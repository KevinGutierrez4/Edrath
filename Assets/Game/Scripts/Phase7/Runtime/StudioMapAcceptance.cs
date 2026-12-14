using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    // Opt-in evidence journey. Never instantiated by normal campaign gameplay.
    public sealed class StudioMapAcceptance
    {
        readonly string folder;readonly Action<bool,string> check;
        public StudioMapAcceptance(string path,Action<bool,string> assertion){folder=path;check=assertion;Directory.CreateDirectory(path);}
        IEnumerator Wait(Func<bool> ready,string label,float seconds=90)
        {float end=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(label);yield return null;}}
        void Check(bool ok,string label){check(ok,label);if(!ok)throw new InvalidOperationException(label);}
        public IEnumerator Run(bool newCampaign,bool measure=true)
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Studio map menu ready");
            if(newCampaign)Check(Bootstrap.Instance.BeginCampaign(),"Studio view uses normal campaign entry");
            else{var menu=Object.FindAnyObjectByType<MainMenuView>();Check(menu.ContinueButton.interactable,"Studio view can continue isolated campaign");menu.ContinueButton.onClick.Invoke();}
            VeldrathWorldDirector world=null;
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Integrated world ready");
            Check(Bootstrap.Instance.Scenes.CurrentContentPath==PhaseSevenScenes.Reference,"Art is in cumulative reference scene");
            var state=Object.FindObjectsByType<StudioEnvironmentIntegration>().Single();Check(state.Placements.Length==100&&state.Bridges.Length==6,"100 placed instances and six fitted crossings loaded in game");
            Check(state.Placements.Select(p=>p.SourceId).Distinct().Count()==27,"All 27 prepared sources in campaign");
            world.Canonical.AutomaticEncounters=false;var arena=world.Host.Arena;var orbit=arena.Binding.OrbitControl;bool enabled=orbit.enabled;
            orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var camera=arena.Binding.CameraRig.Output;
            var diagnostic=new GameObject("Studio evidence overview camera");var view=diagnostic.AddComponent<Camera>();view.enabled=false;view.fieldOfView=52;view.nearClipPlane=.05f;view.farClipPlane=600;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.12f,.16f,.18f);
            void Overview(string path){bool fog=RenderSettings.fog;try{RenderSettings.fog=false;VeldrathCapture.Render(view,path,1600,900);}finally{RenderSettings.fog=fog;}}
            try
            {
                int index=0;
                foreach(var bridge in ground.RegionalSurface.RiverTerrain.Bridges)
                {
                    int k=bridge.Left.Length/2;var at=(bridge.Left[k]+bridge.Right[k])*.5f;arena.Player.Teleport(at+Vector3.up*.04f,Quaternion.identity);yield return null;
                    arena.Binding.CameraRig.SnapToTarget();yield return null;Check(camera.enabled&&camera.isActiveAndEnabled,"Bridge "+(++index)+" production camera active");
                    VeldrathCapture.Render(camera,folder+"/Bridge"+index+"-game.png");
                    view.transform.position=at+new Vector3(17,12,-23);view.transform.LookAt(at);view.aspect=16f/9;
                    state.SetPresentation(false);yield return null;Overview(folder+"/Bridge"+index+"-before.png");
                    state.SetPresentation(true);yield return null;Overview(folder+"/Bridge"+index+"-after.png");
                    Check(state.Presentation.activeInHierarchy&&state.Bridges[index-1].Presentation.GetComponent<MeshRenderer>().enabled,"Bridge "+index+" fitted art active");
                }
                var sites=new[]{new Vector2(297.6f,357.6f),new Vector2(595.2f,570.4f)};
                for(int i=0;i<sites.Length;i++)
                {
                    var at=ground.At(sites[i]);arena.Player.Teleport(at+Vector3.up*.04f,Quaternion.identity);arena.Binding.CameraRig.SnapToTarget();yield return null;
                    view.transform.position=at+(i==0?new Vector3(72,65,-82):new Vector3(40,40,-55));view.transform.LookAt(at);
                    foreach(bool current in new[]{false,true}){state.SetPresentation(current);yield return null;Overview(folder+"/"+(i==0?"City":"Coast")+(current?"-after":"-before")+".png");}
                }
                // Identical world/physics and production camera for paired frame windows.
                if(measure)
                {
                    foreach(bool current in new[]{false,true})
                    {
                        state.SetPresentation(current);string path=folder+"/Perf-"+(current?"after":"before");Directory.CreateDirectory(path);
                        var probe=world.gameObject.AddComponent<RegionalPerformanceProbe>();probe.Begin(path,"Studio paired coast; presentation="+current+"; same physics/camera; batch="+Application.isBatchMode);
                        yield return Wait(()=>probe.Done,"Paired performance windows",120);Object.Destroy(probe);
                    }
                }
                state.SetPresentation(true);arena.Binding.CameraRig.SnapToTarget();yield return VeldrathCapture.WaitForCaptureFrame();
                var window=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(folder+"/native-window-or-batch-camera.png",window.EncodeToPNG());Object.Destroy(window);
                File.WriteAllText(folder+"/Scope.txt","Real cumulative campaign. Game images use production camera and fog; overview before/after images use temporary diagnostic camera with fog disabled solely during each render. Before toggles old presentation only, same current physics. Native window image exists only when batch=false; otherwise camera fallback. Batch="+Application.isBatchMode+"; width="+Screen.width+"; height="+Screen.height+". No human artistic approval inferred.");
                Check(state.Placements.All(p=>p.Root!=null&&p.Root.activeInHierarchy),"All integrated placements survived campaign entry and presentation comparison");
            }
            finally{state.SetPresentation(true);orbit.enabled=enabled;Object.Destroy(diagnostic);}
            Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Studio evidence cleanup");
        }
    }
}
