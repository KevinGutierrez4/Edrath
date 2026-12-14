using System;
using Edrath.Character;

namespace Edrath.Weapons
{
    public sealed class AmmunitionReserve
    {
        public int Maximum { get; }
        public int Count { get; private set; }
        public AmmunitionReserve(int maximum, int count)
        {
            if (maximum <= 0 || count < 0 || count > maximum) throw new ArgumentOutOfRangeException(nameof(count)); Maximum = maximum; Count = count;
        }
        public bool CanSpend(int amount) { if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount)); return Count >= amount; }
        public bool TrySpend(int amount) { if (!CanSpend(amount)) return false; Count -= amount; return true; }
        public int Add(int amount) { if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount)); int applied = Math.Min(Maximum - Count, amount); Count += applied; return applied; }
    }

    public static class WeaponPayment
    {
        public static bool CanPay(CharacterVitals vitals, AmmunitionReserve ammo, WeaponAttackRules rules) => vitals.Alive &&
            (rules.Mana <= 0 || !(vitals.Afflictions?.MagicBlocked ?? false)) &&
            vitals.Stamina.CanSpend(vitals.StaminaCost(rules.Stamina)) && vitals.Mana.CanSpend(rules.Mana) && ammo.CanSpend(rules.Arrows);
        // One main-thread transaction: all preconditions precede every mutation.
        public static bool TryPay(CharacterVitals vitals, AmmunitionReserve ammo, WeaponAttackRules rules, float now)
        {
            rules.Validate(); ResourcePool.RequireNonNegative(now, nameof(now));
            if (!CanPay(vitals, ammo, rules)) return false;
            vitals.Stamina.TrySpend(vitals.StaminaCost(rules.Stamina), now); vitals.Mana.TrySpend(rules.Mana, now); ammo.TrySpend(rules.Arrows); return true;
        }
    }
}
