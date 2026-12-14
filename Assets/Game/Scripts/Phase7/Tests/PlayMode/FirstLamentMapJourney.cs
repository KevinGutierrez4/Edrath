using System;
using System.IO;
using System.Collections;
using Edrath.Character;
using Edrath.Core;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Edrath.Veldrath.Tests
{
    public sealed class FirstLamentMapJourney
    {
        string previous,appearance;
        [UnityTest,Timeout(720000)]public IEnumerator CollectionLoadsThroughCampaignAndPreservesNavigationAndMotor()
        {
            string folder=Path.GetFullPath("Docs/Phase9/FirstLamentMapIntegration_20261127_01/Play/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);previous=Bootstrap.TestPersistenceRoot;appearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=folder;AppearanceProfileStore.TestRoot=folder;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return new FirstLamentMapAcceptance(folder,(ok,label)=>Assert.That(ok,Is.True,label)).Run(true,false);
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();while(Bootstrap.Instance.Scenes.IsLoading)yield return null;}Bootstrap.TestPersistenceRoot=previous;AppearanceProfileStore.TestRoot=appearance;}
    }
}
