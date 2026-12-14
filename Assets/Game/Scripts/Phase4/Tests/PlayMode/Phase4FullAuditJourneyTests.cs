#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Edrath.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Edrath.Enemies.Tests
{
    public sealed class Phase4FullAuditJourneyTests
    {
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;yield return null;}
        [UnityTest]public IEnumerator DuePoisonTickDoesNotDamageDuringPause()
        {
            Time.timeScale=1;Application.runInBackground=true;
            EditorSceneManager.LoadSceneInPlayMode(PhaseFourScenes.CombatDemo,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return null;
            var arena=Object.FindAnyObjectByType<ArenaDirector>();if(arena.Binding.OrbitControl!=null)arena.Binding.OrbitControl.enabled=false;Time.timeScale=1;
            arena.Player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);arena.PlayerVitals.RestoreAtRest();
            var folder="Docs/Phase4/Evidence/FullAudit-20261113-01/PauseBoundary-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff");
            var scenario=new Phase4AuditScenario(arena,Object.FindAnyObjectByType<CombatFxDirector>(),folder,"PlayMode real poison pause boundary");
            yield return scenario.DuePoisonPauseBoundary();Assert.That(scenario.Checks,Is.EqualTo(3));
        }
        [UnityTest]public IEnumerator HudRewardsAndRestartReleaseBarsAndSubscriptions()
        {
            Time.timeScale=1;Application.runInBackground=true;
            EditorSceneManager.LoadSceneInPlayMode(PhaseFourScenes.CombatDemo,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return null;
            var arena=Object.FindAnyObjectByType<ArenaDirector>();if(arena.Binding.OrbitControl!=null)arena.Binding.OrbitControl.enabled=false;Time.timeScale=1;
            var folder="Docs/Phase4/Evidence/FullAudit-20261113-01/Hud-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff");
            var scenario=new Phase4AuditScenario(arena,Object.FindAnyObjectByType<CombatFxDirector>(),folder,"PlayMode real HUD");
            yield return scenario.HudRewardsAndRepeatedRestart();Assert.Greater(scenario.Checks,40);
        }
    }
}
#endif
