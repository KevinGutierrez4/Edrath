using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.Inventory;
using Edrath.Phase6;
using Edrath.SceneFlow;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    // Opt-in, isolated save roots. Never active in normal play.
    public sealed partial class VeldrathNativeVerification:MonoBehaviour
    {
        sealed class Driver:IGameplayInputSource{public Vector2 Move;public Vector3 Aim=Vector3.forward;public InputCommand Press;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Aim,Press);public InputCommand ConsumePressed(){var p=Press;Press=InputCommand.None;return p;}}
        [Serializable]sealed class Check{public string name;public bool passed;}
        [Serializable]sealed class Report{public string utc,error,graphics,processor;public bool completed;public int passed,failed,runtimeErrors,width,height;public long memoryBytes;public float loadSeconds;public List<Check> checks=new List<Check>();}
        string output;bool integrated,resume;Report report=new Report();VeldrathWorldDirector world;InventoryDemoHost host;VeldrathGround ground;Driver input=new Driver();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-edrath-unified-resume");bool reopening=at>=0;if(!reopening)at=Array.IndexOf(args,"-edrath-unified-verify");bool unified=at>=0;if(!unified)at=Array.IndexOf(args,"-edrath-phase7-verify");if(at<0)return;string folder=Path.GetFullPath(args[at+1]);Directory.CreateDirectory(folder);if(File.Exists(Path.Combine(folder,"result.json")))throw new IOException("Fresh F7 evidence required");
            int rootAt=Array.IndexOf(args,"-edrath-campaign-root");if(reopening&&rootAt<0)throw new ArgumentException("Reopen an explicit isolated campaign root");
            Bootstrap.PersistenceRootOverride=rootAt>=0?Path.GetFullPath(args[rootAt+1]):Path.Combine(folder,"campaign-isolated");InventoryDemoHost.PersistenceRootOverride=Path.Combine(folder,"world-isolated");var go=new GameObject("VeldrathNativeVerification");DontDestroyOnLoad(go);var verifier=go.AddComponent<VeldrathNativeVerification>();verifier.output=folder;verifier.integrated=unified;verifier.resume=reopening;
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;report.utc=DateTime.UtcNow.ToString("O");report.graphics=SystemInfo.graphicsDeviceType+" / "+SystemInfo.graphicsDeviceName;report.processor=SystemInfo.processorType;Application.logMessageReceived+=Log;
            var stack=new Stack<IEnumerator>();stack.Push(Journey());while(stack.Count>0){object current=null;bool moved=false;try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}catch(Exception e){report.error=e.ToString();report.failed++;UnityEngine.Debug.LogException(e);break;}if(!moved){stack.Pop();continue;}if(current is IEnumerator nested){stack.Push(nested);continue;}yield return current;}
            report.completed=report.error==null;report.memoryBytes=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();report.width=Screen.width;report.height=Screen.height;Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(report,true));
#if !UNITY_EDITOR
            Application.Quit(report.completed&&report.failed==0&&report.runtimeErrors==0?0:1);
