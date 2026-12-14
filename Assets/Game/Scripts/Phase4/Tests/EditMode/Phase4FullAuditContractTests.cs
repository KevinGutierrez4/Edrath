#if UNITY_EDITOR
using System;
using System.Linq;
using Edrath.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Edrath.Enemies.Tests
{
    public sealed class Phase4FullAuditContractTests
    {
        [Test]public void SerializedCombatSceneHasNoMissingScriptsAndPreservesEightProfilesAndFourWaves()
        {
            var scene=EditorSceneManager.OpenScene(PhaseFourScenes.CombatDemo,OpenSceneMode.Additive);
            try
            {
                var components=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                Assert.That(components.Length,Is.GreaterThan(5));Assert.That(components.All(c=>c!=null),Is.True,"Missing serialized MonoBehaviour in actual combat scene");
                var arena=components.OfType<ArenaDirector>().Single();Assert.That(arena.Binding,Is.Not.Null);
                Assert.That(arena.Profiles.Length,Is.EqualTo(8));CollectionAssert.AreEquivalent(Enum.GetValues(typeof(EnemyRole)),arena.Profiles.Select(p=>p.Role).ToArray());
                Assert.That(arena.Waves.Length,Is.EqualTo(4));Assert.That(arena.Waves.Sum(w=>w.Enemies.Length),Is.EqualTo(8));
                Assert.That(arena.Profiles.All(p=>p.Views.Length==8&&p.Views.All(v=>v!=null)),Is.True);
                foreach(var profile in arena.Profiles)Assert.DoesNotThrow(profile.Validate,profile.name);
                Assert.That(arena.SpriteMaterial,Is.Not.Null);Assert.That(arena.TelegraphMaterial.shader.name,Does.Contain("Telegraph"));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
#endif
