#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Prologue;
using Edrath.Player;
using Edrath.InputSystem;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Veldrath.Tests
{
    public sealed class PrologueInteractionReview
    {
        sealed class MoveDriver:IGameplayInputSource
        {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        static Transform Anchor(string name)=>UnityEngine.Object.FindObjectsByType<Transform>().Single(t=>t.name==name);
        static void Place(PrologueExplorationBinding binding,Vector3 point,Vector3 facing)
        {
            Physics.SyncTransforms();Assert.True(Physics.Raycast(point+Vector3.up*4,Vector3.down,out var hit,12,binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore));
            var toward=Vector3.ProjectOnPlane(facing-hit.point,Vector3.up).normalized;binding.Player.Teleport(hit.point+Vector3.up*.045f,Quaternion.LookRotation(toward));
        }
        [UnityTest,Timeout(120000)]
        public IEnumerator ReachOcclusionDevicesGateAndFactsAreVerified()
        {
            string root=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence/PrologueProduction_20261208/InteractionReview","Interactions");Assert.False(Directory.Exists(root));Directory.CreateDirectory(root);
            InputSettings oldSettings=UnityEngine.InputSystem.InputSystem.settings;InputSettings settings=null;
            Keyboard keyboard=null;Gamepad pad=null;Mouse mouse=null;float prior=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;
            try
            {
                settings=UnityEngine.Object.Instantiate(oldSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=settings;
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Prologue_ForbiddenRuins.unity",new LoadSceneParameters(LoadSceneMode.Single));for(int i=0;i<4;i++)yield return null;
                var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();var director=binding.GetComponent<PrologueInteractionDirector>();var mechanism=director.Targets.Single(t=>t.Kind==PrologueInteractionKind.Mechanism);Assert.False(mechanism.TryInteract());
                var direction=Vector3.ProjectOnPlane(Anchor("AfterGate").position-Anchor("BeforeGate").position,Vector3.up).normalized;
                Place(binding,Anchor("BeforeGate").position,Anchor("AfterGate").position);var driver=new MoveDriver{Move=new Vector2(direction.x,direction.z)};binding.Player.BindInput(driver,null);
                for(int i=0;i<45;i++)yield return null;Assert.Less(Vector3.Dot(binding.Player.transform.position-Anchor("PrologueGateFrame").position,direction),-.4f,"Closed gate did not block the motor");driver.Move=Vector2.zero;
                binding.Player.BindInput(binding.Input,binding.View.transform);
                var approach=mechanism.Approach.position;var back=Vector3.ProjectOnPlane(mechanism.Anchor.position-approach,Vector3.up).normalized;
                Place(binding,approach-back*.6f,mechanism.Anchor.position);for(int i=0;i<6;i++)yield return null;director.Rescan();Assert.AreEqual(mechanism,director.Selected);
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Test-only sight obstruction";wall.transform.position=Vector3.Lerp(binding.Player.transform.position+Vector3.up*1.45f,mechanism.Anchor.position,.5f);wall.transform.localScale=new Vector3(.18f,3,.18f);Physics.SyncTransforms();director.Rescan();Assert.IsNull(director.Selected);Assert.False(mechanism.TryInteract());UnityEngine.Object.Destroy(wall);yield return null;Physics.SyncTransforms();director.Rescan();Assert.AreEqual(mechanism,director.Selected);
                Time.timeScale=0;Assert.False(mechanism.TryInteract());Time.timeScale=1;
                keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();pad=UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();binding.Input.RuntimeActions.devices=new InputDevice[]{keyboard,pad,mouse};
                var action=binding.Input.RuntimeActions.FindActionMap(GameplayInputReader.MapName,true).FindAction("Interact",true);
                for(int i=0;i<action.bindings.Count;i++)if(!action.bindings[i].isComposite&&!action.bindings[i].isPartOfComposite)action.ApplyBindingOverride(i,(action.bindings[i].groups??"").Contains("Gamepad")?"<Gamepad>/buttonSouth":"<Keyboard>/e");
                Assert.True(action.enabled,"The tested gameplay action must be enabled");Assert.True(action.controls.Contains(keyboard.eKey),"The tested action must use the injected keyboard");
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));for(int i=0;i<4;i++)yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());for(int i=0;i<2;i++)yield return null;
                Assert.AreEqual(1,director.Gate.OpenCount);Assert.AreEqual(PrologueGatePhase.Opening,director.Gate.Phase);Assert.True(director.Gate.Blocker.enabled);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));for(int i=0;i<3;i++)yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());Assert.AreEqual(1,director.Gate.OpenCount);
                float until=Time.time+5;while(director.Gate.Phase!=PrologueGatePhase.Open){yield return null;Assert.Less(Time.time,until);}Assert.False(director.Gate.Blocker.enabled);Capture(binding,root+"/MechanismOpened.png");
                Place(binding,Anchor("BeforeGate").position,Anchor("AfterGate").position);driver.Move=new Vector2(direction.x,direction.z);binding.Player.BindInput(driver,null);for(int i=0;i<45;i++)yield return null;Assert.Greater(Vector3.Dot(binding.Player.transform.position-Anchor("PrologueGateFrame").position,direction),.5f,"Open gate remained impassable");binding.Player.BindInput(binding.Input,binding.View.transform);
                var first=director.Targets.Single(t=>t.Kind==PrologueInteractionKind.Inscription&&t.Index==0);Place(binding,first.Approach.position,first.Anchor.position);for(int i=0;i<8;i++)yield return null;director.Rescan();Assert.AreEqual(first,director.Selected);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));for(int i=0;i<4;i++)yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());for(int i=0;i<3;i++)yield return null;
                Assert.True(director.HasExamined(0));var view=binding.GetComponent<ProloguePromptView>();StringAssert.Contains(EdrathControlPreferences.Display("Interact",true,""),view.PromptText);Assert.AreEqual(InputDeviceKind.Gamepad,binding.Input.ActiveDevice);Capture(binding,root+"/InscriptionGamepad.png");
                var second=director.Targets.Single(t=>t.Kind==PrologueInteractionKind.Inscription&&t.Index==1);Place(binding,second.Approach.position,second.Anchor.position);for(int i=0;i<10;i++)yield return null;director.Rescan();for(int i=0;i<4;i++)yield return null;
                var button=view.Canvas.GetComponentInChildren<UnityEngine.UI.Button>();var point=RectTransformUtility.WorldToScreenPoint(null,button.transform.position);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point});for(int i=0;i<3;i++)yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});for(int i=0;i<3;i++)yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point});for(int i=0;i<5;i++)yield return null;Assert.True(director.HasExamined(1),"Mouse click did not use the contextual button");Capture(binding,root+"/InscriptionMouse.png");
                string facts=JsonUtility.ToJson(director.CaptureFacts());File.WriteAllText(root+"/Facts.json",facts);
                
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Prologue_ForbiddenRuins.unity",new LoadSceneParameters(LoadSceneMode.Single));for(int i=0;i<4;i++)yield return null;
                binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();director=binding.GetComponent<PrologueInteractionDirector>();director.RestoreFacts(JsonUtility.FromJson<PrologueExplorationFacts>(facts));Assert.True(director.HasExamined(0)&&director.HasExamined(1));Assert.AreEqual(PrologueGatePhase.Open,director.Gate.Phase);Assert.AreEqual(0,director.Gate.OpenCount);Assert.False(director.Gate.Blocker.enabled);
                Place(binding,Anchor("BeforeGate").position,Anchor("AfterGate").position);for(int i=0;i<12;i++)yield return null;Capture(binding,root+"/RestoredGate.png");
                File.WriteAllText(root+"/Result.json","{\"executed\":true,\"reachGuard\":true,\"sightGuard\":true,\"pauseGuard\":true,\"keyboard\":true,\"gamepad\":true,\"mouse\":true,\"gateCollisionVerified\":true,\"gateOpenedOnce\":true,\"factsRoundTrip\":true,\"diskCampaignSaveIntegrated\":false}");
            }
            finally{UnityEngine.InputSystem.InputSystem.settings=oldSettings;if(settings!=null)UnityEngine.Object.Destroy(settings);Time.timeScale=1;Time.captureDeltaTime=prior;if(keyboard!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);if(pad!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);if(mouse!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);}
        }
        public static void Capture(PrologueExplorationBinding binding,string path)
        {
            var view=binding.GetComponent<ProloguePromptView>();if(view==null||view.Canvas==null){VeldrathCapture.Render(binding.View,path,1280,720);return;}
            var canvas=view.Canvas;var mode=canvas.renderMode;var camera=canvas.worldCamera;float distance=canvas.planeDistance;
            try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=binding.View;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();VeldrathCapture.Render(binding.View,path,1280,720);}
            finally{canvas.renderMode=mode;canvas.worldCamera=camera;canvas.planeDistance=distance;Canvas.ForceUpdateCanvases();}
        }
    }
}
#endif
