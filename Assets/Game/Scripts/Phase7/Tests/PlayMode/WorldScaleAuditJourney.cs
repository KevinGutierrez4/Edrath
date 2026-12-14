using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Veldrath.Tests
{
    public sealed class WorldScaleAuditJourney
    {
        string prior,appearance;
        [UnityTest,Timeout(240000)]public IEnumerator MeasureActualHeroNpcAndBuildingProportions()
        {
            string root=Path.GetFullPath("Docs/Phase9/ScaleReview_20261126_01/Play/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);prior=Bootstrap.TestPersistenceRoot;appearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return WorldScaleAudit.Run(root,true);Assert.That(File.Exists(root+"/Measurements.json"),Is.True);
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();while(Bootstrap.Instance.Scenes.IsLoading)yield return null;}Bootstrap.TestPersistenceRoot=prior;AppearanceProfileStore.TestRoot=appearance;}
    }
}
