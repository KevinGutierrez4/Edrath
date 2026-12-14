using System;
using Edrath.Character;

namespace Edrath.Weapons
{
    public enum UpgradeMaterial { Coins, Basic, Biome, Tool, Elite, Boss, Core }

    [Serializable]
    public sealed class WeaponSaveState
    {
        public int Equipped, Arrows = 30;
        public int[] Levels = new int[12], Materials = new int[7];
        public bool[] Known = { true, false, false, false }, LegendaryQuestCertified = new bool[4];
        public float[] SpecialCooldownRemaining = new float[4];
        public float TrapCooldownRemaining;
        public WeaponSaveState Copy() => new WeaponSaveState { Equipped = Equipped, Arrows = Arrows, Levels = (int[])Levels.Clone(), Materials = (int[])Materials.Clone(), Known = (bool[])Known.Clone(), LegendaryQuestCertified = (bool[])LegendaryQuestCertified.Clone(), SpecialCooldownRemaining = (float[])SpecialCooldownRemaining.Clone(), TrapCooldownRemaining = TrapCooldownRemaining };
        public static WeaponSaveState New(WeaponKind weapon, int arrows = 30)
        {
            var result = new WeaponSaveState { Equipped = (int)weapon, Arrows = arrows, Known = new bool[4] }; result.Known[(int)weapon] = true; result.Validate(); return result;
        }
        public void Validate()
        {
            if (Equipped < 0 || Equipped > 3 || Arrows < 0 || Arrows > 1000000 || Levels == null || Levels.Length != 12 || Materials == null || Materials.Length != 7 ||
                Known == null || Known.Length != 4 || !Known[Equipped] || LegendaryQuestCertified == null || LegendaryQuestCertified.Length != 4 || SpecialCooldownRemaining == null || SpecialCooldownRemaining.Length != 4) throw new ArgumentException("Invalid weapon save state.");
            foreach (int level in Levels) if (level < 0 || level > 4) throw new ArgumentException("Weapon branch level must be between zero and four.");
            foreach (int count in Materials) if (count < 0 || count > 1000000) throw new ArgumentException("Material count is out of range.");
            foreach (float n in SpecialCooldownRemaining) ResourcePool.RequireNonNegative(n, nameof(SpecialCooldownRemaining));
            ResourcePool.RequireNonNegative(TrapCooldownRemaining, nameof(TrapCooldownRemaining));
        }
    }

    [Serializable]
    public sealed class UpgradeTierCost
    {
        public int Coins, Basic, Biome, Tool, Elite, Boss, Core;
        public int[] Counts() => new[] { Coins, Basic, Biome, Tool, Elite, Boss, Core };
    }
    [Serializable]
    public sealed class WeaponUpgradeRules
    {
        public UpgradeTierCost[] Tiers = {
            new UpgradeTierCost { Coins = 50, Basic = 3 }, new UpgradeTierCost { Coins = 100, Biome = 2, Tool = 1 },
            new UpgradeTierCost { Coins = 200, Elite = 1, Boss = 1 }, new UpgradeTierCost { Coins = 300, Core = 1 } };
        public float OffensiveDamage = .1f, TechnicalCostReduction = .08f, StaffAreaControl = .1f, AxeDefenseDamage = .2f,
            AxeStagger = .1f, RapierMobility = .05f, RapierCritical = .12f, RapierCounterWindow = .1f, RapierDodgeCostReduction = .05f,
            BowTrapControl = .15f, SpecialDamage = .12f, SpecialCooldownReduction = .08f;
        public int BowPiercingTechnicalLevel = 2;
        public void Validate()
        {
            if (Tiers == null || Tiers.Length != 4) throw new ArgumentException("Four upgrade tiers required.");
            foreach (var tier in Tiers) { if (tier == null) throw new ArgumentException("Missing upgrade cost."); foreach (int count in tier.Counts()) if (count < 0 || count > 1000000) throw new ArgumentException("Invalid upgrade cost."); }
            foreach (float n in new[] { OffensiveDamage, TechnicalCostReduction, StaffAreaControl, AxeDefenseDamage, AxeStagger, RapierMobility,
                RapierCritical, RapierCounterWindow, RapierDodgeCostReduction, BowTrapControl, SpecialDamage, SpecialCooldownReduction })
                ResourcePool.RequireNonNegative(n, nameof(WeaponUpgradeRules));
            if (TechnicalCostReduction >= .25f || SpecialCooldownReduction >= .25f || RapierDodgeCostReduction >= .25f || BowPiercingTechnicalLevel < 1 || BowPiercingTechnicalLevel > 4)
                throw new ArgumentException("Upgrade reductions must leave a positive cost/cooldown.");
        }
    }

