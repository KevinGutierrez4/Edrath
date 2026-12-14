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
    public class CombatFxJourneyTests
    {
        CombatFxAcceptanceScenario scenario;float priorCaptureDelta;
        [UnitySetUp]public IEnumerator Setup()
        {
            priorCaptureDelta=Time.captureDeltaTime;Time.captureDeltaTime=1f/60;Application.runInBackground=true;Time.timeScale=1;SceneManager.sceneLoaded+=Loaded;
            EditorSceneManager.LoadSceneInPlayMode(PhaseFourScenes.CombatDemo,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return null;
            SceneManager.sceneLoaded-=Loaded;
            var arena=Object.FindAnyObjectByType<ArenaDirector>();var fx=Object.FindAnyObjectByType<CombatFxDirector>();Assert.NotNull(arena);Assert.NotNull(fx);
            if(arena.Binding.OrbitControl!=null)arena.Binding.OrbitControl.enabled=false;Time.timeScale=1;
            scenario=new CombatFxAcceptanceScenario(arena,fx,Path.Combine("Docs/Phase4/Evidence/CartoonFXCombatIntegration",TestContext.CurrentContext.Test.Name+"-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff")),"Editor PlayMode real scene");
        }
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            var arena=Object.FindAnyObjectByType<ArenaDirector>();if(arena?.Binding?.OrbitControl!=null)arena.Binding.OrbitControl.enabled=false;
        }
        [UnityTearDown]public IEnumerator Cleanup(){SceneManager.sceneLoaded-=Loaded;Time.timeScale=1;Time.captureDeltaTime=priorCaptureDelta;scenario?.Save();yield return null;}
        [UnityTest]public IEnumerator FourWeaponsUseRealReleaseChargeAndContact(){yield return scenario.Weapons();Assert.Greater(scenario.Checks,40);}
        [UnityTest]public IEnumerator DefenseDodgeCriticalStatesAndDeath(){yield return scenario.Reactions();Assert.Greater(scenario.Checks,8);}
        [UnityTest]public IEnumerator EightProfilesExecuteTheirExistingAttacks(){yield return scenario.EnemyAttacks();Assert.Greater(scenario.Checks,25);}
        [UnityTest]public IEnumerator PauseCancellationDeathAndPoolReuse(){yield return scenario.Lifecycle();Assert.Greater(scenario.Checks,8);}
        [UnityTest]public IEnumerator EightRolesFourEncountersBossPhasesAndRestart(){yield return scenario.Encounters();Assert.Greater(scenario.Checks,20);}
        [UnityTest]public IEnumerator ConcurrentFeedbackHasBoundedParticlesAndInstances(){yield return scenario.Performance();Assert.AreEqual(12,scenario.Checks);}
    }
}
#endif
