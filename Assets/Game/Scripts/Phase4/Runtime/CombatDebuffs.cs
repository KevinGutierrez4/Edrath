using Edrath.Character;
using UnityEngine;

namespace Edrath.Enemies
{
    public enum CombatDebuffKind { Exposed, Slow, Exhaustion, Frailty, Silence, Chill }
    public sealed partial class CombatStatusReceiver
    {
        readonly float[] debuffUntil={float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity};
        readonly float[] debuffStrength=new float[6];
        int coldStacks;
        public string LastIdentity{get;private set;}="";
        public void Identify(GameObject source){LastIdentity=source!=null?source.GetComponent<EnemyActor>()?.Definition?.Id??"":"";}
        public float FrozenUntil{get;private set;}=float.NegativeInfinity;
        public float FreezeImmuneUntil{get;private set;}=float.NegativeInfinity;
        public CombatDebuffKind LastDebuff{get;private set;}
        public bool Frozen=>Time.time<FrozenUntil;
        public string Summary=>Frozen?"CONGELADO":Rooted?"ENRAIZADO":HasDebuff(CombatDebuffKind.Exposed)?"DEFENSA -"+Mathf.RoundToInt(Strength(CombatDebuffKind.Exposed)*100)+"%":MagicBlocked?"SILENCIO":ChillStacks>0?"FRIO "+ChillStacks+"/3":HasDebuff(CombatDebuffKind.Slow)?"LENTITUD":HasDebuff(CombatDebuffKind.Exhaustion)?"AGOTAMIENTO":HasDebuff(CombatDebuffKind.Frailty)?"FRAGILIDAD":Poisoned?"VENENO":"";
        public bool ActionsLocked=>Frozen;
        public int ChillStacks=>HasDebuff(CombatDebuffKind.Chill)?coldStacks:0;
        public bool MagicBlocked=>HasDebuff(CombatDebuffKind.Silence);
        public float StaminaCostMultiplier=>1+Strength(CombatDebuffKind.Exhaustion);
        public float MovementMultiplier=>Rooted||Staggered?0:Mathf.Min(1-Strength(CombatDebuffKind.Slow),1-ChillStacks*.12f);
        public bool HasDebuff(CombatDebuffKind kind)=>Time.time<debuffUntil[(int)kind];
        public float Remaining(CombatDebuffKind kind)=>Mathf.Max(0,debuffUntil[(int)kind]-Time.time);
        public float Strength(CombatDebuffKind kind)=>HasDebuff(kind)?debuffStrength[(int)kind]:0;
        public float Incoming(DamageHit hit,float defendedAmount)
        {
            if(defendedAmount<=0)return 0; // Parry and absolute immunity remain absolute.
            // Restore a fraction of prevented damage. No extra damage when nothing was mitigated.
            float result=defendedAmount+Mathf.Max(0,hit.Amount-defendedAmount)*Strength(CombatDebuffKind.Exposed);
            if((hit.Kind&DamageKind.Magic)!=0)result*=1+Strength(CombatDebuffKind.Frailty);
            return result;
        }
        public bool ApplyDebuff(CombatDebuffKind kind,float seconds,float strength,GameObject source,int team)
        {
            if(!System.Enum.IsDefined(typeof(CombatDebuffKind),kind))throw new System.ArgumentOutOfRangeException(nameof(kind));
            ResourcePool.RequireNonNegative(seconds,nameof(seconds));ResourcePool.RequireNonNegative(strength,nameof(strength));
            if(vitals==null||!vitals.Alive||!isActiveAndEnabled||Time.timeScale<=0||seconds<=0||strength<=0||team==vitals.Team||(vitals.ActionInvulnerability?.Invoke()??false))return false;
            if(source!=null&&source.transform.IsChildOf(transform))return false;
            if(kind==CombatDebuffKind.Chill&&Time.time<FreezeImmuneUntil)return false;
            int index=(int)kind;bool wasActive=HasDebuff(kind);LastDebuff=kind;Identify(source);
            debuffUntil[index]=Mathf.Max(debuffUntil[index],Time.time+Mathf.Min(12,seconds));
            debuffStrength[index]=Mathf.Max(wasActive?debuffStrength[index]:0,Mathf.Min(.65f,strength));
            if(kind==CombatDebuffKind.Chill)
            {
                coldStacks=(wasActive?coldStacks:0)+Mathf.Clamp(Mathf.CeilToInt(strength),1,2);
                if(coldStacks>=3)
                {
                    FrozenUntil=Time.time+.65f*Mathf.Clamp01(ControlMultiplier);FreezeImmuneUntil=Time.time+3;
                    coldStacks=0;debuffUntil[index]=float.NegativeInfinity;
                    GetComponent<CharacterActions>()?.CancelPreparedAttack(Time.time);
                }
            }
            StatusApplied?.Invoke(this);return true;
        }
        void ClearDebuffs()
        {for(int i=0;i<debuffUntil.Length;i++){debuffUntil[i]=float.NegativeInfinity;debuffStrength[i]=0;}coldStacks=0;LastIdentity="";FrozenUntil=FreezeImmuneUntil=float.NegativeInfinity;}
    }
}
