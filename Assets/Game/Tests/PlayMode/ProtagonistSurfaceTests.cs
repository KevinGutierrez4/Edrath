#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Edrath.CameraSystem;
using Edrath.Core;
using Edrath.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    // Actual prefab/motor against temporary geometry. Nothing is saved into PrototypeRoom.
    public sealed class ProtagonistSurfaceTests
    {
        private static readonly Vector3 Origin = new Vector3(1000, 0, 1000);
        private readonly List<GameObject> fixtures = new List<GameObject>();
        private ProtagonistController player;
        private PlayerMovementSettings settings;
        private Transform view;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync(PhaseOneScenes.PrototypeRoom, LoadSceneMode.Single);
            yield return null;
            yield return null;
            PreviousCameraRegression.Select();
            player = Object.FindFirstObjectByType<ProtagonistController>();
            player.enabled = false;
            Object.FindFirstObjectByType<ThirdPersonCameraRig>().enabled = false;
            settings = Object.Instantiate(player.Settings);
            player.ApplySettings(settings);
            view = new GameObject("SurfaceTestView").transform;
            fixtures.Add(view.gameObject);
            player.BindInput(null, view);
            Box("Floor", new Vector3(0, -.5f, 0), new Vector3(80, 1, 80));
            Physics.SyncTransforms();
            player.Teleport(Origin, Quaternion.identity);
        }

        private GameObject Box(string name, Vector3 localPosition, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "SurfaceTest_" + name;
            box.transform.position = Origin + localPosition;
            box.transform.localScale = size;
            fixtures.Add(box);
            return box;
        }

        private void Advance(Vector2 direction, int frames)
        {
            for (int i = 0; i < frames; i++) player.Step(direction, 1f / 60);
        }

        [UnityTest]
        public IEnumerator LowStepIsClimbedAndTallStepIsRefused()
        {
            Box("LowStep", new Vector3(0, .08f, 3), new Vector3(8, .16f, 3));
            Box("TallStep", new Vector3(12, .3f, 3), new Vector3(8, .6f, 3));
            Physics.SyncTransforms();
            player.Teleport(Origin + Vector3.back, Quaternion.identity);
            Advance(Vector2.up, 70);
            Assert.That(player.transform.position.z - Origin.z, Is.GreaterThan(2));
            Assert.That(player.transform.position.y, Is.InRange(.14f, .24f));
            Assert.That(player.Motor.Grounded, Is.True);
            float climbedY = player.transform.position.y;

            player.Teleport(Origin + new Vector3(12, 0, -1), Quaternion.identity);
            Advance(Vector2.up, 150);
            Assert.That(player.transform.position.z - Origin.z, Is.LessThan(1.3f));
            Assert.That(player.transform.position.y, Is.LessThan(.12f));
            Assert.That((player.Motor.Collisions & CollisionFlags.Sides) != 0, Is.True);
            Debug.Log("[PLAYER-SURFACE] lowStepY=" + climbedY + " tallStepStopZ=" + (player.transform.position.z - Origin.z));
            yield return null;
        }

        [UnityTest]
        public IEnumerator UphillDownhillAndRestHoldAThirtyDegreeRamp()
        {
            var ramp = Box("Ramp30", new Vector3(0, 3, 0), new Vector3(8, .25f, 10));
            ramp.transform.rotation = Quaternion.Euler(-30, 0, 0);
            Physics.SyncTransforms();
            player.Teleport(Origin + new Vector3(0, 4, -2), Quaternion.identity);
            Advance(Vector2.zero, 120);
            Assert.That(player.Motor.Grounded, Is.True);
            float bottomY = player.transform.position.y;
            int airborne = 0;
            for (int i = 0; i < 60; i++)
            {
                player.Step(Vector2.up, 1f / 60);
                if (!player.Motor.Grounded) airborne++;
            }
            Assert.That(player.transform.position.y - bottomY, Is.GreaterThan(1.5f));
            Assert.That(airborne, Is.LessThanOrEqualTo(2));
            Advance(Vector2.zero, 30);
            Vector3 resting = player.transform.position;
            Advance(Vector2.zero, 120);
            float restDrift = Vector3.Distance(resting, player.transform.position);
            Assert.That(restDrift, Is.LessThan(.005f));
            float topY = player.transform.position.y;
            airborne = 0;
            for (int i = 0; i < 60; i++)
            {
                player.Step(Vector2.down, 1f / 60);
                if (!player.Motor.Grounded) airborne++;
            }
            Assert.That(topY - player.transform.position.y, Is.GreaterThan(1.5f));
            Assert.That(airborne, Is.LessThanOrEqualTo(2));
            Debug.Log("[PLAYER-SURFACE] ramp30 downAirborneFrames=" + airborne + " restDrift=" + restDrift);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SixtyDegreeFaceCannotBeClimbedByHoldingForward()
        {
            var ramp = Box("TooSteep60", new Vector3(0, 3, 0), new Vector3(8, .25f, 8));
            ramp.transform.rotation = Quaternion.Euler(-60, 0, 0);
            Physics.SyncTransforms();
            player.Teleport(Origin + new Vector3(0, 0, -4), Quaternion.identity);
            float peak = 0;
            for (int i = 0; i < 300; i++)
            {
                player.Step(Vector2.up, 1f / 60);
                peak = Mathf.Max(peak, player.transform.position.y);
                if (player.Motor.Grounded)
                    Assert.That(Vector3.Angle(player.Motor.GroundNormal, Vector3.up), Is.LessThanOrEqualTo(settings.SlopeLimit + .1f));
            }
            Assert.That(peak, Is.LessThan(.6f), "Held input must not turn stepOffset into a ladder on an unwalkable face.");
            Assert.That(player.transform.position.z - Origin.z, Is.LessThan(-1));
            Debug.Log("[PLAYER-SURFACE] steep60 peak=" + peak + " stopZ=" + (player.transform.position.z - Origin.z));
            yield return null;
        }

        [UnityTest]
        public IEnumerator WalkingOffALedgeFallsInsteadOfSnappingToTheFloorBelow()
        {
            Box("Ledge", new Vector3(0, 1, 0), new Vector3(8, 2, 4));
            Physics.SyncTransforms();
            player.Teleport(Origin + Vector3.up * 2.04f, Quaternion.identity);
            int airborne = 0;
            float maximumDrop = 0;
            for (int i = 0; i < 180; i++)
            {
                float previousY = player.transform.position.y;
                player.Step(Vector2.up, 1f / 60);
                maximumDrop = Mathf.Max(maximumDrop, previousY - player.transform.position.y);
                if (!player.Motor.Grounded) airborne++;
            }
            Assert.That(airborne, Is.GreaterThan(12));
            Assert.That(maximumDrop, Is.LessThan(.19f));
            Assert.That(player.Motor.Grounded, Is.True);
            Assert.That(player.transform.position.y, Is.InRange(-.02f, .07f));
            Debug.Log("[PLAYER-SURFACE] ledgeAirborneFrames=" + airborne + " maxDropPerStep=" + maximumDrop);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DiagonalInputSlidesAlongAWallWithoutPassingThroughIt()
        {
            Box("SlideWall", new Vector3(1.8f, 1.5f, 0), new Vector3(.4f, 3, 30));
            Physics.SyncTransforms();
            player.Teleport(Origin + Vector3.back * 4, Quaternion.identity);
            Advance(Vector2.one, 120);
            Assert.That(player.transform.position.x - Origin.x, Is.LessThan(1.3f));
            Assert.That(player.transform.position.z - (Origin.z - 4), Is.GreaterThan(4));
            Assert.That(player.Motor.Grounded, Is.True);
            Assert.That((player.Motor.Collisions & CollisionFlags.Sides) != 0, Is.True);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (player != null) player.enabled = false;
            foreach (var fixture in fixtures) if (fixture != null) Object.Destroy(fixture);
            fixtures.Clear();
            if (settings != null) Object.Destroy(settings);
            yield return null;
        }
    }
}
#endif
