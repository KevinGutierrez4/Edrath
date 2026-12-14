#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class CharacterUiJourneyTests
    {
        private InputFocusTestScope focus;
        private Mouse mouse;
        private Keyboard keyboard;
        private InputActionAsset source;
        private ReadOnlyArray<InputDevice>? previousDevices;
        [UnitySetUp] public IEnumerator Load()
        {
            focus = new InputFocusTestScope();
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/PrototypeRoom.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            PreviousCameraRegression.Select();
            mouse = UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>(); keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
            source = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"); previousDevices = source.devices;
            source.devices = new InputDevice[] { mouse, keyboard };
            var actor = Object.FindAnyObjectByType<ProtagonistController>(); var rig = Object.FindAnyObjectByType<ThirdPersonCameraRig>();
            Object.FindAnyObjectByType<GameplayInputReader>().Initialize(source, actor.transform, rig.Output, new InputDevice[] { mouse, keyboard });
            yield return null;
        }
        [UnityTest] public IEnumerator MouseOpensCustomizationWithoutAttackingOrMovingWhileEditing()
        {
            var button = Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
                .Single(b => b.GetComponentInChildren<UnityEngine.UI.Text>()?.text == "Personalizar");
            var center = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = center }); yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = center, buttons = 1 }); yield return null; yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = center }); yield return null; yield return null;
            var creator = Object.FindAnyObjectByType<CharacterCreatorView>();
            Assert.That(creator, Is.Not.Null, "Real UI mouse click must open the creator.");
            var actor = Object.FindAnyObjectByType<ProtagonistController>(); var state = actor.GetComponent<CharacterActions>();
            Assert.That(state.Action, Is.EqualTo(CharacterAction.None), "UI click must not trigger gameplay AttackBasic.");
            Assert.That(actor.InputSuspended, Is.True);
            var position = actor.transform.position;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.D, Key.Space));
            float until = Time.time + .25f; while (Time.time < until) yield return null;
            Assert.That(Vector3.ProjectOnPlane(actor.transform.position - position, Vector3.up).magnitude, Is.LessThan(.001f));
            Assert.That(state.Action, Is.EqualTo(CharacterAction.None));
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            creator.ConfirmButton.onClick.Invoke(); yield return null;
            Assert.That(actor.InputSuspended, Is.False); Assert.That(Object.FindAnyObjectByType<CharacterCreatorView>(), Is.Null);
        }
        [UnityTearDown] public IEnumerator Restore()
        {
            if (source != null) source.devices = previousDevices;
            if (mouse != null && mouse.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);
            if (keyboard != null && keyboard.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
            focus?.Dispose(); yield return null;
        }
    }
}
#endif
