#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Edrath.Core;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Phase6.Tests
{
    public sealed class InventoryDeliveryPreflightTests
    {
        [UnityTest]public IEnumerator FullDeliveryJourneyBeforeBuildingUsesIsolatedSavesAndRealCaptures()
        {
            string path=Path.GetFullPath("Docs/Phase6/Evidence/EditorDelivery/"+Guid.NewGuid().ToString("N"));Bootstrap.TestPersistenceRoot=Path.Combine(path,"campaign-isolated");InventoryDemoHost.PersistenceRootOverride=Path.Combine(path,"trial-isolated");Time.timeScale=1;Application.runInBackground=true;
            EditorSceneManager.LoadSceneInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));float until=Time.realtimeSinceStartup+20;
            while(Bootstrap.Instance==null||Bootstrap.Instance.Scenes.IsLoading||Bootstrap.Instance.Scenes.CurrentContentPath!=PhaseOneScenes.MainMenu){Assert.Less(Time.realtimeSinceStartup,until);yield return null;}
            var go=new GameObject("InventoryDeliveryPreflight");UnityEngine.Object.DontDestroyOnLoad(go);var verifier=go.AddComponent<InventoryNativeVerification>();verifier.ConfigureEditorVerification(path);until=Time.realtimeSinceStartup+120;
            while(!verifier.Finished){Assert.Less(Time.realtimeSinceStartup,until,"Delivery preflight deadline");yield return null;}
            Assert.That(verifier.Success,Is.True,File.ReadAllText(Path.Combine(path,"result.json")));UnityEngine.Object.Destroy(go);
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;Bootstrap.TestPersistenceRoot=null;InventoryDemoHost.PersistenceRootOverride=null;yield return null;}
    }
}
#endif
