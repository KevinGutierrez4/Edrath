using UnityEngine;

namespace Edrath.Enemies
{
    public enum EnemyTacticalIntent { None,Approach,Attack,AwaitOpening,Flank,KeepDistance,Assist,CounterWindow }
    // Scores only legal attacks on the brain's decision tick. No damage, navigation or target transforms here.
    public static class EnemyTacticalDecision
    {
        public static float Score(EnemyRole role,EnemyAttackDefinition attack,EnemyCombatObservation observation,float distance,bool repeated,int repetitions,float repeatPenalty)
        {
            float score=1+attack.SelectionWeight;
            if(repeated)score-=repeatPenalty*Mathf.Min(3,repetitions);
            if(attack.Delivery==EnemyDelivery.HealAllies)return score+3;
            if(attack.Delivery==EnemyDelivery.Melee)score+=Mathf.Clamp01(1-distance/attack.Range)*.3f;
            if(observation.Has(PlayerCombatCue.Strong|PlayerCombatCue.Special|PlayerCombatCue.Charge|PlayerCombatCue.Vulnerable))score+=.4f;
            if(observation.Has(PlayerCombatCue.Guard)&&attack.DefenseDamage>0)score+=.5f;
            if(observation.Has(PlayerCombatCue.Charge|PlayerCombatCue.Ranged)&&attack.Delivery==EnemyDelivery.Projectile)score+=.35f;
            if(observation.Has(PlayerCombatCue.WeaponSwitch))score+=.15f;
            if(observation.Valid&&(observation.Weapon==Edrath.Weapons.WeaponKind.Staff||observation.Weapon==Edrath.Weapons.WeaponKind.Bow)&&attack.Delivery==EnemyDelivery.Melee)score+=.25f;
            if(observation.Valid&&observation.Weapon==Edrath.Weapons.WeaponKind.Rapier&&attack.Delivery==EnemyDelivery.Melee)score+=(1-Mathf.Clamp01(attack.Windup))*.3f;
            if(role==EnemyRole.Elite&&attack.Damage>=15&&observation.Has(PlayerCombatCue.Strong|PlayerCombatCue.Special|PlayerCombatCue.Charge))score+=.35f;
            if(role==EnemyRole.Support&&attack.Delivery!=EnemyDelivery.HealAllies)score-=.2f;
            return score;
        }
    }
}
