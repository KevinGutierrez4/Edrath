#if UNITY_EDITOR
using System.Collections;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Enemies.Tests
{
    public sealed class CombatDebuffJourneyTests
    {
        GameObject target,source;CharacterVitals health;CombatStatusReceiver status;CharacterGameplayProfile rules;
        [UnitySetUp]public IEnumerator Setup()
        {Time.timeScale=1;source=new GameObject("Hostile status source");target=new GameObject("Status target");rules=ScriptableObject.CreateInstance<CharacterGameplayProfile>();rules.DamageProtection=0;health=target.AddComponent<CharacterVitals>();health.Configure(rules,1);status=target.AddComponent<CombatStatusReceiver>();yield return null;}
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;Object.Destroy(target);Object.Destroy(source);Object.Destroy(rules);yield return null;}
        [UnityTest]public IEnumerator ExposureReducesMitigationWithoutHealthCostOnApplication()
        {
            health.DamageFilter=(hit,t)=>hit.Amount*.25f;Assert.IsTrue(status.ApplyDebuff(CombatDebuffKind.Exposed,6,.3f,source,2));Assert.AreEqual(100,health.Health.Value);
            Assert.IsTrue(health.Receive(new DamageHit(80,source,2)));Assert.AreEqual(62,health.Health.Value,.01f);yield return null;
        }
        [UnityTest]public IEnumerator ParryAndDodgeRemainAbsoluteWhileExposed()
        {
            status.ApplyDebuff(CombatDebuffKind.Exposed,6,.3f,source,2);health.DamageFilter=(hit,t)=>0;Assert.IsFalse(health.Receive(new DamageHit(80,source,2)));Assert.AreEqual(100,health.Health.Value);
            health.DamageFilter=null;health.ActionInvulnerability=()=>true;Assert.IsFalse(health.Receive(new DamageHit(80,source,2)));Assert.IsFalse(status.ApplyDebuff(CombatDebuffKind.Silence,2,.3f,source,2));yield return null;
        }
        [UnityTest]public IEnumerator ChillAccumulatesBeforeShortFreezeAndCannotChainLock()
        {
            Assert.IsTrue(status.ApplyDebuff(CombatDebuffKind.Chill,4,1,source,2));Assert.AreEqual(1,status.ChillStacks);Assert.IsFalse(status.Frozen);Assert.AreEqual(.88f,status.MovementMultiplier,.001f);
            status.ApplyDebuff(CombatDebuffKind.Chill,4,1,source,2);status.ApplyDebuff(CombatDebuffKind.Chill,4,1,source,2);Assert.IsTrue(status.Frozen);Assert.AreEqual(0,status.MovementMultiplier);Assert.IsFalse(status.ApplyDebuff(CombatDebuffKind.Chill,4,2,source,2));
            yield return new WaitForSeconds(.72f);Assert.IsFalse(status.Frozen);Assert.IsFalse(status.ApplyDebuff(CombatDebuffKind.Chill,4,1,source,2));
        }
        [UnityTest]public IEnumerator PauseStopsExpirationAndSpatialShaderClock()
        {
            status.ApplyDebuff(CombatDebuffKind.Exposed,.4f,.3f,source,2);var fx=target.GetComponent<AttackStatusIdentityVfx>();fx.Play("veldrath:lobo-corrupto",1);yield return null;Time.timeScale=0;float remaining=status.Remaining(CombatDebuffKind.Exposed),clock=fx.ShaderClock;
            yield return new WaitForSecondsRealtime(.12f);Assert.AreEqual(remaining,status.Remaining(CombatDebuffKind.Exposed),.001f);Assert.AreEqual(clock,fx.ShaderClock,.001f);Time.timeScale=1;yield return new WaitForSeconds(.45f);Assert.IsFalse(status.HasDebuff(CombatDebuffKind.Exposed));
        }
        [UnityTest]public IEnumerator DeathRestAndDisableClearDebuffsAndGeometry()
        {
            status.ApplyDebuff(CombatDebuffKind.Exhaustion,6,.25f,source,2);Assert.AreEqual(25,health.StaminaCost(20));health.RestoreAtRest();Assert.AreEqual(20,health.StaminaCost(20));
            status.ApplyDebuff(CombatDebuffKind.Slow,6,.4f,source,2);var fx=target.GetComponent<AttackStatusIdentityVfx>();fx.Play("nivoria:coloso-permafrost",1);health.ApplyInternalDamage(1000,Time.time);Assert.AreEqual(1,status.MovementMultiplier);Assert.IsFalse(fx.Visible);yield return null;target.SetActive(false);Assert.IsNull(health.CombatDebuffs);
        }
        [UnityTest]public IEnumerator TeamsResistanceAndMagicDebuffsRemainBounded()
        {
            Assert.IsFalse(status.ApplyDebuff(CombatDebuffKind.Slow,4,.3f,source,1));status.ApplyDebuff(CombatDebuffKind.Slow,4,9,source,2);Assert.GreaterOrEqual(status.MovementMultiplier,.35f);
            status.ApplyDebuff(CombatDebuffKind.Frailty,4,.2f,source,2);Assert.AreEqual(12,status.Incoming(new DamageHit(10,source,2,kind:DamageKind.Magic),10),.001f);Assert.AreEqual(10,status.Incoming(new DamageHit(10,source,2),10));
            status.ApplyDebuff(CombatDebuffKind.Silence,1,.2f,source,2);Assert.IsTrue(health.MagicBlocked);yield return null;
        }
        [UnityTest]public IEnumerator SpatialEffectsAreRealMeshesAndGlobalBudgetIsReleased()
        {
            var fx=target.GetComponent<AttackStatusIdentityVfx>();fx.Play("nivoria:capitan-escarchado",1);yield return null;Assert.IsTrue(fx.Visible);Assert.Greater(fx.SpatialMesh.bounds.size.z,.1f);Assert.IsEmpty(target.GetComponentsInChildren<SpriteRenderer>());Assert.IsEmpty(target.GetComponentsInChildren<ParticleSystem>());Assert.LessOrEqual(fx.VertexCount,6000);int before=AttackStatusIdentityVfx.ActiveCount;target.SetActive(false);Assert.Less(AttackStatusIdentityVfx.ActiveCount,before);
        }
    }
}
#endif
