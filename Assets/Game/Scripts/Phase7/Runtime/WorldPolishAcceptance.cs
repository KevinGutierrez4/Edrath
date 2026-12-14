using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Edrath.ArtTests;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    // Opt-in real-campaign journey. Normal gameplay never installs this verifier.
    public sealed class WorldPolishAcceptance
    {
        readonly string folder;readonly Action<bool,string> check;
        [Serializable]sealed class CameraRow{public string npc,file;public int logicalPixelsPerTexel;public float yaw,renderedYaw,heroHeight,npcHeight,heroDistance,npcDistance,nominalNpcHeight;public Vector3 camera,player;}
        [Serializable]sealed class Cameras{public List<CameraRow> samples=new List<CameraRow>();}
        public WorldPolishAcceptance(string path,Action<bool,string> assertion){folder=path;check=assertion;Directory.CreateDirectory(path);}
        void Require(bool value,string label){check(value,label);if(!value)throw new InvalidOperationException(label);}
        IEnumerator Wait(Func<bool> ready,string label){float end=Time.realtimeSinceStartup+120;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(label);yield return null;}}
        public IEnumerator Run(bool newCampaign,bool profile)
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Polish menu ready");
            if(newCampaign)Require(Bootstrap.Instance.BeginCampaign(),"Polish enters normal campaign");else{var menu=Object.FindAnyObjectByType<MainMenuView>();Require(menu.ContinueButton.interactable,"Polish continues isolated campaign");menu.ContinueButton.onClick.Invoke();}
            VeldrathWorldDirector world=null;yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Polished world ready");world.Canonical.AutomaticEncounters=false;
            var state=Object.FindAnyObjectByType<WorldPolishPresentation>();Require(state!=null&&state.Detailed,"Polish active in cumulative campaign");var ground=Object.FindAnyObjectByType<VeldrathGround>();var arena=world.Host.Arena;var rig=arena.Binding.CameraRig;var camera=rig.Output;var orbit=arena.Binding.OrbitControl;bool enabled=orbit.enabled;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            var viewGo=new GameObject("Polish overview diagnostic");var view=viewGo.AddComponent<Camera>();view.enabled=false;view.fieldOfView=52;view.aspect=16f/9;view.nearClipPlane=.05f;view.farClipPlane=600;view.backgroundColor=new Color(.12f,.16f,.18f);view.clearFlags=CameraClearFlags.SolidColor;
            var sites=new List<(string name,Vector3 point,Vector3 offset)>();var net=ground.RegionalSurface.RiverTerrain;
            for(int i=0;i<net.Bridges.Length;i++){var b=net.Bridges[i];int k=b.Left.Length/2;sites.Add(("Bridge"+(i+1),(b.Left[k]+b.Right[k])*.5f,new Vector3(17,12,-23)));}
            sites.Add(("Town0",ground.At(new Vector2(249.6f,21.6f)),new Vector3(35,25,-38)));sites.Add(("Town1",ground.At(new Vector2(297.6f,357.6f)),new Vector3(35,25,-38)));
            var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var route=roads.Routes[0];sites.Add(("ForestRoad",ground.At(new Vector2(route.Points[route.Points.Length/2].x,route.Points[route.Points.Length/2].z)),new Vector3(27,21,-30)));sites.Add(("Coast",ground.At(new Vector2(595.2f,570.4f)),new Vector3(35,30,-40)));
            try
            {
                foreach(var site in sites)
                {
                    state.SetDetailed(true);arena.Player.Teleport(site.point+Vector3.up*.04f,Quaternion.identity);rig.SnapToTarget();yield return null;view.transform.position=site.point+site.offset;view.transform.LookAt(site.point);float prior=Time.timeScale;Time.timeScale=0;
                    try{foreach(bool after in new[]{false,true}){state.SetDetailed(after);yield return null;bool fog=RenderSettings.fog;try{RenderSettings.fog=false;VeldrathCapture.Render(view,folder+"/"+site.name+(after?"-after":"-before")+".png",1600,900);}finally{RenderSettings.fog=fog;}}}finally{Time.timeScale=prior;state.SetDetailed(true);}
                    VeldrathCapture.Render(camera,folder+"/"+site.name+"-game.png");Require(camera.enabled&&state.DetailRoot.activeInHierarchy,site.name+" game camera and details active");
                    if(profile&&(site.name=="Bridge1"||site.name=="Town0"||site.name=="ForestRoad"||site.name=="Coast"))
                    {
                        int cap=Application.targetFrameRate,vsync=QualitySettings.vSyncCount;Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
                        try{foreach(bool after in new[]{false,true}){state.SetDetailed(after);string p=folder+"/Perf-"+site.name+(after?"-after":"-before");Directory.CreateDirectory(p);var probe=world.gameObject.AddComponent<RegionalPerformanceProbe>();probe.Begin(p,"Polish composite comparison, same camera/scene; graphics="+SystemInfo.graphicsDeviceType+"; batch="+Application.isBatchMode+"; vsync=0; cap=-1; details="+after);yield return Wait(()=>probe.Done,"Polish profile windows");Object.Destroy(probe);}}finally{Application.targetFrameRate=cap;QualitySettings.vSyncCount=vsync;state.SetDetailed(true);}
                    }
                }
                var cameras=new Cameras();int index=0;foreach(var npc in Object.FindObjectsByType<RegionalServiceKeeperView>())
                {
                    Vector3 spot=default;bool found=false;
                    for(int trial=0;trial<12&&!found;trial++){float angle=trial*30*Mathf.Deg2Rad;var p=npc.transform.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*2.4f;if(!NavMesh.SamplePosition(p,out var hit,.8f,NavMesh.AllAreas))continue;var overlaps=Physics.OverlapCapsule(hit.position+Vector3.up*.45f,hit.position+Vector3.up*1.8f,.32f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);if(overlaps.Any(c=>!c.transform.IsChildOf(arena.Player.transform)))continue;spot=hit.position+Vector3.up*.04f;found=true;}
                    Require(found,"Clear protagonist standing point near "+npc.name);arena.Player.Teleport(spot,Quaternion.identity);rig.UseFreeOrbit();
                    foreach(float yaw in new[]{0,90,180}){rig.SetOrbitAngles(yaw,17);yield return null;yield return null;Require(Mathf.Abs(Mathf.DeltaAngle(yaw,rig.RenderedYaw))<.5f,"Requested NPC orbit angle was actually rendered: "+yaw);var avatar=arena.Player.GetComponent<PixelMotionAvatar>();var hb=WorldScaleAudit.OpaqueBounds(avatar.Portrait);var nb=WorldScaleAudit.OpaqueBounds(npc.Body);float nominal=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue").Entries.Single(e=>e.Art==npc.Art).TargetHeight;var file="Npc"+index+"-angle"+yaw+".png";VeldrathCapture.Render(camera,folder+"/"+file);cameras.samples.Add(new CameraRow{npc=npc.name,file=file,yaw=yaw,renderedYaw=rig.RenderedYaw,heroHeight=hb.size.y,npcHeight=nb.size.y,nominalNpcHeight=nominal,logicalPixelsPerTexel=avatar.LogicalPixelsPerTexel,heroDistance=Vector3.Distance(camera.transform.position,hb.center),npcDistance=Vector3.Distance(camera.transform.position,nb.center),camera=camera.transform.position,player=arena.Player.transform.position});File.WriteAllText(folder+"/CameraTrace.json",JsonUtility.ToJson(cameras,true));Require(Mathf.Abs(nb.size.y-nominal)<nominal*.06f&&avatar.LogicalPixelsPerTexel>=1&&float.IsFinite(hb.size.y)&&hb.size.y>0,"NPC retains catalogue scale and hero retains integer texels at orbit "+yaw+": "+npc.name);}
                    index++;
                }
                File.WriteAllText(folder+"/CameraTrace.json",JsonUtility.ToJson(cameras,true));state.SetDetailed(true);yield return VeldrathCapture.WaitForCaptureFrame();var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(folder+"/native-window-or-camera.png",image.EncodeToPNG());Object.Destroy(image);
                File.WriteAllText(folder+"/Scope.txt","Real cumulative campaign, isolated save. Game camera/settings unchanged; existing orbit APIs sample0/90/180. Setup teleports use sampled NavMesh and clear standing capsules, not arbitrary points inside crates. Overview camera disables fog only per render. Presentation comparison is not a full save/navigation rollback: restore the checkpoint for that. Performance: unlocked cap, vsync0,30 warmup frames+3x90 windows per state/site; original settings restored. Human art approval pending.");
            }
            finally{state.SetDetailed(true);Time.timeScale=1;orbit.enabled=enabled;Object.Destroy(viewGo);}
            Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Polish cleanup");
        }
    }
}
