using System;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Enemies.Tests
{
    public class EnemyContractTests
    {
        GameObject root;CharacterGameplayProfile vitals;EnemyDefinition profile;
        [SetUp]public void Setup()
        {
            root=new GameObject("EnemyContract");vitals=ScriptableObject.CreateInstance<CharacterGameplayProfile>();vitals.DamageProtection=0;
            profile=ScriptableObject.CreateInstance<EnemyDefinition>();profile.Id="test";profile.DisplayName="test";profile.Vitals=vitals;profile.Attacks=new[]{new EnemyAttackDefinition()};
        }
        [TearDown]public void Cleanup(){UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(profile);UnityEngine.Object.DestroyImmediate(vitals);}
        CharacterVitals Health()
        {
            var health=root.AddComponent<CharacterVitals>();health.Configure(vitals,2);
            root.AddComponent<EnemyDefense>().Configure(profile);return health;
        }
        [Test]public void DefenseResistanceAndCriticalUseTheExistingDamageContract()
        {
            profile.MaximumDefense=20;profile.PhysicalMultiplier=.5f;
            var health=Health();Assert.That(health.ReceiveAt(new DamageHit(20,sourceTeam:1,defenseDamage:10,kind:DamageKind.Physical|DamageKind.Critical),0),Is.True);
            Assert.That(health.Health.Value,Is.EqualTo(97.5f).Within(.001));Assert.That(root.GetComponent<EnemyDefense>().CriticalHitsReceived,Is.EqualTo(1));
            health.ReceiveAt(new DamageHit(20,sourceTeam:1,defenseDamage:10),1);
            Assert.That(health.Health.Value,Is.EqualTo(87.5f).Within(.001));Assert.That(root.GetComponent<EnemyDefense>().DefenseBreaks,Is.EqualTo(1));
        }
        [Test]public void RefusedFriendlyAndInvulnerableHitsCannotConsumeDefense()
        {
            profile.MaximumDefense=40;var health=Health();
            Assert.That(health.ReceiveAt(new DamageHit(30,sourceTeam:2,defenseDamage:100),0),Is.False);
            health.ActionInvulnerability=()=>true;Assert.That(health.ReceiveAt(new DamageHit(30,sourceTeam:1,defenseDamage:100),0),Is.False);
            Assert.That(root.GetComponent<EnemyDefense>().Defense,Is.EqualTo(40));Assert.That(health.Health.Value,Is.EqualTo(100));
        }
        [Test]public void RewardsBelongToOneLifeAndOnlyThePlayerTeam()
        {
            var rewards=new EncounterRewards();var recipient=new WeaponProgression(new WeaponSaveState());
            Assert.That(rewards.TryClaim(1,2,profile,recipient),Is.False);Assert.That(rewards.TryClaim(1,1,profile,recipient),Is.True);
            Assert.That(rewards.TryClaim(1,1,profile,recipient),Is.False);Assert.That(rewards.Coins,Is.EqualTo(profile.Coins));
            Assert.That(recipient.Material(UpgradeMaterial.Coins),Is.EqualTo(profile.Coins));Assert.That(rewards.Claims,Is.EqualTo(1));
        }
        [Test]public void EveryDemoRoleHasValidatedDataAndEightPersistedViews()
        {
            foreach(EnemyRole role in Enum.GetValues(typeof(EnemyRole)))
            {
                var p=AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Game/Data/Phase4Demo/"+role+".asset");
                Assert.That(p,Is.Not.Null,role.ToString());Assert.DoesNotThrow(p.Validate);
                Assert.That(p.Views.Length,Is.EqualTo(8));foreach(var sprite in p.Views)Assert.That(sprite,Is.Not.Null);
            }
        }
        [Test]public void InvalidAttackAndCanonicalPromotionAreRejected()
        {
            profile.Attacks[0].Windup=0;Assert.Throws<ArgumentException>(profile.Validate);
            profile.Attacks[0].Windup=.5f;profile.PrototypeOnly=false;Assert.Throws<ArgumentException>(profile.Validate);
        }
    }
}