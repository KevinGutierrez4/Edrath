using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.InputSystem;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    // Runs after the existing normal campaign journey; no new scene, save manager or player.
    public sealed class CitySliceAcceptance
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        [Serializable]sealed class Sample{public float time,distance,animation;public string id,activity;public Vector3 position;}
        [Serializable]sealed class Timeline{public List<Sample> samples=new List<Sample>();}
        readonly string folder;readonly Action<bool,string> assert;readonly Driver input=new Driver();readonly Timeline timeline=new Timeline();
        VeldrathWorldDirector world;VeldrathGround ground;UrbanLifeDirector life;UrbanLifeDefinition data;
        public CitySliceAcceptance(string path,Action<bool,string> assertion){folder=path;assert=assertion;Directory.CreateDirectory(path);}
        void Check(bool ok,string label){assert(ok,label);if(!ok)throw new InvalidOperationException(label);}
        IEnumerator Wait(Func<bool> ready,string label,float seconds=30)
        {float end=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(label);yield return null;}}
        void Trace()
        {
            foreach(var r in life.Residents)
            {
                Check(r.Agent.isOnNavMesh&&float.IsFinite(r.transform.position.y),"Resident remains on shared NavMesh: "+r.Definition.Id);
                timeline.samples.Add(new Sample{time=Time.time,id=r.Definition.Id,activity=r.Activity.ToString(),position=r.transform.position,distance=r.DistanceTravelled,animation=r.AnimationPhase});
            }
        }
        void Teleport(Vector3 point){input.Move=Vector2.zero;world.Host.Arena.Player.Teleport(ground.At(new Vector2(point.x,point.z))+Vector3.up*.04f,Quaternion.identity);}
        IEnumerator Shot(string name)
        {world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/"+name+".png",1280,720);}
        IEnumerator WalkTo(Vector3 target)
        {
            var player=world.Host.Arena.Player;var path=new NavMeshPath();Check(NavMesh.SamplePosition(target,out var hit,.8f,NavMesh.AllAreas)&&NavMesh.CalculatePath(player.transform.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Quality reference path is complete");
            float end=Time.realtimeSinceStartup+60;
            foreach(var corner in path.corners.Skip(1))while(Vector3.ProjectOnPlane(corner-player.transform.position,Vector3.up).sqrMagnitude>.0064f)
            {if(Time.realtimeSinceStartup>end)throw new TimeoutException("Reference walk blocked: "+player.transform.position+" -> "+corner);var d=corner-player.transform.position;input.Move=Vector2.ClampMagnitude(new Vector2(d.x,d.z)*3,1);yield return null;}
            input.Move=Vector2.zero;Check(Vector3.ProjectOnPlane(hit.position-player.transform.position,Vector3.up).magnitude<.6f,"Real protagonist motor reaches reference destination");
        }
        public IEnumerator Run()
        {
            world=Object.FindAnyObjectByType<VeldrathWorldDirector>();ground=Object.FindAnyObjectByType<VeldrathGround>();data=Resources.Load<UrbanLifeDefinition>("F9CitySliceLife");Check(world!=null&&world.Ready&&data!=null,"Quality reference exists in cumulative campaign");data.Validate();
            yield return Wait(()=>{life=Object.FindAnyObjectByType<UrbanLifeDirector>();return life!=null&&life.Ready;},"Residents initialize on shared navigation");
            Check(Object.FindObjectsByType<UrbanLifeDirector>().Length==1&&life.Residents.Count==data.Residents.Length&&life.Residents.Count>=4,"Exactly one resident owner and all authored residents");
            world.Host.Arena.Player.BindInput(input,null);Teleport(data.Plaza+new Vector3(-2,0,1));yield return Shot("Plaza-gameplay");
            var walkers=life.Residents.Where(r=>!r.Definition.Conversing).ToArray();var distances=walkers.Select(r=>r.DistanceTravelled).ToArray();var talkers=life.Residents.Where(r=>r.Definition.Conversing).ToArray();var talkPositions=talkers.Select(r=>r.transform.position).ToArray();
            yield return Wait(()=>walkers.Select((r,i)=>r.DistanceTravelled>distances[i]+2).All(v=>v),"Both residents actually walk with movement-driven cycles",35);Trace();
            Check(walkers.All(r=>r.AnimationPhase>0&&r.Body.sprite!=null),"Walking art advances from actual travel distance");
            Check(talkers.Select((r,i)=>Vector3.Distance(r.transform.position,talkPositions[i])<.05f&&r.Activity==UrbanActivity.Conversing).All(v=>v),"Courtyard neighbours remain in their social meeting");
            Time.timeScale=0;yield return null;var positions=life.Residents.Select(r=>r.transform.position).ToArray();var phases=life.Residents.Select(r=>r.AnimationPhase).ToArray();var sprites=life.Residents.Select(r=>r.Body.sprite).ToArray();
            for(int i=0;i<15;i++)yield return null;
            Check(life.Residents.Select((r,i)=>Vector3.Distance(r.transform.position,positions[i])<.001f&&Mathf.Abs(r.AnimationPhase-phases[i])<.001f&&r.Body.sprite==sprites[i]).All(v=>v),"Pause freezes resident movement and animation");Time.timeScale=1;
            float before=walkers[0].DistanceTravelled;yield return Wait(()=>walkers[0].DistanceTravelled>before+.2f,"Resident resumes after pause");
            var yielding=walkers[0];Teleport(yielding.transform.position+yielding.transform.forward*1.5f);yield return Wait(()=>yielding.Activity==UrbanActivity.Yielding,"Resident yields to nearby player");var brakingStart=yielding.transform.position;yield return Wait(()=>yielding.Agent.velocity.sqrMagnitude<.0025f,"Resident decelerates safely before waiting",2);
            Check(Vector3.ProjectOnPlane(yielding.transform.position-brakingStart,Vector3.up).magnitude<.4f,"Yield braking has bounded travel");var stopped=yielding.transform.position;for(int i=0;i<8;i++)yield return null;Check(Vector3.ProjectOnPlane(stopped-yielding.transform.position,Vector3.up).magnitude<.04f,"Resident waits without pushing or blocking player");Teleport(data.Plaza+new Vector3(-2,0,1));yield return Wait(()=>yielding.Activity!=UrbanActivity.Yielding,"Resident safely resumes its route");
            foreach(var street in data.Streets)
            {
                var beginning=street.Points[0];Teleport(beginning);foreach(int i in new[]{street.Points.Length/3,street.Points.Length*2/3,street.Points.Length-1})yield return WalkTo(street.Points[i]);yield return Shot(street.Label+"-gameplay");
            }
            Teleport(ground.At(new Vector2(data.Plaza.x-10.5f,data.Plaza.z-17)));yield return Shot("Courtyard-neighbours");
            var services=Resources.Load<VeldrathSettlementContent>("F9Settlements").Services.Where(s=>s.Id.StartsWith("campaign:f9:town0:")).ToArray();
            foreach(var service in services)
            {Teleport(service.Position+Vector3.back*1.6f);yield return null;var source=world.Host.Sources.Single(s=>s.PersistentId==service.Id);Check(world.Host.Nearest()==source&&world.Host.Interact(),"Existing interaction selection opens distinct reference station: "+service.Id);Check(Cursor.visible&&Cursor.lockState==CursorLockMode.None&&world.Host.Arena.Player.InputSuspended,"Reference station retains usable mouse/input ownership");world.Host.Stations.Close();yield return Shot("Station-"+(int)service.Kind);}
            Trace();File.WriteAllText(folder+"/ResidentTimeline.json",JsonUtility.ToJson(timeline,true));File.WriteAllText(folder+"/Scope.txt","Normal cumulative campaign and real player/nav movement. Setup teleports between sampled start points are explicit. Four ambient residents: two real walk cycles, two visual social idles (no invented voiced dialogue/work animation). Pause/yield and both curved streets tested. Existing stations own all inventory/state. Offscreen production-camera images; human art acceptance pending, no OS foreground activation.");
        }
    }
}
