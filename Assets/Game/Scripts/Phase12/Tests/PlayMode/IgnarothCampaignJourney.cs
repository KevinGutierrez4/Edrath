using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Ignaroth;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace Edrath.Veldrath.Tests
{
    public sealed class IgnarothCampaignJourney
    {
        string oldRoot,oldAppearance;
        [UnityTest,Timeout(900000)]public IEnumerator ExteriorTravelHazardsAndContinueUseTheCumulativeCampaign(){
            string folder=".phase-evidence/IgnarothStart_20261208/Review-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldRoot=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));var go=new GameObject("IgnarothEditorVerification");UnityEngine.Object.DontDestroyOnLoad(go);var driver=go.AddComponent<IgnarothVerification>();try{yield return driver.Review(folder);Assert.True(driver.Result.success,driver.Result.error);Assert.Zero(driver.Result.runtimeErrors);}finally{UnityEngine.Object.Destroy(go);}
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();float until=Time.realtimeSinceStartup+120;while(Bootstrap.Instance.Scenes.IsLoading&&Time.realtimeSinceStartup<until)yield return null;}Bootstrap.TestPersistenceRoot=oldRoot;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}
