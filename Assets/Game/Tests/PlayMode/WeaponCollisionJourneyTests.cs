#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class WeaponCollisionJourneyTests
    {
        private sealed class StillInput : IGameplayInputSource { public GameplayInputFrame Frame => new GameplayInputFrame(Vector2.zero, Vector3.forward, InputCommand.None); public InputCommand ConsumePressed() => InputCommand.None; }
        private ProtagonistController actor; private CharacterActions actions; private CharacterVitals vitals; private WeaponCombat combat;
        private readonly List<GameObject> objects = new List<GameObject>(); private readonly List<ScriptableObject> profiles = new List<ScriptableObject>();
        private readonly Vector3 origin = new Vector3(300, 0, 300);
        [UnitySetUp] public IEnumerator Load()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/PrototypeRoom.unity", new LoadSceneParameters(LoadSceneMode.Single)); yield return null; yield return null;
            PreviousCameraRegression.Select();
            actor = Object.FindAnyObjectByType<ProtagonistController>(); actions = actor.GetComponent<CharacterActions>(); vitals = actor.GetComponent<CharacterVitals>(); vitals.enabled = false;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.position = origin + Vector3.down * .5f; floor.transform.localScale = new Vector3(30, 1, 30); objects.Add(floor);
            Physics.SyncTransforms(); actor.Teleport(origin, Quaternion.identity); actor.BindInput(new StillInput(), null);
            var rig = Object.FindAnyObjectByType<ThirdPersonCameraRig>(); rig.SnapToTarget(); rig.enabled = false;
            combat = actor.GetComponent<WeaponCombat>() ?? actor.gameObject.AddComponent<WeaponCombat>();
            foreach (WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind))) combat.UnlockForTraining(kind);
            yield return null;
        }
        private WeaponTrainingTarget Target(Vector3 offset, bool twoHurtboxes = false)
        {
            var root = new GameObject("WeaponFixture_NoAI"); root.layer = 9; root.transform.position = origin + offset; objects.Add(root);
            var capsule = root.AddComponent<CapsuleCollider>(); capsule.height = 1.8f; capsule.center = Vector3.up * .9f; capsule.radius = .3f;
            if (twoHurtboxes) { var child = new GameObject("SecondHurtbox"); child.layer = 9; child.transform.SetParent(root.transform, false); var box = child.AddComponent<BoxCollider>(); box.center = Vector3.up; box.size = new Vector3(.6f, .6f, .6f); }
            var profile = ScriptableObject.CreateInstance<CharacterGameplayProfile>(); profile.MaximumHealth = 5000; profile.DamageProtection = 0; profiles.Add(profile);
            var health = root.AddComponent<CharacterVitals>(); health.Configure(profile, 2); health.enabled = false;
            var target = root.AddComponent<WeaponTrainingTarget>(); target.SetDefense(0); Physics.SyncTransforms(); return target;
        }
        private GameObject Wall(float z)
        { var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.position = origin + new Vector3(0, 1.5f, z); wall.transform.localScale = new Vector3(4, 3, .05f); objects.Add(wall); Physics.SyncTransforms(); return wall; }
        private IEnumerator CompleteAttack()
        { float deadline = Time.time + 3; while (actions.Busy) { Assert.That(Time.time, Is.LessThan(deadline)); yield return null; } yield return null; }
        [UnityTest] public IEnumerator AxeWindowOverTwoHurtboxesDealsOneHitAndItsNextComboDealsAnother()
        {
            var target = Target(new Vector3(0, 0, 1.3f), true); Assert.That(combat.TryEquip(WeaponKind.Axe), Is.True);
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return CompleteAttack();
            Assert.That(target.Hits, Is.EqualTo(1)); Assert.That(target.Vitals.Health.Value, Is.EqualTo(4972).Within(.01f));
            Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); yield return CompleteAttack();
            Assert.That(target.Hits, Is.EqualTo(2)); Assert.That(target.Vitals.Health.Value, Is.EqualTo(4941).Within(.01f));
            int before = target.Hits; var rules = combat.Definition.Basic;
            for (int i = 0; i < 3; i++) combat.World.SweepMelee(combat.Muzzle, Vector3.forward, rules, 1, new HashSet<IDamageReceiver>(),
                (point, direction) => new DamageHit(1, actor.gameObject, 1, 999, direction, point), WeaponKind.Axe);
            Assert.That(target.Hits - before, Is.EqualTo(3), "Negative control: discarding the per-attack hit list reproduces repeated damage.");
            Debug.Log("[WEAPON-COLLISION] axe two-hurtbox contacts deduplicated; second swing distinct; fresh-list negative control=3 hits");
        }
        [UnityTest] public IEnumerator FastArrowStopsAtThinWallAndRemovingItsLayerProvesTheControl()
        {
            var target = Target(new Vector3(0, 0, 3)); Wall(1.5f); combat.World.enabled = false;
            var rules = combat.Catalogue.Get(WeaponKind.Bow).Basic.Copy(); rules.ProjectileSpeed = 100;
            var hit = new DamageHit(18, actor.gameObject, 1, 1001, Vector3.forward);
            Assert.That(combat.World.Launch(combat.Muzzle, Vector3.forward, rules, hit, WeaponKind.Bow), Is.True); combat.World.Tick(.1f);
            Assert.That(target.Hits, Is.Zero); Assert.That(combat.World.ActiveShots, Is.Zero);
            combat.World.CollisionMask = 1 << 9;
            combat.World.Launch(combat.Muzzle, Vector3.forward, rules, hit, WeaponKind.Bow); combat.World.Tick(.1f);
            Assert.That(target.Hits, Is.EqualTo(1), "Removing the solid wall layer must expose the target.");
            Debug.Log("[WEAPON-COLLISION] 100 units/s arrow, wall thickness .05, step .1s: blocked; mask negative control hits"); yield return null;
        }
        [UnityTest] public IEnumerator SphereHitsEachReceiverOnceAndItsAreaDoesNotCrossASolidWall()
        {
            var first = Target(new Vector3(0, 0, 3), true); var second = Target(new Vector3(1, 0, 3)); var behind = Target(new Vector3(0, 0, 4.2f)); Wall(3.5f);
            combat.World.enabled = false; var rules = combat.Catalogue.Get(WeaponKind.Staff).Special.Copy();
            var hit = new DamageHit(40, actor.gameObject, 1, 2001, Vector3.forward, defenseDamage: 20, kind: DamageKind.Magic | DamageKind.Projectile);
            combat.World.Launch(combat.Muzzle, Vector3.forward, rules, hit, WeaponKind.Staff); combat.World.Tick(.6f);
            Assert.That(first.Hits, Is.EqualTo(1)); Assert.That(second.Hits, Is.EqualTo(1)); Assert.That(behind.Hits, Is.Zero);
            first.Vitals.RestoreAtRest(); second.Vitals.RestoreAtRest(); behind.Vitals.RestoreAtRest(); combat.World.CollisionMask = 1 << 9;
            combat.World.Launch(combat.Muzzle, Vector3.forward, rules, hit, WeaponKind.Staff); combat.World.Tick(.6f);
            Assert.That(behind.Hits, Is.EqualTo(1), "Area LOS negative control excludes wall layer."); yield return null;
        }
        [UnityTest] public IEnumerator TrapArmsBeforeTriggeringRootsARealMovingFixtureAndExpiresWhenEmpty()
        {
            var target = Target(new Vector3(0, 0, 1.2f)); target.MoveInLane = true; target.LaneExtent = .1f;
            combat.World.enabled = false; var rules = combat.Catalogue.Get(WeaponKind.Bow).Trap.Copy();
            var hit = new DamageHit(8, actor.gameObject, 1, 3001, kind: DamageKind.Physical | DamageKind.Trap, staggerSeconds: 2);
            combat.World.PlaceTrap(origin + Vector3.forward * 1.2f, rules, hit); combat.World.Tick(.1f); Assert.That(target.Hits, Is.Zero);
            combat.World.Tick(.16f); Assert.That(target.Hits, Is.EqualTo(1)); Assert.That(target.Controlled, Is.True); var stopped = target.transform.position;
            yield return new WaitForSeconds(.2f); Assert.That(Vector3.Distance(stopped, target.transform.position), Is.LessThan(.001f));
            yield return new WaitForSeconds(2.1f); Assert.That(target.Controlled, Is.False); Assert.That(Vector3.Distance(stopped, target.transform.position), Is.GreaterThan(.001f));
            combat.World.PlaceTrap(origin + Vector3.forward * 6, rules, hit); combat.World.Tick(9); Assert.That(combat.World.ActiveTraps, Is.Zero);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        { foreach (var item in objects) if (item != null) Object.Destroy(item); foreach (var profile in profiles) if (profile != null) Object.Destroy(profile); objects.Clear(); profiles.Clear(); yield return null; }
    }
}
#endif
