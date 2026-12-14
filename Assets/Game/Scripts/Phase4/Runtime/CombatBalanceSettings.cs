using System;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Enemies
{
    [CreateAssetMenu(menuName="Edrath/Phase4/Encounter balance")]
    public sealed class CombatBalanceSettings:ScriptableObject
    {
        [Tooltip("Seconds after an active window before the next hostile preparation. Indexed by encounter.")]
        public float[] AttackSeparations={.65f,.8f,.55f,.7f};
        [Tooltip("Keep one readable hostile projectile pattern in flight. Healing does not reserve the attack slot.")]
        public bool WaitForHostileProjectiles=true;
        [Header("Enemy attack tempo; applied once to each private life profile")]
        [Range(.5f,1.5f)]public float PreparationMultiplier=1,ExecutionMultiplier=1,RecoveryMultiplier=1;
        [Range(.5f,2)]public float ProjectileSpeedMultiplier=1;
        public bool RetimesAttacks=>PreparationMultiplier!=1||ExecutionMultiplier!=1||RecoveryMultiplier!=1||ProjectileSpeedMultiplier!=1;
        public void ApplyToPrivateLife(EnemyDefinition profile)
        {
            // Caller owns a runtime copy, including the generated regional repertoire.
            foreach(var attack in profile.Attacks)
            {
                attack.Windup=Mathf.Max(.1f,attack.Windup*PreparationMultiplier);
                attack.ActiveSeconds=Mathf.Max(.08f,attack.ActiveSeconds*ExecutionMultiplier);
                attack.Recovery=Mathf.Max(.1f,attack.Recovery*RecoveryMultiplier);
                attack.ProjectileSpeed*=ProjectileSpeedMultiplier;
            }
        }
        [Header("Observed combat and contextual coordination")]
        public float ObservationReaction=.35f,ObservationMemory=1.25f,CounterOpportunity=.5f;
        public float IntentLifetime=.4f,WaitingPriority=.75f,RepeatPenalty=.45f;
        public float RepositionInterval=.9f,RepositionSeconds=.55f,RepositionDistance=1.3f,RepositionCooldown=1.5f;
        public float Separation(int wave,float fallback)=>wave>=0&&wave<AttackSeparations.Length?AttackSeparations[wave]:fallback;
        public void Validate()
        {
            foreach(float n in new[]{PreparationMultiplier,ExecutionMultiplier,RecoveryMultiplier})
                if(!float.IsFinite(n)||n<.5f||n>1.5f)throw new ArgumentException("Attack tempo multiplier must be between .5 and 1.5.");
            if(!float.IsFinite(ProjectileSpeedMultiplier)||ProjectileSpeedMultiplier<.5f||ProjectileSpeedMultiplier>2)throw new ArgumentException("Invalid hostile projectile tempo.");
            if(AttackSeparations==null||AttackSeparations.Length!=4)throw new ArgumentException("Four existing encounters required.");
            foreach(float n in AttackSeparations){ResourcePool.RequireNonNegative(n,nameof(AttackSeparations));if(n<.2f||n>3)throw new ArgumentException("Encounter separation must be between .2 and 3 seconds.");}
            foreach(float n in new[]{ObservationReaction,ObservationMemory,CounterOpportunity,IntentLifetime,WaitingPriority,RepeatPenalty,RepositionInterval,RepositionSeconds,RepositionDistance,RepositionCooldown})ResourcePool.RequireNonNegative(n,nameof(CombatBalanceSettings));
            if(ObservationReaction<.2f||ObservationMemory<ObservationReaction||IntentLifetime<.2f||WaitingPriority<=0||RepeatPenalty>2||RepositionInterval<.25f||RepositionSeconds<.2f||RepositionDistance<=0||RepositionCooldown<RepositionSeconds)throw new ArgumentException("Invalid contextual coordination timing.");
        }
    }
}
