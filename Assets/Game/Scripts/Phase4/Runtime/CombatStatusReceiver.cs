using Edrath.Character;
using UnityEngine;

namespace Edrath.Enemies
{
    // An adapter over the existing vitals. Root locks movement; stagger also cancels attacks.
    [DisallowMultipleComponent,RequireComponent(typeof(CharacterVitals))]
    public sealed partial class CombatStatusReceiver:MonoBehaviour,ICombatDebuffs
    {
        private CharacterVitals vitals;
        private GameObject poisonSource;private int poisonTeam;private float poisonDamage,nextPoison;
        private static ulong nextStatusAttack;
        public float RootedUntil{get;private set;}=float.NegativeInfinity;
        public float StaggeredUntil{get;private set;}=float.NegativeInfinity;
        public float PoisonedUntil{get;private set;}=float.NegativeInfinity;
        public float ControlMultiplier{get;set;}=1;
        public int PoisonTicks{get;private set;}
        public event System.Action<CombatStatusReceiver> StatusApplied;
        public event System.Action StatusCleared;
        public bool Rooted=>Time.time<RootedUntil||Frozen;
        public bool Staggered=>Time.time<StaggeredUntil||Frozen;
        public bool Poisoned=>Time.time<PoisonedUntil;
        private void Awake()=>vitals=GetComponent<CharacterVitals>();
        private void OnEnable(){if(vitals==null)vitals=GetComponent<CharacterVitals>();vitals.CombatDebuffs=this;vitals.Damaged+=OnDamage;vitals.Restored+=Clear;vitals.Died+=Clear;(GetComponent<AttackStatusIdentityVfx>()??gameObject.AddComponent<AttackStatusIdentityVfx>()).Configure(this);}
        private void OnDisable(){if(vitals!=null){vitals.Damaged-=OnDamage;vitals.Restored-=Clear;vitals.Died-=Clear;if(ReferenceEquals(vitals.CombatDebuffs,this))vitals.CombatDebuffs=null;}Clear();}
        private void OnDamage(DamageHit hit,float amount)
        {
            if(hit.StaggerSeconds<=0)return;
            Identify(hit.Source);
            if((hit.Kind&DamageKind.Trap)!=0)RootedUntil=Mathf.Max(RootedUntil,Time.time+hit.StaggerSeconds*ControlMultiplier);
            else StaggeredUntil=Mathf.Max(StaggeredUntil,Time.time+hit.StaggerSeconds*ControlMultiplier);
            StatusApplied?.Invoke(this);
        }
        public void ApplyPoison(GameObject source,int sourceTeam,float seconds,float damagePerTick)
        {
            ResourcePool.RequireNonNegative(seconds,nameof(seconds));ResourcePool.RequireNonNegative(damagePerTick,nameof(damagePerTick));
            if(!vitals.Alive||seconds<=0||damagePerTick<=0||sourceTeam==vitals.Team)return;
            if(!Poisoned)nextPoison=Time.time+1;
            PoisonedUntil=Mathf.Max(PoisonedUntil,Time.time+seconds);poisonDamage=Mathf.Max(poisonDamage,damagePerTick);poisonSource=source;poisonTeam=sourceTeam;Identify(source);
            StatusApplied?.Invoke(this);
        }
        private void Update()
        {
            if(Time.timeScale<=0||!vitals.Alive||!Poisoned||Time.time<nextPoison)return;
            // One tick per rendered step; no accumulated catch-up burst after a hitch or pause.
            nextPoison=Time.time+1;PoisonTicks++;
            vitals.Receive(new DamageHit(poisonDamage,poisonSource,poisonTeam,++nextStatusAttack,point:transform.position+Vector3.up,kind:DamageKind.Magic));
        }
        public void Clear(){RootedUntil=StaggeredUntil=PoisonedUntil=float.NegativeInfinity;poisonDamage=0;poisonSource=null;ClearDebuffs();StatusCleared?.Invoke();}
        public bool RemovePoison()
        {if(Time.timeScale<=0||!vitals.Alive||!Poisoned)return false;PoisonedUntil=float.NegativeInfinity;poisonDamage=0;poisonSource=null;StatusCleared?.Invoke();return true;}
        public bool ApplyRoot(float seconds)
        =>ApplyRoot(seconds,null);
        public bool ApplyRoot(float seconds,GameObject source)
        {ResourcePool.RequireNonNegative(seconds,nameof(seconds));if(Time.timeScale<=0||!vitals.Alive||seconds<=0)return false;Identify(source);RootedUntil=Mathf.Max(RootedUntil,Time.time+seconds*ControlMultiplier);StatusApplied?.Invoke(this);return true;}
    }
}
