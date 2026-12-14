using UnityEngine;

namespace Edrath.Character
{
    [CreateAssetMenu(menuName = "Edrath/Character/Provisional gameplay profile")]
    public sealed class CharacterGameplayProfile : ScriptableObject
    {
        [Header("P0: provisional profile authorized on 2026-11-04, not final balance")]
        public float MaximumHealth = 100, MaximumStamina = 100, MaximumMana = 80;
        public float StaminaRecovery = 25, StaminaRecoveryDelay = .6f;
        public float ManaRecovery = 8, ManaRecoveryDelay = 1.5f;
        public float DodgeCost = 20, DodgeDuration = .28f, DodgeSpeed = 8, DodgeCooldown = .35f;
        public float DodgeInvulnerabilityStart = .06f, DodgeInvulnerabilityEnd = .20f;
        public float HurtDuration = .18f, DamageProtection = .45f;
        public float UnarmedAttackDuration = .5f, DeathDuration = .8f;
        public void Validate()
        {
            foreach (float value in new[] { MaximumHealth, MaximumStamina, MaximumMana, StaminaRecovery, StaminaRecoveryDelay,
                ManaRecovery, ManaRecoveryDelay, DodgeCost, DodgeDuration, DodgeSpeed, DodgeCooldown,
                DodgeInvulnerabilityStart, DodgeInvulnerabilityEnd, HurtDuration, DamageProtection, UnarmedAttackDuration, DeathDuration })
                ResourcePool.RequireNonNegative(value, nameof(CharacterGameplayProfile));
            if (MaximumHealth <= 0 || MaximumStamina <= 0 || MaximumMana <= 0 || DodgeDuration <= 0 || DodgeSpeed <= 0 ||
                DodgeCooldown < DodgeDuration || DodgeInvulnerabilityStart > DodgeInvulnerabilityEnd ||
                DodgeInvulnerabilityEnd > DodgeDuration || HurtDuration <= 0 || UnarmedAttackDuration <= 0 || DeathDuration <= 0)
                throw new System.ArgumentException("Invalid character resource/action rules.");
        }
    }
}
