using System.Collections.Generic;
using Edrath.Character;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Enemies
{
    public enum EnemyAttackStage { Idle, Windup, Active, Recovery }
    [DisallowMultipleComponent]
    public sealed partial class EnemyAttackController:MonoBehaviour
    {
        private struct Payload { public EnemyAttackDefinition Definition;public float Until; }
        private EnemyActor actor;private WeaponWorld world;private float started,readyAt,nextCleanup;private bool emitted,subscribed;
        private readonly HashSet<IDamageReceiver> hits=new HashSet<IDamageReceiver>();
        private readonly Dictionary<ulong,Payload> payloads=new Dictionary<ulong,Payload>();private readonly List<ulong> expired=new List<ulong>();
        private static ulong sequence;
        EnemyRepertoireDriver repertoire;
        readonly Dictionary<EnemyAttackDefinition,float> lastUses=new Dictionary<EnemyAttackDefinition,float>();
        public EnemyRepertoireDriver Repertoire=>repertoire;
        public ulong NextRepertoireHitId()=>++sequence;
        // The room may nominate its defining attack. Only its first legal use receives priority.
        public string OpeningPattern { get; set; }
        public bool OpeningPending(EnemyAttackDefinition attack) =>
            !string.IsNullOrEmpty(OpeningPattern) && attack.Label==OpeningPattern && !lastUses.ContainsKey(attack);
        public float RepertoireSelectionBonus(EnemyAttackDefinition a)=>!lastUses.TryGetValue(a,out var t)?.5f:Mathf.Clamp01((Time.time-t)/20)*.4f;
        private readonly Dictionary<EnemyAttackDefinition,float> cooldowns=new Dictionary<EnemyAttackDefinition,float>();
        public int MissedWindows{get;private set;}
        // Optional campaign coordination adapter; existing arena reservation remains authoritative.
        public System.Func<EnemyAttackDefinition,bool> Permission {get;set;}
        public EnemyAttackDefinition LastRitual {get;private set;}
        float ritualReadyAt;
        public bool CanUse(EnemyAttackDefinition attack,Vector3 point)
        {
            if(!float.IsFinite(point.x)||!float.IsFinite(point.y)||!float.IsFinite(point.z))return false;
            if(attack==null||!Ready||Time.timeScale<=0||actor==null||actor.Vitals==null||!actor.Vitals.Alive||actor.Status.Staggered||world==null)return false;
            if(attack.Delivery==EnemyDelivery.Choreography&&!EnemyRepertoireDriver.SlotAvailable)return false;
            if(Permission!=null&&!Permission(attack))return false;
            if(actor.Status.MagicBlocked&&(attack.Kind&DamageKind.Magic)!=0)return false;
            if(attack.Ultimate&&Time.time<ritualReadyAt)return false;
            if(cooldowns.TryGetValue(attack,out var until)&&Time.time<until)return false;
            if(actor.Brain!=null&&(attack.MinimumPhase>actor.Brain.Phase||attack.MaximumPhase<actor.Brain.Phase))return false;
            float distance=Vector3.ProjectOnPlane(point-transform.position,Vector3.up).magnitude;
            if(distance<attack.MinimumRange||distance>attack.Range)return false;
            if(attack.Delivery==EnemyDelivery.Projectile&&attack.ProjectileRelayHomeOffset.sqrMagnitude>.001f){var relay=actor.Home+attack.ProjectileRelayHomeOffset;return WeaponCollisionQueries.ClearOfSolids(actor.Muzzle,relay,gameObject,Physics.DefaultRaycastLayers)&&WeaponCollisionQueries.ClearOfSolids(relay,point+Vector3.up,gameObject,Physics.DefaultRaycastLayers);}
            return WeaponCollisionQueries.ClearOfSolids(actor.Muzzle,point+Vector3.up,gameObject,Physics.DefaultRaycastLayers);
        }
        public EnemyAttackStage Stage{get;private set;}
        public EnemyAttackDefinition Current{get;private set;}
        public Vector3 LockedDirection{get;private set;}
        public Vector3 LockedPoint{get;private set;}
        public ulong AttackId{get;private set;}
        public int GroundZoneMask{get;private set;}=1;
        public int AttacksStarted{get;private set;}
        public int ConsecutiveUses{get;private set;}
        public float LastStartedAt{get;private set;}=float.NegativeInfinity;
        public int MeleeOffers{get;private set;}
        public int ProjectilesLaunched{get;private set;}
        public event System.Action<EnemyAttackController> Executed;
        public float Elapsed=>Time.time-started;
        public float Progress=>Current==null?0:Mathf.Clamp01(Elapsed/(Current.Windup+Current.ActiveSeconds+Current.Recovery));
        public bool Ready=>Stage==EnemyAttackStage.Idle&&Time.time>=readyAt;
        public void Configure(EnemyActor subject,WeaponWorld shared){actor=subject;world=shared;if(EnemyAbilityCatalogue.Supported(subject.Definition.Id)||Edrath.Xalkora.XalkoraRepertoire.Owns(subject.Definition.Id)){repertoire=GetComponent<EnemyRepertoireDriver>()??gameObject.AddComponent<EnemyRepertoireDriver>();repertoire.Configure(subject,shared);}if(isActiveAndEnabled)Subscribe();}
        private void Subscribe(){if(subscribed||world==null)return;world.Offered+=OnOffered;subscribed=true;}
        private void OnEnable(){Subscribe();}
        private void OnDisable(){if(subscribed&&world!=null)world.Offered-=OnOffered;subscribed=false;Cancel();if(world!=null)world.CancelSource(gameObject);payloads.Clear();}
        public bool TryBegin(EnemyAttackDefinition attack,Vector3 point)
        {
            if(!CanUse(attack,point))return false;
            attack.Validate();if((attack.Delivery==EnemyDelivery.Projectile||attack.Delivery==EnemyDelivery.Radial)&&!world.CanLaunch(attack.ProjectileCount))return false;
            if(actor.Arena!=null&&!actor.Arena.TryReserveAttack(actor,attack,point))return false;
            ConsecutiveUses=Current==attack?ConsecutiveUses+1:1;LastStartedAt=Time.time;
            Current=attack;LockedPoint=point;var forward=Vector3.ProjectOnPlane(point-transform.position,Vector3.up);
            LockedDirection=forward.sqrMagnitude>.001f?forward.normalized:transform.forward;Stage=EnemyAttackStage.Windup;started=Time.time;AttackId=++sequence;AttacksStarted++;emitted=false;hits.Clear();
            lastUses[attack]=Time.time;
            if(attack.Ultimate&&actor.Definition.Id.StartsWith("veldrath:")){
                LastRitual=attack;
                ritualReadyAt=Time.time+attack.Windup+attack.ActiveSeconds+attack.Recovery+attack.Cooldown;
            }
            if(attack.Delivery==EnemyDelivery.Choreography&&(repertoire==null||!repertoire.Begin())){Cancel();return false;}
            GroundZoneMask=1;
            if(attack.Delivery==EnemyDelivery.GroundBurst)for(int i=1;i<attack.GroundZones;i++)
            {
                var center=EnemyAbilityGeometry.Center(attack,LockedPoint,LockedDirection,i);
                if(WeaponCollisionQueries.ClearOfSolids(actor.Muzzle,center+Vector3.up*.7f,gameObject,Physics.DefaultRaycastLayers)&&EnemyAbilityGeometry.SupportedGround(center))GroundZoneMask|=1<<i;
            }
            if(attack.Affliction!=EnemyAffliction.None)payloads[AttackId]=new Payload{Definition=attack,Until=Time.time+attack.Windup+attack.ActiveSeconds+attack.ProjectileRange/Mathf.Max(.1f,attack.ProjectileSpeed)+2};
            return true;
        }
        private DamageHit Hit(Vector3 point,Vector3 direction)
        {
            var kind=Current.Kind;if(Current.Critical)kind|=DamageKind.Critical;
            if(Current.Delivery==EnemyDelivery.Projectile||Current.Delivery==EnemyDelivery.Radial)kind|=DamageKind.Projectile;
            return new DamageHit(Current.Damage*(Current.Critical?Current.CriticalMultiplier:1),gameObject,actor.Vitals.Team,AttackId,direction,point,Current.DefenseDamage,kind);
        }
        private WeaponAttackRules Rules()=>new WeaponAttackRules{Damage=Mathf.Max(.01f,Current.Damage),DefenseDamage=Current.DefenseDamage,Range=Current.Range,ArcDegrees=Current.ArcDegrees,Duration=Current.Windup+Current.ActiveSeconds+Current.Recovery,Windup=Current.Windup/(Current.Windup+Current.ActiveSeconds+Current.Recovery),ActiveEnd=(Current.Windup+Current.ActiveSeconds)/(Current.Windup+Current.ActiveSeconds+Current.Recovery),Radius=Current.ProjectileRadius,ProjectileSpeed=Current.ProjectileSpeed};
        public void Tick()
        {
            if(Time.timeScale<=0)return;
            if(actor==null||!actor.Vitals.Alive||actor.Status.Staggered){Cancel();return;}
            if(Time.time>=nextCleanup){nextCleanup=Time.time+1;expired.Clear();foreach(var p in payloads)if(Time.time>p.Value.Until)expired.Add(p.Key);foreach(var id in expired)payloads.Remove(id);}
            if(Stage==EnemyAttackStage.Idle||Current==null)return;
            float activeEnd=Current.Windup+Current.ActiveSeconds,end=activeEnd+Current.Recovery;
            if(Current.Delivery==EnemyDelivery.Choreography&&repertoire!=null)
            {
                Stage=Elapsed<Current.Windup?EnemyAttackStage.Windup:Elapsed<activeEnd?EnemyAttackStage.Active:EnemyAttackStage.Recovery;
                if(Stage==EnemyAttackStage.Active&&!emitted){emitted=true;Executed?.Invoke(this);if(Stage==EnemyAttackStage.Idle||!actor.Vitals.Alive)return;}
                int before=repertoire.Offers;bool advanced=repertoire.Advance(Elapsed);MeleeOffers+=repertoire.Offers-before;
                if(!advanced){Cancel();return;}
            }
            if(Elapsed<Current.Windup){Stage=EnemyAttackStage.Windup;return;}
            // Never offer damage after the advertised active window, even on a long frame.
            if(Elapsed<activeEnd){Stage=EnemyAttackStage.Active;Emit();}
            else if(!emitted){emitted=true;MissedWindows++;}
            if(Elapsed>=end){Stage=EnemyAttackStage.Idle;readyAt=Time.time+(repertoire!=null?Current.FollowupDelay:Current.Cooldown);cooldowns[Current]=Time.time+Current.Cooldown;repertoire?.Stop();}
            else if(Elapsed>=activeEnd)Stage=EnemyAttackStage.Recovery;
        }
        private void Emit()
        {
            if(Current.Delivery==EnemyDelivery.Melee)
            {
                bool first=!emitted;emitted=true;if(first)Executed?.Invoke(this);MeleeOffers+=world.SweepMelee(actor.Muzzle,LockedDirection,Rules(),actor.Vitals.Team,hits,(p,d)=>Hit(p,d),WeaponKind.Axe);return;
            }
            if(emitted)return;emitted=true;
            Executed?.Invoke(this);
            if(Current.Delivery==EnemyDelivery.Choreography)return;
            if(Current.Delivery==EnemyDelivery.StatusPulse){EmitStatusPulse();return;}
            if(Current.Delivery==EnemyDelivery.GroundBurst)
            {
                for(int i=0;i<Current.GroundZones;i++)
                {
                    if((GroundZoneMask&(1<<i))==0)continue;
                    var center=EnemyAbilityGeometry.Center(Current,LockedPoint,LockedDirection,i);
                    MeleeOffers+=world.SweepGround(center,Current.BurstRadius,actor.Vitals.Team,hits,(p,d)=>Hit(p,d),gameObject);
                }
                return;
            }
            if(Current.Delivery==EnemyDelivery.HealAllies){actor.Arena?.HealAllies(actor,Current.Range,Current.Damage);return;}
            var rules=Rules();rules.Range=Current.ProjectileRange;
            // One hostile volley is one opportunity to dodge/parry, including overlapping projectiles.
            var volleyHits=new HashSet<IDamageReceiver>();
            Vector3 origin=Current.Delivery==EnemyDelivery.Radial?transform.position+Vector3.up*Current.RadialOriginHeight:actor.Muzzle;
            if(Current.Delivery==EnemyDelivery.Projectile&&Current.ProjectileRelayHomeOffset.sqrMagnitude>.001f){origin=actor.Home+Current.ProjectileRelayHomeOffset;if(!WeaponCollisionQueries.ClearOfSolids(actor.Muzzle,origin,gameObject,Physics.DefaultRaycastLayers)||!WeaponCollisionQueries.ClearOfSolids(origin,LockedPoint+Vector3.up,gameObject,Physics.DefaultRaycastLayers))return;}
            for(int i=0;i<Current.ProjectileCount;i++)
            {
                Vector3 direction;
                if(Current.Delivery==EnemyDelivery.Radial)direction=Quaternion.Euler(0,360f*i/Current.ProjectileCount,0)*LockedDirection;
                else{direction=(LockedPoint+Vector3.up-origin).normalized;if(Current.ProjectileCount>1)direction=Quaternion.Euler(0,(i-(Current.ProjectileCount-1)*.5f)*9,0)*direction;}
                if(world.Launch(origin,direction,rules,Hit(origin,direction),WeaponKind.Staff,volleyHits,GetComponent<EnemyAbilityVfx>()?.ProjectileMaterial))ProjectilesLaunched++;
            }
        }
        private void OnOffered(IDamageReceiver receiver,DamageHit hit,bool accepted)
        {
            if(!accepted||hit.Source!=gameObject||!(receiver is Component component))return;
            var status=component.GetComponent<CombatStatusReceiver>();if(status==null)return;
            if(Current?.Delivery==EnemyDelivery.Choreography&&repertoire!=null&&repertoire.Owns(hit.AttackId))
            {
                if(repertoire.FirstStatus(receiver))
                {
                    EnemyStatusCatalogue.Apply(status,Current,gameObject,actor.Vitals.Team);
                    if(actor.Definition.Id.StartsWith("nivoria:")&&(hit.Kind&DamageKind.Cold)!=0&&Current.Affliction!=EnemyAffliction.Chill)status.ApplyDebuff(CombatDebuffKind.Chill,5,1,gameObject,actor.Vitals.Team);
                }
                return;
            }
            bool described=payloads.TryGetValue(hit.AttackId,out var payload);
            if(described)EnemyStatusCatalogue.Apply(status,payload.Definition,gameObject,actor.Vitals.Team);
            // Cold buildup belongs to accepted attack contacts, never to rendered particles.
            if(actor.Definition.Id.StartsWith("nivoria:")&&(hit.Kind&DamageKind.Cold)!=0&&(!described||payload.Definition.Affliction!=EnemyAffliction.Chill))status.ApplyDebuff(CombatDebuffKind.Chill,5,1,gameObject,actor.Vitals.Team);
        }
        public void Cancel()
        {
            repertoire?.Stop();
            if(actor!=null)actor.Arena?.ReleaseIntent(actor);
            if(Stage!=EnemyAttackStage.Idle&&Current!=null){readyAt=Time.time+(repertoire!=null?.65f:Mathf.Max(.25f,Current.Cooldown));cooldowns[Current]=Time.time+Mathf.Max(.25f,Current.Cooldown);}
            Stage=EnemyAttackStage.Idle;hits.Clear();if(world!=null)world.CancelSource(gameObject);payloads.Clear();
        }
    }
}
