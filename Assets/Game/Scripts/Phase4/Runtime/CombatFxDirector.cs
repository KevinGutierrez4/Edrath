using System;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Enemies
{
    // Scene-local adapter: observes combat results, never offers damage or changes an action.
    [DefaultExecutionOrder(450)] public sealed class CombatFxDirector:MonoBehaviour
    {
        ArenaDirector arena;readonly List<CombatFxActor> actors=new List<CombatFxActor>();
        readonly List<WeaponWorld> worlds=new List<WeaponWorld>();
        readonly Queue<WeaponCombat> releases=new Queue<WeaponCombat>();
        struct Context{public WeaponKind Kind;public WeaponMove Move;public float Until;}
        readonly Dictionary<(GameObject,ulong),Context> contexts=new Dictionary<(GameObject,ulong),Context>();
        readonly List<(GameObject,ulong)> expired=new List<(GameObject,ulong)>();
        public CombatFxPool Pool{get;private set;}
        public int DamageSignals{get;private set;}public int DefenseSignals{get;private set;}public int ReleaseSignals{get;private set;}
        public int DamageEffects{get;private set;}public Vector3 LastDamagePosition{get;private set;}
        public int StatusSignals{get;private set;}public int DeathSignals{get;private set;}public int BossPhaseSignals{get;private set;}
        public string LastEffect{get;private set;}public Vector3 LastPosition{get;private set;}
        public readonly Dictionary<string,int> EventCounts=new Dictionary<string,int>();
        public readonly Dictionary<string,int> EffectCounts=new Dictionary<string,int>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.path!=Edrath.Core.PhaseFourScenes.CombatDemo&&scene.path!=Edrath.Core.PhaseOneScenes.PrototypeRoom&&scene.path!=Edrath.Inventory.PhaseSixScenes.Demo&&!Edrath.Core.PhaseSevenScenes.IsCampaignPath(scene.path))return;
            foreach(var root in scene.GetRootGameObjects())if(root.GetComponent<CombatFxDirector>()!=null)return;
            var library=Resources.Load<CombatFxLibrary>("CombatFxApproved");if(library==null)return;
            var go=new GameObject("CombatFX_EventDirector");SceneManager.MoveGameObjectToScene(go,scene);
            var director=go.AddComponent<CombatFxDirector>();director.Pool=go.AddComponent<CombatFxPool>();director.Pool.Configure(library);
            director.gameObject.AddComponent<Phase234FxBinding>().Configure(director);
        }
        void LateUpdate()
        {
            if(!discovered){discovered=true;foreach(var root in gameObject.scene.GetRootGameObjects()){if(arena==null)arena=root.GetComponentInChildren<ArenaDirector>();if(player==null)player=root.GetComponentInChildren<Edrath.Player.ProtagonistController>();}}
            if(arena==null){if(player!=null){var combat=player.GetComponent<WeaponCombat>();if(combat!=null){BindWorld(combat.World);BindActor(player.GetComponent<CharacterVitals>(),null);}}}
            else if(arena.PlayerCombat!=null&&arena.HostileWorld!=null){
            BindWorld(arena.PlayerCombat.World);BindWorld(arena.HostileWorld);
            BindActor(arena.PlayerVitals,null);foreach(var actor in arena.Actors)if(actor!=null)BindActor(actor.Vitals,actor);
            }
            foreach(var world in worlds)if(world!=null)world.SetFeedbackAudioPaused(Time.timeScale<=0);
            while(releases.Count>0){var combat=releases.Dequeue();if(combat!=null&&combat.isActiveAndEnabled&&combat.GetComponent<CharacterVitals>().Alive)PresentRelease(combat);}
            for(int i=actors.Count-1;i>=0;i--)if(actors[i]==null)actors.RemoveAt(i);
            expired.Clear();foreach(var c in contexts)if(c.Value.Until<Time.time)expired.Add(c.Key);foreach(var key in expired)contexts.Remove(key);
        }
        void BindActor(CharacterVitals vitals,EnemyActor enemy)
        {
            if(vitals==null||vitals.GetComponent<CombatFxActor>()!=null)return;
            if(enemy==null && vitals.TryGetComponent<WeaponCombat>(out _) && !vitals.TryGetComponent<PlayerWeaponArt3D>(out _))
                vitals.gameObject.AddComponent<PlayerWeaponArt3D>();
            var adapter=vitals.gameObject.AddComponent<CombatFxActor>();adapter.Bind(this,vitals,enemy);actors.Add(adapter);
        }
        bool discovered;Edrath.Player.ProtagonistController player;
        void BindWorld(WeaponWorld world)
        {
            if(world==null||worlds.Contains(world))return;worlds.Add(world);world.IntegratedFeedback=true;
            world.ProjectileLaunched+=Projectile;world.SurfaceImpacted+=Surface;world.TransientsCleared+=Clear;world.SourceCancelled+=Cancel;
        }
        public void Count(string name){EventCounts.TryGetValue(name,out int n);EventCounts[name]=n+1;}
        public bool Emit(string id,Vector3 point,GameObject owner,int priority=1,bool detached=false,Vector3 direction=default,bool attackCue=false,float visualScale=1f)
        {
            if(!isActiveAndEnabled)return false;
            var flat=Vector3.ProjectOnPlane(direction,Vector3.up);var rotation=flat.sqrMagnitude>.001f?Quaternion.LookRotation(flat):Quaternion.identity;
            if(!Pool.Play(id,point,owner,priority,detached,rotation,attackCue,visualScale))return false;
            LastEffect=id;LastPosition=point;EffectCounts.TryGetValue(id,out int n);EffectCounts[id]=n+1;return true;
        }
        void Projectile(DamageHit hit,WeaponKind kind)
        {
            var combat=hit.Source!=null?hit.Source.GetComponent<WeaponCombat>():null;
            if(contexts.Count>=256){expired.Clear();foreach(var p in contexts)if(p.Value.Until<Time.time)expired.Add(p.Key);foreach(var k in expired)contexts.Remove(k);}
            if(contexts.Count<256)contexts[(hit.Source,hit.AttackId)]=new Context{Kind=kind,Move=combat!=null?combat.Move:WeaponMove.Basic,Until=Time.time+15};
        }
        Context Resolve(DamageHit hit)
        {
            if(contexts.TryGetValue((hit.Source,hit.AttackId),out var c))return c;
            var combat=hit.Source!=null?hit.Source.GetComponent<WeaponCombat>():null;
            return new Context{Kind=combat!=null?combat.Equipped:WeaponKind.Axe,Move=combat!=null?combat.Move:WeaponMove.Basic};
        }
        void Surface(DamageHit hit,WeaponKind kind)
        {
            Count("surface");var c=Resolve(hit);string id=(hit.Kind&DamageKind.Cold)!=0?CombatFxIds.Frost:(hit.Kind&DamageKind.Heat)!=0?CombatFxIds.Ember:kind==WeaponKind.Bow?(c.Move==WeaponMove.Basic?CombatFxIds.Arrow:CombatFxIds.Burst):CombatFxIds.Seal;
            Emit(id,hit.Point,hit.Source,1,true,hit.Direction);
        }
        public void Release(WeaponCombat combat)
        {
            ReleaseSignals++;Count(combat.Equipped+"/"+combat.Move+"/release");
            releases.Enqueue(combat);
        }
        void PresentRelease(WeaponCombat combat)
        {
            // Existing projected hand registration is read only. A muzzle remains the actual
            // projectile origin; the held sprite's socket is used for melee contact preparation.
            var sockets=combat.GetComponent<WeaponHandSockets>();Vector3 hand=sockets!=null&&sockets.RightHand!=null?sockets.RightHand.position:combat.Muzzle;
            switch(combat.Equipped)
            {
                case WeaponKind.Axe:if(combat.Move==WeaponMove.Special)Emit(CombatFxIds.Dust,combat.transform.position+Vector3.up*.08f,combat.gameObject,0,attackCue:true);break;
                case WeaponKind.Rapier:Emit(combat.Move==WeaponMove.Special?CombatFxIds.Precise:CombatFxIds.Thrust,hand,combat.gameObject,0,direction:combat.AttackDirection,attackCue:true,visualScale:.42f);break;
                case WeaponKind.Bow:Emit(combat.Move==WeaponMove.Basic?CombatFxIds.Arrow:combat.Move==WeaponMove.Strong?CombatFxIds.Discharge:CombatFxIds.Burst,combat.Muzzle,combat.gameObject,0,direction:combat.AttackDirection,attackCue:true);break;
                case WeaponKind.Staff:Emit(combat.Move==WeaponMove.Special?CombatFxIds.Runes:combat.Move==WeaponMove.Strong?CombatFxIds.Seal:CombatFxIds.Motes,combat.Move==WeaponMove.Special?combat.transform.position+Vector3.up*.05f:combat.Muzzle,combat.gameObject,0,attackCue:true);break;
            }
        }
        public void Damage(CharacterVitals target,EnemyActor enemy,DamageHit hit,float amount)
        {
            DamageSignals++;Count("damage");var c=Resolve(hit);string id;
            var sourceEnemy=hit.Source!=null?hit.Source.GetComponent<EnemyActor>():null;
            var spatial=sourceEnemy!=null?sourceEnemy.GetComponent<EnemyAbilityVfx>():null;
            if(spatial!=null&&spatial.Ready){if(spatial.PresentContact(hit.Point,hit.Direction)){DamageEffects++;LastDamagePosition=hit.Point;}return;}
            if(sourceEnemy!=null&&sourceEnemy.Definition.Role==EnemyRole.Afflicter&&(hit.Kind&DamageKind.Projectile)==0&&target.GetComponent<CombatStatusReceiver>()?.Poisoned==true){Count("poison-tick");return;}
            if((hit.Kind&DamageKind.Critical)!=0){id=CombatFxIds.Critical;Count("critical");}
            else if((hit.Kind&DamageKind.Heat)!=0)id=CombatFxIds.Ember;
            else if((hit.Kind&DamageKind.Cold)!=0)id=CombatFxIds.Frost;
            else if(enemy!=null&&enemy.Defense.Defense>0){id=enemy.Definition.Role==EnemyRole.Armored?CombatFxIds.Frost:CombatFxIds.Iron;Count("armor");}
            else if(hit.Source!=null&&hit.Source.GetComponent<WeaponCombat>()!=null)
                id=c.Kind==WeaponKind.Axe?(c.Move==WeaponMove.Basic?CombatFxIds.Iron:CombatFxIds.Forge):c.Kind==WeaponKind.Rapier?CombatFxIds.Thrust:c.Kind==WeaponKind.Bow?(c.Move==WeaponMove.Basic?CombatFxIds.Arrow:CombatFxIds.Burst):CombatFxIds.Seal;
            else id=(hit.Kind&DamageKind.Magic)!=0?CombatFxIds.Ember:CombatFxIds.Iron;
            // Keep the explicit contact supplied by the damage event; never move projectile
            // impacts to an invented socket or a predicted future position.
            var point=hit.Point;if(Emit(id,point,target.gameObject,(hit.Kind&DamageKind.Critical)!=0?3:2,detached:!target.Alive,direction:hit.Direction)){DamageEffects++;LastDamagePosition=point;}
        }
        public void Defend(WeaponCombat combat,DamageHit hit,bool parry)
        {
            DefenseSignals++;Count(parry?"parry":"block");
            // A block intercepts at the registered weapon hand. The incoming hurt-capsule
            // contact can lie behind the protagonist's opaque billboard in the rear view.
            var sockets=combat.GetComponent<WeaponHandSockets>();Vector3 point=hit.Point;
            if(sockets!=null&&sockets.CurrentBinding!=null&&sockets.RightHand!=null&&sockets.LeftHand!=null)point=(sockets.CurrentBinding.LeftHand?sockets.LeftHand:sockets.RightHand).position;
            Emit(parry?CombatFxIds.Parry:CombatFxIds.Block,point,combat.gameObject,3,direction:-hit.Direction);
            combat.World.PlaySound(WeaponKind.Rapier,WeaponMove.Basic,point);
        }
        public void EnemyRelease(EnemyActor enemy)
        {
            ReleaseSignals++;Count(enemy.Definition.Role+"/phase"+enemy.Brain.Phase+"/release");
            var attack=enemy.Attack.Current;
            if(enemy.GetComponent<EnemyAbilityVfx>()?.Ready==true)return; // Canonical casts own their mesh-only discharge; legacy approved cues remain for existing training profiles.
            if(attack.Delivery==EnemyDelivery.HealAllies)Emit(CombatFxIds.Motes,enemy.Muzzle,enemy.gameObject,1,attackCue:true);
            else if(enemy.Definition.Role==EnemyRole.Boss)Emit(enemy.Brain.Phase==1?CombatFxIds.Runes:CombatFxIds.Seal,enemy.Brain.Phase==1?enemy.transform.position+Vector3.up*.05f:enemy.Muzzle,enemy.gameObject,1,attackCue:true);
            else if(attack.Delivery!=EnemyDelivery.Melee)Emit(enemy.Definition.Role==EnemyRole.Afflicter?CombatFxIds.Poison:CombatFxIds.Ember,enemy.Definition.Role==EnemyRole.Afflicter?enemy.transform.position+Vector3.up*.08f:enemy.Muzzle,enemy.gameObject,0,attackCue:true);
        }
        public void Status(CombatStatusReceiver status)
        {
            StatusSignals++;Count(status.Poisoned?"poison":status.Rooted?"root":"stagger");
            if(EnemyAbilityCatalogue.Supported(status.LastIdentity))return; // Canonical status cues own their true 3D meshes.
            // One cue on application, not a permanent cloud or a timer driving gameplay.
            Emit(status.Poisoned?CombatFxIds.Poison:status.Rooted?CombatFxIds.Residue:CombatFxIds.Motes,status.transform.position+Vector3.up*.1f,status.gameObject,0);
        }
        public void Death(CharacterVitals target,EnemyActor enemy)
        {
            DeathSignals++;Count(enemy!=null?enemy.Definition.Role+"/death":"player/death");Pool.CancelOwner(target.gameObject);
            Emit(enemy!=null&&enemy.Definition.Role==EnemyRole.Boss?CombatFxIds.Ash:CombatFxIds.Souls,target.transform.position+Vector3.up*.15f,target.gameObject,3,true);
        }
        public void BossPhase(EnemyActor enemy){BossPhaseSignals++;Count("boss/phase-transition");Pool.CancelOwner(enemy.gameObject);var spatial=enemy.GetComponent<EnemyAbilityVfx>();if(spatial!=null&&spatial.Ready)spatial.PresentPhaseTransition();else Emit(CombatFxIds.Runes,enemy.transform.position+Vector3.up*.05f,enemy.gameObject,2);}
        void Cancel(GameObject source){Pool.CancelAttack(source);}
        public void Clear(){if(Pool!=null)Pool.Clear();contexts.Clear();releases.Clear();}
        void OnDisable()
        {
            foreach(var world in worlds)if(world!=null){world.ProjectileLaunched-=Projectile;world.SurfaceImpacted-=Surface;world.TransientsCleared-=Clear;world.SourceCancelled-=Cancel;world.IntegratedFeedback=false;}
            worlds.Clear();Clear();
        }
    }
    public sealed class CombatFxActor:MonoBehaviour
    {
        CombatFxDirector director;CharacterVitals vitals;EnemyActor enemy;WeaponCombat combat;CombatStatusReceiver status;int phase;bool bound;
        bool defended;ulong defendedId;GameObject defendedSource;EnemyAttackStage previousStage;
        public void Bind(CombatFxDirector owner,CharacterVitals health,EnemyActor hostile)
        {
            director=owner;vitals=health;enemy=hostile;combat=GetComponent<WeaponCombat>();status=GetComponent<CombatStatusReceiver>();phase=enemy!=null?enemy.Brain.Phase:0;bound=true;Subscribe();
        }
        void Subscribe(){vitals.Damaged+=Damaged;vitals.Died+=Died;vitals.Restored+=Restored;if(combat!=null){combat.AttackReleased+=Released;combat.Defended+=Defended;}if(enemy!=null)enemy.Attack.Executed+=Executed;if(status!=null)status.StatusApplied+=Applied;}
        void OnEnable(){if(bound)Subscribe();}
        void OnDisable(){if(!bound)return;vitals.Damaged-=Damaged;vitals.Died-=Died;vitals.Restored-=Restored;if(combat!=null){combat.AttackReleased-=Released;combat.Defended-=Defended;}if(enemy!=null)enemy.Attack.Executed-=Executed;if(status!=null)status.StatusApplied-=Applied;if(director!=null)director.Pool.CancelOwner(gameObject);}
        void Damaged(DamageHit h,float amount){if(director==null)return;if(defended&&h.AttackId==defendedId&&h.Source==defendedSource){defended=false;director.Count("blocked-chip");return;}director.Damage(vitals,enemy,h,amount);}
        void Died(){if(director!=null)director.Death(vitals,enemy);}
        void Restored(){if(director!=null)director.Pool.CancelOwner(gameObject);}
        void Released(WeaponCombat c){if(director!=null)director.Release(c);}
        void Defended(DamageHit h,bool parry){defended=true;defendedId=h.AttackId;defendedSource=h.Source;if(director!=null)director.Defend(combat,h,parry);}
        void Executed(EnemyAttackController a){if(director!=null)director.EnemyRelease(enemy);}
        void Applied(CombatStatusReceiver s){if(director!=null)director.Status(s);}
        void LateUpdate(){if(director==null||enemy==null||!vitals.Alive||Time.timeScale<=0)return;if(phase!=enemy.Brain.Phase){phase=enemy.Brain.Phase;director.BossPhase(enemy);}if(previousStage!=enemy.Attack.Stage&&enemy.Attack.Stage==EnemyAttackStage.Recovery&&enemy.Defense.RecoveryVulnerable){director.Count("boss/recovery");director.Emit(CombatFxIds.Residue,enemy.transform.position+Vector3.up*.05f,gameObject,0);}previousStage=enemy.Attack.Stage;}
    }
}
