using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace Edrath.Veldrath.Tests
{
    public sealed class HybridWardrobeJourney
    {
        string priorSave,priorAppearance,folder;
        IEnumerator Wait(Func<bool> ready){float end=Time.realtimeSinceStartup+90;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end);yield return null;}}
        [UnityTest,Timeout(300000)]public IEnumerator RealCampaignWardrobeUiPersistenceGripsAndPause()
        {
            folder="ArtDirection/candidates/HybridWardrobe_v001/Evidence/Campaign-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            priorSave=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
            CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu);Assert.IsTrue(Bootstrap.Instance.BeginCampaign());
            yield return Wait(()=>UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>()?.Ready==true&&!Bootstrap.Instance.Scenes.IsLoading);
            int checks=0;yield return HybridWardrobeAcceptance.Run(folder,(ok,label)=>{Assert.IsTrue(ok,label);checks++;});Assert.GreaterOrEqual(checks,15);
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;AudioListener.pause=false;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading);}Bootstrap.TestPersistenceRoot=priorSave;AppearanceProfileStore.TestRoot=priorAppearance;}
    }
}
