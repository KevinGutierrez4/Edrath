#if UNITY_EDITOR
using System.Collections;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.Player;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class CharacterActionJourneyTests
    {
        private ProtagonistController actor;
        private CharacterActions actions;
        private CharacterVitals vitals;
        private PixelMotionAvatar avatar;
        private ThirdPersonCameraRig rig;
        private Vector3 spawn;
        [UnitySetUp] public IEnumerator Load()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/PrototypeRoom.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            PreviousCameraRegression.Select();
            actor = Object.FindFirstObjectByType<ProtagonistController>(); actions = actor.GetComponent<CharacterActions>(); vitals = actor.GetComponent<CharacterVitals>();
            avatar = actor.GetComponent<PixelMotionAvatar>(); rig = Object.FindFirstObjectByType<ThirdPersonCameraRig>();
            Assert.That(actions, Is.Not.Null); Assert.That(vitals.Profile, Is.Not.Null); Assert.That(avatar.Actions, Is.Not.Null);
            actor.enabled = rig.enabled = avatar.enabled = vitals.enabled = false; spawn = actor.transform.position;
        }
        private void Tick(float now) { actions.Tick(now); actor.Step(Vector2.zero, .02f); avatar.Present(.02f); }
        [UnityTest] public IEnumerator AttackDodgeHurtAndDeathRenderAllEightViewsAndReturnCorrectly()
        {
            foreach (var kind in PixelActionSet.Actions) for (int d = 0; d < 8; d++)
            {
                vitals.RestoreAtRest(); actor.Teleport(spawn, Quaternion.identity);
                var offset = Quaternion.AngleAxis(-45 * d, Vector3.up) * Vector3.forward * 7;
                rig.Output.transform.position = spawn + offset + Vector3.up * 2.4f; rig.Output.transform.LookAt(spawn + Vector3.up);
                float now = Time.time;
                if (kind == CharacterAction.Attack) Assert.That(actions.TryAttack(vitals.Profile.UnarmedAttackDuration, now), Is.True);
                if (kind == CharacterAction.Dodge) Assert.That(actions.TryDodge(Vector2.zero, now), Is.True);
                if (kind == CharacterAction.Hurt) Assert.That(vitals.Receive(new DamageHit(10)), Is.True);
                if (kind == CharacterAction.Death) Assert.That(vitals.Receive(new DamageHit(100)), Is.True);
                Assert.That(actions.Action, Is.EqualTo(kind)); actions.Tick(now + .1f); avatar.Present(0);
                Assert.That(avatar.DirectionIndex, Is.EqualTo(d));
                Assert.That(avatar.Animator.GetCurrentAnimatorStateInfo(0).shortNameHash, Is.EqualTo(Animator.StringToHash(PixelActionSet.State(kind, d))));
                Assert.That(avatar.Portrait.sprite.name, Does.StartWith(kind + "_" + PixelMotionSet.Views[d] + "_"));
                var toward = Vector3.ProjectOnPlane(rig.Output.transform.position - avatar.Portrait.transform.position, Vector3.up).normalized;
                Assert.That(Vector3.Dot(-avatar.Portrait.transform.forward, toward), Is.GreaterThan(.999f));
                actions.Tick(now + 1); avatar.Present(0);
                Assert.That(actions.Action, Is.EqualTo(kind == CharacterAction.Death ? CharacterAction.Death : CharacterAction.None));
                if (kind == CharacterAction.Death) Assert.That(avatar.Portrait.sprite, Is.SameAs(avatar.Actions.Frame(kind, d, 7)), "Death holds final pose.");
                yield return null;
            }
            Debug.Log("[PHASE2-ACTIONS] executed=32 views; attack,dodge,hurt,death; billboard; recovery; death-hold");
        }
        [UnityTest] public IEnumerator DodgeUsesExistingMotorStopsAtWallsAndHasTimedInvulnerability()
        {
            actor.Teleport(spawn, Quaternion.identity); vitals.RestoreAtRest(); float now = Time.time;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "DodgeWall_NegativeControl";
            wall.transform.position = spawn + new Vector3(0, 1, 1.25f); wall.transform.localScale = new Vector3(4, 2, .1f); Physics.SyncTransforms();
            try
            {
                Assert.That(actions.TryDodge(Vector2.zero, now), Is.True); Assert.That(vitals.Stamina.Value, Is.EqualTo(80)); Assert.That(vitals.Mana.Value, Is.EqualTo(80));
                actions.Tick(now + .1f); Assert.That(vitals.ReceiveAt(new DamageHit(25), now + .1f), Is.False, "Dodge iframe refuses damage.");
                for (int i = 1; i <= 13; i++) Tick(now + i * .02f);
                Assert.That(actor.transform.position.z - spawn.z, Is.LessThan(1.05f), "No tunnelling through a thin wall.");
                Assert.That(actor.Motor.Collisions & CollisionFlags.Sides, Is.Not.EqualTo(CollisionFlags.None));
                Tick(now + .29f); Assert.That(actions.DodgeRecovery, Is.True); Assert.That(actions.TryDodge(Vector2.zero, now + .30f), Is.False);
                actions.Tick(now + .36f); Assert.That(actions.DodgeRecovery, Is.False); Assert.That(vitals.ReceiveAt(new DamageHit(25), now + .36f), Is.True);
                Assert.That(vitals.Health.Value, Is.EqualTo(75));
            }
            finally { Object.Destroy(wall); }
            yield return null;
        }
        [UnityTest] public IEnumerator InsufficientResourcesAndDeathRejectActionsAndRestRestoresControl()
        {
            actor.Teleport(spawn, Quaternion.identity); vitals.RestoreAtRest(); float now = Time.time;
            vitals.Stamina.Drain(90, now); Assert.That(actions.TryDodge(Vector2.zero, now), Is.False); Assert.That(actions.Action, Is.EqualTo(CharacterAction.None));
            Assert.That(vitals.Receive(new DamageHit(100)), Is.True); Assert.That(actions.Action, Is.EqualTo(CharacterAction.Death));
            Assert.That(actions.TryAttack(.5f, now + 1), Is.False); Assert.That(actions.TryDodge(Vector2.zero, now + 1), Is.False);
            var before = actor.transform.position; actor.Step(Vector2.one, .02f); Assert.That(Vector3.ProjectOnPlane(actor.transform.position - before, Vector3.up).magnitude, Is.LessThan(.001f));
            vitals.RestoreAtRest(); Assert.That(vitals.Alive, Is.True); Assert.That(vitals.Stamina.Value, Is.EqualTo(100)); Assert.That(actions.Action, Is.EqualTo(CharacterAction.None));
            Assert.That(actions.TryAttack(.5f, Time.time), Is.True); yield return null;
        }
    }
}
#endif
