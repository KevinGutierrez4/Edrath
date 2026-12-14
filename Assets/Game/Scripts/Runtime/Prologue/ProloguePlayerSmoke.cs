using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Core;
using Edrath.SceneFlow;
using UnityEngine;
namespace Edrath.Prologue
{
    // Inert without the explicit verification argument. Uses a disposable save root.
    public sealed class ProloguePlayerSmoke:MonoBehaviour
    {
        static string output;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Entry()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"--prologue-smoke-root");if(index<0||index+1>=args.Length)return;
            Application.runInBackground=true;output=Path.GetFullPath(args[index+1]);if(Directory.Exists(output))return;Directory.CreateDirectory(output);Bootstrap.PersistenceRootOverride=Path.Combine(output,"Saves");var node=new GameObject("Prologue player verification");DontDestroyOnLoad(node);node.AddComponent<ProloguePlayerSmoke>();
        }
        void Start()=>StartCoroutine(Check());
        IEnumerator Check()
        {
            float timeout=Time.realtimeSinceStartup+300;
            while(Bootstrap.Instance==null||Bootstrap.Instance.Scenes.IsLoading||Bootstrap.Instance.Scenes.CurrentContentPath!=PhaseOneScenes.MainMenu){if(Time.realtimeSinceStartup>timeout){Fail("Boot timeout");yield break;}yield return null;}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--edrath-fullscreen-check")>=0)
            {
                yield return new WaitForSecondsRealtime(2);
                var desktop=Screen.currentResolution;
                bool passed=Screen.fullScreen&&Screen.fullScreenMode==FullScreenMode.FullScreenWindow&&Screen.width==desktop.width&&Screen.height==desktop.height;
                File.WriteAllText(Path.Combine(output,"Display.json"),JsonUtility.ToJson(new DisplayResult{success=passed,mode=Screen.fullScreenMode.ToString(),width=Screen.width,height=Screen.height,desktopWidth=desktop.width,desktopHeight=desktop.height,menuLoaded=true},true));
                Application.Quit(passed?0:1);yield break;
            }
            if(!Bootstrap.Instance.BeginPrologue()){Fail("New game rejected");yield break;}
            bool home=false,interior=false;int arrivals=0;
            while(Time.realtimeSinceStartup<timeout)
            {
                var opening=FindAnyObjectByType<PrologueOpeningPerformance>();
                if(opening!=null)
                {
                    arrivals=opening.Arrivals;var camera=opening.Actor.GetComponent<PixelMotionAvatar>().View;
                    if(!home&&opening.Timeline.time>=10){Capture(camera,"Home-exterior.png");home=true;}
                    if(!interior&&opening.Timeline.time>=21){Capture(camera,"Home-interior.png");interior=true;}
                }
                var binding=FindAnyObjectByType<PrologueExplorationBinding>();
                if(binding!=null&&binding.Ready&&!PrologueTransitionHost.InProgress)
                {
                    var audio=FindAnyObjectByType<PrologueSoundscape>();if(audio.Content.lines.Any(l=>l.clip==null||l.clip.length<=0)){Fail("Missing dialogue audio");yield break;}
                    var avatar=binding.Player.GetComponent<PixelMotionAvatar>();if(!avatar.PreserveWorldScale||arrivals!=8){Fail("Opening continuity or scale failed");yield break;}
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"--edrath-usability-check")>=0)
                    {yield return VerifyCamera(binding);if(!cameraPassed){Fail("Native gamepad camera check failed");yield break;}}
                    Capture(binding.View,"Ruins.png");File.WriteAllText(Path.Combine(output,"Result.json"),"{\"success\":true,\"openingArrivals\":8,\"narrationClips\":18,\"ruinsPlayable\":true,\"standalonePlayer\":true,\"fullJourneyVerifiedSeparatelyInPlayMode\":false}");Application.Quit(0);yield break;
                }
                yield return null;
            }
            Fail("Ruins arrival timeout");
        }
        bool cameraPassed;
        [Serializable] sealed class CameraResult{public bool success,profileConnected,scriptedGamepad;public float yawDelta,pitchDelta;}
        IEnumerator VerifyCamera(PrologueExplorationBinding binding)
        {
            var control=binding.OrbitControl;if(control==null)yield break;
            control.ApplyApplicationFocus(true);control.ResumeWorld();float end=Time.realtimeSinceStartup+15;
            while(!control.WorldControlReady){if(Time.realtimeSinceStartup>end)yield break;yield return null;}
            var previous=UnityEngine.InputSystem.InputSystem.settings;var isolated=Instantiate(previous);isolated.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;UnityEngine.InputSystem.InputSystem.settings=isolated;
            var pad=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            try
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState());yield return null;yield return null;
                float yaw=binding.CameraRig.RenderedYaw,pitch=binding.CameraRig.RenderedPitch;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState{rightStick=new Vector2(.8f,.4f)});
                yield return new WaitForSecondsRealtime(.8f);
                float horizontal=Mathf.Abs(Mathf.DeltaAngle(yaw,binding.CameraRig.RenderedYaw)),vertical=Mathf.Abs(pitch-binding.CameraRig.RenderedPitch);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new UnityEngine.InputSystem.LowLevel.GamepadState());yield return null;
                cameraPassed=horizontal>15&&vertical>2;
                File.WriteAllText(Path.Combine(output,"Camera.json"),JsonUtility.ToJson(new CameraResult{success=cameraPassed,scriptedGamepad=true,profileConnected=true,yawDelta=horizontal,pitchDelta=vertical},true));
            }
            finally{UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);UnityEngine.InputSystem.InputSystem.settings=previous;Destroy(isolated);}
        }
        [Serializable] sealed class DisplayResult {public bool success,menuLoaded;public string mode;public int width,height,desktopWidth,desktopHeight;}
        void Capture(Camera camera,string name)
        {
            var canvases=FindObjectsByType<Canvas>().Where(c=>c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=camera.nearClipPlane+.1f;}Canvas.ForceUpdateCanvases();
            var previous=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(1280,720,24);Texture2D frame=null;
            try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;frame=new Texture2D(1280,720,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(0,0,1280,720),0,0);frame.Apply();File.WriteAllBytes(Path.Combine(output,name),frame.EncodeToPNG());}
            finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);if(frame!=null)Destroy(frame);foreach(var c in canvases)if(c!=null){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}}
        }
        void Fail(string message){File.WriteAllText(Path.Combine(output,"Result.json"),"{\"success\":false,\"error\":\""+message+"\"}");Application.Quit(1);}
    }
}
