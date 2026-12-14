#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class WeaponInputJourneyTests : WeaponJourneyFixture
    {
        private InputFocusTestScope focus; private Mouse mouse; private Keyboard keyboard; private Gamepad pad;
        [UnitySetUp] public IEnumerator SetupDevices()
        {
            focus = new InputFocusTestScope(); mouse = UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>(); keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>(); pad = UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();
            var reader = Object.FindAnyObjectByType<GameplayInputReader>(); var source = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            reader.Initialize(source, actor.transform.Find("WeaponAimOrigin"), rig.Output, new InputDevice[] { mouse, keyboard, pad }); actor.BindInput(reader, rig.Output.transform); yield return null;
        }
        [UnityTest] public IEnumerator MouseWorldChargeFiresOnceOnReleaseAndUiOriginCannotStartOne()
        {
            Equip(WeaponKind.Staff); var button = Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).Single(b => b.name == "OpenArsenal");
            var ui = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = ui }); yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = ui, buttons = 2 }); yield return null; yield return null;
            Assert.That(combat.IsCharging, Is.False); Assert.That(actions.Busy, Is.False);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = ui }); yield return null;
            var world = new Vector2(Screen.width * .65f, Screen.height * .65f);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = world, buttons = 2 }); yield return null; yield return null;
            Assert.That(combat.IsCharging, Is.True); Assert.That(vitals.Mana.Value, Is.EqualTo(80)); yield return new WaitForSeconds(.3f);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = world }); yield return null; yield return null;
            Assert.That(combat.Activations, Is.EqualTo(1)); Assert.That(vitals.Mana.Value, Is.EqualTo(62)); yield return Complete();
            Assert.That(combat.World.Launched, Is.EqualTo(1)); Assert.That(combat.Activations, Is.EqualTo(1));
            Debug.Log("[WEAPON-INPUT] Real virtual mouse UI/world held+release: denied UI charge, one world release, one payment/projectile.");
        }
        [UnityTest] public IEnumerator KeyboardDodgeCancelsMouseChargeAndShortTapConsumesNothing()
        {
            Equip(WeaponKind.Bow); var world = new Vector2(Screen.width * .65f, Screen.height * .65f); int arrows = combat.Ammunition.Count;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = world, buttons = 2 }); yield return null; yield return null;
            Assert.That(combat.IsCharging, Is.True);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space)); yield return null; yield return null;
            Assert.That(actions.Action, Is.EqualTo(CharacterAction.Dodge)); Assert.That(combat.Activations, Is.Zero); Assert.That(combat.Ammunition.Count, Is.EqualTo(arrows));
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = world }); UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Complete(); yield return new WaitForSeconds(.1f); Assert.That(combat.Activations, Is.Zero);
            Assert.That(combat.BeginCharge(Vector3.forward, Time.time), Is.True); Assert.That(combat.ReleaseCharge(Time.time + .01f), Is.False);
            Assert.That(combat.Ammunition.Count, Is.EqualTo(arrows)); Assert.That(combat.Activations, Is.Zero);
        }
        [UnityTest] public IEnumerator VirtualGamepadUsesIndependentAimAndOneHeldTriggerRelease()
        {
            Equip(WeaponKind.Bow);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState { leftTrigger = 1, rightStick = Vector2.up }); yield return null; yield return null;
            Assert.That(combat.IsCharging, Is.True); var direction = combat.AttackDirection; Assert.That(direction.sqrMagnitude, Is.EqualTo(1).Within(.001f));
            yield return new WaitForSeconds(.3f); Assert.That(combat.Activations, Is.Zero);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.up }); yield return null; yield return null;
            Assert.That(combat.Activations, Is.EqualTo(1)); Assert.That(combat.Ammunition.Count, Is.EqualTo(29)); Assert.That(vitals.Stamina.Value, Is.EqualTo(88)); yield return Complete();
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = 1 }); yield return null; yield return null; yield return Complete();
            Assert.That(combat.Activations, Is.EqualTo(2)); Assert.That(combat.Ammunition.Count, Is.EqualTo(28)); yield return new WaitForSeconds(.2f); Assert.That(combat.Activations, Is.EqualTo(2), "Holding basic must not auto-repeat a press.");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState()); yield return null;
        }
        private void Send(bool gamepad, InputCommand command, Vector2 cursor)
        {
            if (gamepad)
            {
                var state = new GamepadState { rightStick = Vector2.up, rightTrigger = command == InputCommand.AttackBasic ? 1 : 0, leftTrigger = command == InputCommand.AttackStrong ? 1 : 0 };
                if (command == InputCommand.Block) state = state.WithButton(GamepadButton.LeftShoulder);
                if (command == InputCommand.Special) state = state.WithButton(GamepadButton.RightShoulder);
                if (command == InputCommand.UseItem) state = state.WithButton(GamepadButton.North);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, state);
            }
            else
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor, buttons = command == InputCommand.AttackBasic ? (ushort)1 : command == InputCommand.AttackStrong ? (ushort)2 : (ushort)0 });
                var keys = command == InputCommand.Special ? new KeyboardState(Key.Q) : command == InputCommand.UseItem ? new KeyboardState(Key.R) : command == InputCommand.Block ? new KeyboardState(Key.LeftShift) : new KeyboardState();
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, keys);
            }
        }
        [UnityTest] public IEnumerator AllFourWeaponsUseBasicStrongSpecialAndTrapThroughBothDeviceSchemes()
        {
            int verified = 0;
            foreach (bool gamepad in new[] { false, true }) foreach (WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind)))
            {
                Equip(kind); actor.Teleport(origin, Quaternion.identity); var source = Target(Vector3.forward * 1.3f);
                var normalized = rig.Output.WorldToViewportPoint(combat.Muzzle + Vector3.forward * 3);
                var viewport = rig.Output.GetComponent<Edrath.ArtTests.IntegerPixelPresentation>().Viewport;
                var cursor = new Vector2(viewport.x + normalized.x * viewport.width, viewport.y + normalized.y * viewport.height);
                foreach (var command in new[] { InputCommand.AttackBasic, InputCommand.AttackStrong, InputCommand.Special })
                {
                    vitals.RestoreAtRest(); combat.Ammunition.Add(99);
                    if (command == InputCommand.Special && combat.SpecialRemaining(Time.time) > 0) yield return new WaitForSeconds(combat.SpecialRemaining(Time.time) + .02f);
                    if (kind == WeaponKind.Rapier && command == InputCommand.Special)
                    {
                        Send(gamepad, InputCommand.Block, cursor); yield return null; yield return null;
                        Assert.That(combat.Blocking, Is.True); Assert.That(vitals.Receive(new DamageHit(20, source.gameObject, 2)), Is.False); Assert.That(combat.CounterAvailable, Is.True);
                        Send(gamepad, InputCommand.None, cursor); yield return null;
                    }
                    int before = combat.Activations; Send(gamepad, command, cursor); yield return null; yield return null;
                    Assert.That(Vector3.Dot(combat.AttackDirection, Vector3.forward), Is.GreaterThan(.99f), "Physical pointer must map through the integer presentation viewport.");
                    if (command == InputCommand.AttackStrong && combat.Definition.ChargesStrong) { Assert.That(combat.IsCharging, Is.True); yield return new WaitForSeconds(.2f); }
                    Send(gamepad, InputCommand.None, cursor); yield return null; yield return null;
                    Assert.That(combat.Activations, Is.EqualTo(before + 1), gamepad + " " + kind + " " + command + ": " + combat.LastMessage);
                    yield return Complete(); verified++;
                }
                if (kind == WeaponKind.Bow)
                {
                    vitals.RestoreAtRest(); float ready = combat.CaptureState(Time.time).TrapCooldownRemaining; if (ready > 0) yield return new WaitForSeconds(ready + .02f);
                    int before = combat.Activations, arrows = combat.Ammunition.Count; Send(gamepad, InputCommand.UseItem, cursor); yield return null; yield return null;
                    Send(gamepad, InputCommand.None, cursor); yield return Complete(); Assert.That(combat.Activations, Is.EqualTo(before + 1)); Assert.That(combat.Ammunition.Count, Is.EqualTo(arrows - 2)); verified++;
                }
                source.gameObject.SetActive(false);
            }
            Assert.That(verified, Is.EqualTo(26)); Debug.Log("[WEAPON-INPUT] 26 actual InputAction->reader->actions->weapon activations: 4x3 attacks plus bow trap, both keyboard/mouse and virtual gamepad; real block opening for rapier counter.");
        }
        [UnityTearDown] public IEnumerator CleanupDevices()
        {
            if (mouse != null && mouse.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse); if (keyboard != null && keyboard.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard); if (pad != null && pad.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
            focus?.Dispose(); yield return null;
        }
    }
}
#endif
