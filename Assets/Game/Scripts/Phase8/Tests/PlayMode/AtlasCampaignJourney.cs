using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Edrath.Character;
using Edrath.Core;
using Edrath.Phase6;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Edrath.Atlas.Tests
{
    public sealed class AtlasCampaignJourney
    {
        [Serializable] sealed class Result
        {
            public bool completed;
            public int passed, failed, runtimeErrors;
            public string error, scope;
        }

        string priorTestRoot, priorAppearanceRoot, priorReferenceRoot;
        bool priorHistoricalHarness, priorBackground;
        int priorFrameRate;
        float priorTimeScale;
        GameObject verifier;

        [UnitySetUp] public IEnumerator Setup()
        {
            priorTestRoot = Bootstrap.TestPersistenceRoot;
            priorAppearanceRoot = AppearanceProfileStore.TestRoot;
            priorReferenceRoot = InventoryDemoHost.PersistenceRootOverride;
            priorHistoricalHarness = CanonicalVeldrathContent.UseHistoricalReferenceHarness;
            priorBackground = Application.runInBackground;
            priorFrameRate = Application.targetFrameRate;
            priorTimeScale = Time.timeScale;
            Time.timeScale = 1;
            CanonicalVeldrathContent.UseHistoricalReferenceHarness = false;
            yield return null;
        }

        [UnityTest] public IEnumerator AtlasInputRenderingAndPersistenceUseCumulativeCampaign()
        {
            string root = Path.GetFullPath("Docs/Phase9/Evidence/Audit_20261119_01/AtlasCampaignTest-" + Guid.NewGuid().ToString("N"));
            Assert.That(Directory.Exists(root), Is.False, "Fresh evidence and isolated saves required");
            Directory.CreateDirectory(root);
            Bootstrap.TestPersistenceRoot = Path.Combine(root, "campaign-isolated");
            AppearanceProfileStore.TestRoot = Bootstrap.TestPersistenceRoot;
            InventoryDemoHost.PersistenceRootOverride = Path.Combine(root, "reference-isolated");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot, new LoadSceneParameters(LoadSceneMode.Single));
            verifier = new GameObject("AtlasCampaignVerificationTest");
            verifier.SetActive(false);
            Object.DontDestroyOnLoad(verifier);
            var component = verifier.AddComponent<AtlasNativeVerification>();
            typeof(AtlasNativeVerification).GetField("output", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(component, root);
            verifier.SetActive(true);
            string resultPath = Path.Combine(root, "result.json");
            float deadline = Time.realtimeSinceStartup + 180;
            while (!File.Exists(resultPath))
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Campaign atlas journey timed out; evidence: " + root);
                yield return null;
            }
            var result = JsonUtility.FromJson<Result>(File.ReadAllText(resultPath));
            Assert.That(result.completed, Is.True, result.error + " Evidence: " + root);
            Assert.That(result.failed, Is.Zero, root);
            Assert.That(result.runtimeErrors, Is.Zero, root);
            Assert.That(result.passed, Is.GreaterThanOrEqualTo(73), root);
            Assert.That(result.scope, Does.StartWith("Unity Editor PlayMode"), "Editor evidence must not claim native execution");
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (verifier != null) Object.Destroy(verifier);
            if (Bootstrap.Instance != null && !Bootstrap.Instance.Scenes.IsLoading)
            {
                Bootstrap.Instance.Scenes.TryLoadMenu();
                float deadline = Time.realtimeSinceStartup + 35;
                while (Bootstrap.Instance != null && Bootstrap.Instance.Scenes.IsLoading && Time.realtimeSinceStartup < deadline) yield return null;
            }
            Bootstrap.TestPersistenceRoot = priorTestRoot;
            AppearanceProfileStore.TestRoot = priorAppearanceRoot;
            InventoryDemoHost.PersistenceRootOverride = priorReferenceRoot;
            CanonicalVeldrathContent.UseHistoricalReferenceHarness = priorHistoricalHarness;
            Application.runInBackground = priorBackground;
            Application.targetFrameRate = priorFrameRate;
            Time.timeScale = priorTimeScale;
            yield return null;
        }
    }
}
