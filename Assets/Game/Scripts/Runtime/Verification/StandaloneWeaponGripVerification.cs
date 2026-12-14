using System;
using System.Collections;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Edrath.Verification
{
    public sealed partial class StandaloneVerificationRunner
    {
        private bool CorrectHeldGrip(ProtagonistController actor)
        {
            var sockets = actor.GetComponent<WeaponHandSockets>(); var avatar = actor.GetComponent<PixelMotionAvatar>();
            if (sockets == null || sockets.Embedded || !sockets.WeaponRenderer.enabled || sockets.CurrentFrame == null || sockets.CurrentFrame.Sprite.name != avatar.Portrait.sprite.name) return false;
            var hand = sockets.CurrentBinding.LeftHand ? sockets.LeftHand : sockets.RightHand;
            return Vector3.Distance(sockets.GripWorldPosition(), hand.position) < .001f && actor.GetComponentsInChildren<SpriteRenderer>(true).Count(s => s.name == "HeldWeapon") == 1;
        }
        private IEnumerator GripJourney(ProtagonistController actor, ThirdPersonCameraRig rig, GameplayInputReader reader, WeaponCombat combat)
        {
            var hud = FindAnyObjectByType<WeaponPrototypeHud>(); var vitals = actor.GetComponent<CharacterVitals>(); var avatar = actor.GetComponent<PixelMotionAvatar>();
            Add("Grip display camera and original Cinemachine", FindObjectsByType<Camera>().Any(c => c.isActiveAndEnabled && c.targetTexture == null && c.cullingMask == 0) &&
                rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>() != null && rig.Output.targetTexture != null, "World camera/Cinemachine unchanged; empty camera supplies display target.");
            foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState()); UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                hud.Arena.Enter(true); vitals.RestoreAtRest(); if (!combat.TryEquip(kind)) throw new InvalidOperationException(combat.LastMessage);
                actor.BindInput(reader, rig.Output.transform); yield return null; yield return new WaitForEndOfFrame();
                Add(kind + " held idle grip", CorrectHeldGrip(actor), "Actual equipped hand/handle coordinates and one renderer."); CaptureScreen("40-" + kind + "-held-idle");
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.up * .5f });
                float until = Time.time + .3f; while (Time.time < until) yield return new WaitForEndOfFrame();
                Add(kind + " held walking grip", avatar.Gait == PixelGait.Walk && CorrectHeldGrip(actor), "Real analog input; sampled current animation hand."); CaptureScreen("41-" + kind + "-held-walk");
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.up });
                until = Time.time + .3f; while (Time.time < until) yield return new WaitForEndOfFrame();
                Add(kind + " held running grip", avatar.Gait == PixelGait.Run && CorrectHeldGrip(actor), "Real full-stick input; no head-relative offset."); CaptureScreen("42-" + kind + "-held-run");
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState()); until = Time.time + .25f; while (Time.time < until) yield return new WaitForEndOfFrame();
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift)); yield return null; yield return new WaitForEndOfFrame();
                Add(kind + " held blocking grip", combat.Blocking && CorrectHeldGrip(actor), "Existing block mechanics; carried prop stays held."); CaptureScreen("43-" + kind + "-held-block");
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return new WaitForEndOfFrame();
                foreach (var size in new[] { new Vector2Int(1280, 960), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080), new Vector2Int(900, 1600) })
                { CaptureWorld(rig, avatar, size, "grip-" + kind); yield return null; }
            }
        }
    }
}
