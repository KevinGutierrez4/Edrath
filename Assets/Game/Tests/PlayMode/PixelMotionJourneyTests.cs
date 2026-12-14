#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.InputSystem;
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
    public sealed class PixelMotionJourneyTests
    {
        private PixelMotionAvatar avatar;
        private ThirdPersonCameraRig rig;
        private IntegerPixelPresentation presentation;
        private PixelContactShadow shadow;
        private InputFocusTestScope focus;
        private Keyboard keyboard;
        private Gamepad pad;
        private Mouse mouse;
        private string evidence;

        [UnitySetUp] public IEnumerator SetUp()
        {
            focus = new InputFocusTestScope();
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/ArtTests/Phase2PixelMotionProbe.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            avatar = UnityEngine.Object.FindFirstObjectByType<PixelMotionAvatar>();
            rig = UnityEngine.Object.FindFirstObjectByType<ThirdPersonCameraRig>(); presentation = rig.Output.GetComponent<IntegerPixelPresentation>();
            shadow = UnityEngine.Object.FindFirstObjectByType<PixelContactShadow>();
            keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>(); pad = UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>(); mouse = UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
            UnityEngine.Object.FindFirstObjectByType<GameplayInputReader>().Initialize(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),
                avatar.Actor.transform, rig.Output, new InputDevice[] { keyboard, pad, mouse });
            EventSystem.current.GetComponent<InputSystemUIInputModule>().enabled = false;
            evidence = Path.GetFullPath("Docs/Verification/Phase2PixelMotion/captures-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff")); Directory.CreateDirectory(evidence);
            float deadline = Time.realtimeSinceStartup + 40;
            while (ShaderUtil.anythingCompiling) { Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline)); yield return null; }
        }

        [UnityTest] public IEnumerator ActualMotorDrivesIdleWalkRunAndStopsAgainstObstacle()
        {
            var actor = avatar.Actor; actor.Teleport(new Vector3(0, .02f, 0), Quaternion.identity); rig.SnapToTarget();
            yield return RunFor(.2f); Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Idle));
            int idle = avatar.FrameIndex; var start = actor.transform.position;
            yield return RunFor(.3f); Assert.That(avatar.FrameIndex, Is.Not.EqualTo(idle));
            Assert.That(Vector3.Distance(start, actor.transform.position), Is.LessThan(.03f));
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0, .5f) });
            yield return RunFor(.4f); Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Walk));
            Assert.That(avatar.ActualSpeed, Is.InRange(.2f, 2.7f)); yield return Capture("walking-gamepad", true);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState()); yield return RunFor(.3f);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); yield return RunFor(.4f);
            Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Run)); Assert.That(avatar.ActualSpeed, Is.EqualTo(actor.Settings.MoveSpeed).Within(.1f));
            yield return Capture("running-keyboard", true);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return RunFor(.4f);
            Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Idle));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "TEST_TransientWall";
            wall.transform.position = actor.transform.position + actor.transform.forward * 1.3f + Vector3.up; wall.transform.localScale = new Vector3(5, 3, .3f);
            wall.transform.rotation = actor.transform.rotation; Physics.SyncTransforms();
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); yield return RunFor(.9f);
            Assert.That((actor.Motor.Collisions & CollisionFlags.Sides) != 0, Is.True);
            Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Idle), "Held input must not animate locomotion through a wall.");
            Assert.That(actor.Motor.Grounded, Is.True); Assert.That(shadow.HasSurface, Is.True); yield return Capture("blocked-idle-shadow", true);
            UnityEngine.Object.Destroy(wall);
        }

        [UnityTest] public IEnumerator EveryGaitAndDirectionAnimatesWithStablePhaseWithoutWritingActorOrCamera()
        {
            avatar.Actor.enabled = false; rig.enabled = false; avatar.enabled = false;
            var start = avatar.Actor.transform.position; var facing = avatar.Actor.transform.rotation;
            foreach (PixelGait gait in Enum.GetValues(typeof(PixelGait)))
            {
                if (gait != PixelGait.Idle) avatar.Actor.Motor.Move(Vector3.forward * (gait == PixelGait.Walk ? 1.5f : 4), 0, Vector3.forward, 540, .02f);
                start = avatar.Actor.transform.position; facing = avatar.Actor.transform.rotation;
                float phase = avatar.Phase;
                for (int d = 0; d < 8; d++)
                {
                    float angle = -d * 45 * Mathf.Deg2Rad;
                    rig.Output.transform.position = start + new Vector3(Mathf.Sin(angle) * 6, 2.8f, Mathf.Cos(angle) * 6);
                    rig.Output.transform.LookAt(start + Vector3.up * 1.2f); var cameraPosition = rig.Output.transform.position;
                    avatar.Present(0); Assert.That(avatar.Gait, Is.EqualTo(gait)); Assert.That(avatar.DirectionIndex, Is.EqualTo(d));
                    if (d > 0) Assert.That(avatar.Phase, Is.EqualTo(phase).Within(.0001f));
                    phase = avatar.Phase;
                    for (int frame = 0; frame < 8; frame++)
                    {
                        // Exercise the real animator's sprite curves at every frame, including wrap.
                        avatar.Animator.Play(Animator.StringToHash("Base Layer." + PixelMotionSet.State(gait, d)), 0, (frame + .2f) / 8);
                        avatar.Animator.Update(0);
                        var state = avatar.Animator.GetCurrentAnimatorStateInfo(0);
                        Debug.Log("[MOTION-CURVE] " + gait + " dir=" + d + " frame=" + frame + " sprite=" + avatar.Portrait.sprite.name + " length=" + state.length + " phase=" + state.normalizedTime);
                        Assert.That(avatar.Portrait.sprite, Is.EqualTo(avatar.Motion.Frame(gait, d, frame)));
                        if (gait == PixelGait.Run && d == 4) yield return Capture("unity-run-back-frame-" + frame, false, false);
                    }
                    Assert.That(avatar.Actor.transform.position, Is.EqualTo(start)); Assert.That(avatar.Actor.transform.rotation, Is.EqualTo(facing));
                    Assert.That(rig.Output.transform.position, Is.EqualTo(cameraPosition));
                    avatar.Present(0); yield return Capture(gait + "-direction-" + d, false);
                    // Advance a deterministic clock only after each phase-preservation assertion.
                    avatar.Present(.07f); phase = avatar.Phase;
                }
            }
        }

        [UnityTest] public IEnumerator ShadowUsesSupportSurfaceFadesWithHeightAndHasNoPhysicsOwnership()
        {
            avatar.Actor.enabled = false; rig.enabled = false;
            avatar.Actor.Teleport(new Vector3(0, .02f, 0), Quaternion.identity); Physics.SyncTransforms(); shadow.Refresh();
            Assert.That(shadow.HasSurface, Is.True); Assert.That(Vector3.Angle(shadow.SurfaceNormal, Vector3.up), Is.LessThan(1));
            Assert.That(shadow.GetComponent<Collider>(), Is.Null);
            var block = new MaterialPropertyBlock(); shadow.Surface.GetPropertyBlock(block); float grounded = block.GetColor("_Color").a;
            avatar.Actor.Teleport(new Vector3(0, .9f, 0), Quaternion.identity); Physics.SyncTransforms(); shadow.Refresh();
            shadow.Surface.GetPropertyBlock(block); Assert.That(block.GetColor("_Color").a, Is.LessThan(grounded));
            avatar.Actor.Teleport(new Vector3(0, 4, 0), Quaternion.identity); Physics.SyncTransforms(); shadow.Refresh();
            Assert.That(shadow.HasSurface, Is.False); Assert.That(shadow.Surface.enabled, Is.False);
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube); ramp.transform.SetPositionAndRotation(new Vector3(40, 0, 40), Quaternion.Euler(0, 0, 20)); ramp.transform.localScale = new Vector3(5, .2f, 5);
            avatar.Actor.Teleport(new Vector3(40, .4f, 40), Quaternion.identity); Physics.SyncTransforms(); shadow.Refresh();
            Assert.That(shadow.HasSurface, Is.True); Assert.That(Vector3.Angle(shadow.SurfaceNormal, Vector3.up), Is.EqualTo(20).Within(1));
            Assert.That(Vector3.Angle(shadow.Surface.transform.forward, shadow.SurfaceNormal), Is.LessThan(.01f));
            UnityEngine.Object.Destroy(ramp); yield return null;
        }

        [UnityTest] public IEnumerator RearCameraPixelGridAndPointerProjectionRemainStableDuringTurns()
        {
            avatar.Actor.Teleport(new Vector3(0, .02f, 0), Quaternion.identity); rig.SnapToTarget();
            foreach (var key in new[] { Key.W, Key.D, Key.S, Key.A })
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return RunFor(.2f);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return RunFor(.6f);
                Assert.That(Vector3.Distance(rig.Output.transform.position, avatar.Actor.CameraReference.position), Is.InRange(1, 10));
                Assert.That(avatar.LogicalPixelsPerTexel, Is.GreaterThanOrEqualTo(1));
                var projected = rig.Output.WorldToScreenPoint(avatar.Portrait.transform.position);
                Assert.That(projected.x, Is.EqualTo(Mathf.Round(projected.x)).Within(.002f));
                Assert.That(projected.y, Is.EqualTo(Mathf.Round(projected.y)).Within(.002f));
                var towardCamera = Vector3.ProjectOnPlane(rig.Output.transform.position - avatar.Portrait.transform.position, Vector3.up).normalized;
                Assert.That(Vector3.Dot(-avatar.Portrait.transform.forward, towardCamera), Is.GreaterThan(.999f));
                Assert.That(Vector3.Dot(avatar.Portrait.transform.up, Vector3.up), Is.GreaterThan(.999f));
            }
            yield return RunFor(1);
            Assert.That(Vector3.Dot(Vector3.ProjectOnPlane(avatar.Actor.transform.position - rig.Output.transform.position, Vector3.up).normalized, avatar.Actor.transform.forward), Is.GreaterThan(.8f));
            var desired = avatar.Actor.transform.position + avatar.Actor.transform.forward * 2 + avatar.Actor.transform.right;
            var pixel = rig.Output.WorldToScreenPoint(desired);
            var physical = new Vector2(presentation.Viewport.x + pixel.x * presentation.IntegerScale, presentation.Viewport.y + pixel.y * presentation.IntegerScale);
            Assert.That(AimProjector.TryPointerDirection(rig.Output, physical, avatar.Actor.transform.position, out var actual), Is.True);
            Assert.That(Vector3.Angle(actual, (desired - avatar.Actor.transform.position).normalized), Is.LessThan(.05f));
            Assert.That(presentation.TryScreenToCamera(new Vector2(-1, -1), out _), Is.False);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = physical }); yield return null;
            Assert.That(Vector3.Angle(UnityEngine.Object.FindFirstObjectByType<GameplayInputReader>().Frame.Aim, actual), Is.LessThan(.1f));
            yield return Capture("rear-camera-contact-pixel-grid", true);
            // Verify the actual overlay reproduces each logical pixel as a constant NxN block.
            var other = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).Where(c => c != presentation.PresentationCanvas && c.enabled).ToArray();
            foreach (var c in other) c.enabled = false;
            yield return new WaitForEndOfFrame();
            var screen = ScreenCapture.CaptureScreenshotAsTexture(); var rgba = screen.GetPixels32(); var rect = presentation.Viewport; int scale = presentation.IntegerScale;
            int unequal = 0;
            for (int y = rect.yMin; y < rect.yMax; y += scale) for (int x = rect.xMin; x < rect.xMax; x += scale)
            { var p = rgba[y * screen.width + x]; for (int yy = 0; yy < scale; yy++) for (int xx = 0; xx < scale; xx++) if (!rgba[(y + yy) * screen.width + x + xx].Equals(p)) unequal++; }
            File.WriteAllBytes(Path.Combine(evidence, "actual-screen-world-integer.png"), screen.EncodeToPNG());
            File.WriteAllText(Path.Combine(evidence, "pixel-grid.json"), JsonUtility.ToJson(new GridEvidence { width = screen.width, height = screen.height, scale = scale, unequalPixels = unequal, logicalWidth = presentation.Buffer.width, logicalHeight = presentation.Buffer.height }, true));
            UnityEngine.Object.Destroy(screen); foreach (var c in other) c.enabled = true;
            Assert.That(unequal, Is.EqualTo(0), "Actual composed world image contains uneven blocks.");
        }

        [UnityTest] public IEnumerator ActualGameViewAtFourResolutionsHasUniformPixelsAndVisibleRearSprite()
        {
            // APIs were inspected in this Editor version; restore the user's selected size and remove our temporary entries.
            var assembly = typeof(UnityEditor.Editor).Assembly;
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var sizes = sizesType.BaseType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var group = sizesType.GetProperty("currentGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sizes);
            var groupType = group.GetType();
            int builtin = (int)groupType.GetMethod("GetBuiltinCount").Invoke(group, null);
            int custom = (int)groupType.GetMethod("GetCustomCount").Invoke(group, null);
            var viewType = assembly.GetType("UnityEditor.GameView"); var window = EditorWindow.GetWindow(viewType);
            var selection = viewType.GetProperty("selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            int original = (int)selection.GetValue(window); int added = 0;
            var sizeType = assembly.GetType("UnityEditor.GameViewSize"); var modeType = assembly.GetType("UnityEditor.GameViewSizeType");
            var other = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).Where(c => c != presentation.PresentationCanvas && c.enabled).ToArray();
            try
            {
                foreach (var c in other) c.enabled = false;
                foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 960), new Vector2Int(2560, 1080), new Vector2Int(900, 1600) })
                {
                    var entry = Activator.CreateInstance(sizeType, new object[] { Enum.Parse(modeType, "FixedResolution"), size.x, size.y, "Edrath temporary pixel verification" });
                    groupType.GetMethod("AddCustomSize").Invoke(group, new[] { entry });
                    selection.SetValue(window, builtin + custom + added); added++; window.Repaint();
                    float deadline = Time.realtimeSinceStartup + 15;
                    while (Screen.width != size.x || Screen.height != size.y) { Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "GameView did not resize."); yield return null; }
                    yield return null; rig.SnapToTarget(); avatar.Present(0); yield return new WaitForEndOfFrame();
                    var layout = IntegerPixelPresentation.CalculateLayout(size.x, size.y);
                    Assert.That(presentation.IntegerScale, Is.EqualTo(layout.Scale));
                    Assert.That(presentation.Buffer.width, Is.EqualTo(layout.Width)); Assert.That(presentation.Buffer.height, Is.EqualTo(layout.Height));
                    foreach (float y in new[] { 20f, 154f })
                    {
                        var p = rig.Output.WorldToViewportPoint(avatar.Portrait.transform.TransformPoint(new Vector3(0, (y - 20) / 64, 0)));
                        Assert.That(p.z, Is.GreaterThan(0)); Assert.That(p.x, Is.InRange(.01f, .99f)); Assert.That(p.y, Is.InRange(.01f, .99f));
                    }
                    var screen = ScreenCapture.CaptureScreenshotAsTexture(); var pixels = screen.GetPixels32(); int unequal = 0;
                    var rect = presentation.Viewport; int scale = presentation.IntegerScale;
                    for (int y = rect.yMin; y < rect.yMax; y += scale) for (int x = rect.xMin; x < rect.xMax; x += scale)
                    { var p = pixels[y * screen.width + x]; for (int yy = 0; yy < scale; yy++) for (int xx = 0; xx < scale; xx++) if (!pixels[(y + yy) * screen.width + x + xx].Equals(p)) unequal++; }
                    File.WriteAllBytes(Path.Combine(evidence, "actual-aspect-" + size.x + "x" + size.y + ".png"), screen.EncodeToPNG());
                    File.WriteAllText(Path.Combine(evidence, "actual-aspect-" + size.x + "x" + size.y + ".json"), JsonUtility.ToJson(new GridEvidence { width = screen.width, height = screen.height, scale = scale, unequalPixels = unequal, logicalWidth = presentation.Buffer.width, logicalHeight = presentation.Buffer.height }, true));
                    UnityEngine.Object.Destroy(screen); Assert.That(unequal, Is.EqualTo(0), "Nonuniform world pixels at " + size);
                    Assert.That(avatar.DirectionIndex, Is.EqualTo(4), "Resting rear camera should show the back.");
                }
            }
            finally
            {
                selection.SetValue(window, original);
                for (int i = added - 1; i >= 0; i--) groupType.GetMethod("RemoveCustomSize").Invoke(group, new object[] { builtin + custom + i });
                foreach (var c in other) if (c != null) c.enabled = true;
                window.Repaint();
            }
        }

        private IEnumerator RunFor(float seconds) { float end = Time.realtimeSinceStartup + seconds; while (Time.realtimeSinceStartup < end) yield return new WaitForEndOfFrame(); }
        private IEnumerator Capture(string name, bool screen, bool present = true)
        {
            if (present) avatar.Present(0); yield return new WaitForEndOfFrame();
            Texture2D image;
            if (screen) image = ScreenCapture.CaptureScreenshotAsTexture();
            else
            {
                var active = RenderTexture.active; RenderTexture.active = presentation.Buffer;
                image = new Texture2D(presentation.Buffer.width, presentation.Buffer.height, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0); image.Apply(); RenderTexture.active = active;
            }
            File.WriteAllBytes(Path.Combine(evidence, name + ".png"), image.EncodeToPNG()); UnityEngine.Object.Destroy(image);
        }
        [Serializable] private sealed class GridEvidence { public int width, height, scale, unequalPixels, logicalWidth, logicalHeight; }
        [UnityTearDown] public IEnumerator TearDown()
        {
            foreach (var device in new InputDevice[] { keyboard, pad, mouse }) if (device != null && device.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(device);
            focus?.Dispose(); focus = null; yield return null;
        }
    }
}
#endif