#endif
        }
        void Log(string t,string s,LogType k){if(k==LogType.Error||k==LogType.Exception||k==LogType.Assert)report.runtimeErrors++;}
        void CheckThat(bool yes,string name){report.checks.Add(new Check{name=name,passed=yes});if(yes){report.passed++;return;}report.failed++;throw new InvalidOperationException(name);}
        IEnumerator Wait(Func<bool> ready,string name){float until=Time.realtimeSinceStartup+25;while(!ready()){if(Time.realtimeSinceStartup>until)throw new TimeoutException(name);yield return null;}}
        void At(Vector2 point,float yaw=0){host.Arena.Player.Teleport(ground.At(point)+Vector3.up*.035f,Quaternion.Euler(0,yaw,0));host.Arena.Binding.CameraRig.SnapToTarget();Physics.SyncTransforms();}
        IEnumerator Shot(string name)
        {
            for(int i=0;i<12;i++)yield return null;yield return VeldrathCapture.WaitForCaptureFrame();var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(Path.Combine(output,name+(Application.isBatchMode?"-camera-batch.png":"-window.png")),image.EncodeToPNG());Object.Destroy(image);if(host!=null&&host.Ready)VeldrathCapture.Render(host.Arena.Binding.CameraRig.Output,Path.Combine(output,name+"-world.png"));
        }
        IEnumerator Journey()
        {
            if(resume){yield return UnifiedResume();yield break;}
            if(integrated){yield return UnifiedJourney();if(!Application.isEditor)yield return VeldrathPerformance.Run(world,output,CheckThat);yield break;}
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");var boot=Bootstrap.Instance;string inventory=JsonUtility.ToJson(boot.InventoryState),mandate=JsonUtility.ToJson(boot.Mandate.Capture()),weapons=JsonUtility.ToJson(boot.WeaponState);
            CheckThat(Object.FindObjectsByType<UnityEngine.UI.Button>().Any(b=>b.name=="BeginVeldrathReference"),"F7 actual menu entry exists");float begin=Time.realtimeSinceStartup;CheckThat(boot.BeginVeldrathReference(),"Registered reference loads through existing scene flow");
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready;},"World ready");report.loadSeconds=Time.realtimeSinceStartup-begin;host=world.Host;ground=Object.FindAnyObjectByType<VeldrathGround>();world.AutomaticEncounters=false;host.Arena.Binding.OrbitControl.enabled=false;host.Arena.Player.BindInput(input,null);
            CheckThat(host.Sources.Count==12&&world.RestPoints.Length==2,"Twelve resources and two rests");CheckThat(host.Actor.Session.Count("material.coins")==0,"No F6 fixture wealth in reference");yield return Shot("01-entrance");
            foreach(var route in VeldrathLayout.Routes)for(int reverse=0;reverse<2;reverse++)
            {
                host.Arena.Player.enabled=false;int first=reverse==0?0:route.Length-1;At(route[first]);for(int k=1;k<route.Length;k++){int n=reverse==0?k:route.Length-1-k;int budget=2500;while(Vector2.Distance(new Vector2(host.Actor.transform.position.x,host.Actor.transform.position.z),route[n])>.2f&&budget-->0){var d=ground.At(route[n])-host.Actor.transform.position;host.Arena.Player.Step(new Vector2(d.x,d.z).normalized,1/60f);CheckThat(host.Actor.transform.position.y>=ground.At(new Vector2(host.Actor.transform.position.x,host.Actor.transform.position.z)).y-.1f,"Route feet remain above terrain");if(budget%120==0)yield return null;}CheckThat(budget>0,"Motor route waypoint reached "+route[n]);}
            }
            host.Arena.Player.enabled=true;At(new Vector2(0,4));for(int n=0;n<8;n++){float a=n*Mathf.PI/4;input.Move=new Vector2(Mathf.Sin(a),Mathf.Cos(a));yield return new WaitForSeconds(.12f);CheckThat(host.Arena.Player.Motor.Velocity.sqrMagnitude>.1f,"Controller movement direction "+n);}input.Move=Vector2.zero;yield return new WaitForSeconds(.35f);CheckThat(Vector3.ProjectOnPlane(host.Arena.Player.Motor.Velocity,Vector3.up).magnitude<.05f,"Controller releases to rest");
            string[] names={"02-main-path","03-dense-west","04-clearing","05-tree-roots","06-plants","07-moss-rocks","08-point-of-interest","09-walking"};Vector2[] places={new Vector2(-3,8),new Vector2(-24,31),new Vector2(0,78),new Vector2(-18,15),new Vector2(13,26),new Vector2(27,49),new Vector2(-23,16),new Vector2(6,24)};
            for(int n=0;n<places.Length;n++){At(places[n]);if(host.Arena.Binding.CameraRig.IsFreeOrbit)host.Arena.Binding.CameraRig.SetOrbitAngles(n==1?90:0,17);if(n==7)input.Move=Vector2.up;yield return Shot(names[n]);input.Move=Vector2.zero;}
            var herb=host.Sources.First(s=>s.Kind==ResourceSourceKind.Plant);At(new Vector2(herb.transform.position.x,herb.transform.position.z-.7f));CheckThat(host.Interact(),"Actual herb collection");yield return new WaitForSeconds(.25f);CheckThat(host.Actor.Session.Count("material.plant")==3&&!herb.GetComponent<InventoryPropView>().Gatherable.activeSelf,"Herb grant and visual depletion");CheckThat(!host.Interact(),"No duplicate herb collection");
            var chest=host.Sources.First(s=>s.Kind==ResourceSourceKind.Chest);At(new Vector2(chest.transform.position.x,chest.transform.position.z-.8f));CheckThat(host.Interact(),"Chest opens existing container UI");CheckThat(host.Panel.IsOpen&&host.Arena.Player.InputSuspended,"Container acquires input lease");yield return Shot("10-chest-ui");CheckThat(host.Actor.Session.Transfer(chest.PersistentId,"material.coins",20,false),"Container transfers actual coins");host.Panel.Close();CheckThat(!host.Arena.Player.InputSuspended,"Closing container restores controls");
            var ore=host.Sources.First(s=>s.Kind==ResourceSourceKind.Mineral);At(new Vector2(ore.transform.position.x,ore.transform.position.z-.8f));CheckThat(host.Interact(),"Ore collection");CheckThat(host.Actor.Session.Count("material.ore")==3,"Ore received");
            At(new Vector2(7,21));CheckThat(host.Arena.StartNextWave(),"Localized existing encounter begins");yield return Wait(()=>host.Arena.Actors.Any(e=>e.Senses.Visible),"Enemy perception in terrain");CheckThat(host.Arena.Actors.All(e=>e.Definition!=null),"Approved enemy profiles in reference");
            var target=host.Arena.Actors[0];foreach(var e in host.Arena.Actors){e.Brain.enabled=false;e.Mover.Stop();}At(new Vector2(target.transform.position.x,target.transform.position.z-3));CheckThat(host.Arena.PlayerCombat.TryEquip(WeaponKind.Staff),"Staff equips");float health=target.Vitals.Health.Value;input.Aim=(target.transform.position-host.Actor.transform.position).normalized;CheckThat(host.Arena.PlayerCombat.TryUse(WeaponMove.Basic,input.Aim,Time.time),"Existing staff basic starts");yield return Wait(()=>target.Vitals.Health.Value<health,"Actual projectile impact on enemy");CheckThat(target.Vitals.Health.Value<health,"Existing weapon damages actual enemy");yield return Shot("11-combat");
            foreach(var enemy in host.Arena.Actors)if(enemy.Vitals.Alive)enemy.Vitals.ReceiveAt(new DamageHit(10000,host.Actor.gameObject,1),Time.time);yield return null;CheckThat(world.CompletedEncounters==1,"Encounter completion fixture state");yield return Wait(()=>!host.Actor.GetComponent<CharacterActions>().Busy,"Combat action resolves before rest");
            At(new Vector2(0,-4));host.Arena.PlayerVitals.Health.Drain(25,Time.time);host.Arena.PlayerCombat.Ammunition.TrySpend(3);int arrows=host.Arena.PlayerCombat.Ammunition.Count;CheckThat(world.Interact(),"E action opens actual rest panel");CheckThat(world.RestPanel.Opened,"Rest panel visible");yield return Shot("12-rest-ui");var save=world.RestPanel.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="WorldRestSave");save.onClick.Invoke();CheckThat(host.Saves.Load().Success,"Rest button commits actual save");CheckThat(host.Arena.PlayerVitals.Health.Fraction==1&&host.Arena.PlayerCombat.Ammunition.Count==arrows,"Rest heals without manufacturing ammunition");world.RestPanel.Close();host.Actor.Session.Consume("material.plant",1);CheckThat(world.LoadSaved(),"Reference save loads");CheckThat(world.CompletedEncounters==1&&host.Actor.Session.Count("material.plant")==3,"Inventory and completed encounter restored");
            foreach(var resolution in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)}){VeldrathCapture.RenderInteger(host.Arena.Binding.CameraRig.Output,Path.Combine(output,"integer-"+resolution.x+"x"+resolution.y+".png"),resolution.x,resolution.y);yield return null;}
            yield return VeldrathPerformance.Run(world,output,CheckThat);At(new Vector2(-24,31));if(host.Arena.Binding.CameraRig.IsFreeOrbit)host.Arena.Binding.CameraRig.SetOrbitAngles(90,17);var overlay=Edrath.UI.PrototypeUiFactory.Overlay("NativeMeasurementEvidence",210);var box=Edrath.UI.PrototypeUiFactory.Rect("Metrics",overlay.transform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-310,-255),new Vector2(310,-120));box.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color(0,0,0,.85f);var text=Edrath.UI.PrototypeUiFactory.Label(box,"Measured",VeldrathPerformance.Summary,18);text.alignment=TextAnchor.MiddleCenter;yield return Shot("13-performance-site");Object.Destroy(overlay.gameObject);
            CheckThat(boot.Scenes.TryLoadMenu(),"Return to menu");yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu return");yield return null;CheckThat(JsonUtility.ToJson(boot.InventoryState)==inventory&&JsonUtility.ToJson(boot.Mandate.Capture())==mandate&&JsonUtility.ToJson(boot.WeaponState)==weapons,"Original campaign inventory, Mandate and weapons preserved");CheckThat(boot.BeginVeldrathReference(),"Reference reentry");yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready;},"Reentry ready");CheckThat(world.CompletedEncounters==1&&world.Host.Actor.Session.Count("material.plant")==3,"Reentry automatically restores reference checkpoint");
        }
    }
}
