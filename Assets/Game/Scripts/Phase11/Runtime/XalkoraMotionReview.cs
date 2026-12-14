using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Veldrath;
using UnityEngine;

namespace Edrath.Xalkora
{
    // Explicit opt-in diagnostic. Seed setup is the existing isolated -edrath-xalkora-play driver.
    [DefaultExecutionOrder(1800)] public sealed class XalkoraMotionReview:MonoBehaviour
    {
        [Serializable]sealed class Result{public bool success;public int checks,errors,frames,attacks;public string error,scope="Diagnostic actors in the cumulative scene, actual navigation/attack clocks and fixture damage. No earned campaign victories. Editorial camera captures, not normal-camera or human art acceptance.";public List<string> evidence=new List<string>();}
        Result result=new Result();string folder,clip,phase;EnemyActor actor;XalkoraCreatureMotion motion;VeldrathWorldDirector world;XalkoraFrontier frontier;Camera view;GameObject stage;float nextCapture,orbit;int frame;bool recording,turning;HashSet<int> directions=new HashSet<int>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-xalkora-motion");if(i<0)return;if(i+1>=args.Length)throw new ArgumentException("Explicit fresh review folder required");string p=Path.GetFullPath(args[i+1]);if(Directory.Exists(p))throw new IOException("Preserve prior motion evidence");Directory.CreateDirectory(p);var go=new GameObject("XalkoraMotionReview_OPT_IN_ONLY");DontDestroyOnLoad(go);var review=go.AddComponent<XalkoraMotionReview>();review.folder=p;}
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;Time.captureDeltaTime=1f/20;AudioListener.volume=0;Application.logMessageReceived+=Log;
            var stack=new Stack<IEnumerator>();stack.Push(Journey());while(stack.Count>0){bool next=false;object current=null;try{next=stack.Peek().MoveNext();if(next)current=stack.Peek().Current;}catch(Exception e){result.error=e.ToString();break;}if(!next){stack.Pop();continue;}if(current is IEnumerator nested)stack.Push(nested);else yield return current;}
            recording=false;Time.timeScale=1;Time.captureDeltaTime=0;result.success=string.IsNullOrEmpty(result.error)&&result.errors==0;Application.logMessageReceived-=Log;File.WriteAllText(folder+"/Result.json",JsonUtility.ToJson(result,true));Application.Quit(result.success?0:2);
        }
        void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){result.errors++;File.AppendAllText(folder+"/RuntimeErrors.txt",message+"\n"+trace+"\n");}}
        void Check(bool pass,string label){if(!pass)throw new InvalidOperationException(label);result.checks++;result.evidence.Add(label);File.WriteAllText(folder+"/Progress.json",JsonUtility.ToJson(result,true));}
        IEnumerator Wait(Func<bool> condition,string label,float seconds=180){float until=Time.realtimeSinceStartup+seconds;while(!condition()){if(Time.realtimeSinceStartup>until)throw new TimeoutException(label);yield return null;}}
        IEnumerator Sample(float seconds,string label,bool rotate=false){phase=label;turning=rotate;float until=Time.time+seconds;while(Time.time<until)yield return null;turning=false;}
        void Update(){if(actor==null||view==null)return;actor.Attack.Tick();if(turning)orbit+=Time.deltaTime*140;PointCamera(orbit);}
        void PointCamera(float angle){if(actor==null||view==null)return;float h=actor.Definition.Height;Vector3 at=actor.transform.position+Vector3.up*h*.46f;view.orthographic=true;view.orthographicSize=h*.73f;view.transform.position=at+Quaternion.Euler(0,angle,0)*new Vector3(0,h*.19f,-6);view.transform.LookAt(at);}
        void LateUpdate()
        {
            if(!recording||view==null||actor==null||Time.timeScale<=0&&Time.realtimeSinceStartup<nextCapture)return;nextCapture=Time.realtimeSinceStartup+1f/15;
            VeldrathCapture.Render(view,clip+"/"+frame.ToString("D5")+".png",960,720);File.AppendAllText(clip+"/Timeline.tsv",frame+"\t"+Time.time.ToString(System.Globalization.CultureInfo.InvariantCulture)+"\t"+phase+"\t"+motion.State+"\t"+actor.Attack.Stage+"\t"+actor.GetComponent<EnemyPresentation>().Direction+"\n");directions.Add(actor.GetComponent<EnemyPresentation>().Direction);frame++;result.frames++;
        }
        IEnumerator Journey()
        {
            yield return Wait(()=>{world=FindAnyObjectByType<VeldrathWorldDirector>();frontier=FindAnyObjectByType<XalkoraFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Inside&&frontier.Ready&&world.Host.Actor.Session.Level==20&&FindAnyObjectByType<XalkoraCompletionVerification>()==null;},"Existing isolated preview ready");
            world.Host.Arena.Player.BindInput(null,null);stage=new GameObject("MotionDiagnosticActors_Only");var cameraObject=new GameObject("MotionEditorialCamera_Only");view=cameraObject.AddComponent<Camera>();view.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);view.enabled=false;view.aspect=4f/3;view.rect=new Rect(0,0,1,1);view.farClipPlane=80;
            string before=JsonUtility.ToJson(frontier.CaptureState());Check(frontier.CaptureState().bossMask==0,"Review starts without jungle victories");
            for(int n=0;n<10;n++)
            {
                var data=XalkoraCast.Create(n<6?n:n-6,n>=6);actor=XalkoraCast.Spawn(data,stage.transform,XalkoraRoutes.Guardian(0),world.Host.Arena,(ulong)(10000+n),view);
                // Diagnostic controller owns the requested cases; production AI is untouched.
                actor.GetComponent<XalkoraEnemyLife>().enabled=false;actor.Brain.enabled=false;motion=actor.GetComponent<XalkoraCreatureMotion>();world.Host.Arena.Player.Teleport(XalkoraRoutes.Guardian(0)+Vector3.forward*27,Quaternion.identity);Physics.SyncTransforms();
                clip=folder+"/"+n.ToString("D2")+"-"+data.Id.Split(':')[1];Directory.CreateDirectory(clip);frame=0;nextCapture=0;orbit=0;directions.Clear();recording=true;
                yield return Sample(.8f,"Reposo");Check(motion.RenderMesh!=null&&motion.RenderMesh.vertexCount>1000,"Articulated mesh "+data.Id);Check(motion.AnimationClock>0,"Live animation clock "+data.Id);
                for(int d=0;d<8;d++){orbit=d*45;PointCamera(orbit);phase="Vista "+d;int captured=frame+2;yield return Wait(()=>frame>=captured,"Two actual frames for view "+d,4);}Check(directions.Count==8,"Eight actual rendered views "+data.Id);
                Vector3 start=actor.transform.position;Check(actor.Mover.MoveTo(start+Vector3.right*3,data.ChaseSpeed,.12f),"Actual navigation request "+data.Id);yield return Sample(1.6f,"Caminar",true);Check(Vector3.Distance(start,actor.transform.position)>1,"Actor really moved "+data.Id);Check(motion.WalkEvaluations>8,"Continuous gait evaluated "+data.Id);actor.Mover.Stop();yield return Sample(.5f,"Frenar");
                float frozen=motion.AnimationClock;Time.timeScale=0;float pauseEnd=Time.realtimeSinceStartup+.2f;while(Time.realtimeSinceStartup<pauseEnd)yield return null;Check(motion.AnimationClock==frozen,"Pause freezes animation "+data.Id);Time.timeScale=1;
                int moveIndex=0;foreach(var attack in data.Attacks)
                {
                    if(attack.MinimumPhase>1&&actor.Brain.Phase<2)
                    {
                        actor.Vitals.Receive(new DamageHit(data.Vitals.MaximumHealth*.9f,sourceTeam:1,attackId:(ulong)(20000+n),direction:Vector3.forward,kind:DamageKind.Magic));
                        phase="Cambio de fase";float until=Time.time+4;while(actor.Brain.Phase<2||actor.Brain.State==EnemyState.PhaseTransition){actor.Brain.Tick();if(Time.time>until)throw new TimeoutException("Actual boss phase transition");yield return null;}actor.Attack.Cancel();actor.Mover.Stop();yield return Sample(.3f,"Cambio de fase");
                    }
                    yield return Wait(()=>actor.Attack.Ready,"Attack recovery ready",60);Vector3 at=actor.transform.position+Vector3.forward*(attack.MinimumRange>0?Mathf.Max(2.6f,attack.MinimumRange+.2f):Mathf.Min(2,attack.Range*.8f));
                    int recoveryBefore=motion.RecoveryEvaluations;float emitted=-1;Action<EnemyAttackController> on=a=>{emitted=a.Elapsed;result.attacks++;};actor.Attack.Executed+=on;
                    Check(actor.Attack.TryBegin(attack,at),"Actual attack began "+data.Id+"/"+attack.Label);phase="Preparación / golpe / recuperación: "+attack.Label;
                    yield return Sample(attack.Windup+attack.ActiveSeconds+attack.Recovery+.12f,phase);
                    actor.Attack.Executed-=on;Check(emitted>=attack.Windup-.001f&&emitted<=attack.Windup+.2f,"Damage clock retained "+data.Id+"/"+attack.Label);Check(motion.RecoveryEvaluations>recoveryBefore,"Recovery motion "+data.Id+"/"+(moveIndex++));
                }
                yield return Sample(.5f,"Reposo final");Check(actor.Vitals.Receive(new DamageHit(1,sourceTeam:1,attackId:(ulong)(30000+n),direction:Vector3.right,kind:DamageKind.Magic)),"Real hurt event "+data.Id);yield return Sample(.35f,"Retroceso al daño");
                yield return Wait(()=>actor.Vitals.Receive(new DamageHit(99999,sourceTeam:1,attackId:(ulong)(40000+n),direction:Vector3.forward,kind:DamageKind.Magic)),"Damage protection expires before death case "+data.Id,3);Check(!actor.Vitals.Alive,"Actual death event "+data.Id);yield return Sample(.15f,"Caída inicial");
                float fallClock=motion.AnimationClock;Time.timeScale=0;float deathPause=Time.realtimeSinceStartup+.2f;while(Time.realtimeSinceStartup<deathPause)yield return null;Check(motion.AnimationClock==fallClock,"Pause freezes falling body "+data.Id);Time.timeScale=1;yield return Sample(.15f,"Reanudar caída");bool finite=true;foreach(var v in motion.RenderMesh.vertices)finite&=float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z);Check(finite,"Rendered fall remains finite after pause "+data.Id);
                Check(motion.State==XalkoraCreatureMotion.MotionState.Falling,"Death remains animated before corpse "+data.Id);yield return Sample(1.1f,"Caída y cadáver");Check(motion.State==XalkoraCreatureMotion.MotionState.Dead,"Death settles "+data.Id);Check(motion.GroundPenetrationFrames==0,"Opaque body retains floor support throughout fall "+data.Id);Check(motion.MaximumVertexTravel>.01f,"Actual rendered vertex motion "+data.Id);
                recording=false;File.WriteAllText(clip+"/Clip.json",JsonUtility.ToJson(new ClipInfo{id=data.Id,frames=frame,anatomy=motion.BodyType.ToString(),directions=directions.Count,walk=motion.WalkEvaluations,recovery=motion.RecoveryEvaluations},true));Destroy(actor.gameObject);actor=null;yield return null;
            }
            Check(before==JsonUtility.ToJson(frontier.CaptureState()),"Diagnostic does not grant campaign progress");
        }
        [Serializable]sealed class ClipInfo{public string id,anatomy;public int frames,directions,walk,recovery;}
    }
}
