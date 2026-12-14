#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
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
    public sealed class PixelArtProbeJourneyTests
    {
        private PixelArtProbeAvatar avatar;
        private ThirdPersonCameraRig rig;
        private InputFocusTestScope inputScope;
        private Keyboard keyboard;
        private Gamepad gamepad;
        private string evidence;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            inputScope = new InputFocusTestScope();
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/ArtTests/Phase2PixelArtProbe.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            avatar = UnityEngine.Object.FindFirstObjectByType<PixelArtProbeAvatar>();
            rig = UnityEngine.Object.FindFirstObjectByType<ThirdPersonCameraRig>();
            Assert.That(avatar, Is.Not.Null);
            keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
            gamepad = UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();
            var reader = UnityEngine.Object.FindFirstObjectByType<GameplayInputReader>();
            reader.Initialize(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),
                avatar.Actor.transform, rig.Output, new InputDevice[] { keyboard, gamepad });
            EventSystem.current.GetComponent<InputSystemUIInputModule>().enabled = false;
            evidence = Path.GetFullPath("Docs/Verification/Phase2PixelArt/captures-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff"));
            Directory.CreateDirectory(evidence);
        }

        [UnityTest]
        public IEnumerator DirectionSelectionLeavesActorAndCameraOwnershipIntact()
        {
            avatar.Actor.enabled = false; rig.enabled = false;
            Vector3 actorPosition = avatar.Actor.transform.position;
            Quaternion actorRotation = avatar.Actor.transform.rotation;
            for (int index = 0; index < 8; index++)
            {
                float radians = index * 45 * Mathf.Deg2Rad;
                rig.Output.transform.position = actorPosition + new Vector3(Mathf.Sin(radians) * 6, 2.8f, Mathf.Cos(radians) * 6);
                rig.Output.transform.LookAt(actorPosition + Vector3.up * 1.2f);
                var viewPosition = rig.Output.transform.position; var viewRotation = rig.Output.transform.rotation;
                avatar.ApplyPresentation();
                Assert.That(avatar.DirectionIndex, Is.EqualTo(index));
                Assert.That(avatar.Actor.transform.position, Is.EqualTo(actorPosition));
                Assert.That(Quaternion.Angle(avatar.Actor.transform.rotation, actorRotation), Is.LessThan(.001f));
                Assert.That(rig.Output.transform.position, Is.EqualTo(viewPosition));
                Assert.That(Quaternion.Angle(rig.Output.transform.rotation, viewRotation), Is.LessThan(.001f));
                Assert.That(Vector3.Angle(avatar.Portrait.transform.up, Vector3.up), Is.LessThan(.001f));
                yield return Capture("view-" + index, 960, 540);
            }
        }

        [UnityTest]
        public IEnumerator ExistingKeyboardGamepadAndRearCameraFrameTheSpriteAtFourAspects()
        {
            var actor = avatar.Actor;
            var initial = actor.transform.position;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return RunFor(.45f);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return RunFor(.3f);
            Assert.That(Vector3.Distance(initial, actor.transform.position), Is.GreaterThan(.7f));
            var beforePad = actor.transform.position;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(gamepad, new GamepadState { leftStick = new Vector2(.3f, .8f) });
            yield return RunFor(.45f);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return RunFor(.4f);
            Assert.That(Vector3.Distance(beforePad, actor.transform.position), Is.GreaterThan(.4f));
            Assert.That(actor.Motor.Grounded, Is.True);
            yield return new WaitForEndOfFrame();
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(evidence, "game-view.png"), shot.EncodeToPNG()); UnityEngine.Object.Destroy(shot);
            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 960), new Vector2Int(2560, 1080), new Vector2Int(900, 1600) })
            {
                rig.Output.aspect = (float)size.x / size.y; rig.SnapToTarget(); avatar.ApplyPresentation();
                foreach (float y in new[] { .05f, actor.Settings.Height })
                {
                    var p = rig.Output.WorldToViewportPoint(actor.transform.position + Vector3.up * y);
                    Assert.That(p.z, Is.GreaterThan(0)); Assert.That(p.x, Is.InRange(.05f, .95f)); Assert.That(p.y, Is.InRange(.03f, .97f));
                }
                yield return Capture("aspect-" + size.x + "x" + size.y, size.x, size.y);
            }
            Debug.Log("[PIXEL-PROBE] keyboard/gamepad moved existing motor; aspects=4; staticViews=8; animation=false");
        }

        private IEnumerator RunFor(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return new WaitForEndOfFrame();
        }

        private IEnumerator Capture(string name, int width, int height)
        {
            float deadline = Time.realtimeSinceStartup + 40;
            while (ShaderUtil.anythingCompiling) { Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline)); yield return null; }
            var camera = rig.Output;
            var previous = camera.targetTexture; var active = RenderTexture.active; float aspect = camera.aspect;
            var rt = new RenderTexture(width, height, 24) { antiAliasing = 1 };
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.aspect = (float)width / height; camera.targetTexture = rt;
                avatar.ApplyPresentation(); camera.Render(); RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                string path = Path.Combine(evidence, name + ".png"); File.WriteAllBytes(path, image.EncodeToPNG());
                Assert.That(new FileInfo(path).Length, Is.GreaterThan(10000));
                File.WriteAllText(Path.Combine(evidence, name + ".json"), JsonUtility.ToJson(new Shot {
                    name = name, width = width, height = height, frame = Time.frameCount, direction = avatar.DirectionIndex,
                    actor = avatar.Actor.transform.position, camera = camera.transform.position }, true));
                Debug.Log("[PIXEL-SHOT] " + path);
            }
            finally { camera.targetTexture = previous; camera.aspect = aspect; RenderTexture.active = active;
                rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(image); }
        }

        [Serializable] private sealed class Shot { public string name; public int width, height, frame, direction; public Vector3 actor, camera; }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (keyboard != null && keyboard.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
            if (gamepad != null && gamepad.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(gamepad);
            inputScope?.Dispose(); inputScope = null;
            yield return null;
        }
    }
}
#endif
