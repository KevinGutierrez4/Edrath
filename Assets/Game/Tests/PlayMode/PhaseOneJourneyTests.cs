#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Persistence;
using Edrath.InputSystem;
using Edrath.CameraSystem;
using Edrath.SceneFlow;
using Edrath.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class PhaseOneJourneyTests
    {
        private Keyboard keyboard;
        private Gamepad pad;
        private Mouse mouse;
        private InputActionAsset uiActions;
        private ReadOnlyArray<InputDevice>? previousDevices;
        private string persistenceRoot;
        private string captures;
        private InputFocusTestScope inputScope;

        [UnitySetUp] public IEnumerator SetUp()
        {
            inputScope=new InputFocusTestScope();
            persistenceRoot=Path.GetFullPath(Path.Combine("Temp","EdrathPhase1Journey",Guid.NewGuid().ToString("N")));
            captures=Path.GetFullPath(Path.Combine("Docs","Verification","Phase1","visual-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmss")));
            Directory.CreateDirectory(captures);
            Bootstrap.TestPersistenceRoot=persistenceRoot;
            keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
            pad=UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();
            mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
            uiActions=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            previousDevices=uiActions.devices;
            uiActions.devices=new InputDevice[]{keyboard,pad,mouse};
            yield return SceneManager.LoadSceneAsync(PhaseOneScenes.Boot,LoadSceneMode.Single);
            yield return Ready(()=>Bootstrap.Instance!=null && Bootstrap.Instance.State.Phase==GamePhase.MainMenu,"main menu");
            yield return null;
        }

        [UnityTest] public IEnumerator BootMenuRestSaveContinueAndTransitionsUseRealUiInput()
        {
            var boot=Bootstrap.Instance;
            Assert.That(boot.Saves.FilePath.StartsWith(persistenceRoot,StringComparison.OrdinalIgnoreCase),Is.True,"Test must never use real user saves.");
            Assert.That(boot.Saves.Load().Status,Is.EqualTo(SaveLoadStatus.NotFound));
            var menu=UnityEngine.Object.FindFirstObjectByType<MainMenuView>();
            Assert.That(menu.ContinueButton.interactable,Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(menu.BeginButton.gameObject));
            yield return Capture("01-menu");

            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
            yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return Ready(()=>UnityEngine.Object.FindFirstObjectByType<CharacterCreatorView>()!=null,"character creator after keyboard Submit");
            var creator=UnityEngine.Object.FindFirstObjectByType<CharacterCreatorView>();
            creator.NameInput.text="Prueba";
            int selectedOptions=0;
            foreach(string category in new[]{"Rostro","Cabello","Ropa","Accesorios","Identidad"})
            {
                creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Tab"&&b.transform.parent.name==category).onClick.Invoke();
                var options=creator.GetComponentsInChildren<UnityEngine.UI.Button>().Where(b=>b.name=="Select").ToArray();
                foreach(var option in options){option.onClick.Invoke();selectedOptions++;}
                yield return null;
            }
            Assert.That(selectedOptions,Is.EqualTo(18),"All choices across the five appearance categories must be reachable.");
            yield return Capture("01b-character-creator"); creator.ConfirmButton.onClick.Invoke();
            yield return Ready(()=>boot.State.Phase==GamePhase.PrototypeRoom,"prototype room after keyboard Submit"); PreviousCameraRegression.Select();
            yield return null;
            Assert.That(File.Exists(boot.Saves.FilePath),Is.False,"Scene entry must not save.");
            Assert.That(boot.Character.Name,Is.EqualTo("Prueba")); Assert.That(boot.Character.HairStyle,Is.EqualTo(1));
            var appearance=UnityEngine.Object.FindFirstObjectByType<Edrath.Character.CharacterAppearance>();
            Assert.That(appearance.Identity.Outfit,Is.EqualTo(1)); Assert.That(appearance.Identity.Accessory,Is.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None).Length,Is.EqualTo(1),"The authorized protagonist must have one movement owner.");
            Assert.That(UnityEngine.Object.FindObjectsByType<Edrath.Player.ProtagonistController>(FindObjectsSortMode.None).Length,Is.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length,Is.Zero);
            var room=UnityEngine.Object.FindFirstObjectByType<PrototypeRoomView>();
            Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(room.RestButton.gameObject));
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return Ready(()=>File.Exists(boot.Saves.FilePath),"save created by rest-point UI Submit");
            var saved=boot.Saves.Load();
            Assert.That(saved.Success,Is.True);Assert.That(saved.Data.restPointId,Is.EqualTo(PhaseOneScenes.RestPointId));
            Assert.That(saved.Data.character.Name,Is.EqualTo("Prueba"));Assert.That(saved.Data.character.HairStyle,Is.EqualTo(1));
            string snapshot=File.ReadAllText(boot.Saves.FilePath);
            yield return Capture("02-rest-point");

            room.BackButton.onClick.Invoke();
            yield return Ready(()=>boot.State.Phase==GamePhase.MainMenu,"return to menu");yield return null;
            menu=UnityEngine.Object.FindFirstObjectByType<MainMenuView>();
            Assert.That(menu.ContinueButton.interactable,Is.True);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.DpadDown));
            yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(menu.ContinueButton.gameObject),"Gamepad navigation must select Continue.");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return Ready(()=>boot.State.Phase==GamePhase.PrototypeRoom,"continue from rest point"); PreviousCameraRegression.Select();yield return null;
            Assert.That(boot.ResumedRestPointId,Is.EqualTo(PhaseOneScenes.RestPointId));
            Assert.That(boot.Character.Outfit,Is.EqualTo(1));Assert.That(boot.Character.Voice,Is.EqualTo(1));
            Assert.That(File.ReadAllText(boot.Saves.FilePath),Is.EqualTo(snapshot),"Continue must not save automatically.");
            Assert.That(UnityEngine.Object.FindObjectsByType<Bootstrap>(FindObjectsSortMode.None).Length,Is.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length,Is.EqualTo(1));
            Assert.That(boot.Scenes.TryLoad("Assets/Scenes/NotRegistered.unity"),Is.False);
            Assert.That(boot.State.Phase,Is.EqualTo(GamePhase.PrototypeRoom));
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);
            Assert.That(boot.Scenes.TryLoadPrototype(),Is.False,"Overlapping loads must be rejected.");
            yield return Ready(()=>boot.State.Phase==GamePhase.MainMenu,"final menu");
            Debug.Log("[PHASE1-JOURNEY] verified=boot,keyboard-submit,gamepad-submit,gamepad-navigation,rest-save,continue,overlap,invalid-path screen="+Screen.width+"x"+Screen.height);
        }

        [UnityTest] public IEnumerator InputReaderNormalizesDiagonalLatchesOnceAndReadsGamepadAim()
        {
            // Gameplay actions are player-loop input. EditMode does not process them as a running game.
            EventSystem.current.GetComponent<InputSystemUIInputModule>().enabled=false;
            var obj=new GameObject("fixture-reader");
            var cameraObject=new GameObject("fixture-aim-camera",typeof(UnityEngine.Camera),typeof(OrthographicFollowRig));
            var origin=new GameObject("fixture-aim-origin");
            var camera=cameraObject.GetComponent<UnityEngine.Camera>();camera.enabled=false;camera.aspect=16f/9f;
            cameraObject.GetComponent<OrthographicFollowRig>().Bind(origin.transform);
            var reader=obj.AddComponent<GameplayInputReader>();
            reader.Initialize(uiActions,origin.transform,camera,new InputDevice[]{keyboard,pad,mouse});
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.D,Key.Space));
            yield return null;yield return null;reader.Sample();
            Assert.That(reader.Frame.Move.magnitude,Is.EqualTo(1).Within(0.001f));
            Assert.That(reader.Frame.Move.x,Is.GreaterThan(0));Assert.That(reader.Frame.Move.y,Is.GreaterThan(0));
            Assert.That(reader.ConsumePressed().HasFlag(InputCommand.Dodge),Is.True);
            Assert.That(reader.ConsumePressed(),Is.EqualTo(InputCommand.None));
            yield return null;Assert.That(reader.ConsumePressed(),Is.EqualTo(InputCommand.None));
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.left,rightStick=Vector2.right});
            yield return null;yield return null;reader.Sample();
            Assert.That(reader.ActiveDevice,Is.EqualTo(InputDeviceKind.Gamepad));
            Assert.That(reader.Frame.Aim.x,Is.GreaterThan(0.99f));Assert.That(reader.Frame.Aim.y,Is.Zero);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=camera.WorldToScreenPoint(Vector3.forward*3)});
            yield return null;yield return null;reader.Sample();
            Assert.That(reader.ActiveDevice,Is.EqualTo(InputDeviceKind.KeyboardMouse));
            Assert.That(reader.Frame.Aim.z,Is.GreaterThan(0.99f),"Mouse position must project onto XZ relative to the aim origin.");
            UnityEngine.Object.Destroy(obj);
            UnityEngine.Object.Destroy(cameraObject);UnityEngine.Object.Destroy(origin);
            yield return null;
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            if(uiActions!=null)uiActions.devices=previousDevices;
            if(keyboard!=null && keyboard.added)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
            if(pad!=null && pad.added)UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
            if(mouse!=null && mouse.added)UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);
            var cleanup=SceneManager.CreateScene("Phase1JourneyCleanup");SceneManager.SetActiveScene(cleanup);
            foreach(string path in new[]{PhaseOneScenes.MainMenu,PhaseOneScenes.PrototypeRoom,PhaseOneScenes.Boot})
            {
                var scene=SceneManager.GetSceneByPath(path);if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
            }
            Bootstrap.TestPersistenceRoot=null;
            inputScope?.Dispose();inputScope=null;
        }

        private static IEnumerator Ready(Func<bool> predicate,string name)
        {
            float start=Time.realtimeSinceStartup;
            while(!predicate())
            {
                Assert.That(Time.realtimeSinceStartup-start,Is.LessThan(30),"Timeout waiting for "+name);
                yield return null;
            }
        }

        private IEnumerator Capture(string name)
        {
            string path=Path.Combine(captures,name+".png");
            yield return null;
            yield return Ready(()=>!ShaderUtil.anythingCompiling,"Editor shader variants before capture "+name);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            yield return Ready(()=>File.Exists(path),"fresh capture "+name);
            Debug.Log("[PHASE1-SHOT] "+name+" phase="+Bootstrap.Instance.State.Phase+" frame="+Time.frameCount);
        }
    }
}
#endif
