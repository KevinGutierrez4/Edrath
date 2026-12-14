using Edrath.Character;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Enemies
{
    [DisallowMultipleComponent]
    public sealed class EnemyActor:MonoBehaviour
    {
        public EnemyDefinition Definition{get;private set;}
        public CharacterVitals Vitals{get;private set;}
        public EnemyDefense Defense{get;private set;}
        public CombatStatusReceiver Status{get;private set;}
        public EnemyLocomotion Mover{get;private set;}
        public EnemyPerception Senses{get;private set;}
        public EnemyAttackController Attack{get;private set;}
        public EnemyBrain Brain{get;private set;}
        public ArenaDirector Arena{get;private set;}
        public ulong SpawnId{get;private set;}
        public Vector3 Home{get;private set;}
        public Vector3 Muzzle=>transform.position+Vector3.up*(Definition.Height*.7f);
        public DamageHit LastHit{get;private set;}
        public float LastDamage{get;private set;}
        public float LastDamageAt{get;private set;}=float.NegativeInfinity;
        public float DeathAt{get;private set;}=float.PositiveInfinity;
        private bool configured,subscribed,deathHandled,ownsDefinition;
        private CharacterGameplayProfile ownedVitals;
        public int Level=>EnemyProgression.Level(Definition);
        public EnemyCategory Category=>EnemyProgression.Category(Definition);
        public bool EncounterActive=>Arena==null||Arena.State==ArenaState.Fighting;
        public void Configure(EnemyDefinition data,CharacterVitals target,WeaponWorld hostileWorld,ArenaDirector owner,ulong spawnId)
        {
            if(configured)throw new System.InvalidOperationException("An enemy life is configured once; re-enabling is not resurrection.");
            var authored=data;data=EnemyAbilityCatalogue.ForLife(data);ownsDefinition=data!=authored;
            var tempo=owner!=null&&owner.Balance!=null?owner.Balance:Resources.Load<CombatBalanceSettings>("CombatBalanceP0");
            if(tempo!=null&&tempo.RetimesAttacks)
            {
                tempo.Validate();
                if(!ownsDefinition){data=Instantiate(data);data.name=authored.name+" [combat tempo]";ownsDefinition=true;}
                tempo.ApplyToPrivateLife(data);
            }
            if(!data.PrototypeOnly){if(!ownsDefinition){data=Instantiate(data);ownsDefinition=true;}ownedVitals=Instantiate(data.Vitals);data.Vitals=ownedVitals;EnemyProgression.Apply(data,Edrath.SceneFlow.Bootstrap.Instance?.Difficulty??Edrath.Progression.CampaignDifficulty.Intermediate);}
            data.Validate();Definition=data;Arena=owner;SpawnId=spawnId;Home=transform.position;
            EnemyCollisionVolumes.Configure(this,data);
            Vitals=GetComponent<CharacterVitals>();Vitals.Configure(data.Vitals,2);
            Defense=GetComponent<EnemyDefense>();Defense.Configure(data);Status=GetComponent<CombatStatusReceiver>();Status.ControlMultiplier=data.ControlDurationMultiplier;
            Mover=GetComponent<EnemyLocomotion>();Mover.Configure(data);Senses=GetComponent<EnemyPerception>();Senses.Configure(data,target);
            Attack=GetComponent<EnemyAttackController>();Attack.Configure(this,hostileWorld);Brain=GetComponent<EnemyBrain>();Brain.Configure(this);
            configured=true;if(isActiveAndEnabled)Subscribe();
            if(!data.PrototypeOnly)(GetComponent<EnemyAttackArt3D>()??gameObject.AddComponent<EnemyAttackArt3D>()).Configure(this,hostileWorld);
            (GetComponent<EnemySoundFeedback>()??gameObject.AddComponent<EnemySoundFeedback>()).Configure(this,hostileWorld);
            if(EnemyAbilityCatalogue.Supported(data.Id)||HuntBestiary.Seal(data.Id)>0)gameObject.AddComponent<EnemyAbilityVfx>().Configure(this,hostileWorld);
            if(EnemyAbilityCatalogue.Supported(data.Id))(GetComponent<AttackStatusIdentityVfx>()??gameObject.AddComponent<AttackStatusIdentityVfx>()).Configure(this);
        }
        private void OnEnable(){if(configured)Subscribe();}
        private void OnDestroy(){if(ownedVitals!=null)Destroy(ownedVitals);if(ownsDefinition&&Definition!=null)Destroy(Definition);}
        private void Subscribe(){if(subscribed)return;Vitals.Damaged+=OnDamaged;Vitals.Died+=OnDied;subscribed=true;}
        private void OnDisable(){if(subscribed){Vitals.Damaged-=OnDamaged;Vitals.Died-=OnDied;subscribed=false;}if(configured){Attack.Cancel();Mover.Stop();}}
        private void OnDamaged(DamageHit hit,float amount){LastHit=hit;LastDamage=amount;LastDamageAt=Time.time;Senses.ThreatDirection(hit.Direction);if(hit.Direction.sqrMagnitude>.01f)Mover.Face(-hit.Direction);}
        private void OnDied()
        {
            if(deathHandled)return;deathHandled=true;DeathAt=Time.time;GuardianFarewell.Begin(this);Brain.Die();Attack.Cancel();Mover.Stop();
            Arena?.HostileWorld.CancelSource(gameObject);foreach(var collider in GetComponentsInChildren<Collider>())collider.enabled=false;
            Arena?.EnemyDied(this,LastHit.SourceTeam);
        }
    }
}
