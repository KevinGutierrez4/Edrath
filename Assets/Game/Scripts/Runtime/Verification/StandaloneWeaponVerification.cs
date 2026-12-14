using System;
using System.Collections;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Edrath.Verification
{
    public sealed partial class StandaloneVerificationRunner
    {
        private IEnumerator ArmedComplete(CharacterActions actions, string capture)
        {
            float deadline = Time.realtimeSinceStartup + 8; bool photographed = false;
            var world = actions.GetComponent<WeaponCombat>().World;
            // Recovery ending does not imply a slow projectile has reached its target.
            while (actions.Busy || world.ActiveShots > 0)
            {
                if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Weapon action did not finish: " + capture);
                yield return new WaitForEndOfFrame();
                if (!photographed && actions.NormalizedTime >= .3f) { var held = actions.GetComponent<WeaponHandSockets>(); Add(capture + " grip presentation", held != null && (!held.Embedded || !held.WeaponRenderer.enabled), "Baked weapon poses never receive a duplicate prop."); CaptureScreen(capture); photographed = true; }
            }
            yield return new WaitForEndOfFrame();
        }
        private IEnumerator WeaponJourney(ProtagonistController actor, ThirdPersonCameraRig rig, GameplayInputReader reader, WeaponCombat combat,bool repeatPresentation=false)
        {
            var vitals = actor.GetComponent<CharacterVitals>(); var state = actor.GetComponent<CharacterActions>();
            var avatar = actor.GetComponent<PixelMotionAvatar>(); var bridge = actor.GetComponent<WeaponAnimationBridge>(); var hud = FindAnyObjectByType<WeaponPrototypeHud>();
            Add("Phase 3 weapon composition", combat.Catalogue.Weapons.Length == 4 && bridge != null && bridge.Visuals.Controller.animationClips.Distinct().Count() == 168 && hud != null,
                "Four P0 definitions, 112 additional weapon/charge clips plus all 56 previous clips, real HUD.");
            vitals.RestoreAtRest(); actor.ResetIntent();
            var arsenal = Array.Find(FindObjectsByType<UnityEngine.UI.Button>(), b => b.name == "OpenArsenal");
            var cursor = RectTransformUtility.WorldToScreenPoint(null, arsenal.transform.position);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor }); yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor, buttons = 1 }); yield return null; yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor }); yield return null; yield return new WaitForEndOfFrame();
            var modal = FindAnyObjectByType<WeaponArsenalView>(); Add("Player mouse opens arsenal without attacking", modal != null && actor.InputSuspended && !state.Busy, "Actual UI input, no gameplay press leak.");
            if (modal == null) throw new InvalidOperationException("Arsenal did not open."); CaptureScreen("20-weapon-arsenal");
            modal.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == "EnterRanged").onClick.Invoke(); yield return new WaitForEndOfFrame();
            Add("Player training fixtures", hud.Arena.Targets.Count == 7 && Enum.GetValues(typeof(WeaponKind)).Cast<WeaponKind>().All(combat.Known), "Explicit arena unlock; fixtures have no enemy AI.");
            var ranged = hud.Arena.Targets.Where(t => t.name.StartsWith("Rain_")).ToArray(); var center = ranged.Single(t => t.name == "Rain_Center");
            var melee = hud.Arena.Targets.Single(t => t.name == "Defense50_Melee");
            vitals.enabled = false; actor.BindInput(null, rig.Output.transform);
            foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
            {
                bool close = kind == WeaponKind.Axe || kind == WeaponKind.Rapier; hud.Arena.Enter(!close); actor.BindInput(null, rig.Output.transform);
                if (!combat.TryEquip(kind)) throw new InvalidOperationException(combat.LastMessage);
                // The five rain fixtures include a nearer capsule on this sightline.
                // Ordinary projectiles correctly hit that capsule before the center.
                var target = close ? melee : ranged.OrderBy(t => Vector3.Distance(actor.transform.position, t.transform.position)).First(); target.SetDefense(0);
                int before = target.Hits; var basic = combat.Progression.Resolve(combat.Definition, WeaponMove.Basic);
                float stamina = vitals.Stamina.Value, mana = vitals.Mana.Value; int arrows = combat.Ammunition.Count;
                bool committed = combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time);
                Add(kind + " player SFX playback", FindObjectsByType<AudioSource>().Any(s => s.name.StartsWith("WeaponVoice_") && s.isPlaying && s.clip != null && s.clip.name == kind + "_Basic_P0"), "Imported weapon WAV playing on an actual pooled AudioSource.");
                Add(kind + " basic atomic payment", committed && Mathf.Abs(vitals.Stamina.Value - (stamina - basic.Stamina)) < .01f && Mathf.Abs(vitals.Mana.Value - (mana - basic.Mana)) < .01f && combat.Ammunition.Count == arrows - basic.Arrows, "Payment observed immediately after commit.");
                var basicJourney = ArmedComplete(state, "21-" + kind + "-basic"); while (basicJourney.MoveNext()) yield return basicJourney.Current;
                Add(kind + " basic hit and own animation", target.Hits == before + 1, target.name + " hits " + before + "->" + target.Hits + "; flights=" + combat.World.ActiveShots + "; animation captured during action.");
                if (combat.Definition.ChargesStrong)
                {
                    actor.BindInput(reader, rig.Output.transform);
                    var normalized = rig.Output.WorldToViewportPoint(combat.Muzzle + Vector3.forward * 8); var viewport = rig.Output.GetComponent<IntegerPixelPresentation>().Viewport;
                    cursor = new Vector2(viewport.x + normalized.x * viewport.width, viewport.y + normalized.y * viewport.height);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor, buttons = 2 }); yield return null; yield return null;
                    Add(kind + " mouse charge begins", combat.IsCharging && avatar.CurrentState.StartsWith(kind + "_Charge_"), "Actual right mouse held; correct directional charge state.");
                    float until = Time.time + 1.23f; while (Time.time < until) yield return new WaitForEndOfFrame(); CaptureScreen("22-" + kind + "-charge");
                    before = combat.Activations; UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor }); yield return null; yield return new WaitForEndOfFrame();
                    Add(kind + " mouse release commits once", combat.Activations == before + 1 && state.Action == CharacterAction.Attack, "Held/released InputAction contract in executable.");
                    actor.BindInput(null, rig.Output.transform);
                }
                else { vitals.Stamina.Fill(); if (!combat.TryUse(WeaponMove.Strong, Vector3.forward, Time.time)) throw new InvalidOperationException(combat.LastMessage); }
                var strongJourney = ArmedComplete(state, "23-" + kind + "-strong"); while (strongJourney.MoveNext()) yield return strongJourney.Current;
                Add(kind + " strong delivered", target.Hits >= 2 && target.LastHit.Amount >= combat.Definition.Strong.Damage * .99f, target.name + " hits=" + target.Hits + " damage=" + target.LastHit.Amount + "; full-charge/heavy/precise contact.");
                vitals.Stamina.Fill(); vitals.Mana.Fill();
                if (kind == WeaponKind.Axe) target.Vitals.RestoreAtRest();
                if (kind == WeaponKind.Axe) target.SetDefense(50);
                if (kind == WeaponKind.Rapier)
                {
                    bool denied = !combat.TryUse(WeaponMove.Special, Vector3.forward, Time.time); Add("Rapier counter rejects without a real opening", denied, combat.LastMessage);
                    actor.BindInput(reader, rig.Output.transform); hud.Arena.RequestStrike(); float until = Time.time + .5f; while (Time.time < until) yield return new WaitForEndOfFrame();
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
                    until = Time.time + .19f; while (Time.time < until) yield return new WaitForEndOfFrame();
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
                    Add("Player perfect block opens counter", combat.CounterAvailable && combat.Parries > 0 && vitals.Health.Value == 100, "Telegraphed fixture strike and real LeftShift timing."); actor.BindInput(null, rig.Output.transform);
                }
                before = target.Hits; int priorArrows = combat.Ammunition.Count; if (!combat.TryUse(WeaponMove.Special, Vector3.forward, Time.time)) throw new InvalidOperationException(combat.LastMessage);
                var specialJourney = ArmedComplete(state, "24-" + kind + "-special"); while (specialJourney.MoveNext()) yield return specialJourney.Current;
                bool success = kind == WeaponKind.Bow ? ranged.All(t => t.Hits > 0) && combat.Ammunition.Count == priorArrows - 5 : target.Hits > before;
                if (kind == WeaponKind.Axe) success &= target.Defense == 0 && target.DefenseBreaks == 1;
                Add(kind + " special delivered", success, kind == WeaponKind.Bow ? "Five distinct rain fixtures and five-arrow payment." : kind == WeaponKind.Axe ? "50 defense broken by rupture." : "Actual special damage contact.");
                Add(kind + " special cooldown rejects retry", !combat.TryUse(WeaponMove.Special, Vector3.forward, Time.time), "No repeated special within its reuse timer.");
            }
            var moving = hud.Arena.Targets.Single(t => t.name == "Moving_Trap"); moving.MoveInLane = false;
            actor.Teleport(new Vector3(39, 0, 3.8f), Quaternion.identity); moving.transform.position = actor.transform.position + Vector3.forward * 1.2f; rig.SnapToTarget(); Physics.SyncTransforms();
            vitals.Stamina.Fill(); if (!combat.TryUse(WeaponMove.Trap, Vector3.forward, Time.time)) throw new InvalidOperationException(combat.LastMessage);
            var trapJourney = ArmedComplete(state, "25-Bow-trap"); while (trapJourney.MoveNext()) yield return trapJourney.Current;
            Add("Player bow trap control", moving.Hits > 0 && moving.Controlled, "Armed trap collision applies finite root to fixture.");
            int remaining = combat.Ammunition.Count; vitals.RestoreAtRest(); Add("Rest preserves arrow scarcity", combat.Ammunition.Count == remaining, "No implicit ammunition refill.");
            if(!repeatPresentation){
                foreach (UpgradeMaterial material in Enum.GetValues(typeof(UpgradeMaterial))) combat.Progression.GrantFixtureMaterial(material, 1000);
                bool upgrades = true; foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind))) foreach (UpgradeBranch branch in Enum.GetValues(typeof(UpgradeBranch))) upgrades &= combat.Progression.TryUpgrade(kind, branch, out _);
                Add("Player upgrades pay twelve independent branches", upgrades && combat.Progression.Material(UpgradeMaterial.Coins) == 400, "12 common upgrades consume 600 fixture coins; no quest is certified.");
            }
            var rest = FindAnyObjectByType<Edrath.Persistence.RestPoint>(); bool saved = rest.TryRest(out var error); var snapshot = Bootstrap.Instance.Saves.Load();
            Add("Player rest persists equipped weapon and upgrades", saved && snapshot.Success && snapshot.Data.weapons.Arrows == remaining && snapshot.Data.weapons.Levels.All(n => n == 1), error ?? "Atomic save read back from isolated persistence root.");
            foreach (var size in new[] { new Vector2Int(1280, 960), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080), new Vector2Int(900, 1600) })
            { CaptureWorld(rig, avatar, size, "phase3-world"); yield return null; }
            vitals.enabled = true;
        }
    }
}
