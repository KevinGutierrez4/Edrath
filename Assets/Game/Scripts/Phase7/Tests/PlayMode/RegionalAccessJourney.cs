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
    public sealed class RegionalAccessJourney
    {
        string prior,appearance;
        [UnityTest]public IEnumerator PublicStairsAreReachableWithTheExistingMotor()
        {
            var folder=Path.GetFullPath("Docs/Phase9/Evidence/VisualGameplayCorrections_20261125_01/Access-"+Guid.NewGuid().ToString("N"));prior=Bootstrap.TestPersistenceRoot;appearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=folder;AppearanceProfileStore.TestRoot=folder;yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return new RegionalAccessAcceptance(folder,(ok,label)=>Assert.That(ok,Is.True,label)).Run();
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();while(Bootstrap.Instance.Scenes.IsLoading)yield return null;}Bootstrap.TestPersistenceRoot=prior;AppearanceProfileStore.TestRoot=appearance;}
    }
}
