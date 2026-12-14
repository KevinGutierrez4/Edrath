using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Edrath.Character;
using Edrath.Core;
using Edrath.Persistence;
using Edrath.SceneFlow;
using Edrath.UI;
using NUnit.Framework;
using TMPro;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace Edrath.Tests
{
    public sealed class CinematicMenuJourneyTests
    {
        static string doc => (Environment.GetEnvironmentVariable("EDRATH_UI_EVIDENCE_ROOT") ?? "Docs/UI/CinematicVeldrath_20261202_01").TrimEnd('/', '\\') + "/";
        string folder,oldRoot,oldAppearance,oldVisionKey;bool oldMotion;float oldScale;
        EditorWindow window;object group;Type groupType;PropertyInfo selection;int previous,first,added;
        readonly List<string> shots=new List<string>();readonly List<Window> windows=new List<Window>();
        IEnumerator Wait(Func<bool> ready,string message,float seconds=90){float end=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),message);yield return null;}}
        void Initialize()
        {
            folder=doc+"Captures/"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);shots.Clear();windows.Clear();added=0;
            oldRoot=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;oldMotion=EdrathUiTheme.ReducedMotion;oldScale=Time.timeScale;oldVisionKey=CinematicPreferences.Key;
            Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;CinematicPreferences.Key="Edrath.Cinematic.Test."+Guid.NewGuid();CinematicPreferences.VisionMode=2;EdrathUiTheme.ReducedMotion=false;
            var asm=typeof(UnityEditor.Editor).Assembly;var type=asm.GetType("UnityEditor.GameViewSizes");var catalog=type.BaseType.GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);group=type.GetProperty("currentGroup").GetValue(catalog);groupType=group.GetType();first=(int)groupType.GetMethod("GetTotalCount").Invoke(group,null);
            var view=asm.GetType("UnityEditor.GameView");window=EditorWindow.GetWindow(view);selection=view.GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);previous=(int)selection.GetValue(window);
        }
        IEnumerator Resize(int w,int h)
        {
            var asm=typeof(UnityEditor.Editor).Assembly;var t=asm.GetType("UnityEditor.GameViewSize");var entry=Activator.CreateInstance(t,new object[]{Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),w,h,"Cinematic UI audit"});groupType.GetMethod("AddCustomSize").Invoke(group,new[]{entry});selection.SetValue(window,first+added++);window.Focus();window.Repaint();
            yield return Wait(()=>Screen.width==w&&Screen.height==h&&!ShaderUtil.anythingCompiling,"Actual offscreen size/shader readiness");yield return null;yield return null;
        }
        IEnumerator Capture(string name)
        {
            yield return Wait(()=>Object.FindObjectsByType<MenuScreenReveal>().All(r=>r.Complete)&&Object.FindObjectsByType<CinematicBackdrop>().Where(s=>s.IsFrontmost).All(s=>s.TransitionSettled),"Visual transition settled (input remains available)");yield return null;var image=UIOffscreenCapture.Render(Screen.width,Screen.height);
            var pixels=image.GetPixels32();Assert.That(pixels.Select(p=>(int)p.r<<16|(int)p.g<<8|p.b).Distinct().Take(201).Count(),Is.GreaterThan(200));
            Assert.That(pixels.Count(p=>p.r>230&&p.b>230&&p.g<35),Is.LessThan(pixels.Length/200),"No error-shader magenta");
            string file=name+"-"+Screen.width+"x"+Screen.height+".png";File.WriteAllBytes(folder+"/"+file,image.EncodeToPNG());shots.Add(file);Object.Destroy(image);
        }
        static void Click(Button b)
        {
            Canvas.ForceUpdateCanvases();var c=new Vector3[4];((RectTransform)b.transform).GetWorldCorners(c);var e=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,(c[0]+c[2])*.5f),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);Assert.That(hits.Count,Is.GreaterThan(0));Assert.That(hits[0].gameObject.GetComponentInParent<Button>(),Is.EqualTo(b));ExecuteEvents.Execute(b.gameObject,e,ExecuteEvents.pointerClickHandler);
        }
        static void Inside(RectTransform r){var c=new Vector3[4];r.GetWorldCorners(c);foreach(var p in c){var q=RectTransformUtility.WorldToScreenPoint(null,p);Assert.That(q.x,Is.InRange(-1,Screen.width+1),r.name);Assert.That(q.y,Is.InRange(-1,Screen.height+1),r.name);}}
        static void NoRemovedUi()
        {
            var names=Object.FindObjectsByType<RectTransform>().Select(r=>r.name).ToArray();foreach(string name in new[]{"ContinueCampaignCard","PreviousGames","ImportPrototype","ImportReference","ShowDiagnostics"})Assert.That(names,Does.Not.Contain(name));
            foreach(var canvas in Object.FindObjectsByType<Canvas>().Where(c=>c.name=="AtlasLauncher"||c.name.EndsWith("MenuEntry"))){var g=canvas.GetComponent<CanvasGroup>();Assert.That(g,Is.Not.Null);Assert.That(g.alpha,Is.Zero);Assert.That(g.blocksRaycasts,Is.False);}
        }
        [UnityTest,Timeout(360000)]public IEnumerator FourRegionsPairedStatesAndAccessibleMenus()
        {
            Initialize();
            // Even with an existing legacy slot the removed import panel stays absent.
            new SaveStore(Path.Combine(Bootstrap.TestPersistenceRoot,"Phase1","rest-point.json")).Save(SaveData.AtRestPoint(PhaseOneScenes.PrototypeId,PhaseOneScenes.RestPointId));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Object.FindAnyObjectByType<MainMenuPresentation>()?.Ready==true&&!Bootstrap.Instance.Scenes.IsLoading,"Boot menu ready");
            var p=Object.FindAnyObjectByType<MainMenuPresentation>();var menu=Object.FindAnyObjectByType<MainMenuView>();var stage=p.Cinematic;
            yield return Wait(()=>stage.Ready&&p.ArrivalComplete,"First pair and arrival");NoRemovedUi();Assert.That(menu.ContinueButton.interactable,Is.False);Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(menu.BeginButton.gameObject));Assert.That(Object.FindObjectsByType<EventSystem>().Length,Is.EqualTo(1));
            yield return Resize(1920,1080);
            for(int r=0;r<4;r++)
            {
                stage.ShowForReview(r,16,0);yield return Wait(()=>stage.Ready&&stage.LoadedRegion==r,"Regional pair "+r);yield return null;var pan=stage.Frame.Pan;float zoom=stage.Frame.Zoom;
                yield return Capture("Region"+r+"-Normal");stage.ShowForReview(r,16,1);yield return null;
                Assert.That(stage.Frame.Pan,Is.EqualTo(pan));Assert.That(stage.Frame.Zoom,Is.EqualTo(zoom));yield return Capture("Region"+r+"-Mandato");
                Assert.That(stage.GetComponentInChildren<CinematicPlateGraphic>().canvasRenderer.GetMesh().vertexCount,Is.EqualTo(2993));Assert.That(CinematicBackdrop.ResidentPairs,Is.LessThanOrEqualTo(2));
            }
            stage.ShowForReview(0,8,0);yield return Wait(()=>stage.Ready&&stage.LoadedRegion==0,"Veldrath return");
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)}){yield return Resize(size.x,size.y);p.ApplyLayout(true);Inside(p.MenuRect);Inside((RectTransform)menu.BeginButton.transform);NoRemovedUi();yield return Capture("Menu");}
            yield return Resize(1920,1080);Click(Object.FindObjectsByType<Button>().Single(b=>b.name=="OpenPresentationSettings"));yield return null;var options=Object.FindAnyObjectByType<EdrathOptionsView>();yield return Wait(()=>options.Ambient.Cinematic.Ready,"Options pair loaded");
            Assert.That(stage.IsFrontmost,Is.False);Assert.That(options.Ambient.Cinematic.IsFrontmost,Is.True);
            var visionButton=options.GetComponentsInChildren<Button>().Single(b=>b.name=="MandateVisions");Click(visionButton);Assert.That(CinematicPreferences.VisionMode,Is.Zero);Click(visionButton);Assert.That(CinematicPreferences.VisionMode,Is.EqualTo(1));
            Click(options.GetComponentsInChildren<Button>().Single(b=>b.name=="ReducedMotion"));yield return null;yield return null;Assert.That(options.Ambient.Cinematic.CameraPan,Is.EqualTo(Vector2.zero));yield return Capture("Options-Reduced");options.Close();yield return null;
            Click(menu.BeginButton);yield return null;var creator=Object.FindAnyObjectByType<CharacterCreatorView>();Assert.That(creator.LaunchCampaign,Is.True);yield return Capture("Creator-Neutral");
            Click(creator.GetComponentsInChildren<Button>().Single(b=>b.name=="Cancel"));yield return null;
            EdrathUiTheme.ReducedMotion=false;CinematicPreferences.VisionMode=2;
            // Same batch instrument, paired normal/vision windows; not presented FPS.
            yield return Resize(1920,1080);stage.ShowForReview(0,16,0);yield return Wait(()=>stage.Ready,"Profile pair warm");
            var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);var descriptions=handles.Select(ProfilerRecorderHandle.GetDescription).ToArray();
            File.WriteAllLines(doc+"CounterCatalogue.txt",descriptions.Select(d=>d.Category.Name+" / "+d.Name+" / "+d.UnitType));
            foreach(int vision in new[]{0,1})
            {
                stage.ShowForReview(0,16,vision);for(int i=0;i<30;i++)yield return null;
                var watch=System.Diagnostics.Stopwatch.StartNew();double last=watch.Elapsed.TotalMilliseconds;var intervals=new double[90];
                for(int i=0;i<90;i++){yield return null;double now=watch.Elapsed.TotalMilliseconds;intervals[i]=now-last;last=now;}
                Array.Sort(intervals);windows.Add(new Window{state=vision==0?"Normal":"Mandato",frames=90,medianMs=intervals[45],p95Ms=intervals[85],worstMs=intervals[89],residentPairs=CinematicBackdrop.ResidentPairs,textureBytes=Object.FindObjectsByType<CinematicPlateGraphic>().Where(g=>g.enabled&&g.Normal!=null).Sum(g=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(g.Normal)+UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(g.Ruin))});
            }
            Assert.That(Bootstrap.Instance.CampaignSaves.Load().Success,Is.False,"Viewing a cinematic must not manufacture a campaign slot");
            File.WriteAllText(doc+"LatestCinematicJourney.json",JsonUtility.ToJson(new Evidence{folder=folder,shots=shots.ToArray(),windows=windows.ToArray(),offscreen=true,device=SystemInfo.graphicsDeviceName,mode="Editor batch D3D11, no presented frames",pairStates=8,resolutions=4},true));
        }
        [UnityTest,Timeout(180000)]public IEnumerator ContinueFocusInputHintsAndMenuMixPreserveTheSavedCampaign()
        {
            Initialize();yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Object.FindAnyObjectByType<MainMenuPresentation>()?.Ready==true&&!Bootstrap.Instance.Scenes.IsLoading,"First boot");
            var saved=SaveData.AtRestPoint(PhaseSevenScenes.ReferenceId,"reference-entry");saved.character=new CharacterIdentity{Name="Prueba de menú"};saved.referenceWorld=new ReferenceWorldState{sceneId=saved.sceneId,completedEncounters=0};
            Bootstrap.Instance.CampaignSaves.Save(saved);string before=File.ReadAllText(Bootstrap.Instance.CampaignSaves.FilePath);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Object.FindAnyObjectByType<MainMenuPresentation>()?.Ready==true&&!Bootstrap.Instance.Scenes.IsLoading,"Menu with supported campaign");
            var p=Object.FindAnyObjectByType<MainMenuPresentation>();var menu=Object.FindAnyObjectByType<MainMenuView>();
            Assert.That(menu.ContinueButton.interactable,Is.True);Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(menu.ContinueButton.gameObject));
            yield return Resize(1920,1080);yield return Wait(()=>p.Cinematic.Ready&&p.ArrivalComplete,"Wordmark and background ready");
            NoRemovedUi();yield return Capture("Continue-Selected");
            Assert.That(p.GetComponentInChildren<EdrathWordmarkGraphic>().canvasRenderer.GetMesh().vertexCount,Is.InRange(100,2000));
            Assert.That(p.Cinematic.GetComponentInChildren<CinematicAtmosphereGraphic>().canvasRenderer.GetMesh().vertexCount,Is.InRange(100,4096));
            var pad=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            try
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState{leftStick=Vector2.right});yield return null;yield return null;
                var hint=p.transform.Find("IdentityComposition/Footer/InputHint").GetComponent<TextMeshProUGUI>();Assert.That(hint.text,Does.Contain("A  ACEPTAR"));
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState());yield return null;yield return Capture("Gamepad-Hints");
            }
            finally{UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);}
            p.Cinematic.ShowForReview(0,16,0);yield return Wait(()=>p.Cinematic.Ready,"Veldrath audio ready");yield return null;yield return null;
            var audio=p.Cinematic.GetComponent<CinematicMenuAudio>();Assert.That(audio.AmbienceDuck,Is.EqualTo(1).Within(.001f));
            p.Cinematic.ShowForReview(0,16,1);yield return null;yield return null;Assert.That(audio.AmbienceDuck,Is.EqualTo(Mathf.Pow(10,-12f/20)).Within(.001f));
            p.OpenPreferences();yield return Wait(()=>p.PreferencesOpen&&Object.FindAnyObjectByType<EdrathOptionsView>().Ambient.Cinematic.TransitionSettled,"Options scenic approach");
            var options=Object.FindAnyObjectByType<EdrathOptionsView>();Assert.That(options.Ambient.Cinematic.InterfaceZoom,Is.GreaterThan(1.03f));options.SelectSection(1);yield return Capture("Options-Music");options.Close();
            yield return Wait(()=>p.Cinematic.IsFrontmost&&p.Cinematic.TransitionSettled,"Scenic return");Assert.That(p.Cinematic.InterfaceZoom,Is.LessThan(1.001f));
            Assert.That(File.ReadAllText(Bootstrap.Instance.CampaignSaves.FilePath),Is.EqualTo(before),"Viewing menus must not rewrite a campaign");NoRemovedUi();
            File.WriteAllText(doc+"DecorationJourney.json",JsonUtility.ToJson(new Evidence{folder=folder,shots=shots.ToArray(),offscreen=true,mode="Isolated supported save; virtual gamepad; real Canvas render; no physical gamepad approval"},true));
        }
        [UnityTest,Timeout(240000)]public IEnumerator LivingBackgroundsMoveWithAFixedCameraAndFreezeWithReducedMotion()
        {
            bool hd=Environment.GetEnvironmentVariable("EDRATH_UI_VIDEO_HD")=="1";int w=hd?1920:960,h=hd?1080:540,fps=hd?30:15,frames=hd?360:90;
            Initialize();yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Object.FindAnyObjectByType<MainMenuPresentation>()?.Ready==true&&!Bootstrap.Instance.Scenes.IsLoading,"Living menu ready");
            var presentation=Object.FindAnyObjectByType<MainMenuPresentation>();yield return Wait(()=>presentation.ArrivalComplete&&presentation.Cinematic.Ready,"Arrival complete");yield return Resize(w,h);
            var stage=presentation.Cinematic;var plate=stage.GetComponentInChildren<CinematicPlateGraphic>();var atmosphere=stage.GetComponentInChildren<CinematicAtmosphereGraphic>();
            if(hd)foreach(var graphic in Object.FindObjectsByType<Graphic>())if(graphic!=plate&&graphic!=atmosphere)graphic.enabled=false;
            var records=new List<MotionRecord>();string output=Path.GetFullPath(folder+"/Videos");Directory.CreateDirectory(output);
            string ffmpeg=Environment.GetEnvironmentVariable("EDRATH_UI_FFMPEG")??"C:/Users/Kevin/AppData/Local/Microsoft/WinGet/Links/ffmpeg.exe";Assert.That(File.Exists(ffmpeg),Is.True,"Use the already installed encoder only");
            for(int r=0;r<4;r++)
            {
                stage.enabled=true;stage.ShowForReview(r,16,0);yield return Wait(()=>stage.Ready&&stage.LoadedRegion==r&&!ShaderUtil.anythingCompiling,"Motion pair ready");stage.enabled=false;atmosphere.enabled=false;
                var fixedFrame=new CinematicFrame(r,16,0,0,1.055f,Vector2.zero,1);var entry=stage.Library.Regions[r];
                plate.SetFrame(fixedFrame,Vector2.zero,entry,false,16);var a=UIOffscreenCapture.Render(w,h);var pixels=a.GetPixels32();Object.Destroy(a);
                plate.SetFrame(fixedFrame,Vector2.zero,entry,false,18);var b=UIOffscreenCapture.Render(w,h);var animated=b.GetPixels32();Object.Destroy(b);
                int changed=Enumerable.Range(0,pixels.Length).Count(i=>Mathf.Abs(pixels[i].r-animated[i].r)+Mathf.Abs(pixels[i].g-animated[i].g)+Mathf.Abs(pixels[i].b-animated[i].b)>9);
                Assert.That(changed,Is.GreaterThan(200),"The background animates while mesh/camera are fixed, not just a pan");
                plate.SetFrame(fixedFrame,Vector2.zero,entry,true,16);a=UIOffscreenCapture.Render(w,h);pixels=a.GetPixels32();Object.Destroy(a);
                plate.SetFrame(fixedFrame,Vector2.zero,entry,true,19);b=UIOffscreenCapture.Render(w,h);var still=b.GetPixels32();Object.Destroy(b);
                Assert.That(still.SequenceEqual(pixels),Is.True,"Reduced motion freezes every time-dependent shader effect");
                string file=Path.Combine(output,"Living-"+entry.Id+".mp4");var start=new System.Diagnostics.ProcessStartInfo(ffmpeg,"-hide_banner -loglevel error -y -f rawvideo -pix_fmt rgba -s "+w+"x"+h+" -r "+fps+" -i pipe:0 -vf vflip -an -c:v libx264 -preset fast -crf 18 -pix_fmt yuv420p \""+file+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true};
                using(var encoder=System.Diagnostics.Process.Start(start))
                {
                    try
                    {
                        for(int frame=0;frame<frames;frame++)
                        {
                            float clock=16+frame/(float)fps;plate.SetFrame(fixedFrame,Vector2.zero,entry,false,clock);atmosphere.enabled=true;atmosphere.SetFrame(fixedFrame,entry,false,clock,Vector2.zero);
                            var image=UIOffscreenCapture.Render(w,h);var bytes=image.GetRawTextureData<byte>().ToArray();encoder.StandardInput.BaseStream.Write(bytes,0,bytes.Length);Object.Destroy(image);
                            if(frame%15==0)yield return null;
                        }
                    }
                    finally{encoder.StandardInput.Close();}
                    string errors=encoder.StandardError.ReadToEnd();Assert.That(encoder.WaitForExit(30000),Is.True,"Encoder completed");Assert.That(encoder.ExitCode,Is.Zero,errors);
                }
                records.Add(new MotionRecord{region=entry.Id,video=file,changedPixels=changed,totalPixels=w*h,fixedCamera=true,reducedFrozen=true,frames=frames,fps=fps,seconds=frames/(float)fps});
            }
            stage.enabled=true;File.WriteAllText(doc+"LivingBackgrounds.json",JsonUtility.ToJson(new MotionEvidence{folder=folder,records=records.ToArray(),mode="Actual Canvas GPU renders with fixed camera; authored shader clock sampled at requested video frame rate; not a real-time FPS benchmark"},true));
        }
        [Serializable]sealed class MotionEvidence{public string folder,mode;public MotionRecord[] records;}
        [Serializable]sealed class MotionRecord{public string region,video;public int changedPixels,totalPixels,frames,fps;public float seconds;public bool fixedCamera,reducedFrozen;}
        [UnityTest,Timeout(240000)]public IEnumerator AutomaticFullCycleKeepsCampaignAndCameraContinuous()
        {
            Initialize();yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Object.FindAnyObjectByType<MainMenuPresentation>()?.Ready==true&&!Bootstrap.Instance.Scenes.IsLoading,"Automatic menu ready");
            var stage=Object.FindAnyObjectByType<MainMenuPresentation>().Cinematic;yield return Wait(()=>stage.Ready,"First automatic pair");
            var seen=new bool[4];var full=new double[4];var previousFrame=stage.Frame;double last=stage.PlaybackSeconds,start=last;var sceneHandle=stage.gameObject.scene.handle;int peak=0;var events=new List<string>();int priorPhase=-1;
            var clock=System.Diagnostics.Stopwatch.StartNew();var frameTimes=new List<double>();double lastFrame=clock.Elapsed.TotalMilliseconds;
            while(stage.PlaybackSeconds-start<stage.Library.SecondsPerRegion*4+2)
            {
                yield return null;double now=stage.PlaybackSeconds;var frame=stage.Frame;double delta=now-last;last=now;
                double ms=clock.Elapsed.TotalMilliseconds;frameTimes.Add(ms-lastFrame);lastFrame=ms;
                seen[frame.Region]=true;if(frame.Vision>.9999f&&delta<.2)full[frame.Region]+=delta;
                peak=Mathf.Max(peak,CinematicBackdrop.ResidentPairs);Assert.That(peak,Is.LessThanOrEqualTo(2),"Automatic preloading remains bounded");
                if(frame.Region==previousFrame.Region&&delta<.1){Assert.That((frame.Pan-previousFrame.Pan).magnitude,Is.LessThan(.0002));Assert.That(Mathf.Abs(frame.Zoom-previousFrame.Zoom),Is.LessThan(.0002));}
                if(frame.LocalTime>3&&frame.LocalTime<stage.Library.SecondsPerRegion-3)Assert.That(stage.Ready,Is.True,"Pair loaded during its curtain, no mid-shot stall");
                int phase=frame.Region*10+(frame.Vision>.9999?2:frame.Vision>0?1:0);if(phase!=priorPhase){events.Add(now.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" region="+frame.Region+" vision="+frame.Vision.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));priorPhase=phase;}
                Assert.That(stage.gameObject.scene.handle,Is.EqualTo(sceneHandle));Assert.That(Bootstrap.Instance.Scenes.IsLoading,Is.False);previousFrame=frame;
            }
            Assert.That(seen.All(v=>v),Is.True);foreach(var duration in full)Assert.That(duration,Is.InRange(.82,1.18),"Observed full devastated plateau, excluding ramps");
            var sorted=frameTimes.OrderBy(v=>v).ToArray();File.WriteAllText(doc+"AutomaticCycle.json",JsonUtility.ToJson(new CycleEvidence{seconds=stage.PlaybackSeconds-start,peakPairs=peak,fullVisionSeconds=full,events=events.ToArray(),samples=sorted.Length,medianMs=sorted[sorted.Length/2],p95Ms=sorted[(int)(sorted.Length*.95)],worstMs=sorted[sorted.Length-1],mode="Unscaled natural clock; Editor batch D3D11; no presented FPS"},true));
        }
        [Serializable]sealed class CycleEvidence{public double seconds,medianMs,p95Ms,worstMs;public int peakPairs,samples;public double[] fullVisionSeconds;public string[] events;public string mode;}
        [Serializable]sealed class Window{public string state;public int frames,residentPairs;public double medianMs,p95Ms,worstMs;public long textureBytes;}
        [Serializable]sealed class Evidence{public string folder,device,mode;public string[] shots;public Window[] windows;public bool offscreen;public int pairStates,resolutions;}
        [UnityTearDown]public IEnumerator Cleanup()
        {
            Time.timeScale=1;foreach(var options in Object.FindObjectsByType<EdrathOptionsView>())options.Close();
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}
            if(window!=null){selection.SetValue(window,previous);for(int i=added-1;i>=0;i--)groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[]{first+i});}
            PlayerPrefs.DeleteKey(CinematicPreferences.Key);CinematicPreferences.Key=oldVisionKey;EdrathUiTheme.ReducedMotion=oldMotion;Time.timeScale=oldScale;Bootstrap.TestPersistenceRoot=oldRoot;AppearanceProfileStore.TestRoot=oldAppearance;
        }
    }
}
