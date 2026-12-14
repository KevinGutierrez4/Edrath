using System;
using System.IO;
using System.Collections;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class FirstLamentRouteJourney
    {
        sealed class Driver:IGameplayInputSource{public GameplayInputFrame Frame=>new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        string oldSave,oldAppearance;InputSettings oldSettings,settings;RenderTexture nativeTarget;UnityEngine.Camera nativeCamera;RenderTexture oldTarget;float oldAspect;
        IEnumerator Wait(Func<bool> ready,string label){float end=Time.realtimeSinceStartup+80;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnityTest,Timeout(180000)]public IEnumerator FullRoadAndVisibleGuidesPreserveExistingInputAndCampaignState()
        {
            var folder="Docs/Phase9/FirstLamentRoute_20261130_01/Play/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder);AppearanceProfileStore.TestRoot=Path.GetFullPath(folder);
            oldSettings=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(oldSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;UnityEngine.InputSystem.InputSystem.settings=settings;
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.IsTrue(Bootstrap.Instance.BeginCampaign());
            VeldrathWorldDirector world=null;yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Campaign");
            world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UseFreeMode();orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            var actor=world.Host.Arena.Player;var input=new Driver();actor.BindInput(input,null);yield return Wait(()=>!actor.InputSuspended,"Released input");var position=actor.transform.position;bool enabled=actor.enabled;
            // Reproduce the standalone viewport without changing the production camera or user window.
            nativeCamera=world.Host.Arena.Binding.CameraRig.Output;oldTarget=nativeCamera.targetTexture;oldAspect=nativeCamera.aspect;nativeTarget=new RenderTexture(1280,720,24);nativeCamera.targetTexture=nativeTarget;nativeCamera.aspect=16f/9f;
            yield return FirstLamentRouteAcceptance.Run(world,folder,(ok,label)=>Assert.IsTrue(ok,label));Assert.That(Vector3.Distance(actor.transform.position,position),Is.LessThan(.01f));Assert.That(actor.InputSource,Is.SameAs(input));Assert.That(actor.enabled,Is.EqualTo(enabled));Assert.IsFalse(world.AutomaticEncounters||world.Canonical.AutomaticEncounters);
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {Time.timeScale=1;if(nativeCamera!=null){nativeCamera.targetTexture=oldTarget;nativeCamera.aspect=oldAspect;}if(nativeTarget!=null){nativeTarget.Release();Object.Destroy(nativeTarget);}if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}if(oldSettings!=null)UnityEngine.InputSystem.InputSystem.settings=oldSettings;if(settings!=null)Object.Destroy(settings);Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}
