#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Prologue;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class CityArrivalJourney
    {
        string oldRoot,oldAppearance,folder;float oldTime;Bootstrap boot;
        [Serializable]class Review{public int frames,walkingFallbacks;public float cartMetres,walkMetres,wheelDegrees,minHeight=999,maxHeight,minTexel=999,maxTexel;public string minHeightPose,maxHeightPose;public Vector3 landing;public bool completed,saved,continueWithoutReplay,legacyNotReplayed;}
        IEnumerator Wait(Func<bool> ready,string label,float timeout=160){float until=Time.realtimeSinceStartup+timeout;while(!ready()){Assert.Less(Time.realtimeSinceStartup,until,label);var world=Object.FindAnyObjectByType<VeldrathWorldDirector>();if(world!=null&&world.Host!=null&&world.Host.Ready)world.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            var root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");if(string.IsNullOrEmpty(root))root=Path.GetFullPath(".phase-evidence/CityArrival_20261209/Adhoc/"+Guid.NewGuid().ToString("N"));folder=Path.Combine(root,TestContext.CurrentContext.Test.Name);Directory.CreateDirectory(folder);oldRoot=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;oldTime=Time.captureDeltaTime;Bootstrap.TestPersistenceRoot=Path.Combine(folder,"Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;
            if(Bootstrap.Instance!=null){Object.Destroy(Bootstrap.Instance.gameObject);yield return null;}
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");boot=Bootstrap.Instance;
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {Time.timeScale=1;Time.captureDeltaTime=oldTime;Bootstrap.TestPersistenceRoot=oldRoot;AppearanceProfileStore.TestRoot=oldAppearance;if(Bootstrap.Instance!=null)Object.Destroy(Bootstrap.Instance.gameObject);var host=Object.FindAnyObjectByType<PrologueTransitionHost>();if(host!=null)Object.Destroy(host.gameObject);yield return null;}
        IEnumerator Begin()
        {
            // Focused handoff setup: invokes the exact post-contact entry used by the existing prologue,
            // without replaying the already-reviewed village and ruins narrative for each case.
            PrologueTransitionHost.BeginCampaign(SceneManager.GetSceneByPath(PhaseOneScenes.MainMenu),new PrologueSaveState{stage=1,examinedMask=127,mechanismActivated=true});
            yield return Wait(()=>Object.FindAnyObjectByType<VeldrathCityArrival>()?.Running==true,"Post-prologue cinematic begins");
        }
        [UnityTest,Timeout(480000)]public IEnumerator FullArrivalPlaysDisembarksAndContinuesWithoutReplay()
        {
            Time.captureDeltaTime=1/24f;yield return Begin();var arrival=Object.FindAnyObjectByType<VeldrathCityArrival>();var world=Object.FindAnyObjectByType<VeldrathWorldDirector>();var actor=world.Host.Arena.Player;var avatar=actor.GetComponent<PixelMotionAvatar>();var review=new Review();var movie=Path.Combine(folder,"Frames");Directory.CreateDirectory(movie);bool capture=Environment.GetEnvironmentVariable("EDRATH_CITY_ARRIVAL_RECORD")=="1";int frame=0,next=0;float[] at={1,6,12,20,26,34,40};float limit=Time.realtimeSinceStartup+220;
            while(arrival.Running)
            {
                Assert.Less(Time.realtimeSinceStartup,limit,"Arrival did not finish");Assert.False(actor.enabled,"Original motor has the sole cinematic command owner");Assert.True(actor.InputSuspended);Assert.True((actor.InputSource as GameplayInputReader).GameplayBlocked);Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>().Count(l=>l.isActiveAndEnabled));var bounds=WorldScaleAudit.OpaqueBounds(avatar.Portrait);review.minHeight=Mathf.Min(review.minHeight,bounds.size.y);review.maxHeight=Mathf.Max(review.maxHeight,bounds.size.y);
                Assert.True(avatar.PreserveWorldScale);float texel=avatar.Portrait.transform.lossyScale.y/avatar.Portrait.sprite.pixelsPerUnit;review.minTexel=Mathf.Min(review.minTexel,texel);review.maxTexel=Mathf.Max(review.maxTexel,texel);if(bounds.size.y<=review.minHeight+.0001f)review.minHeightPose=avatar.CurrentState;if(bounds.size.y>=review.maxHeight-.0001f)review.maxHeightPose=avatar.CurrentState;
                var output=world.Host.Arena.Binding.CameraRig.Output;
                var pixelView=output.GetComponent<IntegerPixelPresentation>();
                if(pixelView!=null&&pixelView.isActiveAndEnabled){
                    Assert.True(pixelView.PresentationCanvas.isActiveAndEnabled,"Canvas de mundo visible");
                    Assert.AreSame(pixelView.Buffer,output.targetTexture,"Destino de mundo intacto");
                    Assert.True(pixelView.PresentationCanvas.GetComponentsInChildren<UnityEngine.UI.RawImage>().Any(img=>img.isActiveAndEnabled&&img.texture==pixelView.Buffer));
                    if(next<at.Length&&arrival.Clock>=at[next]){
                        var src=pixelView.Buffer;var prior=RenderTexture.active;
                        var frameView=new Texture2D(src.width,src.height,TextureFormat.RGB24,false);
                        try{
                            RenderTexture.active=src;frameView.ReadPixels(new Rect(0,0,src.width,src.height),0,0);frameView.Apply();
                            File.WriteAllBytes(Path.Combine(folder,"Vista"+next+".png"),frameView.EncodeToPNG());
                            Assert.Greater(frameView.GetPixels32().Count(c=>c.r+c.g+c.b>60),src.width*src.height/40,"La imagen presentada está a oscuras");
                        }finally{RenderTexture.active=prior;Object.Destroy(frameView);}
                    }
                }
                string file=null;if(capture){file=Path.Combine(movie,frame.ToString("D5")+".png");VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,file,1280,720);frame++;}
                if(next<at.Length&&arrival.Clock>=at[next]){string still=Path.Combine(folder,(next+1).ToString("D2")+"-arrival.png");if(file!=null)File.Copy(file,still,false);else VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,still);next++;}
                yield return null;
            }
            yield return Wait(()=>!PrologueTransitionHost.InProgress,"Arrival checkpoint commit");yield return Wait(()=>world.Host.Arena.Binding.OrbitControl.WorldControlReady,"Original controls restored",10);
            review.frames=frame;review.cartMetres=arrival.CartTravelled;review.walkMetres=arrival.WalkTravelled;review.wheelDegrees=arrival.WheelDegrees;review.walkingFallbacks=arrival.WalkingFallbacks;review.completed=arrival.Completed;review.landing=actor.transform.position;
            File.WriteAllText(Path.Combine(folder,"ObservedBeforeAssertions.json"),JsonUtility.ToJson(review,true));
            Assert.True(arrival.Completed);Assert.False(arrival.Skipped);Assert.AreEqual(0,arrival.WalkingFallbacks,"Natural disembark must not need a fallback teleport");Assert.Greater(arrival.CartTravelled,38);Assert.Greater(arrival.WalkTravelled,9);Assert.Greater(arrival.WheelDegrees,3000);
            // Walking bends knees and directional frames have different opaque heights. Measure the
            // physical source texel instead of mistaking those approved pose silhouettes for resizing.
            Assert.Less(review.maxTexel/review.minTexel,1.001f,"World units per source texel stay constant across shots and gaits");Assert.Less(Vector3.Distance(actor.transform.position,arrival.Sequence.Landing),.4f);Assert.True(actor.enabled);Assert.False(actor.InputSuspended);Assert.True(actor.GetComponent<CharacterAppearance>().Identity.IsDefault);Assert.IsFalse(Object.FindObjectsByType<Canvas>().Any(c=>c.name=="Llegada · títulos y omitir"));
            var saved=boot.CampaignSaves.Load();Assert.True(saved.Success);Assert.True(Bootstrap.IsWorldSnapshot(saved.Data));Assert.True(saved.Data.prologue.cityArrivalSeen);Assert.True(saved.Data.prologue.cityArrivalCheckpoint);Assert.True(saved.Data.mandate.fragmentReceived);Assert.AreEqual(2,saved.Data.prologue.stage);review.saved=true;string inventory=JsonUtility.ToJson(saved.Data.inventory),weapons=JsonUtility.ToJson(saved.Data.weapons);
            Assert.True(boot.Scenes.TryLoadMenu());yield return Wait(()=>!boot.Scenes.IsLoading,"Menu");Assert.True(boot.ContinueCampaign());yield return Wait(()=>{var w=Object.FindAnyObjectByType<VeldrathWorldDirector>();return !boot.Scenes.IsLoading&&w!=null&&w.Ready;},"Resume city checkpoint");var restored=Object.FindAnyObjectByType<VeldrathCityArrival>();Assert.False(restored.Prepared);Assert.False(restored.Running);Assert.Less(Vector3.Distance(Object.FindAnyObjectByType<VeldrathWorldDirector>().Host.Arena.Player.transform.position,restored.Sequence.Landing),.2f);Assert.AreEqual(inventory,JsonUtility.ToJson(boot.CampaignSaves.Load().Data.inventory));Assert.AreEqual(weapons,JsonUtility.ToJson(boot.CampaignSaves.Load().Data.weapons));review.continueWithoutReplay=true;File.WriteAllText(Path.Combine(folder,"Review.json"),JsonUtility.ToJson(review,true));
        }
        [UnityTest,Timeout(240000)]public IEnumerator PointerSkipCommitsSameArrivalAndLegacySaveDoesNotReplay()
        {
            yield return Begin();var arrival=Object.FindAnyObjectByType<VeldrathCityArrival>();yield return null;var button=arrival.SkipButton;Assert.NotNull(button);var canvas=button.GetComponentInParent<Canvas>();var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,button.transform.position)};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.True(hits.Count>0&&hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>()==button,"Skip receives the actual pointer; transition curtain cannot block it");ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
            yield return Wait(()=>!PrologueTransitionHost.InProgress,"Pointer skip commit");Assert.True(arrival.Completed&&arrival.Skipped);var saved=boot.CampaignSaves.Load();Assert.True(saved.Success&&saved.Data.prologue.cityArrivalSeen);Assert.Less(Vector3.Distance(Object.FindAnyObjectByType<VeldrathWorldDirector>().Host.Arena.Player.transform.position,arrival.Sequence.Landing),.2f);
            // A later ordinary rest at the old entry must not inherit the city landing override.
            var world=Object.FindAnyObjectByType<VeldrathWorldDirector>();world.AutomaticEncounters=false;var rest=Array.Find(world.RestPoints,p=>p.Id=="reference-entry");Assert.NotNull(rest);world.Host.Arena.Player.Teleport(rest.transform.position+Vector3.up*.035f,Quaternion.identity);Physics.SyncTransforms();yield return null;yield return null;Assert.True(world.TryRest(rest,out var restError),restError);var ordinary=boot.CampaignSaves.Load();Assert.True(ordinary.Success&&ordinary.Data.prologue.cityArrivalSeen);Assert.False(ordinary.Data.prologue.cityArrivalCheckpoint);var restPosition=rest.transform.position;Assert.True(boot.Scenes.TryLoadMenu());yield return Wait(()=>!boot.Scenes.IsLoading,"Menu after ordinary rest");Assert.True(boot.ContinueCampaign());yield return Wait(()=>{var w=Object.FindAnyObjectByType<VeldrathWorldDirector>();return !boot.Scenes.IsLoading&&w!=null&&w.Ready;},"Restore ordinary rest after arrival");world=Object.FindAnyObjectByType<VeldrathWorldDirector>();Assert.Less(Vector3.Distance(world.Host.Arena.Player.transform.position,restPosition+Vector3.up*.035f),.2f);Assert.False(Object.FindAnyObjectByType<VeldrathCityArrival>().Prepared);Assert.True(boot.PrologueState.cityArrivalSeen);
            // Optional new fields default false for historical prologue saves: keep their original entry.
            saved=boot.CampaignSaves.Load();saved.Data.prologue.cityArrivalSeen=false;saved.Data.prologue.cityArrivalCheckpoint=false;boot.CampaignSaves.Save(saved.Data);Assert.True(boot.Scenes.TryLoadMenu());yield return Wait(()=>!boot.Scenes.IsLoading,"Menu after pointer skip");Assert.True(boot.ContinueCampaign());yield return Wait(()=>{var w=Object.FindAnyObjectByType<VeldrathWorldDirector>();return !boot.Scenes.IsLoading&&w!=null&&w.Ready;},"Legacy checkpoint");var old=Object.FindAnyObjectByType<VeldrathCityArrival>();Assert.False(old.Prepared);Assert.False(old.Running);Assert.False(boot.PrologueState.cityArrivalSeen);File.WriteAllText(Path.Combine(folder,"Review.json"),"{\"pointerSkip\":true,\"sameLanding\":true,\"legacyFieldFalseNotReplayed\":true,\"ordinaryRestRestoresActualPoint\":true}");
        }
        [UnityTest,Timeout(240000)]public IEnumerator PauseHoldsPoseSubmitSkipAndEarlyUnloadReleaseOwnership()
        {
            yield return Begin();var arrival=Object.FindAnyObjectByType<VeldrathCityArrival>();var actor=Object.FindAnyObjectByType<VeldrathWorldDirector>().Host.Arena.Player;arrival.Timeline.Pause();var before=actor.transform.position;float clock=arrival.Clock,wheel=arrival.WheelDegrees;float end=Time.realtimeSinceStartup+.35f;while(Time.realtimeSinceStartup<end)yield return null;Assert.Less(Vector3.Distance(before,actor.transform.position),.01f);Assert.AreEqual(clock,arrival.Clock,.001f);Assert.AreEqual(wheel,arrival.WheelDegrees,.001f);arrival.Timeline.Resume();ExecuteEvents.Execute(arrival.SkipButton.gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);yield return Wait(()=>!PrologueTransitionHost.InProgress,"Submit skip");Assert.True(arrival.Skipped&&arrival.Completed);
            var bytes=File.ReadAllBytes(boot.CampaignSaves.FilePath);Assert.True(boot.Scenes.TryLoadMenu());yield return Wait(()=>!boot.Scenes.IsLoading,"Menu before cancellation");yield return Begin();Assert.True(boot.Scenes.TryLoadMenu());yield return Wait(()=>!boot.Scenes.IsLoading&&!PrologueTransitionHost.InProgress,"Cancelled sequence releases transition ownership");Assert.True(bytes.SequenceEqual(File.ReadAllBytes(boot.CampaignSaves.FilePath)),"Leaving a partial arrival must not replace the checkpoint");Assert.AreEqual(PhaseOneScenes.MainMenu,boot.Scenes.CurrentContentPath);Assert.AreEqual(1,Time.timeScale);Assert.IsFalse(Object.FindObjectsByType<Canvas>().Any(c=>c.name=="Llegada · títulos y omitir"));File.WriteAllText(Path.Combine(folder,"Review.json"),"{\"pauseHoldsPoseAndWheels\":true,\"submitSkip\":true,\"cancelKeepsCheckpoint\":true}");
        }
    }
}
#endif
