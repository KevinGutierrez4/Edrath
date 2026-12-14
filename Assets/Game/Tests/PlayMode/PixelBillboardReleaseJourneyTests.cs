#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.InputSystem;
using Edrath.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class PixelBillboardReleaseJourneyTests
    {
        private ProtagonistController actor;
        private PixelMotionAvatar avatar;
        private ThirdPersonCameraRig rig;
        private GameplayInputReader reader;
        private Keyboard keyboard;
        private InputFocusTestScope focus;
        private string directory;
        private float sampleTime;
        private StringBuilder trace;

        [UnitySetUp] public IEnumerator SetUp()
        {
            focus = new InputFocusTestScope();
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/PrototypeRoom.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            PreviousCameraRegression.Select();
            actor = Object.FindFirstObjectByType<ProtagonistController>();
            avatar = actor.GetComponent<PixelMotionAvatar>(); rig = Object.FindFirstObjectByType<ThirdPersonCameraRig>();
            reader = Object.FindFirstObjectByType<GameplayInputReader>();
            EventSystem.current.GetComponent<InputSystemUIInputModule>().enabled = false;
            keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
            reader.Initialize(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),
                actor.transform, rig.Output, new InputDevice[] { keyboard });
            actor.enabled = false; rig.enabled = false; avatar.enabled = false;
            directory = Path.GetFullPath("Docs/Verification/Phase2Billboard/release-" + System.DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff"));
            Directory.CreateDirectory(directory);
            trace = new StringBuilder("case,tick,inputX,inputY,desiredX,desiredZ,positionX,positionZ,yaw,cameraYaw,gait,view,phase\n");
            sampleTime = Time.unscaledTime;
        }
        private void Queue(params Key[] keys)
        {
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            UnityEngine.InputSystem.InputSystem.Update();
        }
        private void Tick(string label, int tick)
        {
            sampleTime += .02f; reader.Sample(sampleTime); actor.Step(reader.Frame.Move, .02f); rig.Step(.02f); avatar.Present(.02f);
            var p = actor.transform.position; var d = actor.DesiredDirection; var m = reader.Frame.Move;
            trace.AppendLine(System.FormattableString.Invariant($"{label},{tick},{m.x},{m.y},{d.x},{d.z},{p.x},{p.z},{actor.transform.eulerAngles.y},{rig.Output.transform.eulerAngles.y},{avatar.Gait},{avatar.DirectionIndex},{avatar.Phase}"));
        }
        [UnityTest] public IEnumerator SimultaneousAndOneTickStaggeredDiagonalReleasesDoNotTurnTheActor()
        {
            var origin = actor.transform.position;
            var drifts = new List<float>();
            foreach (string release in new[] { "together", "W-first", "D-first" })
            {
                Queue(); reader.Sample(sampleTime); actor.Teleport(origin, Quaternion.identity); rig.SnapToTarget();
                Queue(Key.W, Key.D);
                for (int tick = 0; tick < 25; tick++) Tick(release, tick);
                var heading = actor.transform.rotation; var position = actor.transform.position;
                if (release != "together") { Queue(release == "W-first" ? Key.D : Key.W); Tick(release, 25); }
                Queue();
                float maximumTurn = 0;
                for (int tick = 26; tick < 66; tick++)
                {
                    Tick(release, tick); maximumTurn = Mathf.Max(maximumTurn, Quaternion.Angle(heading, actor.transform.rotation));
                }
                drifts.Add(maximumTurn);
                Debug.Log($"[BILLBOARD-RELEASE] order={release} yawDrift={maximumTurn:F4} stopDistance={Vector3.Distance(position, actor.transform.position):F4} gait={avatar.Gait}");
                Assert.That(reader.Frame.Move, Is.EqualTo(Vector2.zero));
                Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Idle));
                Assert.That(Vector3.Distance(position, actor.transform.position), Is.LessThan(.6f));
            }
            File.WriteAllText(Path.Combine(directory, "diagonal-release.csv"), trace.ToString());
            File.WriteAllText(Path.Combine(directory, "yaw-drifts.txt"), string.Join(",", drifts));
            Assert.That(drifts, Has.All.LessThan(1f), "One residual cardinal keyboard sample while releasing a diagonal must not steer the actor.");
            yield return null;
        }
        [UnityTest] public IEnumerator HoldingTheRemainingKeyStillAllowsAnIntentionalCardinalTurn()
        {
            var origin = new Vector3(1000, 0, 1000);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "TEST_TransientIntentionalTurnFloor";
            floor.transform.position = origin - Vector3.up * .1f;
            floor.transform.localScale = new Vector3(20, .2f, 20);
            Physics.SyncTransforms();
            actor.Teleport(origin, Quaternion.identity); rig.SnapToTarget();
            Queue(Key.W, Key.D); for (int i = 0; i < 25; i++) Tick("intentional-turn", i);
            Queue(Key.D); for (int i = 25; i < 40; i++) Tick("intentional-turn", i);
            Assert.That(reader.Frame.Move, Is.EqualTo(Vector2.right));
            Assert.That(Vector3.Angle(actor.transform.forward, Vector3.right), Is.LessThan(.1f));
            Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Run));
            File.WriteAllText(Path.Combine(directory, "intentional-cardinal.csv"), trace.ToString());
            Object.Destroy(floor);
            yield return null;
        }

        [UnityTest] public IEnumerator PressingANewDirectionKeyDoesNotWaitForTheReleaseWindow()
        {
            Queue(Key.W, Key.A); for (int i = 0; i < 25; i++) Tick("new-key", i);
            Queue(Key.LeftArrow); Tick("new-key", 25);
            Assert.That(reader.Frame.Move, Is.EqualTo(Vector2.left), "A fresh key press must bypass release coalescing.");
            File.WriteAllText(Path.Combine(directory, "new-direction-key.csv"), trace.ToString());
            yield return null;
        }

        [UnityTest] public IEnumerator LiveKeyboardDiagonalStopKeepsHeadingAndSettlesWithCinemachine()
        {
            actor.Teleport(actor.transform.position, Quaternion.identity); rig.SnapToTarget();
            actor.enabled = rig.enabled = avatar.enabled = true;
            int startFrame = Time.frameCount;
            Queue(Key.W, Key.D);
            float end = Time.realtimeSinceStartup + .55f;
            while (Time.realtimeSinceStartup < end) yield return new WaitForEndOfFrame();
            Assert.That(Time.frameCount - startFrame, Is.GreaterThan(3), "The actual player loop must advance.");
            Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Run));
            var heading = actor.transform.rotation; var position = actor.transform.position;
            SaveScreen("held-W-D");
            Queue();
            float maximumTurn = 0;
            end = Time.realtimeSinceStartup + 1;
            while (Time.realtimeSinceStartup < end)
            {
                yield return new WaitForEndOfFrame();
                maximumTurn = Mathf.Max(maximumTurn, Quaternion.Angle(heading, actor.transform.rotation));
                var p = actor.transform.position;
                trace.AppendLine(System.FormattableString.Invariant($"live-release,{Time.frameCount},{reader.Frame.Move.x},{reader.Frame.Move.y},{actor.DesiredDirection.x},{actor.DesiredDirection.z},{p.x},{p.z},{actor.transform.eulerAngles.y},{rig.Output.transform.eulerAngles.y},{avatar.Gait},{avatar.DirectionIndex},{avatar.Phase}"));
            }
            SaveScreen("stopped-W-D");
            File.WriteAllText(Path.Combine(directory, "live-diagonal-release.csv"), trace.ToString());
            Debug.Log($"[BILLBOARD-LIVE-RELEASE] frames={Time.frameCount-startFrame} turn={maximumTurn:F4} stopDistance={Vector3.Distance(position,actor.transform.position):F4} view={avatar.DirectionIndex}");
            Assert.That(maximumTurn, Is.LessThan(.1f));
            Assert.That(Vector3.Distance(position, actor.transform.position), Is.LessThan(.6f));
            Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Idle));
            Assert.That(avatar.DirectionIndex, Is.EqualTo(4), "After Cinemachine settles behind the actor the view must be Back.");
            var settled = actor.transform.position;
            yield return new WaitForEndOfFrame(); yield return new WaitForEndOfFrame();
            Assert.That(Vector3.Distance(settled, actor.transform.position), Is.LessThan(.002f));
        }
        private void SaveScreen(string name)
        {
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
        [UnityTearDown] public IEnumerator TearDown()
        {
            if (keyboard != null && keyboard.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
            focus?.Dispose(); yield return null;
        }
    }
}
#endif
