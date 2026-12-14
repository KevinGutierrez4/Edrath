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
    public sealed class WorldPolishJourney
    {
        string prior,appearance;
        [UnityTest,Timeout(300000)]public IEnumerator DetailsAndNpcAnglesInTheCumulativeCampaign()
        {string root=Path.GetFullPath("Docs/Phase9/WorldPolish_20261127_01/Play/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);prior=Bootstrap.TestPersistenceRoot;appearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return new WorldPolishAcceptance(root,(ok,label)=>Assert.That(ok,Is.True,label)).Run(true,false);}
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();while(Bootstrap.Instance.Scenes.IsLoading)yield return null;}Bootstrap.TestPersistenceRoot=prior;AppearanceProfileStore.TestRoot=appearance;}
    }
}
