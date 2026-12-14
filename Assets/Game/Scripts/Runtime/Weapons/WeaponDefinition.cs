using System;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Weapons
{
    public enum WeaponKind { Staff, Axe, Rapier, Bow }
    public enum WeaponMove { Basic, Strong, Special, Trap }
    public enum UpgradeBranch { Offensive, Technical, Special }

    [Serializable]
    public sealed class WeaponAttackRules
    {
        public float Damage = 1, DefenseDamage, Duration = .5f, Stamina, Mana;
        public int Arrows;
        public float Range = 2, ArcDegrees = 60, ProjectileSpeed = 20, Radius = .08f, BurstRadius, StaggerSeconds, Cooldown;
        public float Windup = .25f, ActiveEnd = .55f, MoveMultiplier;
        public float ChargeMinimum = .15f, ChargeMaximum = 1.2f;
        public float MinimumChargeDamage = .5f;
        public int ExtraPiercingTargets;
        public WeaponAttackRules Copy() => (WeaponAttackRules)MemberwiseClone();
        public void Validate()
        {
            foreach (float n in new[] { Damage, DefenseDamage, Duration, Stamina, Mana, Range, ArcDegrees, ProjectileSpeed, Radius,
                BurstRadius, StaggerSeconds, Cooldown, Windup, ActiveEnd, MoveMultiplier, ChargeMinimum, ChargeMaximum, MinimumChargeDamage })
                ResourcePool.RequireNonNegative(n, nameof(WeaponAttackRules));
            if (Damage <= 0 || Duration <= 0 || Range <= 0 || ArcDegrees > 360 || Windup >= ActiveEnd || ActiveEnd > 1 ||
                MoveMultiplier > 1 || MinimumChargeDamage > 1 || ChargeMaximum <= 0 || ChargeMinimum > ChargeMaximum || Arrows < 0 || ExtraPiercingTargets < 0)
                throw new ArgumentException("Invalid provisional weapon attack rules.");
        }
    }

    [CreateAssetMenu(menuName = "Edrath/Weapons/Weapon P0")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        public WeaponKind Kind;
        public string DisplayName;
        public WeaponAttackRules Basic = new WeaponAttackRules(), Strong = new WeaponAttackRules(), Special = new WeaponAttackRules(), Trap;
        public string OffensiveBranch, TechnicalBranch, SpecialBranch;
        public float[] BasicComboMultipliers = { 1 };
        public WeaponAttackRules Rules(WeaponMove move) => move == WeaponMove.Basic ? Basic : move == WeaponMove.Strong ? Strong : move == WeaponMove.Special ? Special : Trap;
        public bool ChargesStrong => Kind == WeaponKind.Staff || Kind == WeaponKind.Bow;
        public void Validate()
        {
            if (!Enum.IsDefined(typeof(WeaponKind), Kind) || string.IsNullOrWhiteSpace(DisplayName)) throw new ArgumentException("Weapon identity required.");
            Basic.Validate(); Strong.Validate(); Special.Validate();
            if (BasicComboMultipliers == null || BasicComboMultipliers.Length == 0) throw new ArgumentException("Basic combo required.");
            foreach (float n in BasicComboMultipliers) { ResourcePool.RequireNonNegative(n, nameof(BasicComboMultipliers)); if (n <= 0) throw new ArgumentException("Combo damage multiplier must be positive."); }
            if (Kind == WeaponKind.Bow) { if (Trap == null) throw new ArgumentException("Bow trap rules required."); Trap.Validate(); }
            if ((Kind == WeaponKind.Staff || Kind == WeaponKind.Bow) && (Basic.ProjectileSpeed <= 0 || Strong.ProjectileSpeed <= 0 || Special.ProjectileSpeed <= 0)) throw new ArgumentException("Ranged attacks need a positive projectile speed.");
        }
    }
}
