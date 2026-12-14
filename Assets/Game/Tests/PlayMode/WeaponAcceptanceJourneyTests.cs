#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.UI;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public abstract class WeaponJourneyFixture
    {
        protected sealed class Driver : IGameplayInputSource
        {
            public GameplayInputFrame Frame { get; set; } = new GameplayInputFrame(Vector2.zero, Vector3.forward, InputCommand.None);
            public InputCommand ConsumePressed() { var value = Frame.Pressed; Frame = new GameplayInputFrame(Frame.Move, Frame.Aim, InputCommand.None, Frame.Held, InputCommand.None, Frame.HasAim); return value; }
        }
        protected ProtagonistController actor; protected CharacterActions actions; protected CharacterVitals vitals; protected WeaponCombat combat;
        protected ThirdPersonCameraRig rig; protected PixelMotionAvatar avatar; protected Driver input;
        protected readonly List<GameObject> objects = new List<GameObject>(); protected readonly List<ScriptableObject> profiles = new List<ScriptableObject>();
        protected readonly Vector3 origin = new Vector3(300, 0, 300);
        [UnitySetUp] public IEnumerator SetupWeaponJourney()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/PrototypeRoom.unity", new LoadSceneParameters(LoadSceneMode.Single)); yield return null; yield return null;
            PreviousCameraRegression.Select();
            actor = Object.FindAnyObjectByType<ProtagonistController>(); actions = actor.GetComponent<CharacterActions>(); vitals = actor.GetComponent<CharacterVitals>(); vitals.enabled = false;
            combat = actor.GetComponent<WeaponCombat>(); Assert.That(combat, Is.Not.Null, "The real prefab must contain the weapon integration.");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.position = origin + Vector3.down * .5f; floor.transform.localScale = new Vector3(40, 1, 40); objects.Add(floor);
            Physics.SyncTransforms(); actor.Teleport(origin, Quaternion.identity); actor.BindInput(null, null);
            input = new Driver(); rig = Object.FindAnyObjectByType<ThirdPersonCameraRig>(); rig.SnapToTarget(); rig.enabled = false; avatar = actor.GetComponent<PixelMotionAvatar>();
            foreach (WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind))) combat.UnlockForTraining(kind); yield return null;
        }
        protected WeaponTrainingTarget Target(Vector3 offset, float defense = 0)
        {
            var root = new GameObject("WeaponAcceptance_Fixture_NoAI"); root.transform.position = origin + offset; objects.Add(root);
            var capsule = root.AddComponent<CapsuleCollider>(); capsule.height = 1.8f; capsule.center = Vector3.up * .9f; capsule.radius = .3f;
            var profile = ScriptableObject.CreateInstance<CharacterGameplayProfile>(); profile.MaximumHealth = 5000; profile.DamageProtection = 0; profiles.Add(profile);
            var health = root.AddComponent<CharacterVitals>(); health.Configure(profile, 2); health.enabled = false;
            var target = root.AddComponent<WeaponTrainingTarget>(); target.SetDefense(defense); Physics.SyncTransforms(); return target;
        }
        protected IEnumerator Complete(float extra = 0)
        {
            float deadline = Time.time + 5; while (actions.Busy) { Assert.That(Time.time, Is.LessThan(deadline), "Action must complete."); yield return null; }
            if (extra > 0) yield return new WaitForSeconds(extra); yield return null;
        }
        protected void Equip(WeaponKind kind) { vitals.RestoreAtRest(); Assert.That(combat.TryEquip(kind), Is.True, combat.LastMessage); }
        protected IEnumerator Parry(WeaponTrainingTarget source)
        {
            actor.BindInput(input, null); input.Frame = new GameplayInputFrame(Vector2.zero, Vector3.forward, InputCommand.Block, InputCommand.Block); yield return null;
            Assert.That(combat.Blocking, Is.True); Assert.That(vitals.Receive(new DamageHit(20, source.gameObject, 2, direction: Vector3.back)), Is.False);
            Assert.That(combat.CounterAvailable, Is.True); input.Frame = new GameplayInputFrame(Vector2.zero, Vector3.forward, InputCommand.None); yield return null; actor.BindInput(null, null);
        }
        [UnityTearDown] public IEnumerator CleanupWeaponJourney()
        { foreach (var item in objects) if (item != null) Object.Destroy(item); foreach (var profile in profiles) if (profile != null) Object.Destroy(profile); objects.Clear(); profiles.Clear(); yield return null; }
    }
    public sealed class WeaponAcceptanceJourneyTests : WeaponJourneyFixture
    {
        [UnityTest] public IEnumerator StaffBasicChargedAndSphereSpendManaDeliverDamageAndEnforceCooldown()
        {
            var target = Target(new Vector3(0, 0, 3)); Equip(WeaponKind.Staff);
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return Complete();
            Assert.That(target.Hits, Is.EqualTo(1)); Assert.That(vitals.Mana.Value, Is.EqualTo(75));
            Assert.That(combat.BeginCharge(Vector3.forward, Time.time), Is.True); yield return new WaitForSeconds(1.22f);
            Assert.That(combat.ChargeRatio, Is.EqualTo(1)); Assert.That(combat.ReleaseCharge(Time.time), Is.True); yield return Complete();
            Assert.That(target.Hits, Is.EqualTo(2)); Assert.That(target.LastHit.Amount, Is.EqualTo(50).Within(.01f)); Assert.That(vitals.Mana.Value, Is.EqualTo(57));
            Assert.That(combat.TryUse(WeaponMove.Special, Vector3.forward, Time.time), Is.True);
            float launchDeadline = Time.time + 2; while (combat.World.ActiveShots == 0) { Assert.That(Time.time, Is.LessThan(launchDeadline)); yield return null; }
            var orb = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(f => f.name.StartsWith("Shot_") && f.gameObject.activeInHierarchy);
            Assert.That(orb.sharedMesh.vertexCount, Is.GreaterThan(100), "The energy sphere must use the sphere mesh, not the arrow/cube mesh.");
            yield return Complete(.2f);
            Assert.That(target.Hits, Is.EqualTo(3)); Assert.That(target.LastHit.Kind.HasFlag(DamageKind.Magic), Is.True); Assert.That(vitals.Mana.Value, Is.EqualTo(22));
            float mana = vitals.Mana.Value; Assert.That(combat.TryUse(WeaponMove.Special, Vector3.forward, Time.time), Is.False); Assert.That(vitals.Mana.Value, Is.EqualTo(mana));
            Assert.That(combat.World.SoundEvents, Is.GreaterThanOrEqualTo(4)); Assert.That(combat.World.Impacts, Is.GreaterThanOrEqualTo(3));
            Debug.Log("[WEAPON-ACCEPTANCE] Staff 18/50/40, mana 80->22, real collision impacts and cooldown rejection.");
        }
        [UnityTest] public IEnumerator AxeComboHeavyAndRuptureBreakDefenseWithDistinctWindows()
        {
            var target = Target(new Vector3(0, 0, 1.3f)); Equip(WeaponKind.Axe);
            foreach (float damage in new[] { 28f, 31f, 35f })
            { Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return Complete(); Assert.That(target.LastHit.Amount, Is.EqualTo(damage).Within(.01f)); }
            vitals.Stamina.Fill(); target.Vitals.RestoreAtRest(); target.SetDefense(50);
            Assert.That(combat.TryUse(WeaponMove.Strong, Vector3.forward, Time.time), Is.True); yield return Complete();
            Assert.That(target.Defense, Is.EqualTo(5)); Assert.That(target.Vitals.Health.Value, Is.EqualTo(4985));
            target.Vitals.RestoreAtRest(); Assert.That(combat.TryUse(WeaponMove.Special, Vector3.forward, Time.time), Is.True); yield return Complete();
            Assert.That(target.DefenseBreaks, Is.EqualTo(1)); Assert.That(target.Defense, Is.Zero); Assert.That(target.LastHit.Kind.HasFlag(DamageKind.Rupture), Is.True);
            Assert.That(target.Vitals.Health.Value, Is.EqualTo(4955)); Assert.That(target.Hits, Is.EqualTo(1));
            Debug.Log("[WEAPON-ACCEPTANCE] Axe combo=28/31/35; heavy leaves defense 5/50; rupture breaks 50 and deals 45.");
        }
        [UnityTest] public IEnumerator RapierNeedsRealParryForCounterAndConsumesOnePostDodgeCritical()
        {
            var target = Target(new Vector3(0, 0, 1.3f)); Equip(WeaponKind.Rapier);
            Assert.That(combat.TryUse(WeaponMove.Special, Vector3.forward, Time.time), Is.False); Assert.That(vitals.Stamina.Value, Is.EqualTo(100));
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return Complete(); Assert.That(target.LastHit.Amount, Is.EqualTo(10));
            Assert.That(combat.TryUse(WeaponMove.Strong, Vector3.forward, Time.time), Is.True); yield return Complete(); Assert.That(target.LastHit.Amount, Is.EqualTo(28));
            vitals.Stamina.Fill(); yield return Parry(target);
            Assert.That(vitals.Health.Value, Is.EqualTo(100)); Assert.That(combat.Parries, Is.EqualTo(1)); Assert.That(vitals.Stamina.Value, Is.EqualTo(85));
            Assert.That(combat.TryUse(WeaponMove.Special, Vector3.forward, Time.time), Is.True); yield return Complete(); Assert.That(target.LastHit.Amount, Is.EqualTo(55)); Assert.That(combat.CounterAvailable, Is.False);
            vitals.RestoreAtRest(); target.Vitals.RestoreAtRest(); Assert.That(actions.TryDodge(Vector2.zero, Time.time), Is.True);
            yield return Complete(); yield return new WaitForSeconds(.08f); actor.Teleport(origin, Quaternion.identity);
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return Complete(); Assert.That(target.LastHit.Amount, Is.EqualTo(16)); Assert.That(combat.CriticalHits, Is.EqualTo(1));
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return Complete(); Assert.That(target.LastHit.Amount, Is.EqualTo(10)); Assert.That(combat.CriticalHits, Is.EqualTo(1));
        }
        [UnityTest] public IEnumerator BowConsumesReserveAndRainActuallyHitsFiveSeparateTargetsThenTrapRoots()
        {
            var close = Target(new Vector3(0, 0, 3)); Equip(WeaponKind.Bow); int initial = combat.Ammunition.Count;
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return Complete(); Assert.That(close.LastHit.Amount, Is.EqualTo(18)); Assert.That(combat.Ammunition.Count, Is.EqualTo(initial - 1));
            Assert.That(combat.BeginCharge(Vector3.forward, Time.time), Is.True); yield return new WaitForSeconds(1.22f); Assert.That(combat.ReleaseCharge(Time.time), Is.True); yield return Complete(); Assert.That(close.LastHit.Amount, Is.EqualTo(48));
            var rain = new List<WeaponTrainingTarget> { Target(Vector3.forward * 8) };
            for (int i = 0; i < 4; i++) rain.Add(Target(Vector3.forward * 8 + Quaternion.AngleAxis(i * 90, Vector3.up) * Vector3.right * 1.2f));
            Assert.That(combat.TryUse(WeaponMove.Special, Vector3.forward, Time.time), Is.True); yield return Complete();
            Assert.That(rain.Sum(t => t.Hits), Is.EqualTo(5)); Assert.That(rain.All(t => t.Hits == 1 && Mathf.Approximately(t.LastHit.Amount, 12)), Is.True);
            Assert.That(combat.Ammunition.Count, Is.EqualTo(initial - 7)); var trapped = Target(Vector3.forward * 1.2f);
            Assert.That(combat.TryUse(WeaponMove.Trap, Vector3.forward, Time.time), Is.True); yield return Complete(.1f); Assert.That(trapped.Hits, Is.EqualTo(1)); Assert.That(trapped.Controlled, Is.True);
            Assert.That(combat.Ammunition.Count, Is.EqualTo(initial - 9)); vitals.RestoreAtRest(); Assert.That(combat.Ammunition.Count, Is.EqualTo(initial - 9), "Rest must not manufacture arrows.");
            combat.Ammunition.TrySpend(combat.Ammunition.Count - 4); float stamina = vitals.Stamina.Value;
            // Wait only for the special cooldown; insufficient ammunition must keep both resources unchanged.
            yield return new WaitForSeconds(combat.SpecialRemaining(Time.time) + .01f);
            Assert.That(combat.TryUse(WeaponMove.Special, Vector3.forward, Time.time), Is.False); Assert.That(combat.Ammunition.Count, Is.EqualTo(4)); Assert.That(vitals.Stamina.Value, Is.EqualTo(stamina));
            Debug.Log("[WEAPON-ACCEPTANCE] Bow 1+1+5+2 arrows consumed; five rain targets hit; trap controls; 4-arrow volley rejected atomically.");
        }
        [UnityTest] public IEnumerator GuardRearDamageAndActualIframeAvoidanceHaveDifferentOutcomes()
        {
            var source = Target(Vector3.forward * 1.3f); Equip(WeaponKind.Rapier); yield return Parry(source);
            vitals.RestoreAtRest(); actor.BindInput(input, null); input.Frame = new GameplayInputFrame(Vector2.zero, Vector3.forward, InputCommand.Block, InputCommand.Block); yield return null;
            yield return new WaitForSeconds(.22f); Assert.That(vitals.Receive(new DamageHit(20, source.gameObject, 2)), Is.True); Assert.That(vitals.Health.Value, Is.EqualTo(96)); Assert.That(combat.CounterAvailable, Is.False);
            vitals.RestoreAtRest(); source.transform.position = origin - Vector3.forward; yield return null; Assert.That(vitals.Receive(new DamageHit(20, source.gameObject, 2)), Is.True); Assert.That(vitals.Health.Value, Is.EqualTo(80));
            vitals.RestoreAtRest(); actor.BindInput(null, null); Assert.That(actions.TryDodge(Vector2.zero, Time.time), Is.True); yield return new WaitForSeconds(.09f);
            Assert.That(actions.Invulnerable, Is.True); Assert.That(vitals.Receive(new DamageHit(20, source.gameObject, 2)), Is.False); Assert.That(combat.CounterAvailable, Is.True);
            yield return Complete();
        }
        [UnityTest] public IEnumerator InterruptionClosesPendingHitAndSlowFrameStillEmitsExactlyOnce()
        {
            var target = Target(Vector3.forward * 1.3f); Equip(WeaponKind.Axe);
            Assert.That(combat.TryUse(WeaponMove.Strong, Vector3.forward, Time.time), Is.True); Assert.That(vitals.Receive(new DamageHit(1, target.gameObject, 2)), Is.True); yield return Complete(1.3f);
            Assert.That(target.Hits, Is.Zero); Assert.That(combat.ActiveAttack, Is.False);
            vitals.RestoreAtRest(); Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True);
            // Advance simulation past the whole clip before WeaponCombat gets its first Update.
            actions.enabled = false; actions.Tick(Time.time + 1); Assert.That(actions.Action, Is.EqualTo(CharacterAction.Attack), "Pending hit must survive completion gate.");
            yield return null; Assert.That(target.Hits, Is.EqualTo(1)); actions.enabled = true; yield return Complete(); Assert.That(target.Hits, Is.EqualTo(1));
        }
        [UnityTest] public IEnumerator OwnAnimationStatesKeepEightViewsAndOriginalLocomotionReferences()
        {
            var bridge = actor.GetComponent<WeaponAnimationBridge>(); Assert.That(bridge.Visuals.Controller.animationClips.Distinct().Count(), Is.EqualTo(168));
            foreach (var clip in avatar.Actions.Controller.animationClips) Assert.That(bridge.Visuals.Controller.animationClips, Does.Contain(clip));
            var source = Target(Vector3.forward * 1.3f); int samples = 0, charges = 0;
            foreach (var kind in new[] { WeaponKind.Staff, WeaponKind.Bow })
            {
                Equip(kind); Assert.That(combat.BeginCharge(Vector3.forward, Time.time), Is.True);
                for (int d = 0; d < 8; d++)
                {
                    rig.Output.transform.position = origin + Quaternion.AngleAxis(-45 * d, Vector3.up) * Vector3.forward * 5 + Vector3.up * 2; rig.Output.transform.LookAt(origin + Vector3.up);
                    avatar.Present(0); Assert.That(avatar.DirectionIndex, Is.EqualTo(d)); Assert.That(avatar.CurrentState, Is.EqualTo(WeaponVisualSet.ChargeState(kind, d))); Assert.That(avatar.Portrait.sprite, Is.EqualTo(bridge.Visuals.Pose(kind, d, 3))); charges++;
                }
                Assert.That(combat.ReleaseCharge(Time.time), Is.False, "A synchronous pose probe is shorter than minimum charge and must not consume resources.");
            }
            Assert.That(charges, Is.EqualTo(16));
            foreach (WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind))) foreach (var move in new[] { WeaponMove.Basic, WeaponMove.Strong, WeaponMove.Special })
            {
                Equip(kind); if (kind == WeaponKind.Rapier && move == WeaponMove.Special) yield return Parry(source);
                Assert.That(combat.TryUse(move, Vector3.forward, Time.time), Is.True, combat.LastMessage);
                for (int d = 0; d < 8; d++)
                {
                    rig.Output.transform.position = origin + Quaternion.AngleAxis(-45 * d, Vector3.up) * Vector3.forward * 5 + Vector3.up * 2; rig.Output.transform.LookAt(origin + Vector3.up);
                    avatar.Present(0); Assert.That(avatar.DirectionIndex, Is.EqualTo(d)); Assert.That(avatar.CurrentState, Is.EqualTo(WeaponVisualSet.State(kind, move, d)));
                    Assert.That(avatar.Portrait.sprite, Is.Not.Null); Assert.That(avatar.Portrait.sprite.texture.width, Is.EqualTo(256));
                    Assert.That(Vector3.Dot(avatar.Portrait.transform.up, Vector3.up), Is.GreaterThan(.999f)); samples++;
                }
                yield return Complete();
            }
            Assert.That(samples, Is.EqualTo(96)); Debug.Log("[WEAPON-ANIMATION] 96 actual Animator states; eight billboard views per move; original 56 clips retained.");
        }
        [UnityTest] public IEnumerator ArsenalTrainingMaterialsEquipmentAndAtomicUpgradeFlowUseRealUi()
        {
            // The HUD uses the real scene actor, not a duplicate weapon/controller.
            var hud = Object.FindAnyObjectByType<WeaponPrototypeHud>(); Assert.That(hud, Is.Not.Null); hud.OpenArsenal(); yield return null;
            var view = Object.FindAnyObjectByType<WeaponArsenalView>(); Assert.That(view, Is.Not.Null); Assert.That(actor.InputSuspended, Is.True);
            var buttons = view.GetComponentsInChildren<UnityEngine.UI.Button>();
            buttons.Single(b => b.name == "GrantTrialMaterials").onClick.Invoke(); buttons.Single(b => b.name == "UpgradeOffensive").onClick.Invoke();
            Assert.That(combat.Progression.Level(combat.Equipped, UpgradeBranch.Offensive), Is.EqualTo(1)); Assert.That(combat.Progression.Material(UpgradeMaterial.Coins), Is.EqualTo(950));
            buttons.Single(b => b.name == "EnterRanged").onClick.Invoke(); yield return null; Assert.That(actor.InputSuspended, Is.False); Assert.That(hud.Arena.Targets.Count, Is.EqualTo(7));
            Assert.That(actor.transform.position.x, Is.EqualTo(35).Within(.01f)); Assert.That(combat.TryEquip(WeaponKind.Bow), Is.True);
            Debug.Log("[WEAPON-UI] Real arsenal buttons grant fixture materials, pay upgrade, enter isolated arena and unlock four weapons.");
        }
    }
}
#endif
