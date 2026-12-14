using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.InputSystem;
using Edrath.Phase6;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;
namespace Edrath.Atlas
{
    // Explicit opt-in standalone acceptance run. All writes use fresh evidence save roots.
    public sealed class AtlasNativeVerification:MonoBehaviour
    {
        [Serializable]sealed class Check{public string name;public bool passed;}
        [Serializable]sealed class Window{public string view;public int frames;public double medianMs,p95Ms,worstMs;public long memory;}
        [Serializable]sealed class Report{public string utc,error,graphics,scope;public bool completed;public int passed,failed,runtimeErrors,width,height,triangles;public float openSeconds;public List<Check> checks=new List<Check>();public List<Window> windows=new List<Window>();}
        Report report=new Report();string output;AtlasSceneBinding binding;VeldrathWorldDirector world;Keyboard keyboard;Mouse mouse;Gamepad pad;InputSettings originalSettings,isolatedSettings;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-edrath-phase8-verify");if(at<0)return;var folder=Path.GetFullPath(args[at+1]);if(Directory.Exists(folder)&&File.Exists(Path.Combine(folder,"result.json")))throw new IOException("Fresh F8 evidence required");Directory.CreateDirectory(folder);
            Bootstrap.PersistenceRootOverride=Path.Combine(folder,"campaign-isolated");InventoryDemoHost.PersistenceRootOverride=Path.Combine(folder,"reference-isolated");var go=new GameObject("AtlasNativeVerification");DontDestroyOnLoad(go);go.AddComponent<AtlasNativeVerification>().output=folder;
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;
            Application.logMessageReceived+=Log;report.utc=DateTime.UtcNow.ToString("O");report.graphics=SystemInfo.graphicsDeviceName;report.scope=(Application.isEditor?"Unity Editor PlayMode":"Native Windows executable")+"; virtual devices and explicit camera-focus API. Not physical gamepad/Alt+Tab. Responsive atlas camera renders are separately labelled from window captures.";
            var stack=new Stack<IEnumerator>();stack.Push(Journey());while(stack.Count>0){object current=null;bool moved;try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}catch(Exception e){report.error=e.ToString();break;}if(!moved){stack.Pop();continue;}if(current is IEnumerator nested){stack.Push(nested);continue;}yield return current;}
            if(binding!=null&&binding.Panel!=null)binding.Panel.Close();if(originalSettings!=null)UnityEngine.InputSystem.InputSystem.settings=originalSettings;if(isolatedSettings!=null)Destroy(isolatedSettings);foreach(var device in new InputDevice[]{keyboard,mouse,pad})if(device!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(device);
            report.completed=report.error==null;report.width=Screen.width;report.height=Screen.height;Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(report,true));
#if !UNITY_EDITOR
            Application.Quit(report.completed&&report.failed==0&&report.runtimeErrors==0?0:1);
#endif
        }
        void Log(string text,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)report.runtimeErrors++;}
        void CheckThat(bool yes,string name){report.checks.Add(new Check{name=name,passed=yes});if(yes){report.passed++;return;}report.failed++;throw new InvalidOperationException(name);}
        IEnumerator Wait(Func<bool> condition,string name){float until=Time.realtimeSinceStartup+35;while(!condition()){if(Time.realtimeSinceStartup>until)throw new TimeoutException(name);yield return null;}}
        IEnumerator Key(Key key)
        {UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;}
        IEnumerator Pad(GamepadState state)
        {UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,state);yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;yield return null;}
        IEnumerator Shot(string name)
        {yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(output,name+"-window.png"),texture.EncodeToPNG());Object.Destroy(texture);}
        IEnumerator Journey()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");var boot=Bootstrap.Instance;
            yield return Wait(()=>{binding=Object.FindAnyObjectByType<AtlasSceneBinding>();return binding!=null&&binding.Ready;},"Menu atlas binding");CheckThat(binding.IsMenu&&!binding.HasPhysicalPlayer,"Menu atlas does not fabricate player position");CheckThat(binding.Open(),"Menu atlas opens");yield return null;CheckThat(binding.Panel.Rig.TriangleCount>20000,"Actual modular cartographic geometry");yield return Shot("01-menu-world");binding.Panel.Close();
            CheckThat(boot.BeginCampaign(),"Existing cumulative campaign entry");yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();binding=Object.FindAnyObjectByType<AtlasSceneBinding>();return world!=null&&world.Ready&&binding!=null&&binding.Ready&&!binding.IsMenu&&world.Canonical!=null;},"World atlas ready");world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;
            var host=world.Host;CheckThat(host.IsCampaign&&ReferenceEquals(host.Saves,boot.CampaignSaves),"Atlas uses cumulative campaign and shared save store");var control=host.Arena.Binding.OrbitControl;control.ApplyApplicationFocus(true);control.ResumeWorld();for(int i=0;i<5;i++)yield return null;
            originalSettings=UnityEngine.InputSystem.InputSystem.settings;isolatedSettings=Instantiate(originalSettings);isolatedSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;UnityEngine.InputSystem.InputSystem.settings=isolatedSettings;
            keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();pad=UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();var reader=host.Arena.Player.InputSource as GameplayInputReader;CheckThat(reader!=null,"Existing gameplay reader retained");reader.RuntimeActions.devices=new InputDevice[]{keyboard,mouse,pad};
            int activations=host.Arena.PlayerCombat.Activations;float began=Time.realtimeSinceStartup;yield return Key(UnityEngine.InputSystem.Key.M);CheckThat(binding.Panel!=null&&binding.Panel.Opened,"Real keyboard M opens atlas");report.openSeconds=Time.realtimeSinceStartup-began;report.triangles=binding.Panel.Rig.TriangleCount;CheckThat(reader.GameplayBlocked&&host.Arena.Player.InputSuspended,"Map owns existing UI modal");CheckThat(Time.timeScale==1,"Atlas adds no separate pause clock");
            foreach(var r in AtlasCatalogue.Load().regions){binding.Panel.ShowRegion(AtlasCatalogue.Load().Index(r.id));yield return null;CheckThat(!binding.Session.Discovered(r.sites[0].id),"Reading "+r.id+" does not discover dungeon");for(int d=0;d<4;d++){binding.Panel.Detail.Find("DungeonLink"+d).GetComponentInChildren<UnityEngine.UI.Button>(true).onClick.Invoke();CheckThat(binding.Panel.SelectedSite==r.sites[d].id&&binding.Panel.Description.text.Contains(r.sites[d].name),"Dungeon UI button "+r.sites[d].id);}}
            binding.Panel.ShowRegion(0);yield return null;var pointOnMap=RectTransformUtility.WorldToScreenPoint(null,binding.Panel.Map.rectTransform.TransformPoint(binding.Panel.Map.rectTransform.rect.center));UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=pointOnMap});yield return null;yield return null;float mouseZoom=binding.Panel.Rig.Zoom;UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=pointOnMap,scroll=new Vector2(0,120)});yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=pointOnMap});yield return null;CheckThat(binding.Panel.Rig.Zoom<mouseZoom,"Real mouse wheel reaches atlas viewport through EventSystem");
            var beforeDrag=binding.Panel.Rig.Centre;UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=pointOnMap,buttons=1});yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=pointOnMap+new Vector2(100,30),delta=new Vector2(100,30),buttons=1});yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=pointOnMap+new Vector2(100,30)});yield return null;yield return null;CheckThat(Vector2.Distance(beforeDrag,binding.Panel.Rig.Centre)>.05f,"Real mouse drag pans atlas");
            binding.Panel.ShowRegion(0);var rig=binding.Panel.Rig;var previous=rig.Centre;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=new Vector2(.8f,.4f)});for(int i=0;i<10;i++)yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;CheckThat(Vector2.Distance(previous,rig.Centre)>.1f,"Gamepad right stick pans atlas");
            float zoom=rig.Zoom;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState{rightTrigger=1});for(int i=0;i<10;i++)yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;CheckThat(rig.Zoom<zoom,"Gamepad trigger zooms atlas");yield return Pad(new GamepadState().WithButton(GamepadButton.RightShoulder));CheckThat(rig.RegionIndex==1,"Gamepad shoulder changes region");yield return Pad(new GamepadState().WithButton(GamepadButton.East));CheckThat(!binding.Panel.Opened&&!host.Panel.IsOpen,"Gamepad B closes modal");
            for(int i=0;i<5;i++)yield return null;CheckThat(host.Arena.PlayerCombat.Activations==activations,"UI triggers and close do not attack or dodge after release");
            yield return Pad(new GamepadState().WithButton(GamepadButton.DpadUp));CheckThat(binding.Panel.Opened,"Real virtual gamepad D-pad up opens atlas");binding.Panel.ShowLegend();CheckThat(binding.Panel.Description.text.Contains("LEYENDA")&&binding.Panel.Description.text.Contains("kilómetros"),"Legend explains symbols and honest relative scale");yield return Pad(new GamepadState().WithButton(GamepadButton.East));CheckThat(!binding.Panel.Opened,"Gamepad closes atlas opened with D-pad");for(int i=0;i<4;i++)yield return null;
            // Real input movement remains available after the atlas releases its modal.
            var position=host.Actor.transform.position;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.W));for(int i=0;i<12;i++)yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;CheckThat(Vector3.Distance(position,host.Actor.transform.position)>.02f,"Movement resumes after atlas");
            var ground=Object.FindAnyObjectByType<VeldrathGround>();host.Arena.Player.Teleport(ground.At(new Vector2(3,8))+Vector3.up*.04f,Quaternion.identity);yield return null;yield return null;CheckThat(binding.Session.Discovered("veldrath.reference.herb.1"),"Actual source proximity discovers herb");var entry=world.RestPoints[0];host.Arena.Player.Teleport(entry.transform.position+Vector3.up*.04f,Quaternion.identity);yield return null;yield return null;CheckThat(world.TryRest(entry,out var firstRestError),"Campaign rest establishes valid checkpoint: "+firstRestError);binding.Session.Restore(null);CheckThat(world.LoadSaved(),"Existing campaign world loads composed exploration save");CheckThat(binding.Session.Discovered("veldrath.reference.herb.1"),"Exploration restored with inventory and combat");CheckThat(!binding.Session.Available("nivoria"),"P0 fights and inventory cores do not unlock Nivoria");
            var point=world.RestPoints[0];host.Arena.Player.Teleport(point.transform.position+Vector3.up*.04f,Quaternion.identity);yield return null;yield return null;CheckThat(world.TryRest(point,out var restError),"Existing rest commits cartographic discoveries: "+restError);CheckThat(host.Saves.Load().Data.exploration!=null&&host.Saves.Load().Data.referenceWorld!=null,"Rest save composes exploration and encounter checkpoint");
            yield return Key(UnityEngine.InputSystem.Key.M);CheckThat(binding.Panel.Opened,"Atlas reopens after load");
            binding.Panel.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="AtlasAction3").onClick.Invoke();binding.Panel.Select("veldrath.reference.herb.1");CheckThat(binding.Panel.Description.text.Contains("Descubierto por proximidad real"),"Discovered source details match persisted physical observation");yield return AtlasCapture.Render(binding.Panel,Path.Combine(output,"discovered-reference-closeup.png"),1920,1080);yield return Shot("03-discovered-source");
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})for(int index=-1;index<4;index++){binding.Panel.ShowRegion(index);yield return null;string name=(index<0?"World":AtlasCatalogue.Load().regions[index].id)+"-"+size.x+"x"+size.y;yield return AtlasCapture.Render(binding.Panel,Path.Combine(output,"responsive-"+name+".png"),size.x,size.y);CheckThat(File.Exists(Path.Combine(output,"responsive-"+name+".png")),"Responsive camera render "+name);}
            for(int index=-1;index<4;index++){
                binding.Panel.ShowRegion(index);var sampler=GetComponent<AtlasFrameSampler>();if(sampler==null)sampler=gameObject.AddComponent<AtlasFrameSampler>();for(int w=0;w<3;w++){sampler.BeginWindow();yield return Wait(()=>sampler.Complete,"Thirty warmup + ninety live LateUpdate samples");var values=sampler.Samples.OrderBy(v=>v).ToArray();report.windows.Add(new Window{view=index<0?"World":AtlasCatalogue.Load().regions[index].id,frames=90,medianMs=values[45],p95Ms=values[85],worstMs=values[89],memory=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()});}
                yield return Shot("02-"+(index<0?"World":AtlasCatalogue.Load().regions[index].id));
            }
            CheckThat(report.windows.Count==15&&report.windows.All(w=>w.frames==90&&w.medianMs>0),"Fifteen live 90-frame performance windows");binding.Panel.Close();var saveCount=binding.Session.DiscoveredCount;CheckThat(boot.Scenes.TryLoadMenu(),"Return through existing scene loader");yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu returned");yield return Wait(()=>{binding=Object.FindAnyObjectByType<AtlasSceneBinding>();return binding!=null&&binding.Ready;},"Read-only menu restored");CheckThat(binding.Session.DiscoveredCount==saveCount,"Menu reads same campaign save without duplicate persistence");CheckThat(!binding.HasPhysicalPlayer,"No stale actor marker after unloading world");CheckThat(binding.Open(),"Menu atlas reopens after scene unload");yield return null;CheckThat(Object.FindObjectsByType<AtlasWorldRig>().Length==1,"Scene transitions leave one atlas rig");binding.Panel.Close();
        }
    }
}
