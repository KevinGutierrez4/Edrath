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
    public sealed class StudioMapJourney
    {
        string prior,appearance;
        [UnityTest]public IEnumerator PreparedArtIsLoadedByNormalCampaignAndRendersBeforeAfter()
        {
            string root=Path.GetFullPath("Docs/Phase9/TripoMapIntegration_20261125_01/Play/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);prior=Bootstrap.TestPersistenceRoot;appearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return new StudioMapAcceptance(root,(ok,label)=>Assert.That(ok,Is.True,label)).Run(true,false);
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();while(Bootstrap.Instance.Scenes.IsLoading)yield return null;}Bootstrap.TestPersistenceRoot=prior;AppearanceProfileStore.TestRoot=appearance;}
    }
}
