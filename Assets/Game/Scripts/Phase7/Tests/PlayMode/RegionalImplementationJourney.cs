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
    public sealed class RegionalImplementationJourney
    {
        string prior,appearance;
        [UnityTest]public IEnumerator BridgesServicesAndEightEncountersUseCumulativeCampaign()
        {
            string root=Path.GetFullPath((System.Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??"Docs/Phase9/Evidence")+"/FreeImplementation_20261121_01/Play-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);prior=Bootstrap.TestPersistenceRoot;appearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            var journey=new RegionalImplementationAcceptance(root,(ok,label)=>Assert.That(ok,Is.True,label));yield return journey.Run();yield return new RegionalImplementationAcceptance(root+"/Continue",(ok,label)=>Assert.That(ok,Is.True,label)).Resume();
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();while(Bootstrap.Instance.Scenes.IsLoading)yield return null;}Bootstrap.TestPersistenceRoot=prior;AppearanceProfileStore.TestRoot=appearance;}
    }
}
