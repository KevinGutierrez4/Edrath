#if UNITY_EDITOR
using System.Collections;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class WeaponUpgradeJourneyTests : WeaponJourneyFixture
    {
        private void Materials()
        { foreach (UpgradeMaterial material in System.Enum.GetValues(typeof(UpgradeMaterial))) combat.Progression.GrantFixtureMaterial(material, 1000); }
        [UnityTest] public IEnumerator BowTechnicalUpgradePiercesTwoRealTargetsAndStillStopsAtAWall()
        {
            Equip(WeaponKind.Bow); var first = Target(Vector3.forward * 2); var second = Target(Vector3.forward * 4);
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return Complete();
            Assert.That(first.Hits, Is.EqualTo(1)); Assert.That(second.Hits, Is.Zero, "Base arrow stops on first eligible receiver.");
            Materials(); Assert.That(combat.Progression.TryUpgrade(WeaponKind.Bow, UpgradeBranch.Technical, out _), Is.True);
            Assert.That(combat.Progression.TryUpgrade(WeaponKind.Bow, UpgradeBranch.Technical, out _), Is.True);
            first.Vitals.RestoreAtRest(); second.Vitals.RestoreAtRest(); vitals.RestoreAtRest();
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return Complete();
            Assert.That(first.Hits, Is.EqualTo(1)); Assert.That(second.Hits, Is.EqualTo(1), "Technical tier two must pierce one extra receiver in real physics.");
            Assert.That(first.LastHit.Amount, Is.EqualTo(18)); Assert.That(second.LastHit.Amount, Is.EqualTo(18));
            first.Vitals.RestoreAtRest(); second.Vitals.RestoreAtRest(); vitals.RestoreAtRest();
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); objects.Add(wall); wall.transform.position = origin + new Vector3(0, 1.5f, 3); wall.transform.localScale = new Vector3(4, 3, .05f); Physics.SyncTransforms();
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return Complete();
            Assert.That(first.Hits, Is.EqualTo(1)); Assert.That(second.Hits, Is.Zero, "A remaining pierce must never bypass a solid wall.");
            Assert.That(combat.Ammunition.Count, Is.EqualTo(27), "Exactly one arrow for each of three committed shots.");
            Debug.Log("[WEAPON-UPGRADE] GDD 9.3 bow: base contacts 1/0; technical tier 2 contacts 1/1; .05 wall restores 1/0; three arrows paid.");
        }
        [UnityTest] public IEnumerator RapierOffensiveUpgradeChangesTheActualPostDodgeCriticalOnlyOnce()
        {
            Equip(WeaponKind.Rapier); var target = Target(Vector3.forward * 1.3f); Materials();
            Assert.That(combat.Progression.TryUpgrade(WeaponKind.Rapier, UpgradeBranch.Offensive, out _), Is.True);
            Assert.That(actions.TryDodge(Vector2.zero, Time.time), Is.True); yield return Complete(); yield return new WaitForSeconds(.08f); actor.Teleport(origin, Quaternion.identity);
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return Complete();
            Assert.That(target.LastHit.Kind.HasFlag(DamageKind.Critical), Is.True); Assert.That(target.LastHit.Amount, Is.EqualTo(18.92f).Within(.01f));
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return Complete();
            Assert.That(target.LastHit.Kind.HasFlag(DamageKind.Critical), Is.False); Assert.That(target.LastHit.Amount, Is.EqualTo(11).Within(.01f));
            Assert.That(combat.CriticalHits, Is.EqualTo(1)); Assert.That(target.Hits, Is.EqualTo(2));
            Debug.Log("[WEAPON-UPGRADE] GDD 9.3 rapier: offensive tier 1, real dodge -> critical 18.92, next contact 11 without critical.");
        }
    }
}
#endif
