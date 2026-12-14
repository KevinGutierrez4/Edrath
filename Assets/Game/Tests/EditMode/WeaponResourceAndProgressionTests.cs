using System;
using System.Linq;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class WeaponResourceAndProgressionTests
    {
        [Test] public void AmmunitionReserveIsBoundedAndCannotSpendOrCreateNegativeArrows()
        {
            var ammo = new AmmunitionReserve(99, 30); Assert.That(ammo.TrySpend(31), Is.False); Assert.That(ammo.Count, Is.EqualTo(30));
            Assert.That(ammo.TrySpend(5), Is.True); Assert.That(ammo.Count, Is.EqualTo(25)); Assert.That(ammo.Add(1000), Is.EqualTo(74)); Assert.That(ammo.Count, Is.EqualTo(99));
            Assert.Throws<ArgumentOutOfRangeException>(() => ammo.TrySpend(-1)); Assert.Throws<ArgumentOutOfRangeException>(() => ammo.Add(-1));
        }
        [Test] public void PayingAVolleyIsAtomicAcrossStaminaManaAndAllFiveArrows()
        {
            var root = new GameObject("PaymentTest"); var profile = ScriptableObject.CreateInstance<CharacterGameplayProfile>();
            try
            {
                var vitals = root.AddComponent<CharacterVitals>(); vitals.Configure(profile); var ammo = new AmmunitionReserve(99, 4);
                var volley = new WeaponAttackRules { Damage = 12, Stamina = 35, Mana = 15, Arrows = 5 };
                Assert.That(WeaponPayment.TryPay(vitals, ammo, volley, 1), Is.False); Assert.That(vitals.Stamina.Value, Is.EqualTo(100)); Assert.That(vitals.Mana.Value, Is.EqualTo(80)); Assert.That(ammo.Count, Is.EqualTo(4));
                ammo.Add(1); Assert.That(WeaponPayment.TryPay(vitals, ammo, volley, 2), Is.True); Assert.That(ammo.Count, Is.Zero); Assert.That(vitals.Stamina.Value, Is.EqualTo(65)); Assert.That(vitals.Mana.Value, Is.EqualTo(65));
                vitals.Stamina.Drain(60, 3); ammo.Add(5); Assert.That(WeaponPayment.TryPay(vitals, ammo, volley, 4), Is.False); Assert.That(ammo.Count, Is.EqualTo(5)); Assert.That(vitals.Mana.Value, Is.EqualTo(65));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(profile); }
        }
        [Test] public void EveryWeaponAndBranchHasIndependentFourTierCostsAndLegendaryQuestGate()
        {
            foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind))) foreach (UpgradeBranch branch in Enum.GetValues(typeof(UpgradeBranch)))
            {
                var saved = WeaponSaveState.New(kind); var progression = new WeaponProgression(saved);
                foreach (UpgradeMaterial material in Enum.GetValues(typeof(UpgradeMaterial))) progression.GrantFixtureMaterial(material, 10000);
                for (int level = 1; level <= 3; level++) { Assert.That(progression.TryUpgrade(kind, branch, out _), Is.True); Assert.That(progression.Level(kind, branch), Is.EqualTo(level)); }
                int core = progression.Material(UpgradeMaterial.Core), coins = progression.Material(UpgradeMaterial.Coins);
                Assert.That(progression.TryUpgrade(kind, branch, out var reason), Is.False); Assert.That(reason, Does.Contain("misión"));
                Assert.That(progression.Material(UpgradeMaterial.Core), Is.EqualTo(core)); Assert.That(progression.Material(UpgradeMaterial.Coins), Is.EqualTo(coins));
                progression.CertifyQuestFromVerifiedProgression(kind); Assert.That(progression.TryUpgrade(kind, branch, out _), Is.True); Assert.That(progression.TryUpgrade(kind, branch, out _), Is.False);
                progression.WriteTo(saved); saved.Validate(); Assert.That(saved.Levels.Count(n => n != 0), Is.EqualTo(1)); Assert.That(saved.Levels[(int)kind * 3 + (int)branch], Is.EqualTo(4));
                Assert.That(new WeaponProgression(saved.Copy()).Level(kind, branch), Is.EqualTo(4));
            }
        }
        [Test] public void FailedUpgradeDoesNotConsumeAnythingAndCostsAreConfigurable()
        {
            var saved = WeaponSaveState.New(WeaponKind.Axe); var balance = new WeaponUpgradeRules(); balance.Tiers[0].Coins = 7; balance.Tiers[0].Basic = 2;
            var progression = new WeaponProgression(saved, balance); progression.GrantFixtureMaterial(UpgradeMaterial.Coins, 7); progression.GrantFixtureMaterial(UpgradeMaterial.Basic, 1);
            Assert.That(progression.TryUpgrade(WeaponKind.Axe, UpgradeBranch.Technical, out _), Is.False); Assert.That(progression.Material(UpgradeMaterial.Coins), Is.EqualTo(7));
            progression.GrantFixtureMaterial(UpgradeMaterial.Basic, 1); Assert.That(progression.TryUpgrade(WeaponKind.Axe, UpgradeBranch.Technical, out _), Is.True);
            Assert.That(progression.Material(UpgradeMaterial.Coins), Is.Zero); Assert.That(progression.Material(UpgradeMaterial.Basic), Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => progression.TryUpgrade((WeaponKind)9, UpgradeBranch.Special, out _));
        }
        [Test] public void UpgradeResolutionDoesNotMutateSharedWeaponDataAndRolesRemainDistinct()
        {
            var weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            try
            {
                weapon.Kind = WeaponKind.Axe; weapon.Basic = new WeaponAttackRules { Damage = 28, DefenseDamage = 25, Stamina = 8, StaggerSeconds = .22f };
                var saved = WeaponSaveState.New(WeaponKind.Axe); saved.Levels[3] = 1; saved.Levels[4] = 2;
                var resolved = new WeaponProgression(saved).Resolve(weapon, WeaponMove.Basic);
                Assert.That(resolved.Damage, Is.EqualTo(30.8f).Within(.001f)); Assert.That(resolved.DefenseDamage, Is.EqualTo(35).Within(.001f)); Assert.That(resolved.Stamina, Is.LessThan(8));
                Assert.That(weapon.Basic.Damage, Is.EqualTo(28)); Assert.That(weapon.Basic.DefenseDamage, Is.EqualTo(25)); Assert.That(weapon.Basic.Stamina, Is.EqualTo(8));
                saved.Equipped = 5; Assert.Throws<ArgumentException>(() => saved.Validate());
            }
            finally { UnityEngine.Object.DestroyImmediate(weapon); }
        }
    }
}
