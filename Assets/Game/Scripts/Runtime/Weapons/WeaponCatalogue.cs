using System;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Weapons
{
    [CreateAssetMenu(menuName = "Edrath/Weapons/Catalogue P0")]
    public sealed class WeaponCatalogue : ScriptableObject
    {
        public WeaponDefinition[] Weapons = new WeaponDefinition[4];
        public int StartingArrows = 30, MaximumArrows = 99;
        public float PerfectBlockWindow = .18f, CounterWindow = .9f, DodgeCriticalWindow = .9f, DodgeCriticalMultiplier = 1.6f;
        public float BlockBaseCost = 5, BlockCostPerDamage = .5f, BlockDamageMultiplier = .2f, BlockMoveMultiplier = .4f;
        public int RainArrows = 5, ProjectileCapacity = 64, EffectCapacity = 48, VoiceCapacity = 12;
        public float RainDistance = 8, RainRadius = 1.2f, RainHeight = 6;
        public float TrapArmTime = .25f, TrapLifetime = 8, MuzzleHeightFraction = .6f;
        public float ComboResetTime = 1.2f, ComboBufferTime = .2f, ComboQueueStart = .6f;
        public WeaponUpgradeRules Upgrades = new WeaponUpgradeRules();
        public WeaponDefinition Get(WeaponKind kind) => Weapons[(int)kind];
        public void Validate()
        {
            if (Weapons == null || Weapons.Length != 4 || StartingArrows < 0 || StartingArrows > MaximumArrows || MaximumArrows <= 0 || MaximumArrows > 1000000 || RainArrows <= 0 || ProjectileCapacity < RainArrows || EffectCapacity <= 0 || VoiceCapacity <= 0)
                throw new ArgumentException("Four weapons, bounded ammunition and sufficient pools are required.");
            for (int i = 0; i < 4; i++) { if (Weapons[i] == null || (int)Weapons[i].Kind != i) throw new ArgumentException("Catalogue order must match WeaponKind."); Weapons[i].Validate(); }
            if (Get(WeaponKind.Bow).Special.Arrows != RainArrows) throw new ArgumentException("Rain ammunition must match the atomic volley size.");
            foreach (float n in new[] { PerfectBlockWindow, CounterWindow, DodgeCriticalWindow, DodgeCriticalMultiplier, BlockBaseCost,
                BlockCostPerDamage, BlockDamageMultiplier, BlockMoveMultiplier, RainDistance, RainRadius, RainHeight, TrapArmTime, TrapLifetime,
                MuzzleHeightFraction, ComboResetTime, ComboBufferTime, ComboQueueStart }) ResourcePool.RequireNonNegative(n, nameof(WeaponCatalogue));
            if (BlockDamageMultiplier > 1 || BlockMoveMultiplier > 1 || DodgeCriticalMultiplier < 1 || TrapLifetime <= TrapArmTime ||
                MuzzleHeightFraction <= 0 || MuzzleHeightFraction >= 1 || PerfectBlockWindow <= 0 || CounterWindow <= 0 || ComboQueueStart >= 1)
                throw new ArgumentException("Invalid block, critical, trap, muzzle or combo rules.");
            Upgrades.Validate();
        }
    }
}
