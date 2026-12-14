using System;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class CharacterResourceTests
    {
        [Test] public void OverspendIsAtomicAndPoolsRemainIndependent()
        {
            var stamina = new ResourcePool(100); var mana = new ResourcePool(80);
            Assert.That(stamina.TrySpend(20, 0), Is.True); Assert.That(stamina.TrySpend(81, 1), Is.False);
            Assert.That(stamina.Value, Is.EqualTo(80)); Assert.That(stamina.LastSpentTime, Is.EqualTo(0));
            Assert.That(mana.Value, Is.EqualTo(80)); Assert.That(mana.TrySpend(30, 1), Is.True);
            Assert.That(stamina.Value, Is.EqualTo(80)); Assert.That(mana.Value, Is.EqualTo(50));
        }
        [Test] public void RecoveryIntegratesOnlyTheEligiblePartOfATickAndCapsAtMaximum()
        {
            var pool = new ResourcePool(100); pool.TrySpend(40, 0);
            pool.TickRecovery(25, .6f, .5f, .5f); Assert.That(pool.Value, Is.EqualTo(60));
            pool.TickRecovery(25, .6f, .2f, .7f); Assert.That(pool.Value, Is.EqualTo(62.5f).Within(.0001f));
            pool.TickRecovery(25, .6f, 10, 10.7f); Assert.That(pool.Value, Is.EqualTo(100));
        }
        [Test] public void ZeroCostDoesNotDelayRecoveryAndInvalidNumbersNeverEnterThePool()
        {
            var pool = new ResourcePool(80); pool.TrySpend(20, 0); pool.TrySpend(0, 1);
            Assert.That(pool.LastSpentTime, Is.EqualTo(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => pool.TrySpend(float.NaN, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => pool.Restore(float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ResourcePool(0));
        }
        [Test] public void HealthDamageProtectionDeathAndRestAreExplicitStates()
        {
            var root = new GameObject("Vitals test"); var profile = ScriptableObject.CreateInstance<CharacterGameplayProfile>();
            try
            {
                var vitals = root.AddComponent<CharacterVitals>(); vitals.Configure(profile);
                int deaths = 0; vitals.Died += () => deaths++;
                Assert.That(vitals.ReceiveAt(new DamageHit(30), 0), Is.True);
                Assert.That(vitals.ReceiveAt(new DamageHit(30), .1f), Is.False);
                vitals.Tick(10, 10); Assert.That(vitals.Health.Value, Is.EqualTo(70), "Health has no passive recovery.");
                Assert.That(vitals.ReceiveAt(new DamageHit(300), 10), Is.True);
                Assert.That(vitals.Health.Value, Is.EqualTo(0)); Assert.That(deaths, Is.EqualTo(1));
                Assert.That(vitals.ReceiveAt(new DamageHit(1), 20), Is.False); Assert.That(deaths, Is.EqualTo(1));
                vitals.RestoreAtRest(); Assert.That(vitals.Alive, Is.True); Assert.That(vitals.Health.Value, Is.EqualTo(100));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(profile); }
        }
        [Test] public void TeamSelfAndActionInvulnerabilityRejectDamageWithoutConsumingHealth()
        {
            var root = new GameObject("Vitals test"); var child = new GameObject("Owned source"); child.transform.SetParent(root.transform);
            var profile = ScriptableObject.CreateInstance<CharacterGameplayProfile>();
            try
            {
                var vitals = root.AddComponent<CharacterVitals>(); vitals.Configure(profile);
                Assert.That(vitals.ReceiveAt(new DamageHit(10, sourceTeam: 1), 0), Is.False);
                Assert.That(vitals.ReceiveAt(new DamageHit(10, source: child), 0), Is.False);
                vitals.ActionInvulnerability = () => true;
                Assert.That(vitals.ReceiveAt(new DamageHit(10, sourceTeam: 2), 0), Is.False);
                Assert.That(vitals.Health.Value, Is.EqualTo(100)); Assert.That(vitals.DamageEvents, Is.EqualTo(0));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(profile); }
        }
    }
}
