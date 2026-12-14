using System;
using System.IO;
using System.Linq;
using System.Collections;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Persistence;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Veldrath
{
    // Explicit diagnostic flag only; never starts in normal campaign play.
    public sealed class ExteriorDetailPlayerProbe:MonoBehaviour
    {
        [Serializable]sealed class Report
        {
            public bool success;public string error,unity,gpu,scope="Release-player smoke with isolated save; diagnostic relocation between four exterior sites, actual motor approach and four views each. Real E travel and save regression covered by PlayMode.";
            public int frames,views,hints,profileWindows,restViews;public float motion;public string counterScope="Release D3D11 batch with explicit offscreen render at1280x720; A/B incremental visual finish, same camera; absent counters retained, not a windowed GPU benchmark";public float climbedHeight;public Vector3 returned;public string[] shaders;
        }
        sealed class Driver:IGameplayInputSource
        {
            public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);
            public InputCommand ConsumePressed()=>InputCommand.None;
        }
        readonly Driver driver=new Driver();Report report;string folder;VeldrathWorldDirector world;bool failed;
        static string EvidencePath()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-evidence");return i>=0&&i+1<args.Length?Path.GetFullPath(args[i+1]):Path.GetFullPath("Docs/Phase9/ExteriorDetail_20261206_01/PlayerCheck");
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Launch()
        {
            if(Application.isEditor||!Environment.GetCommandLineArgs().Contains("-edrath-exterior-detail-check"))return;
            Application.runInBackground=true;Application.targetFrameRate=60;
            // Set before Bootstrap.Awake constructs either save store or loads appearance.
            Bootstrap.PersistenceRootOverride=EvidencePath()+"/Campaign";
            var go=new GameObject("ExteriorDetailPlayerProbe");DontDestroyOnLoad(go);go.AddComponent<ExteriorDetailPlayerProbe>();
        }
        void Start()
        {
            folder=EvidencePath();
            Directory.CreateDirectory(folder);report=new Report{unity=Application.unityVersion,gpu=SystemInfo.graphicsDeviceName};
            StartCoroutine(Guard(Run()));
        }
        IEnumerator Guard(IEnumerator routine)
        {
            while(!failed)
            {
                object value=null;bool next=false;Exception error=null;
                try{next=routine.MoveNext();if(next)value=routine.Current;}catch(Exception e){error=e;}
                if(error!=null){failed=true;report.error=error.ToString();Finish(false);yield break;}
                if(!next)yield break;
                if(value is IEnumerator nested)yield return Guard(nested);else yield return value;
            }
        }
        static void Require(bool value,string label){if(!value)throw new InvalidOperationException(label);}
        IEnumerator Wait(Func<bool> ready,string label,float timeout=100)
        {
            float until=Time.realtimeSinceStartup+timeout;while(!ready()){Require(Time.realtimeSinceStartup<until,"Timeout "+label);yield return null;}
        }
        IEnumerator Ready(string scene)
        {
            yield return Wait(()=>{world=FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene.path==scene);return world!=null&&world.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},scene);
            world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(driver,null);
        }
        IEnumerator Walk(Vector3 target,bool useNavigation=true)
        {
            var path=new NavMeshPath();if(useNavigation)Require(NavMesh.CalculatePath(world.Host.Actor.transform.position,target,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Complete motor path");float until=Time.realtimeSinceStartup+30;
            foreach(var p in useNavigation?path.corners.Skip(1):new[]{target})while(Vector3.ProjectOnPlane(p-world.Host.Actor.transform.position,Vector3.up).magnitude>.28f)
            {
                Require(Time.realtimeSinceStartup<until,"Motor blocked "+world.Host.Actor.transform.position);var delta=p-world.Host.Actor.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;Require(world.Host.Actor.transform.position.y>-.1f,"Ground support");yield return null;
            }
            driver.Move=Vector2.zero;for(int n=0;n<5;n++)yield return null;
        }
        IEnumerator Run()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");Require(Bootstrap.Instance.BeginCampaign(),"Begin campaign");yield return Ready(PhaseSevenScenes.Reference);
            var finish=FindAnyObjectByType<DungeonThresholdPresentation>();yield return Wait(()=>finish!=null&&finish.Ready&&FindAnyObjectByType<DungeonExteriorPlacePresentation>()!=null&&FindAnyObjectByType<DungeonExteriorPlacePresentation>().Ready,"Threshold bindings");Require(finish.BoundNames==4,"Four canonical names");var integration=FindAnyObjectByType<ExteriorIntegrationPresentation>();yield return Wait(()=>integration!=null&&integration.Ready,"Integration ready");
            report.shaders=integration.GetComponentsInChildren<Renderer>(true).Concat(FindAnyObjectByType<ExteriorDetailPresentation>().GetComponentsInChildren<Renderer>(true)).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.shader).Concat(FindAnyObjectByType<ExteriorDetailPresentation>().Sites.Select(s=>s.RestMaterial.shader)).Concat(new[]{FindAnyObjectByType<ExteriorDetailPresentation>().TextMaterial.shader}).Distinct().Select(s=>s.name+":"+s.isSupported).ToArray();Require(!report.shaders.Any(s=>s.EndsWith(":False")||s.Contains("InternalErrorShader")),"Supported shipped shaders");var detail=FindAnyObjectByType<ExteriorDetailPresentation>();yield return Wait(()=>detail!=null&&detail.Ready,"Detail ready");int frame=Time.frameCount;
            foreach(var entry in finish.Entries)
            {
                var p=entry.Portal+entry.Outward*18;var ground=FindAnyObjectByType<VeldrathGround>();p=ground.At(new Vector2(p.x,p.z));world.Host.Arena.Player.Teleport(p+Vector3.up*.04f,Quaternion.LookRotation(-entry.Outward));Physics.SyncTransforms();yield return null;
                float farYaw=Mathf.Atan2(-entry.Outward.x,-entry.Outward.z)*Mathf.Rad2Deg;world.Host.Arena.Binding.CameraRig.SnapToTarget();foreach(int offset in new[]{0,35}){world.Host.Arena.Binding.CameraRig.SetOrbitAngles(farYaw+offset,20);for(int n=0;n<12;n++)yield return null;VeldrathCapture.RenderInteger(world.Host.Arena.Binding.CameraRig.Output,folder+"/D"+(entry.Index+1)+"-FarY"+offset+".png",1280,720);report.views++;}
                if(entry.Index==2){yield return Walk(entry.Portal+entry.Outward*9);yield return Walk(entry.Portal+entry.Outward*1.5f,false);}else yield return Walk(entry.Portal+entry.Outward*1.5f);if(entry.Index==2){report.climbedHeight=world.Host.Actor.transform.position.y-entry.Portal.y;Require(report.climbedHeight>.2f,"Actual motor climbs visible staircase support");}Require(world.Canonical.InteractionLabel().Contains(VeldrathRegionalLocations.DungeonName(entry.Index))||entry.Index==3,"Correct nearby entry label");
                float yaw=Mathf.Atan2(-entry.Outward.x,-entry.Outward.z)*Mathf.Rad2Deg;foreach(int offset in new[]{0,35}){world.Host.Arena.Binding.CameraRig.SetOrbitAngles(yaw+offset,22);for(int n=0;n<12;n++)yield return null;VeldrathCapture.RenderInteger(world.Host.Arena.Binding.CameraRig.Output,folder+"/D"+(entry.Index+1)+"-Y"+offset+".png",1280,720);report.views++;}
                float savedCap=Application.targetFrameRate;int savedSync=QualitySettings.vSyncCount;
                try{Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;detail.SetDetailed(false);for(int n=0;n<30;n++)yield return null;VeldrathCapture.RenderInteger(world.Host.Arena.Binding.CameraRig.Output,folder+"/D"+(entry.Index+1)+"-BeforeY35.png",1280,720);yield return ExteriorDetailPerformanceWindow.Sample(world.Host.Arena.Binding.CameraRig.Output,folder+"/Performance","D"+(entry.Index+1)+"-off");detail.SetDetailed(true);for(int n=0;n<30;n++)yield return null;yield return ExteriorDetailPerformanceWindow.Sample(world.Host.Arena.Binding.CameraRig.Output,folder+"/Performance","D"+(entry.Index+1)+"-on");report.profileWindows+=6;}finally{Application.targetFrameRate=(int)savedCap;QualitySettings.vSyncCount=savedSync;detail.SetDetailed(true);}
                if(entry.Index>0){Require(!entry.LegacyLandmark.activeSelf&&entry.AlignedLandmark.activeSelf,"Only aligned gateway active");Require(entry.AlignedLandmark.GetComponentsInChildren<Renderer>().All(r=>!r.forceRenderingOff),"Open gateway remains visible at interaction distance");}
                var restView=detail.Sites[entry.Index];var rp=restView.RestPosition+entry.Outward*2.2f;rp=ground.At(new Vector2(rp.x,rp.z));world.Host.Arena.Player.Teleport(rp+Vector3.up*.04f,Quaternion.LookRotation(-entry.Outward));world.Host.Arena.Binding.CameraRig.SnapToTarget();world.Host.Arena.Binding.CameraRig.SetOrbitAngles(yaw,10);for(int n=0;n<18;n++)yield return null;Require(restView.Label.text=="Descansar"&&!restView.Billboard.enabled,"Integrated rest label");VeldrathCapture.RenderInteger(world.Host.Arena.Binding.CameraRig.Output,folder+"/D"+(entry.Index+1)+"-Rest.png",1280,720);report.restViews++;Require(restView.Label.GetComponent<Renderer>().sharedMaterial.shader.name=="Edrath/Veldrath/InscribedWorldText","Depth-tested inscription shader");var closeGo=new GameObject("DiagnosticRestDetailCamera");var close=closeGo.AddComponent<Camera>();close.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);close.enabled=false;close.fieldOfView=48;close.nearClipPlane=.05f;var side=Vector3.Cross(Vector3.up,entry.Outward);close.transform.position=restView.RestPosition+entry.Outward*3.2f+side*2.0f+Vector3.up*2.1f;close.transform.rotation=Quaternion.LookRotation(restView.RestPosition+Vector3.up*.7f-close.transform.position);var actorViews=world.Host.Arena.Player.GetComponentsInChildren<Renderer>(true);var actorFlags=actorViews.Select(r=>r.forceRenderingOff).ToArray();try{foreach(var r in actorViews)r.forceRenderingOff=true;VeldrathCapture.RenderInteger(close,folder+"/D"+(entry.Index+1)+"-RestDetail.png",1280,720);}finally{for(int n=0;n<actorViews.Length;n++)actorViews[n].forceRenderingOff=actorFlags[n];Destroy(closeGo);}
                
            }
            report.motion=integration.MotionClock;report.frames=Time.frameCount-frame;Require(world.Canonical.Facts.PreviousDungeonsCompleted==0&&!world.Canonical.Facts.coreClaimed,"No fabricated progress");
            Finish(true);
        }
        void Finish(bool success)
        {
            report.success=success;File.WriteAllText(folder+"/Result.json",JsonUtility.ToJson(report,true));Application.Quit(success?0:2);
        }
    }
}
