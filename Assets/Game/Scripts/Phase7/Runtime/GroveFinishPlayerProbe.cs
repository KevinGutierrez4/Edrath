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
    public sealed class GroveFinishPlayerProbe:MonoBehaviour
    {
        [Serializable]sealed class Report
        {
            public bool success;public string error,unity,gpu,scope="Release-player smoke, isolated save. Diagnostic room relocation for pictures; actual motor climb/return in first room. Full combat/puzzle regression is separate in PlayMode.";
            public int frames,views,hints;public float climbedHeight;public Vector3 returned;public string[] shaders;
        }
        sealed class Driver:IGameplayInputSource
        {
            public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);
            public InputCommand ConsumePressed()=>InputCommand.None;
        }
        readonly Driver driver=new Driver();Report report;string folder;VeldrathWorldDirector world;bool failed;
        static string EvidencePath()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-evidence");return i>=0&&i+1<args.Length?Path.GetFullPath(args[i+1]):Path.GetFullPath("Docs/Phase9/GroveFinish_20261205_01/PlayerCheck");
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Launch()
        {
            if(Application.isEditor||!Environment.GetCommandLineArgs().Contains("-edrath-grove-finish-check"))return;
            Application.runInBackground=true;Application.targetFrameRate=60;
            // Set before Bootstrap.Awake constructs either save store or loads appearance.
            Bootstrap.PersistenceRootOverride=EvidencePath()+"/Campaign";
            var go=new GameObject("GroveFinishPlayerProbe");DontDestroyOnLoad(go);go.AddComponent<GroveFinishPlayerProbe>();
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
        IEnumerator Walk(Vector3 target)
        {
            var path=new NavMeshPath();Require(NavMesh.CalculatePath(world.Host.Actor.transform.position,target,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Complete motor path");float until=Time.realtimeSinceStartup+30;
            foreach(var p in path.corners.Skip(1))while(Vector3.ProjectOnPlane(p-world.Host.Actor.transform.position,Vector3.up).magnitude>.28f)
            {
                Require(Time.realtimeSinceStartup<until,"Motor blocked "+world.Host.Actor.transform.position);var delta=p-world.Host.Actor.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;Require(world.Host.Actor.transform.position.y>-.1f,"Ground support");yield return null;
            }
            driver.Move=Vector2.zero;for(int n=0;n<5;n++)yield return null;
        }
        IEnumerator Run()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");Require(Bootstrap.Instance.BeginCampaign(),"Begin campaign");yield return Ready(PhaseSevenScenes.Reference);
            var save=world.Host.CaptureSnapshot();save.canonicalVeldrath.EnableRegionalCampaign();save.sceneId=PhaseSevenScenes.LocalDungeonId(1);save.restPointId=PhaseSevenScenes.LocalRestId(1);save.referenceWorld=new ReferenceWorldState{sceneId=save.sceneId,completedEncounters=0};Require(Bootstrap.Instance.TravelCampaign(save),"Real campaign loader");yield return Ready(PhaseSevenScenes.WhisperGrove);
            var finish=FindAnyObjectByType<GroveFinishPresentation>();yield return Wait(()=>finish!=null&&finish.Ready,"Finish presentation");Require(finish.ZoneRoots.Length==4,"Four zone compositions");
            report.shaders=finish.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.shader).Distinct().Select(s=>s.name+":"+s.isSupported).ToArray();Require(!report.shaders.Any(s=>s.EndsWith(":False")||s.Contains("InternalErrorShader")),"Supported shipped shaders");
            report.hints=FindAnyObjectByType<GroveGroundPresentation>().FinishedHints;Require(report.hints==6,"All whisper clues retained");int frame=Time.frameCount;float clock=finish.MotionClock;for(int n=0;n<40;n++)yield return null;Require(finish.MotionClock>clock,"Runtime presentation actually advances");report.frames=Time.frameCount-frame;
            for(int room=0;room<4;room++)
            {
                Require(NavMesh.SamplePosition(GroveGroundLayout.Rooms[room],out var p,1,NavMesh.AllAreas),"Room sample");world.Host.Arena.Player.Teleport(p.position+Vector3.up*.05f,Quaternion.identity);Physics.SyncTransforms();
                foreach(int yaw in new[]{0,90}){world.Host.Arena.Binding.CameraRig.SetOrbitAngles(yaw,28);yield return new WaitForSecondsRealtime(.5f);VeldrathCapture.RenderInteger(world.Host.Arena.Binding.CameraRig.Output,folder+"/Room"+room+"-Y"+yaw+".png",1280,720);report.views++;}
            }
            Require(NavMesh.SamplePosition(GroveGroundLayout.Rooms[0],out var start,1,NavMesh.AllAreas),"Climb start");world.Host.Arena.Player.Teleport(start.position+Vector3.up*.05f,Quaternion.identity);Physics.SyncTransforms();Require(NavMesh.SamplePosition(new Vector3(-8.8f,0,27),out var goal,1,NavMesh.AllAreas),"Mound sample");yield return Walk(goal.position);report.climbedHeight=world.Host.Actor.transform.position.y;Require(report.climbedHeight>.12f,"Actual release-player mound climb");yield return Walk(start.position);report.returned=world.Host.Actor.transform.position;Require(report.returned.y<.12f,"Return to clear centre");
            Finish(true);
        }
        void Finish(bool success)
        {
            report.success=success;File.WriteAllText(folder+"/Result.json",JsonUtility.ToJson(report,true));Application.Quit(success?0:2);
        }
    }
}
