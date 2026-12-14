using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.CameraSystem;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Inventory;
using Edrath.Player;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;
namespace Edrath.Verification
{
    // Opt-in acceptance uses virtual devices in the real standalone UI; never OS focus.
    public sealed class InventoryPointerNativeVerification:MonoBehaviour
    {
        [Serializable]sealed class Check{public string name;public bool passed;}
        [Serializable]sealed class Report{public bool completed;public int passed,failed,runtimeErrors;public string error;public List<Check> checks=new List<Check>();}
        Report report=new Report();string output;InventoryPanel panel;InventoryRuntimeBinding actor;ProtagonistSceneBinding binding;GameplayInputReader reader;Mouse mouse;Keyboard keyboard;InputSettings original,settings;InputActionAsset sourceCopy;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install()
        {var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-edrath-inventory-pointer-verify");if(at<0)return;string path=Path.GetFullPath(args[at+1]);Directory.CreateDirectory(path);if(File.Exists(Path.Combine(path,"result.json")))throw new IOException("Fresh pointer evidence required");Bootstrap.PersistenceRootOverride=Path.Combine(path,"isolated-campaign");var go=new GameObject("InventoryPointerVerification");DontDestroyOnLoad(go);go.AddComponent<InventoryPointerNativeVerification>().output=path;}
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;Application.logMessageReceived+=Log;original=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(original);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;UnityEngine.InputSystem.InputSystem.settings=settings;
            var stack=new Stack<IEnumerator>();stack.Push(Journey());while(stack.Count>0){bool more=false;object current=null;try{more=stack.Peek().MoveNext();if(more)current=stack.Peek().Current;}catch(Exception e){report.error=e.ToString();report.failed++;Debug.LogException(e);break;}if(!more){stack.Pop();continue;}if(current is IEnumerator nested)stack.Push(nested);else yield return current;}
            if(panel!=null)panel.Close();if(mouse!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);if(keyboard!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);UnityEngine.InputSystem.InputSystem.settings=original;if(settings!=null)Destroy(settings);if(sourceCopy!=null)Destroy(sourceCopy);Time.timeScale=1;Application.logMessageReceived-=Log;report.completed=string.IsNullOrEmpty(report.error);File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(report,true));Application.Quit(report.completed&&report.failed==0&&report.runtimeErrors==0?0:1);
        }
        void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)report.runtimeErrors++;}
        void CheckThat(bool value,string name){report.checks.Add(new Check{name=name,passed=value});if(!value)throw new InvalidOperationException(name);report.passed++;}
        IEnumerator Wait(Func<bool> ready,string label){float until=Time.realtimeSinceStartup+35;while(!ready()){if(Time.realtimeSinceStartup>until)throw new TimeoutException(label);yield return null;}}
        IEnumerator Frames(int count=3){for(int i=0;i<count;i++)yield return null;}
        IEnumerator Key(UnityEngine.InputSystem.Key key,bool down){UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,down?new KeyboardState(key):new KeyboardState());yield return Frames();}
        UnityEngine.UI.Button Button(string name)=>Array.Find(panel.GetComponentsInChildren<UnityEngine.UI.Button>(true),b=>b.name==name);
        IEnumerator Click(UnityEngine.UI.Button button)
        {
            CheckThat(button!=null&&button.interactable&&button.gameObject.activeInHierarchy,"Visible clickable button: "+(button!=null?button.name:"missing"));Canvas.ForceUpdateCanvases();var point=RectTransformUtility.WorldToScreenPoint(null,button.transform.position);
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);CheckThat(hits.Exists(h=>h.gameObject==button.gameObject||h.gameObject.transform.IsChildOf(button.transform)),"Pointer ray reaches "+button.name);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return Frames();UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});yield return Frames();UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return Frames();
        }
        IEnumerator Journey()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot ready");CheckThat(Bootstrap.Instance.BeginInventoryDemo(),"F6 scene accepted");yield return Wait(()=>{panel=Object.FindAnyObjectByType<InventoryPanel>();actor=Object.FindAnyObjectByType<InventoryRuntimeBinding>();binding=Object.FindAnyObjectByType<ProtagonistSceneBinding>();return panel!=null&&actor!=null&&binding!=null&&binding.OrbitControl!=null;},"Pointer scene ready");
            reader=actor.GetComponent<ProtagonistController>().InputSource as GameplayInputReader;CheckThat(reader!=null,"Existing live input reader");mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();sourceCopy=Object.Instantiate(reader.RuntimeActions);reader.Initialize(sourceCopy,actor.transform,binding.CameraRig.Output,new InputDevice[]{mouse,keyboard});binding.Player.BindInput(reader,binding.CameraRig.Output.transform);var orbit=binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.UseFreeMode(true);yield return Wait(()=>orbit.WorldControlReady,"World input acquired");
            foreach(string station in new[]{"merchant","workbench","blacksmith"})
            {
                string objectName="InventorySource_"+(station=="merchant"?"Merchant":station=="workbench"?"Workbench":"Blacksmith");var target=Array.Find(actor.gameObject.scene.GetRootGameObjects(),go=>go.name==objectName);CheckThat(target!=null,"Actual station exists: "+station);binding.Player.Teleport(target.transform.position+Vector3.back*.95f,Quaternion.identity);yield return Frames(10);CheckThat(panel.OpenStation(station),"Open station: "+station);yield return Frames();
                CheckThat(Cursor.lockState==CursorLockMode.None&&Cursor.visible,"Free visible cursor: "+station);CheckThat(!orbit.enabled&&reader.GameplayBlocked,"Interface owns input: "+station);float yaw=orbit.Rig.RenderedYaw;
                var cell=Array.Find(panel.GetComponentsInChildren<UnityEngine.UI.Button>(true),b=>b.name=="SelectItem"&&b.gameObject.activeInHierarchy&&b.GetComponentInChildren<UnityEngine.UI.Text>().text.Contains(station=="blacksmith"?"Arco":"Poción de vida"));yield return Click(cell);CheckThat(panel.Selected==(station=="blacksmith"?"weapon.bow":"potion.health"),"Mouse selects an item: "+station);
                if(station=="merchant"){int count=actor.Session.Count("potion.health"),coins=actor.Session.Count("material.coins");yield return Click(Button("BuySelected"));CheckThat(actor.Session.Count("potion.health")==count+1&&actor.Session.Count("material.coins")==coins-25,"Mouse confirms one purchase and one payment");}
                CheckThat(Mathf.Abs(Mathf.DeltaAngle(yaw,orbit.Rig.RenderedYaw))<.1f,"Mouse does not turn view while selecting");yield return Click(Button("CloseInventory"));CheckThat(!panel.IsOpen&&orbit.enabled,"Close restores input owner");yield return Wait(()=>orbit.WorldControlReady,"World restored");
            }
            yield return Key(UnityEngine.InputSystem.Key.I,true);yield return Key(UnityEngine.InputSystem.Key.I,false);CheckThat(panel.IsOpen&&Cursor.visible,"I opens visible pointer inventory");yield return Key(UnityEngine.InputSystem.Key.Escape,true);yield return Key(UnityEngine.InputSystem.Key.Escape,false);CheckThat(!panel.IsOpen&&!orbit.IsPaused&&Time.timeScale==1,"Escape closes interface without leaving pause");yield return Wait(()=>orbit.WorldControlReady,"Ready after Escape");orbit.PauseWorld();yield return Frames();CheckThat(Cursor.visible&&EventSystem.current.sendNavigationEvents,"Pause navigation remains available");orbit.ResumeWorld();yield return Wait(()=>orbit.WorldControlReady,"Resume");
            CheckThat(panel.Open(),"Open before scene exit");CheckThat(Bootstrap.Instance.Scenes.TryLoadMenu(),"Leave open interface");yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu loaded");yield return Frames();CheckThat(Cursor.lockState==CursorLockMode.None&&Cursor.visible,"Scene exit leaves menu pointer available");
        }
    }
}
