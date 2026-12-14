using System;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Enemies
{
    public enum EnemyRole { Normal, Armored, Ranged, Flying, Afflicter, Support, Elite, Boss }
    public enum EnemyDelivery { Melee, Projectile, Radial, HealAllies, GroundBurst, StatusPulse, Choreography }
    public enum EnemyAffliction { None, Poison, Exposed, Slow, Exhaustion, Frailty, Silence, Chill, Root }
    [Serializable] public sealed class EnemyAttackDefinition
    {
        public string Label="Golpe de ensayo";
        public string RepertoireId="";
        public float FollowupDelay { get; internal set; } = .65f;
        public bool Vocal=>Delivery==EnemyDelivery.StatusPulse||RepertoireId=="new_auto_wolf_roar"||RepertoireId=="new_auto_frost_howl"||RepertoireId=="new_auto_spectre_wail";
        public EnemyDelivery Delivery;
        public float Damage=10,DefenseDamage,Range=1.6f,ArcDegrees=80,Windup=.55f,ActiveSeconds=.18f,Recovery=.8f,Cooldown=.5f;
        public float ProjectileSpeed=8,ProjectileRadius=.12f,ProjectileRange=14,BurstRadius=3;
        [Tooltip("Height above the actor root for a radial projectile ring, independent of sprite/actor height.")]
        public float RadialOriginHeight=1;
        public int ProjectileCount=1,MinimumPhase=1;
        public float MinimumRange;
        [Header("Authored area abilities")]
        public int GroundZones=1;
        public int GroundFormation;
        public bool Ultimate;
        public float SelectionWeight;
        public int MaximumPhase=2;
        [Tooltip("Optional reflected shot relay relative to the initial home position. Zero preserves existing attacks.")]
        public Vector3 ProjectileRelayHomeOffset;
        public bool Critical;
        public float CriticalMultiplier=1.5f;
        public DamageKind Kind=DamageKind.Physical;
        public EnemyAffliction Affliction;
        public float StatusDuration=3,StatusDamage=2;
        public float StatusStrength=.3f;
        public Color Telegraph=new Color32(191,120,75,255);
        public void Validate()
        {
            if(Delivery==EnemyDelivery.Choreography&&(string.IsNullOrWhiteSpace(RepertoireId)||!RepertoireId.StartsWith("new_auto_")))throw new ArgumentException("Reviewed choreography id required.");
            if(GroundZones<1||GroundZones>3||GroundFormation<0||GroundFormation>2||!float.IsFinite(SelectionWeight)||SelectionWeight<0||SelectionWeight>1||Delivery==EnemyDelivery.GroundBurst&&(BurstRadius<.4f||BurstRadius>3.5f))throw new ArgumentException("Invalid authored area ability.");
            if(!float.IsFinite(ProjectileRelayHomeOffset.x)||!float.IsFinite(ProjectileRelayHomeOffset.y)||!float.IsFinite(ProjectileRelayHomeOffset.z)||ProjectileRelayHomeOffset.magnitude>20)throw new ArgumentException("Invalid projectile relay");
            foreach(float n in new[]{Damage,DefenseDamage,Range,MinimumRange,ArcDegrees,Windup,ActiveSeconds,Recovery,Cooldown,ProjectileSpeed,ProjectileRadius,ProjectileRange,BurstRadius,CriticalMultiplier,StatusDuration,StatusDamage,StatusStrength})ResourcePool.RequireNonNegative(n,nameof(EnemyAttackDefinition));
            ResourcePool.RequireNonNegative(RadialOriginHeight,nameof(RadialOriginHeight));if(RadialOriginHeight<.1f||RadialOriginHeight>3)throw new ArgumentException("Radial height must be between .1 and 3 metres.");
            if(string.IsNullOrWhiteSpace(Label)||Range<=0||ArcDegrees>360||Windup<.1f||ActiveSeconds<=0||Recovery<=0||ProjectileCount<1||ProjectileCount>16||MinimumPhase<1||MinimumPhase>2||MaximumPhase<MinimumPhase||MaximumPhase>2||MinimumRange>=Range||CriticalMultiplier<1)throw new ArgumentException("Invalid enemy prototype attack.");
        }
    }
    [CreateAssetMenu(menuName="Edrath/Phase4/Enemy prototype profile")]
    public sealed class EnemyDefinition:ScriptableObject
    {
        [Range(0,40)] public int Level;
        public EnemyCategory Category;
        [Min(0)] public int Experience;
        public bool ExperienceIsEncounterBudget;
        public string Id,DisplayName;
        public EnemyRole Role;
        public bool PrototypeOnly=true;
        public string CanonicalDesignReference;
        public ActorDirectionalArt DirectionalArt;
        public CharacterGameplayProfile Vitals;
        public float MaximumDefense,ArmoredDamageMultiplier=.25f,PhysicalMultiplier=1,MagicMultiplier=1,ControlDurationMultiplier=1;
        [Header("Combat balance: armor by damage kind and recovery punish")]
        public float MagicArmorMultiplier=.25f,RecoveryArmorMultiplier=.25f,PreciseRecoveryMultiplier=1;
        public float Radius=.35f,Height=1.5f,HoverHeight,PatrolSpeed=1.3f,ChaseSpeed=2.7f;
        public float SightRange=7,KeepSightRange=9,SightAngle=110,KeepSightAngle=150,ReactionSeconds=.3f,MemorySeconds=2.5f,LeashRadius=16;
        public float DecisionInterval=.1f,RepathInterval=.25f,PatrolWait=.8f,PreferredDistance;
        [Header("AI routes: local offsets from the initial pose; empty = hold post")]
        public Vector3[] PatrolOffsets = { new Vector3(-1.3f,0,0), new Vector3(1.3f,0,0) };
        public float[] PatrolWaits = Array.Empty<float>();
        public float Acceleration=8, TurnSpeed=360, ArrivalDistance=.2f;
        [Header("Search and bounded navigation recovery")]
        public float SearchSeconds=3, SearchAngle=65, InvestigationTravelSeconds=8, ReturnTravelSeconds=12, ReacquireDelay=1;
        public float StuckSeconds=2, ProgressDistance=.08f, NavigationRetrySeconds=.8f;
        public int NavigationRetryCount=2;
        public float PhaseTwoFraction=.5f,PhaseChangeSeconds=1;
        public int Coins=5,BasicMaterials=1,EliteMaterials,BossMaterials;
        public Color Accent=new Color32(96,122,133,255);
        public Sprite[] Views=new Sprite[8];
        public EnemyAttackDefinition[] Attacks=Array.Empty<EnemyAttackDefinition>();
        public void Validate()
        {
            if(Level<0||Level>40||!Enum.IsDefined(typeof(EnemyCategory),Category)||Experience<0)throw new ArgumentException("Invalid enemy progression");
            if(string.IsNullOrWhiteSpace(Id)||string.IsNullOrWhiteSpace(DisplayName)||Vitals==null||!PrototypeOnly&&(string.IsNullOrWhiteSpace(CanonicalDesignReference)||DirectionalArt==null||!DirectionalArt.Complete)||Attacks==null||Attacks.Length==0)throw new ArgumentException("Enemy vitals, attacks and explicit prototype/canonical art provenance required.");
            Vitals.Validate();foreach(float n in new[]{MaximumDefense,ArmoredDamageMultiplier,PhysicalMultiplier,MagicMultiplier,ControlDurationMultiplier,Radius,Height,HoverHeight,PatrolSpeed,ChaseSpeed,SightRange,KeepSightRange,SightAngle,KeepSightAngle,ReactionSeconds,MemorySeconds,LeashRadius,DecisionInterval,RepathInterval,PatrolWait,PreferredDistance,PhaseTwoFraction,PhaseChangeSeconds})ResourcePool.RequireNonNegative(n,nameof(EnemyDefinition));
            foreach(float n in new[]{MagicArmorMultiplier,RecoveryArmorMultiplier,PreciseRecoveryMultiplier})ResourcePool.RequireNonNegative(n,nameof(EnemyDefinition));
            if(MagicArmorMultiplier>1||RecoveryArmorMultiplier>1||PreciseRecoveryMultiplier<1||PreciseRecoveryMultiplier>2)throw new ArgumentException("Invalid armor/recovery balance.");
            if(ArmoredDamageMultiplier>1||PhysicalMultiplier>1||MagicMultiplier>1||ControlDurationMultiplier>1||Radius<=0||Height<Radius*2||SightRange<=0||KeepSightRange<SightRange||SightAngle>360||KeepSightAngle<SightAngle||KeepSightAngle>360||DecisionInterval<.05f||RepathInterval<.1f||PhaseTwoFraction<=0||PhaseTwoFraction>=1||Coins<0||BasicMaterials<0||EliteMaterials<0||BossMaterials<0)throw new ArgumentException("Invalid enemy prototype data.");
            foreach(float n in new[]{Acceleration,TurnSpeed,ArrivalDistance,SearchSeconds,SearchAngle,InvestigationTravelSeconds,ReturnTravelSeconds,ReacquireDelay,StuckSeconds,ProgressDistance,NavigationRetrySeconds})
                ResourcePool.RequireNonNegative(n,nameof(EnemyDefinition));
            if(PatrolOffsets==null||PatrolWaits==null||(PatrolWaits.Length!=0&&PatrolWaits.Length!=PatrolOffsets.Length)||
                PatrolSpeed<=0||ChaseSpeed<=0||Acceleration<=0||TurnSpeed<=0||ArrivalDistance<=0||SearchAngle>180||
                InvestigationTravelSeconds<=0||ReturnTravelSeconds<=0||StuckSeconds<.1f||ProgressDistance<=0||
                NavigationRetrySeconds<.1f||NavigationRetryCount<0||NavigationRetryCount>8)
                throw new ArgumentException("Invalid enemy route/search/navigation settings.");
            foreach(var point in PatrolOffsets)
                foreach(float n in new[]{point.x,point.y,point.z})
                    if(float.IsNaN(n)||float.IsInfinity(n))throw new ArgumentException("Patrol points must be finite.");
            foreach(float wait in PatrolWaits)ResourcePool.RequireNonNegative(wait,nameof(PatrolWaits));
            foreach(var attack in Attacks){if(attack==null)throw new ArgumentException("Null attack");attack.Validate();}
        }
    }
}
