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
    public sealed class CitySliceJourney
    {
        string prior,appearance;
        [UnityTest,Timeout(600000)]public IEnumerator PlazaStreetsResidentsAndExistingServicesWorkInTheCampaign()
        {
            var folder=Path.GetFullPath("Docs/Phase9/Evidence/CitySlice_20261122_01/Play-"+Guid.NewGuid().ToString("N"));prior=Bootstrap.TestPersistenceRoot;appearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=folder;AppearanceProfileStore.TestRoot=folder;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return new RegionalUrbanAcceptance(folder+"/Regression",(ok,label)=>Assert.That(ok,Is.True,label)).Run();yield return new CitySliceAcceptance(folder+"/Reference",(ok,label)=>Assert.That(ok,Is.True,label)).Run();yield return new RegionalUrbanRenderProof(folder+"/VisualControls",(ok,label)=>Assert.That(ok,Is.True,label)).Run();
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();while(Bootstrap.Instance.Scenes.IsLoading)yield return null;}Bootstrap.TestPersistenceRoot=prior;AppearanceProfileStore.TestRoot=appearance;}
    }
}
