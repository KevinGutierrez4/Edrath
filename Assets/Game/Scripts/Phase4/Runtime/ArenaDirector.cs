using System;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Player;
using Edrath.Weapons;
using Edrath.UI;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Enemies
{
    public enum ArenaState { Ready, Fighting, Intermission, Victory, Defeated }
    [Serializable] public sealed class EnemySpawn { public EnemyRole Role;public string DefinitionId;public Vector3 Position;public float Yaw=180; }
    [Serializable] public sealed class ArenaWave { public string Label;public EnemySpawn[] Enemies; }
    [DefaultExecutionOrder(600)] public sealed partial class ArenaDirector:MonoBehaviour
    {
        [SerializeField]private ProtagonistSceneBinding binding;
        public EnemyDefinition[] Profiles;
        public ArenaWave[] Waves;
        public bool AutoStartAtDemoThreshold=true;
        public WeaponFxLibrary HostileEffects;
        public Material SpriteMaterial,TelegraphMaterial,ShadowMaterial;
        private static ulong spawnSequence;
        private readonly List<EnemyActor> actors=new List<EnemyActor>();
        private readonly Dictionary<EnemyActor,int> authoredOrigins=new Dictionary<EnemyActor,int>();
        public int AuthoredSpawnIndex(EnemyActor actor)=>actor!=null&&authoredOrigins.TryGetValue(actor,out int index)?index:-1;
        public IReadOnlyList<EnemyActor> Actors=>actors;
        public ProtagonistSceneBinding Binding=>binding;
        public ProtagonistController Player=>binding!=null?binding.Player:null;
        public CharacterVitals PlayerVitals{get;private set;}
        public WeaponCombat PlayerCombat{get;private set;}
        public WeaponWorld HostileWorld{get;private set;}
        public EncounterRewards Rewards{get;private set;}=new EncounterRewards();
        public Func<EnemyActor,int,bool> RewardSink { get; set; }
        public event Action<EnemyActor,float> AllyHealed;
        public ArenaState State{get;private set;}=ArenaState.Ready;
        public int WaveIndex{get;private set;}=-1;
        public string Message{get;private set;}="Cruza el umbral para comenzar.";
        public int EnemiesAlive{get{int n=0;foreach(var actor in actors)if(actor!=null&&actor.Vitals.Alive)n++;return n;}}
        public int SupportPulses{get;private set;}
        [Min(0)] public float AttackSeparation=.35f;
        public CombatBalanceSettings Balance{get;private set;}
        public float CurrentAttackSeparation=>Balance!=null?Balance.Separation(WaveIndex,AttackSeparation):AttackSeparation;
        private float nextHostileAttack;
        public bool TryReserveAttack(EnemyActor owner,EnemyAttackDefinition attack,Vector3? point=null)
        {
            if(owner==null||attack==null||owner.Arena!=this||!owner.isActiveAndEnabled||!owner.Vitals.Alive||Time.timeScale<=0)return false;
            if(attack.Delivery==EnemyDelivery.HealAllies||State!=ArenaState.Fighting)return true;
            RegisterIntent(owner,attack,point??owner.Senses.LastKnownPosition);
            if(Time.time<nextHostileAttack)return false;
            // Veldrath packs can threaten from two roles, with staggered readable preparations.
            // Bosses, mixed-region encounters and diagnostic profiles retain their original reservation.
            bool pack=ReadableVeldrathPack(owner);
            if(pack)
            {
                if(!PackProjectileLaneOpen(owner,attack))return false;
                int committed=0;
                foreach(var other in actors)if(other!=null&&other!=owner&&other.Vitals.Alive&&other.Attack.Current!=null&&other.Attack.Current.Delivery!=EnemyDelivery.HealAllies&&
                    (other.Attack.Stage==EnemyAttackStage.Windup||other.Attack.Stage==EnemyAttackStage.Active))
                {
                    committed++;
                }
                if(committed>=2)return false;
                // The owner's existing attack is excluded by CanUse/Ready. One current ally plus this owner is the cap.
            }
            if(Balance!=null&&Balance.WaitForHostileProjectiles&&HostileWorld!=null&&HostileWorld.ActiveShots>0&&(!pack||attack.Delivery==EnemyDelivery.Projectile||attack.Delivery==EnemyDelivery.Radial))return false;
            foreach(var other in actors)
                if(other!=null&&other!=owner&&other.Vitals.Alive&&
                    (other.Attack.Stage==EnemyAttackStage.Windup||other.Attack.Stage==EnemyAttackStage.Active)&&
                    other.Attack.Current!=null&&other.Attack.Current.Delivery!=EnemyDelivery.HealAllies&&!pack)return false;
            if(!OwnsNextOpportunity(owner))return false;
            GrantOpportunity(owner);
            nextHostileAttack=Time.time+(pack?Mathf.Max(.75f,CurrentAttackSeparation):attack.Windup+attack.ActiveSeconds+CurrentAttackSeparation);return true;
        }
        bool ReadableVeldrathPack(EnemyActor owner)
        {
            if(owner.Definition.PrototypeOnly||!owner.Definition.Id.StartsWith("veldrath:")||owner.Definition.Role==EnemyRole.Boss)return false;
            int alive=0;
            foreach(var actor in actors)if(actor!=null&&actor.Vitals.Alive)
            {if(actor.Definition.PrototypeOnly||!actor.Definition.Id.StartsWith("veldrath:")||actor.Definition.Role==EnemyRole.Boss)return false;alive++;}
            return alive>1;
        }
        bool PackProjectileLaneOpen(EnemyActor owner,EnemyAttackDefinition attack)
        {
            if(attack.Delivery!=EnemyDelivery.Projectile&&attack.Delivery!=EnemyDelivery.Radial)return true;
            if(Balance!=null&&Balance.WaitForHostileProjectiles&&HostileWorld!=null&&HostileWorld.ActiveShots>0)return false;
            foreach(var other in actors)if(other!=null&&other!=owner&&other.Vitals.Alive&&other.Attack.Current!=null&&
                (other.Attack.Stage==EnemyAttackStage.Windup||other.Attack.Stage==EnemyAttackStage.Active)&&
                (other.Attack.Current.Delivery==EnemyDelivery.Projectile||other.Attack.Current.Delivery==EnemyDelivery.Radial))return false;
            return true;
        }
        public void ConfigureScene(ProtagonistSceneBinding scene,EnemyDefinition[] profiles,ArenaWave[] waves){binding=scene;Profiles=profiles;Waves=waves;}
        private void Start()
        {
            if(binding==null||Profiles==null||Profiles.Length==0||Waves==null||Waves.Length==0)throw new InvalidOperationException("Arena configuration missing.");
            foreach(var p in Profiles)p.Validate();PlayerVitals=Player.GetComponent<CharacterVitals>();PlayerCombat=Player.GetComponent<WeaponCombat>();
            Balance=Resources.Load<CombatBalanceSettings>("CombatBalanceP0");if(Balance!=null)Balance.Validate();
            // Keep the initialized customization/arsenal adapters for the existing pause menu,
            // while the demo supplies its own uncluttered HUD. No original scene is changed.
            foreach(var root in gameObject.scene.GetRootGameObjects())if(root.name=="CharacterPrototypeHud")
            {var group=root.GetComponent<CanvasGroup>();if(group==null)group=root.AddComponent<CanvasGroup>();group.alpha=0;group.interactable=false;group.blocksRaycasts=false;}
            if(Edrath.SceneFlow.Bootstrap.Instance==null||!Edrath.SceneFlow.Bootstrap.Instance.IsWorldCampaign)
                foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))PlayerCombat.UnlockForTraining(kind);
            if(Player.GetComponent<CombatStatusReceiver>()==null)Player.gameObject.AddComponent<CombatStatusReceiver>();
            HostileWorld=gameObject.AddComponent<WeaponWorld>();HostileWorld.Configure(gameObject,PlayerCombat.Catalogue,HostileEffects);
            PlayerVitals.Died+=PlayerDied;gameObject.AddComponent<ArenaHud>().Initialize(this);
        }
        private void Update()
        {
            if(AutoStartAtDemoThreshold&&State==ArenaState.Ready&&PlayerVitals!=null&&PlayerVitals.Alive&&Player.transform.position.z>=-3)StartNextWave();
        }
        // A roaming patrol uses the same AI and loot sink without advancing a dungeon checkpoint.
        ArenaWave[] mainRoute;
        public int PatrolRoom {get;private set;}=-1;
        public bool StartPatrol(ArenaWave wave,int room)
        {
            if(State!=ArenaState.Ready||WaveIndex!=-1||mainRoute!=null||Waves.Length==0)return false;
            foreach(var spawn in wave.Enemies){
                EnemySpawnResolver.Resolve(Profiles,spawn);
                if(!NavMesh.SamplePosition(spawn.Position,out var spot,1f,NavMesh.AllAreas))return false;
            }
            mainRoute=Waves;Waves=(ArenaWave[])mainRoute.Clone();Waves[0]=wave;PatrolRoom=room;
            if(StartNextWave())return true;
            EndPatrol();return false;
        }
        void EndPatrol()
        {
            if(mainRoute==null)return;
            Waves=mainRoute;mainRoute=null;PatrolRoom=-1;WaveIndex=-1;
        }
        public bool StartNextWave()
        {
            if(HostileWorld==null||PlayerVitals==null||!PlayerVitals.Alive||(State!=ArenaState.Ready&&State!=ArenaState.Intermission))return false;
            int next=WaveIndex+1;if(next>=Waves.Length)return false;
            // Resolve before clearing a live encounter or advancing its state. No fallback for a mistyped explicit ID.
            var wave=Waves[next];var resolved=new EnemyDefinition[wave.Enemies.Length];
            for(int i=0;i<resolved.Length;i++)resolved[i]=EnemySpawnResolver.Resolve(Profiles,wave.Enemies[i]);
            ClearActors();ResetCoordination();nextHostileAttack=0;WaveIndex=next;State=ArenaState.Fighting;Message=Waves[next].Label;
            for(int i=0;i<wave.Enemies.Length;i++)
            {
                var spawn=wave.Enemies[i];var actor=Spawn(resolved[i],spawn.Position,Quaternion.Euler(0,spawn.Yaw,0));authoredOrigins.Add(actor,i);
            }
            return true;
        }
        public bool RestoreEncounterCheckpoint(int completed)
        {
            if(HostileWorld==null||completed<0||completed>Waves.Length)return false;
            EndPatrol();ClearActors();HostileWorld.ClearTransients();nextHostileAttack=0;WaveIndex=completed-1;
            State=completed==Waves.Length?ArenaState.Victory:completed==0?ArenaState.Ready:ArenaState.Intermission;
            Message=completed==Waves.Length?"Encuentros de referencia despejados.":"Explora el siguiente sector.";return true;
        }
        public EnemyActor Spawn(EnemyDefinition definition,Vector3 position,Quaternion facing)
        {
            if(!NavMesh.SamplePosition(position,out var sample,2,NavMesh.AllAreas))throw new InvalidOperationException("Enemy spawn is outside the baked arena navigation: "+position);
            var root=new GameObject(definition.Id+"_"+(spawnSequence+1));root.SetActive(false);root.transform.SetParent(transform,false);root.transform.SetPositionAndRotation(sample.position,facing);
            var body=root.AddComponent<CapsuleCollider>();body.radius=definition.Radius;body.height=definition.Height;body.center=Vector3.up*(definition.Height*.5f);
            var rb=root.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;rb.interpolation=RigidbodyInterpolation.None;
            root.AddComponent<NavMeshAgent>();root.AddComponent<CharacterVitals>();root.AddComponent<EnemyDefense>();root.AddComponent<CombatStatusReceiver>();root.AddComponent<EnemyLocomotion>();root.AddComponent<EnemyPerception>();root.AddComponent<EnemyAttackController>();root.AddComponent<EnemyBrain>();
            var actor=root.AddComponent<EnemyActor>();actor.Configure(definition,PlayerVitals,HostileWorld,this,++spawnSequence);
            // EnemyActor configures one explicit hurt capsule, independent of its solid body.
            root.AddComponent<EnemyPresentation>().Configure(actor,binding.CameraRig.Output,SpriteMaterial,TelegraphMaterial,ShadowMaterial);
            actors.Add(actor);root.SetActive(true);return actor;
        }
        public void EnemyDied(EnemyActor actor,int sourceTeam)
        {
            if(!actors.Contains(actor))return;
            ReleaseIntent(actor);
            bool rewarded=RewardSink!=null?RewardSink(actor,sourceTeam):Rewards.TryClaim(actor.SpawnId,sourceTeam,actor.Definition,PlayerCombat.Progression);
            if(rewarded)Message="Recompensa de sesión: +"+actor.Definition.Coins+" monedas · "+actor.Definition.DisplayName;
            if(State==ArenaState.Fighting&&EnemiesAlive==0&&mainRoute!=null){
                EndPatrol();ResetCoordination();State=ArenaState.Ready;Message="Paso despejado";return;
            }
            if(State==ArenaState.Fighting&&EnemiesAlive==0){State=WaveIndex==Waves.Length-1?ArenaState.Victory:ArenaState.Intermission;Message=State==ArenaState.Victory?"Encuentro completado · prototipo de Fase 4":"Sector despejado. Puedes preparar el siguiente encuentro.";}
        }
        public EnemyActor WoundedAlly(EnemyActor owner,float range)
        {
            EnemyActor result=null;float least=.999f;
            foreach(var other in actors)if(other!=null&&other!=owner&&other.isActiveAndEnabled&&other.Vitals.Alive&&other.Vitals.Health.Fraction<least&&(other.transform.position-owner.transform.position).sqrMagnitude<=range*range&&WeaponCollisionQueries.ClearOfSolids(owner.Muzzle,other.Muzzle,owner.gameObject,Physics.DefaultRaycastLayers))
            {result=other;least=other.Vitals.Health.Fraction;}
            return result;
        }
        public void HealAllies(EnemyActor owner,float range,float amount)
        {
            bool healed=false;foreach(var other in actors)if(other!=null&&other!=owner&&other.isActiveAndEnabled&&other.Vitals.Alive&&(other.transform.position-owner.transform.position).sqrMagnitude<=range*range&&WeaponCollisionQueries.ClearOfSolids(owner.Muzzle,other.Muzzle,owner.gameObject,Physics.DefaultRaycastLayers))
            {float restored=other.Vitals.Health.Restore(amount);if(restored>0){healed=true;if(AllyHealed!=null)foreach(Action<EnemyActor,float> observer in AllyHealed.GetInvocationList())try{observer(other,restored);}catch(Exception error){Debug.LogException(error);}}}
            if(healed)SupportPulses++;
        }
        public bool Prepare()
        {
            if(PlayerVitals==null||!PlayerVitals.Alive||(State!=ArenaState.Ready&&State!=ArenaState.Intermission))return false;
            PlayerVitals.RestoreAtRest();PlayerCombat.Ammunition.Add(PlayerCombat.Ammunition.Maximum-PlayerCombat.Ammunition.Count);Message="Recursos y flechas preparados expresamente para el ensayo.";return true;
        }
        public bool Equip(WeaponKind kind)=>PlayerCombat!=null&&PlayerCombat.TryEquip(kind);
        private void PlayerDied(){State=ArenaState.Defeated;ResetCoordination();Message="Has caído. Reiniciar conserva la partida original.";HostileWorld.ClearTransients();foreach(var enemy in actors)if(enemy!=null){enemy.Attack.Cancel();enemy.Mover.Stop();}}
        public bool Restart()
        {
            if(State==ArenaState.Fighting||PlayerVitals==null)return false;
            ClearActors();HostileWorld.ClearTransients();Rewards=new EncounterRewards();WaveIndex=-1;State=ArenaState.Ready;
            binding.ResetTrial();Prepare();return true;
        }
        private void ClearActors(){ResetCoordination();authoredOrigins.Clear();foreach(var enemy in actors)if(enemy!=null){enemy.gameObject.SetActive(false);Destroy(enemy.gameObject);}actors.Clear();}
        private void OnDestroy(){if(PlayerVitals!=null)PlayerVitals.Died-=PlayerDied;}
    }
}
