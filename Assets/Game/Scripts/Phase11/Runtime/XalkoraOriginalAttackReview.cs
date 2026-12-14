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
    [DefaultExecutionOrder(1800)] public sealed class XalkoraOriginalAttackReview:MonoBehaviour
    {
        [Serializable]sealed class Result{public bool success;public int checks,errors,frames,attacks;public string error,scope="Diagnostic actors in the cumulative scene, actual navigation/attack clocks and fixture damage. No earned campaign victories. Editorial camera captures, not normal-camera or human art acceptance.";public List<string> evidence=new List<string>();}
        Result result=new Result();string folder,clip,phase;EnemyActor actor;XalkoraCreatureMotion motion;VeldrathWorldDirector world;XalkoraFrontier frontier;Camera view;GameObject stage;float nextCapture,orbit;bool wide;CharacterVitals fixture;int frame;bool recording,turning;HashSet<int> directions=new HashSet<int>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-xalkora-original-attacks");if(i<0)return;if(i+1>=args.Length)throw new ArgumentException("Explicit fresh review folder required");string p=Path.GetFullPath(args[i+1]);if(Directory.Exists(p))throw new IOException("Preserve prior motion evidence");Directory.CreateDirectory(p);var go=new GameObject("XalkoraOriginalAttackReview_OPT_IN_ONLY");DontDestroyOnLoad(go);var review=go.AddComponent<XalkoraOriginalAttackReview>();review.folder=p;}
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
        void Update(){if(actor==null||view==null)return;actor.Attack.Tick();if(actor.Attack.Stage!=EnemyAttackStage.Idle)actor.Mover.Face(actor.Attack.LockedDirection);actor.GetComponent<XalkoraEnemyLife>().RefreshIllusions();if(turning)orbit+=Time.deltaTime*140;PointCamera(orbit);}
        void PointCamera(float angle){if(actor==null||view==null)return;float h=actor.Definition.Height;bool beast=XalkoraRepertoire.IsBeast(actor.Definition.Id);Vector3 at=actor.transform.position+Vector3.up*h*.46f;view.orthographic=true;if(wide){at=actor.transform.position+actor.Attack.LockedDirection*(beast?1:2.3f)+Vector3.up*(beast?h*.4f:1.8f);view.orthographicSize=beast?Mathf.Max(2.6f,h*.78f):5.9f;view.transform.position=at+new Vector3(10,12,-14);}else{view.orthographicSize=h*.85f;view.transform.position=at+Quaternion.Euler(0,angle,0)*new Vector3(0,h*.19f,-6);}view.transform.LookAt(at);view.ResetProjectionMatrix();view.ResetWorldToCameraMatrix();view.ResetCullingMatrix();}
        void LateUpdate()
        {
            if(!recording||view==null||actor==null||Time.timeScale<=0&&Time.realtimeSinceStartup<nextCapture)return;nextCapture=Time.realtimeSinceStartup+1f/15;
            VeldrathCapture.Render(view,clip+"/"+frame.ToString("D5")+".png",960,720);File.AppendAllText(clip+"/Timeline.tsv",frame+"\t"+Time.time.ToString(System.Globalization.CultureInfo.InvariantCulture)+"\t"+phase+"\t"+motion.State+"\t"+actor.Attack.Stage+"\t"+actor.GetComponent<EnemyPresentation>().Direction+"\n");directions.Add(actor.GetComponent<EnemyPresentation>().Direction);frame++;result.frames++;
        }
        IEnumerator Journey()
        {
            yield return Wait(()=>{world=FindAnyObjectByType<VeldrathWorldDirector>();frontier=FindAnyObjectByType<XalkoraFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Inside&&frontier.Ready&&world.Host.Actor.Session.Level==20&&FindAnyObjectByType<XalkoraCompletionVerification>()==null;},"Existing isolated preview ready");
            world.Host.Arena.Player.BindInput(null,null);stage=new GameObject("OriginalAttackDiagnosticActors_Only");var cameraObject=new GameObject("MotionEditorialCamera_Only");view=cameraObject.AddComponent<Camera>();view.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);view.enabled=false;view.aspect=4f/3;view.rect=new Rect(0,0,1,1);view.farClipPlane=80;
            // QA-only visibility: the production cave roof otherwise hides the high editorial
            // view. The actual scene/NavMesh/collisions remain; no asset or campaign camera edit.
            view.cullingMask=1<<31;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.035f,.055f,.05f);RenderSettings.fog=false;
            var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="QA_visual_floor_no_collider";Destroy(floor.GetComponent<Collider>());floor.layer=31;floor.transform.position=XalkoraRoutes.Guardian(0)-Vector3.up*.03f;floor.transform.localScale=Vector3.one*8;var floorMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));floorMaterial.SetColor("_BaseColor",new Color(.16f,.20f,.17f));floor.GetComponent<Renderer>().sharedMaterial=floorMaterial;
            var lightObject=new GameObject("QA_only_key_light");var key=lightObject.AddComponent<Light>();key.type=LightType.Directional;key.intensity=1.2f;key.cullingMask=1<<31;lightObject.transform.rotation=Quaternion.Euler(48,-32,0);
            string before=JsonUtility.ToJson(frontier.CaptureState());Check(frontier.CaptureState().bossMask==0,"Review starts without jungle victories");
            for(int n=0;n<10;n++)
            {
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-xalkora-echo-only")>=0&&n!=8)continue;
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-xalkora-beasts-only")>=0&&n!=0&&n!=4&&n!=6)continue;
                var data=XalkoraCast.Create(n<6?n:n-6,n>=6);actor=XalkoraCast.Spawn(data,stage.transform,XalkoraRoutes.Guardian(0),world.Host.Arena,(ulong)(10000+n),view);
                foreach(var child in actor.GetComponentsInChildren<Transform>(true))child.gameObject.layer=31;
                // Diagnostic controller owns the requested cases; production AI is untouched.
                actor.GetComponent<XalkoraEnemyLife>().enabled=false;actor.Brain.enabled=false;motion=actor.GetComponent<XalkoraCreatureMotion>();world.Host.Arena.Player.Teleport(XalkoraRoutes.Guardian(0)+Vector3.forward*27,Quaternion.identity);Physics.SyncTransforms();
                clip=folder+"/"+n.ToString("D2")+"-"+data.Id.Split(':')[1];Directory.CreateDirectory(clip);frame=0;nextCapture=0;orbit=0;directions.Clear();wide=false;recording=true;
                yield return Sample(.8f,"Reposo");Check(motion.RenderMesh!=null&&motion.RenderMesh.vertexCount>1000,"Articulated mesh "+data.Id);Check(motion.AnimationClock>0,"Live animation clock "+data.Id);
                if(n==8)Check(motion.EchoMeshCount==2&&motion.VisibleEchoCount==0,"Two separate hidden echo meshes before phase two");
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
                    yield return Wait(()=>actor.Attack.Ready,"Attack recovery ready",60);Vector3 at=actor.transform.position+Vector3.forward*(attack.MinimumRange>0?Mathf.Max(2.6f,attack.MinimumRange+.2f):Mathf.Min(4.5f,attack.Range*.8f));
                    if(n==8&&actor.Brain.Phase==2){yield return Sample(.1f,"Ecos de fase dos");Check(motion.VisibleEchoCount==2,"Two live articulated echoes in phase two");foreach(var r in actor.GetComponentsInChildren<MeshRenderer>())if(r.name=="ArticulatedEcho_NoCollider"){Check(r.GetComponent<Collider>()==null&&r.sharedMaterial.GetFloat("_ZWrite")==0,"Echo has no collider or opaque depth write");}}
                    if(XalkoraRepertoire.IsBeast(data.Id))Check(!actor.Attack.CanUse(attack,actor.transform.position+Vector3.forward*8),"Beast refuses ranged activation "+attack.Label);
                    wide=true;int recoveryBefore=motion.RecoveryEvaluations;float emitted=-1;Action<EnemyAttackController> on=a=>{emitted=a.Elapsed;result.attacks++;};actor.Attack.Executed+=on;
                    Check(actor.Attack.TryBegin(attack,at),"Actual attack began "+data.Id+"/"+attack.Label);phase="Preparación / golpe / recuperación: "+attack.Label;
                    var shape=new EnemyRepertoireChoreography();var subject=XalkoraRepertoire.Subject(data.Id);var move=EnemyRepertoireCatalogue.Move(data.Id,attack.RepertoireId);EnemyRepertoireChoreography.Volume contact=default;bool found=false;
                    for(int sample=24;sample<100&&!found;sample++){shape.Evaluate(subject,move,1,sample/100f,Vector3.Distance(at,actor.transform.position));if(shape.Contacts.Count>0){contact=shape.Contacts[0];found=true;}}
                    Check(found,"Attack has committed functional volume "+attack.RepertoireId);var point=(actor.Definition.Role==EnemyRole.Boss||XalkoraRepertoire.IsBeast(data.Id))?at:actor.Attack.Repertoire.Frame.MultiplyPoint3x4(contact.point);fixture=CreateFixture(point,actor.transform.position.y);int damageBefore=fixture.DamageEvents;float healthBefore=fixture.Health.Value;
                    yield return Sample(attack.Windup+attack.ActiveSeconds+attack.Recovery+.12f,phase);
                    Check(fixture.DamageEvents>damageBefore,"Spatial volume actually damages receiver "+attack.RepertoireId);Check(healthBefore-fixture.Health.Value<=attack.Damage+.02f,"Multiple colliders cannot multiply damage "+attack.RepertoireId);Check(!actor.Attack.Repertoire.GeometryOverflowed,"No effect geometry overflow "+attack.RepertoireId);if(XalkoraRepertoire.IsBeast(data.Id))Check(Vector3.Angle(actor.transform.forward,actor.Attack.LockedDirection)<5,"Rendered body faces its committed close strike "+attack.Label);Destroy(fixture.gameObject);fixture=null;
                    actor.Attack.Executed-=on;Check(emitted>=attack.Windup-.001f&&emitted<=attack.Windup+.2f,"Damage clock retained "+data.Id+"/"+attack.Label);Check(motion.RecoveryEvaluations>recoveryBefore,"Recovery motion "+data.Id+"/"+(moveIndex++));
                }
                recording=false;yield return Wait(()=>actor.Attack.Ready,"Cancellation probe ready",60);var cancelAttack=data.Attacks[0];var cancelPoint=actor.transform.position+Vector3.forward*Mathf.Min(3,cancelAttack.Range*.8f);fixture=CreateFixture(cancelPoint,actor.transform.position.y);int noHits=fixture.DamageEvents;Check(actor.Attack.TryBegin(cancelAttack,cancelPoint),"Cancellation probe began "+data.Id);yield return Sample(cancelAttack.Windup*.25f,"Cancelar preparación");actor.Attack.Cancel();yield return Sample(cancelAttack.Windup+cancelAttack.ActiveSeconds+.2f,"Después de cancelar");Check(fixture.DamageEvents==noHits&&!actor.Attack.Repertoire.Running,"Cancelled attack has no residual hits or geometry "+data.Id);Destroy(fixture.Profile);Destroy(fixture.gameObject);fixture=null;recording=true;
                wide=false;yield return Sample(.5f,"Reposo final");Check(actor.Vitals.Receive(new DamageHit(1,sourceTeam:1,attackId:(ulong)(30000+n),direction:Vector3.right,kind:DamageKind.Magic)),"Real hurt event "+data.Id);yield return Sample(.35f,"Retroceso al daño");
                yield return Wait(()=>actor.Vitals.Receive(new DamageHit(99999,sourceTeam:1,attackId:(ulong)(40000+n),direction:Vector3.forward,kind:DamageKind.Magic)),"Damage protection expires before death case "+data.Id,3);Check(!actor.Vitals.Alive,"Actual death event "+data.Id);yield return Sample(.15f,"Caída inicial");
                float fallClock=motion.AnimationClock;Time.timeScale=0;float deathPause=Time.realtimeSinceStartup+.2f;while(Time.realtimeSinceStartup<deathPause)yield return null;Check(motion.AnimationClock==fallClock,"Pause freezes falling body "+data.Id);Time.timeScale=1;yield return Sample(.15f,"Reanudar caída");bool finite=true;foreach(var v in motion.RenderMesh.vertices)finite&=float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z);Check(finite,"Rendered fall remains finite after pause "+data.Id);
                Check(motion.State==XalkoraCreatureMotion.MotionState.Falling,"Death remains animated before corpse "+data.Id);yield return Sample(1.1f,"Caída y cadáver");Check(motion.State==XalkoraCreatureMotion.MotionState.Dead,"Death settles "+data.Id);Check(motion.GroundPenetrationFrames==0,"Opaque body retains floor support throughout fall "+data.Id);Check(motion.MaximumVertexTravel>.01f,"Actual rendered vertex motion "+data.Id);
                recording=false;File.WriteAllText(clip+"/Clip.json",JsonUtility.ToJson(new ClipInfo{id=data.Id,frames=frame,anatomy=motion.BodyType.ToString(),directions=directions.Count,walk=motion.WalkEvaluations,recovery=motion.RecoveryEvaluations},true));Destroy(actor.gameObject);actor=null;yield return null;
            }
            Check(before==JsonUtility.ToJson(frontier.CaptureState()),"Diagnostic does not grant campaign progress");
        }
        CharacterVitals CreateFixture(Vector3 point,float floor)
        {
            var go=new GameObject("QA_multi_collider_receiver");go.transform.position=new Vector3(point.x,floor,point.z);var rules=ScriptableObject.CreateInstance<CharacterGameplayProfile>();rules.MaximumHealth=1000;rules.DamageProtection=0;var v=go.AddComponent<CharacterVitals>();v.Configure(rules,1);var c=go.AddComponent<CapsuleCollider>();c.height=1.8f;c.radius=.32f;c.center=Vector3.up*.9f;var second=new GameObject("SecondHurtCollider");second.transform.SetParent(go.transform,false);var box=second.AddComponent<BoxCollider>();box.size=new Vector3(.45f,1.6f,.45f);box.center=Vector3.up*.8f;return v;
        }
        [Serializable]sealed class ClipInfo{public string id,anatomy;public int frames,directions,walk,recovery;}
    }
}
