#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using Edrath.Core;using Edrath.Character;using Edrath.Inventory;using Edrath.Weapons;using Edrath.InputSystem;using Edrath.SceneFlow;using Edrath.UI;using Edrath.Learning;
using NUnit.Framework;using UnityEngine;using UnityEngine.EventSystems;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEngine.SceneManagement;using UnityEngine.TestTools;
using Object=UnityEngine.Object;using Input=UnityEngine.InputSystem.InputSystem;
namespace Edrath.Veldrath.Tests
{
 public sealed class NativePadJourney
 {
  string root,oldSave,oldAppearance,oldOptions,oldControls;InputSettings priorSettings,settings;Gamepad pad;Bootstrap boot;VeldrathWorldDirector world;
  InputActionAsset ui;InputDevice[] oldDevices;readonly List<string> checks=new List<string>();
  IEnumerator Wait(Func<bool> predicate,string label,float limit=160){float end=Time.realtimeSinceStartup+limit;while(!predicate()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
  void Check(bool value,string label){Assert.True(value,label);checks.Add(label);}
  [UnitySetUp]public IEnumerator Setup()
  {
   if(Environment.GetEnvironmentVariable("EDRATH_PAD_LIVE")!="1")Assert.Ignore("Requiere operador y mando físico");checks.Clear();
   root=Path.GetFullPath(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")+"/"+TestContext.CurrentContext.Test.Name);Directory.CreateDirectory(root);
   oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;oldOptions=EdrathOptionsSettings.KeyPrefix;oldControls=EdrathControlPreferences.StorageKey;priorSettings=Input.settings;
   Bootstrap.TestPersistenceRoot=AppearanceProfileStore.TestRoot=root+"/Save";EdrathOptionsSettings.KeyPrefix="Edrath.Tests.Experience."+Guid.NewGuid()+".";EdrathControlPreferences.StorageKey=EdrathOptionsSettings.KeyPrefix+"Bindings";
   settings=Object.Instantiate(priorSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;Input.settings=settings;
   File.WriteAllLines(root+"/PhysicalDevicesBeforeInjection.txt",Input.devices.Select(d=>d.layout+" / "+d.displayName));
   Time.timeScale=1;if(Bootstrap.Instance!=null){Object.Destroy(Bootstrap.Instance.gameObject);yield return null;}
   yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
   yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Boot/main menu");boot=Bootstrap.Instance;yield return null;
   var module=Object.FindAnyObjectByType<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();ui=module.actionsAsset;oldDevices=ui.devices?.ToArray();
  }
  IEnumerator Campaign()
  {
   Assert.True(boot.BeginCampaign());yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&PlayerLearningDirector.Current?.Binding!=null&&!boot.Scenes.IsLoading;},"Campaign");
   world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.UseFreeMode(false);orbit.ResumeWorld();
   var reader=world.Host.Arena.Player.InputSource as GameplayInputReader;reader.Initialize(Resources.Load<EdrathControlCatalog>("EdrathControls").Source,world.Host.Actor.transform,world.Host.Arena.Binding.CameraRig.Output,new InputDevice[]{pad});world.Host.Arena.Player.BindInput(reader,world.Host.Arena.Binding.CameraRig.Output.transform);
   yield return Wait(()=>!world.Host.Arena.Player.InputSuspended&&!reader.GameplayBlocked,"Campaign input lease");yield return null;
  }
  [UnityTest,Timeout(520000)]
  public IEnumerator ControllerInVeldrath()
  {
   File.WriteAllLines(root+"/Devices.txt",Input.devices.Select(d=>d.layout+" "+d.displayName+" native="+d.native));
   float deadline=Time.realtimeSinceStartup+16;while(Gamepad.all.Count==0&&Time.realtimeSinceStartup<deadline)yield return null;File.WriteAllLines(root+"/Devices.txt",Input.devices.Select(d=>d.layout+" "+d.displayName+" native="+d.native));pad=Gamepad.all.FirstOrDefault(p=>p.native);
   Assert.NotNull(pad,"No native Gamepad");
   ui.devices=new InputDevice[]{pad};
   yield return Campaign();
   var player=world.Host.Arena.Player;
   var view=world.Host.Arena.Binding.CameraRig.Output;
   var reader=(GameplayInputReader)player.InputSource;
   string log=root+"/Live.txt";
   File.WriteAllText(log,"READY "+pad.layout+" "+pad.displayName+" native="+pad.native+"\n");
   var keys=new HashSet<string>();
   float left=0,right=0,move=0,look=0,distance=0,angle=0,next=0;
   float start=Time.realtimeSinceStartup;
   bool bag=false,paused=false,sony=false;
   var origin=player.transform.position;
   var orientation=view.transform.rotation;
   while(Time.realtimeSinceStartup-start<150){
    yield return null;
    Assert.True(pad.added,"Device disconnected");
    left=Mathf.Max(left,pad.leftStick.ReadValue().magnitude);right=Mathf.Max(right,pad.rightStick.ReadValue().magnitude);
    move=Mathf.Max(move,reader.Frame.Move.magnitude);look=Mathf.Max(look,reader.CameraLook.Stick.magnitude);
    sony|=EdrathDeviceUsage.Sony;
    if(move>.15f)distance=Mathf.Max(distance,Vector3.ProjectOnPlane(player.transform.position-origin,Vector3.up).magnitude);
    else origin=player.transform.position;
    if(look>.15f)angle=Mathf.Max(angle,Quaternion.Angle(view.transform.rotation,orientation));else orientation=view.transform.rotation;
    foreach(var button in pad.allControls.OfType<UnityEngine.InputSystem.Controls.ButtonControl>())
       if(button.wasPressedThisFrame)keys.Add(button.path);
    bag|=world.Host.Panel.InventoryVisible;paused|=Time.timeScale==0;
    float now=Time.realtimeSinceStartup;
    if(now>=next){
     next=now+1;
     File.AppendAllText(log,$"{now-start:F0} raw={left:F2}/{right:F2} actions={move:F2}/{look:F2} m={distance:F2} deg={angle:F2} Sony={sony} bag={bag} pause={paused} pressed={string.Join(",",keys)}\n");
     if(distance>.25f&&angle>3&&bag&&paused&&keys.Count>=8&&now-start>30)break;
    }
   }
   Assert.Greater(move,.15f,"Movimiento");Assert.Greater(distance,.25f,"Desplazamiento");Assert.Greater(look,.15f,"Cámara");Assert.Greater(angle,3,"Rotación");
  }
  [UnityTearDown]public IEnumerator Cleanup()
  {
   if(priorSettings==null)yield break;if(ui!=null){if(oldDevices==null)ui.devices=null;else ui.devices=oldDevices;}Input.settings=priorSettings;if(settings!=null)Object.Destroy(settings);
   Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;EdrathOptionsSettings.KeyPrefix=oldOptions;EdrathControlPreferences.StorageKey=oldControls;Time.timeScale=1;
   if(boot!=null)Object.Destroy(boot.gameObject);yield return null;
  }
 }
}
#endif




