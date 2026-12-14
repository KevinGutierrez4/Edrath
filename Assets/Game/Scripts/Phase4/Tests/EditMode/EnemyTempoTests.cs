using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Enemies.Tests
{
    public sealed class EnemyTempoTests
    {
        [Test]public void FasterTempoPreservesSourceDamageMovementAndCooldownAcrossAuthoredProfiles()
        {
            var tempo=Resources.Load<CombatBalanceSettings>("CombatBalanceP0");tempo.Validate();
            Assert.That(tempo.PreparationMultiplier,Is.LessThan(1));Assert.That(tempo.ExecutionMultiplier,Is.LessThan(1));
            int profiles=0;
            foreach(var guid in AssetDatabase.FindAssets("t:EnemyDefinition",new[]{"Assets/Game"}))
            {
                var source=AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                string before=JsonUtility.ToJson(source);var life=EnemyAbilityCatalogue.ForLife(source);
                if(life==source)life=Object.Instantiate(source);
                try
                {
                    var prior=JsonUtility.ToJson(life);var copy=Object.Instantiate(life);
                    try
                    {
                        tempo.ApplyToPrivateLife(life);life.Validate();
                        Assert.That(life.ChaseSpeed,Is.EqualTo(copy.ChaseSpeed));Assert.That(life.PatrolSpeed,Is.EqualTo(copy.PatrolSpeed));
                        for(int i=0;i<life.Attacks.Length;i++)
                        {
                            var a=life.Attacks[i];var b=copy.Attacks[i];
                            Assert.That(a.Windup,Is.EqualTo(Mathf.Max(.1f,b.Windup*tempo.PreparationMultiplier)).Within(.0001f));
                            Assert.That(a.ActiveSeconds,Is.EqualTo(Mathf.Max(.08f,b.ActiveSeconds*tempo.ExecutionMultiplier)).Within(.0001f));
                            Assert.That(a.Damage,Is.EqualTo(b.Damage));Assert.That(a.Cooldown,Is.EqualTo(b.Cooldown));
                            Assert.That(a.MinimumPhase,Is.EqualTo(b.MinimumPhase));Assert.That(a.MaximumPhase,Is.EqualTo(b.MaximumPhase));
                            Assert.That(a.ProjectileSpeed,Is.EqualTo(b.ProjectileSpeed*tempo.ProjectileSpeedMultiplier).Within(.0001f));
                        }
                        Assert.That(JsonUtility.ToJson(copy),Is.EqualTo(prior));Assert.That(JsonUtility.ToJson(source),Is.EqualTo(before));profiles++;
                    }
                    finally{Object.DestroyImmediate(copy);}
                }
                finally{Object.DestroyImmediate(life);}
            }
            Assert.That(profiles,Is.GreaterThanOrEqualTo(8));
        }
        [TestCase(float.NaN)][TestCase(0)][TestCase(2)]public void InvalidTempoCannotEraseDamageWindows(float value)
        {
            var tempo=ScriptableObject.CreateInstance<CombatBalanceSettings>();
            try{tempo.ExecutionMultiplier=value;Assert.Throws<ArgumentException>(tempo.Validate);}
            finally{Object.DestroyImmediate(tempo);}
        }
    }
}