    // Upgrade costs only. This is not the future inventory/economy or quest implementation.
    public sealed class WeaponProgression
    {
        private readonly int[] levels, materials;
        private readonly bool[] certification;
        private readonly WeaponUpgradeRules balance;
        public WeaponProgression(WeaponSaveState saved, WeaponUpgradeRules rules = null)
        { saved.Validate(); balance = rules ?? new WeaponUpgradeRules(); balance.Validate(); levels = (int[])saved.Levels.Clone(); materials = (int[])saved.Materials.Clone(); certification = (bool[])saved.LegendaryQuestCertified.Clone(); }
        private static void ValidateKind(WeaponKind kind) { if (!Enum.IsDefined(typeof(WeaponKind), kind)) throw new ArgumentOutOfRangeException(nameof(kind)); }
        private static void ValidateBranch(UpgradeBranch branch) { if (!Enum.IsDefined(typeof(UpgradeBranch), branch)) throw new ArgumentOutOfRangeException(nameof(branch)); }
        public int Level(WeaponKind kind, UpgradeBranch branch) { ValidateKind(kind); ValidateBranch(branch); return levels[(int)kind * 3 + (int)branch]; }
        public int Material(UpgradeMaterial material) => materials[(int)material];
        public bool TryExchangeMaterials(int[] delta)
        {
            if(delta==null||delta.Length!=materials.Length)return false;
            for(int i=0;i<materials.Length;i++)if((long)materials[i]+delta[i]<0||(long)materials[i]+delta[i]>1000000)return false;
            for(int i=0;i<materials.Length;i++)materials[i]+=delta[i];return true;
        }
        public void GrantFixtureMaterial(UpgradeMaterial material, int count)
        { if (count < 0 || count > 1000000 - materials[(int)material]) throw new ArgumentOutOfRangeException(nameof(count)); materials[(int)material] += count; }
        public void CertifyQuestFromVerifiedProgression(WeaponKind kind) { ValidateKind(kind); certification[(int)kind] = true; }
        public int[] Costs(int nextLevel)
        {
            if (nextLevel < 1 || nextLevel > 4) throw new ArgumentOutOfRangeException(nameof(nextLevel)); return balance.Tiers[nextLevel - 1].Counts();
        }
        public bool TryUpgrade(WeaponKind kind, UpgradeBranch branch, out string reason)
        {
            ValidateKind(kind); ValidateBranch(branch); int index = (int)kind * 3 + (int)branch, next = levels[index] + 1; reason = null;
            if (next > 4) { reason = "Rama al máximo."; return false; }
            if (next == 4 && !certification[(int)kind]) { reason = "Requiere una misión legendaria certificada; el ensayo no la completa."; return false; }
            var costs = Costs(next);
            for (int i = 0; i < 7; i++) if (materials[i] < costs[i]) { reason = "Faltan monedas o materiales para este escalón."; return false; }
            for (int i = 0; i < 7; i++) materials[i] -= costs[i]; levels[index] = next; return true;
        }
        public WeaponAttackRules Resolve(WeaponDefinition weapon, WeaponMove move)
        {
            var original = weapon.Rules(move); if (original == null) throw new ArgumentException("Move not available."); var rules = original.Copy();
            int offense = Level(weapon.Kind, UpgradeBranch.Offensive), technical = Level(weapon.Kind, UpgradeBranch.Technical), special = Level(weapon.Kind, UpgradeBranch.Special);
            rules.Damage *= 1 + balance.OffensiveDamage * offense;
            rules.Stamina *= 1 - balance.TechnicalCostReduction * technical; rules.Mana *= 1 - balance.TechnicalCostReduction * technical;
            if (weapon.Kind == WeaponKind.Staff) { rules.BurstRadius *= 1 + balance.StaffAreaControl * technical; rules.StaggerSeconds *= 1 + balance.StaffAreaControl * technical; }
            if (weapon.Kind == WeaponKind.Axe) { rules.DefenseDamage *= 1 + balance.AxeDefenseDamage * technical; rules.StaggerSeconds *= 1 + balance.AxeStagger * technical; }
            if (weapon.Kind == WeaponKind.Rapier) rules.MoveMultiplier = Math.Min(1, rules.MoveMultiplier + balance.RapierMobility * technical);
            if (weapon.Kind == WeaponKind.Bow) { if (technical >= balance.BowPiercingTechnicalLevel && move != WeaponMove.Trap) rules.ExtraPiercingTargets++; if (move == WeaponMove.Trap) rules.StaggerSeconds *= 1 + balance.BowTrapControl * technical; }
            if (move == WeaponMove.Special) { rules.Damage *= 1 + balance.SpecialDamage * special; rules.Cooldown *= 1 - balance.SpecialCooldownReduction * special; }
            rules.Validate(); return rules;
        }
        public void WriteTo(WeaponSaveState saved)
        { saved.Levels = (int[])levels.Clone(); saved.Materials = (int[])materials.Clone(); saved.LegendaryQuestCertified = (bool[])certification.Clone(); }
    }
}
