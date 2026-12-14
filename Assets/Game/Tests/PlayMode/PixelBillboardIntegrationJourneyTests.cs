#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class PixelBillboardIntegrationJourneyTests
    {
        private ProtagonistController actor;
        private PixelMotionAvatar avatar;
        private ThirdPersonCameraRig rig;
        private Camera output;
        private string evidence;

        [UnitySetUp]
        public IEnumerator LoadPrototypeRoom()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/PrototypeRoom.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            PreviousCameraRegression.Select();
            actor = Object.FindAnyObjectByType<ProtagonistController>();
            avatar = actor.GetComponent<PixelMotionAvatar>();
            rig = Object.FindAnyObjectByType<ThirdPersonCameraRig>();
            output = rig.Output;
            Assert.That(avatar, Is.Not.Null);
            Assert.That(avatar.Portrait.sharedMaterial.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
            Assert.That(avatar.Motion.Frames.Length, Is.EqualTo(192));
            evidence = Path.GetFullPath("Docs/Verification/Phase2Billboard/captures-" + System.DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff"));
            Directory.CreateDirectory(evidence);
            float deadline = Time.realtimeSinceStartup + 60;
            while (ShaderUtil.anythingCompiling) { Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline)); yield return null; }
        }

        [UnityTest]
        public IEnumerator AllEightViewsRemainUprightAndCameraFacing()
        {
            actor.Teleport(actor.transform.position, Quaternion.identity);
            avatar.BindView(output);
            int[] visited = new int[8];
            for (int direction = 0; direction < 8; direction++)
            {
                float viewAngle = -direction * 45f;
                var towardCamera = Quaternion.AngleAxis(viewAngle, Vector3.up) * actor.transform.forward;
                output.transform.position = actor.transform.position + towardCamera * 7 + Vector3.up * 2.4f;
                output.transform.LookAt(actor.transform.position + Vector3.up);
                avatar.Present(0);
                visited[avatar.DirectionIndex]++;
                var horizontalToCamera = Vector3.ProjectOnPlane(output.transform.position - avatar.Portrait.transform.position, Vector3.up).normalized;
                Assert.That(Vector3.Dot(-avatar.Portrait.transform.forward, horizontalToCamera), Is.GreaterThan(.999f));
                Assert.That(Vector3.Dot(avatar.Portrait.transform.up, Vector3.up), Is.GreaterThan(.999f));
                Assert.That(avatar.Animator.GetCurrentAnimatorStateInfo(0).shortNameHash,
                    Is.EqualTo(Animator.StringToHash(PixelMotionSet.State(PixelGait.Idle, direction))));
            }
            Assert.That(visited.All(count => count == 1), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator WorldHeadingMatchesTheArtworkFacingOnScreen()
        {
            actor.enabled = rig.enabled = avatar.enabled = false;
            var origin = actor.transform.position;
            output.transform.position = origin + new Vector3(0, 2.4f, -7);
            output.transform.LookAt(origin + Vector3.up);
            // The existing Left/Right artwork names describe the direction on screen.
            // A rear camera must show Right when the actor travels along screen-right.
            int[] expected = { 4, 5, 6, 7, 0, 1, 2, 3 };
            for (int heading = 0; heading < 8; heading++)
            {
                actor.Teleport(origin, Quaternion.Euler(0, heading * 45, 0));
                avatar.Present(0);
                var foot = output.WorldToScreenPoint(origin);
                var ahead = output.WorldToScreenPoint(origin + actor.transform.forward * .5f);
                if (heading == 2) Assert.That(ahead.x - foot.x, Is.GreaterThan(1), "Right artwork must face screen-right.");
                if (heading == 6) Assert.That(ahead.x - foot.x, Is.LessThan(-1), "Left artwork must face screen-left.");
                Assert.That(avatar.DirectionIndex, Is.EqualTo(expected[heading]), "World heading " + heading * 45);
                Assert.That(avatar.Portrait.sprite.name, Does.StartWith("Idle_" + PixelMotionSet.Views[expected[heading]] + "_"));
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator AllEightViewsRemainCorrectForIdleWalkAndRun()
        {
            actor.enabled = rig.enabled = avatar.enabled = false;
            var start = new Vector3(1000, 0, 1000);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "TEST_TransientEightViewStage";
            floor.transform.position = start - Vector3.up * .1f;
            floor.transform.localScale = new Vector3(30, .2f, 30);
            floor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Environment/Phase1_Floor.mat");
            Physics.SyncTransforms();
            var originalRotation = actor.transform.rotation;
            var gaits = new[]
            {
                new { Gait = PixelGait.Idle, Input = Vector2.zero },
                new { Gait = PixelGait.Walk, Input = new Vector2(0, .5f) },
                new { Gait = PixelGait.Run, Input = Vector2.up }
            };

            foreach (var gait in gaits)
            {
                actor.Teleport(start, originalRotation);
                for (int i = 0; i < 20; i++) actor.Step(gait.Input, .02f);
                avatar.Present(0);
                Assert.That(avatar.Gait, Is.EqualTo(gait.Gait), "The setup must reach the requested gait.");

                for (int direction = 0; direction < 8; direction++)
                {
                    float viewAngle = -direction * 45f;
                    var towardCamera = Quaternion.AngleAxis(viewAngle, Vector3.up) * actor.transform.forward;
                    output.transform.position = actor.transform.position + towardCamera * 7 + Vector3.up * 2.4f;
                    output.transform.rotation = Quaternion.LookRotation(actor.transform.position + Vector3.up - output.transform.position,
                        Vector3.up);
                    avatar.Present(0);

                    Assert.That(avatar.DirectionIndex, Is.EqualTo(direction), $"Unexpected view for {gait.Gait}, index {direction}.");
                    Assert.That(avatar.Animator.GetCurrentAnimatorStateInfo(0).shortNameHash,
                        Is.EqualTo(Animator.StringToHash(PixelMotionSet.State(gait.Gait, direction))),
                        $"Unexpected animation for {gait.Gait}, index {direction}.");
                    var horizontalToCamera = Vector3.ProjectOnPlane(output.transform.position - avatar.Portrait.transform.position,
                        Vector3.up).normalized;
                    Assert.That(Vector3.Dot(-avatar.Portrait.transform.forward, horizontalToCamera), Is.GreaterThan(.999f));
                    Assert.That(Vector3.Dot(avatar.Portrait.transform.up, Vector3.up), Is.GreaterThan(.999f));
                    yield return new WaitForEndOfFrame();
                    var image = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(evidence, "matrix-" + gait.Gait + "-" + PixelMotionSet.Views[direction] + ".png"), image.EncodeToPNG());
                    Object.Destroy(image);
                }
            }

            Object.Destroy(floor);
            rig.SnapToTarget();
            yield return null;
        }

        [UnityTest]
        public IEnumerator IdleWalkRunAndDirectionChangesDoNotMoveTheCapsuleWithTheSprite()
        {
            var start = actor.transform.position;
            for (int i = 0; i < 45; i++) actor.Step(new Vector2(0, .5f), .02f);
            avatar.Present(.02f);
            Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Walk));
            for (int i = 0; i < 45; i++) actor.Step(Vector2.up, .02f);
            avatar.Present(.02f);
            Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Run));
            Assert.That(Vector3.Distance(start, actor.transform.position), Is.GreaterThan(.5f));
            var moved = actor.transform.position;
            for (int i = 0; i < 60; i++) actor.Step(Vector2.zero, .02f);
            avatar.Present(.02f);
            Assert.That(avatar.Gait, Is.EqualTo(PixelGait.Idle));
            Assert.That(actor.GetComponent<CharacterController>().enabled, Is.True);
            Assert.That(Vector3.Distance(moved, actor.transform.position), Is.LessThan(.5f));
            rig.SnapToTarget();
            yield return null;
        }

        [UnityTest]
        public IEnumerator CapturesActualLitBillboardAtFourRequestedScreenShapes()
        {
            var sizes = new[] { new Vector2Int(1280, 960), new Vector2Int(1920, 1080),
                new Vector2Int(2560, 1080), new Vector2Int(900, 1600) };
            var presentation = output.GetComponent<IntegerPixelPresentation>();
            Assert.That(presentation, Is.Not.Null, "PrototypeRoom must use the existing integer presentation.");
            var assembly = typeof(UnityEditor.Editor).Assembly;
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var catalog = sizesType.BaseType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var group = sizesType.GetProperty("currentGroup").GetValue(catalog);
            var groupType = group.GetType();
            int first = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
            var viewType = assembly.GetType("UnityEditor.GameView");
            var window = EditorWindow.GetWindow(viewType);
            var selection = viewType.GetProperty("selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            int original = (int)selection.GetValue(window), added = 0;
            var sizeType = assembly.GetType("UnityEditor.GameViewSize");
            var modeType = assembly.GetType("UnityEditor.GameViewSizeType");
            var overlays = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).Where(c => c != presentation.PresentationCanvas && c.enabled).ToArray();
            try
            {
                foreach (var size in sizes)
                {
                    var entry = System.Activator.CreateInstance(sizeType, new object[] { System.Enum.Parse(modeType, "FixedResolution"), size.x, size.y, "Edrath billboard temporary verification" });
                    groupType.GetMethod("AddCustomSize").Invoke(group, new[] { entry });
                    selection.SetValue(window, first + added++); window.Focus(); window.Repaint();
                    float deadline = Time.realtimeSinceStartup + 20;
                    while (Screen.width != size.x || Screen.height != size.y) { Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline)); yield return null; }
                    yield return null; rig.SnapToTarget(); avatar.Present(0);
                    foreach (var canvas in overlays) canvas.enabled = false;
                    yield return new WaitForEndOfFrame();
                    var image = ScreenCapture.CaptureScreenshotAsTexture();
                    Assert.That(image.width, Is.EqualTo(size.x)); Assert.That(image.height, Is.EqualTo(size.y));
                    var pixels = image.GetPixels32(); var rect = presentation.Viewport; int scale = presentation.IntegerScale, unequal = 0;
                    for (int y = rect.yMin; y < rect.yMax; y += scale) for (int x = rect.xMin; x < rect.xMax; x += scale)
                    {
                        var pixel = pixels[y * image.width + x];
                        for (int yy = 0; yy < scale; yy++) for (int xx = 0; xx < scale; xx++)
                            if (!pixels[(y + yy) * image.width + x + xx].Equals(pixel)) unequal++;
                    }
                    File.WriteAllBytes(Path.Combine(evidence, "world-" + size.x + "x" + size.y + ".png"), image.EncodeToPNG());
                    Object.Destroy(image);
                    File.WriteAllText(Path.Combine(evidence, size.x + "x" + size.y + ".json"), JsonUtility.ToJson(new PixelGridEvidence {
                        width = size.x, height = size.y, logicalWidth = presentation.Buffer.width, logicalHeight = presentation.Buffer.height,
                        integerScale = scale, unequalPixels = unequal, sourcePixelsPerTexel = avatar.LogicalPixelsPerTexel, frame = Time.frameCount }, true));
                    Debug.Log($"[BILLBOARD-RESOLUTION] {size.x}x{size.y} scale={scale} unequalPixels={unequal} sourceTexel={avatar.LogicalPixelsPerTexel}");
                    Assert.That(unequal, Is.EqualTo(0), "The composed world must use uniform NxN screen pixels.");
                    Assert.That(avatar.DirectionIndex, Is.EqualTo(4));
                    foreach (var canvas in overlays) canvas.enabled = true;
                    yield return new WaitForEndOfFrame();
                    image = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(evidence, size.x + "x" + size.y + ".png"), image.EncodeToPNG());
                    Object.Destroy(image);
                }
            }
            finally
            {
                selection.SetValue(window, original);
                for (int i = added - 1; i >= 0; i--) groupType.GetMethod("RemoveCustomSize").Invoke(group, new object[] { first + i });
                foreach (var canvas in overlays) if (canvas != null) canvas.enabled = true;
                window.Repaint();
                rig.SnapToTarget();
            }
            Assert.That(Directory.GetFiles(evidence, "world-*.png").Length, Is.EqualTo(4));
            yield return null;
        }
        [UnityTest] public IEnumerator LitAlphaCutoutAndContactShadowHaveRenderedNegativeControls()
        {
            actor.enabled = rig.enabled = avatar.enabled = false;
            rig.SnapToTarget(); avatar.Present(0);
            var shadow = actor.GetComponentInChildren<PixelContactShadow>();
            shadow.Refresh(); Assert.That(shadow.HasSurface, Is.True);
            yield return new WaitForEndOfFrame();
            var drawn = ReadCamera();
            avatar.Portrait.enabled = false;
            var background = ReadCamera();
            var backgroundPixels = background.GetPixels32();
            // Scene SSAO legitimately changes the floor around the silhouette when the
            // sprite is removed. Isolate its layer against a clear background for alpha,
            // then restore the full scene for the independent contact-shadow control.
            int oldMask = output.cullingMask; var oldClear = output.clearFlags; var oldColor = output.backgroundColor;
            Texture2D alphaDrawn, alphaEmpty;
            try
            {
                output.cullingMask = 1 << avatar.Portrait.gameObject.layer;
                output.clearFlags = CameraClearFlags.SolidColor; output.backgroundColor = new Color(1, 0, 1, 0);
                shadow.Surface.enabled = false;
                avatar.Portrait.enabled = true; alphaDrawn = ReadCamera();
                avatar.Portrait.enabled = false; alphaEmpty = ReadCamera();
            }
            finally { output.cullingMask = oldMask; output.clearFlags = oldClear; output.backgroundColor = oldColor; shadow.Refresh(); }
            var bodyPixels = alphaDrawn.GetPixels32(); var alphaBackground = alphaEmpty.GetPixels32();
            var sprite = avatar.Portrait.sprite; var source = sprite.texture.GetPixels32();
            var plane = new Plane(avatar.Portrait.transform.forward, avatar.Portrait.transform.position);
            int transparent = 0, changedTransparent = 0, opaque = 0, changedOpaque = 0;
            for (int y = 0; y < drawn.height; y++) for (int x = 0; x < drawn.width; x++)
            {
                var ray = output.ScreenPointToRay(new Vector3(x + .5f, y + .5f));
                if (!plane.Raycast(ray, out float distance)) continue;
                var local = avatar.Portrait.transform.InverseTransformPoint(ray.GetPoint(distance));
                int sx = Mathf.FloorToInt(local.x * sprite.pixelsPerUnit + sprite.pivot.x);
                int sy = Mathf.FloorToInt(local.y * sprite.pixelsPerUnit + sprite.pivot.y);
                if (sx < 0 || sx >= sprite.rect.width || sy < 0 || sy >= sprite.rect.height) continue;
                int index = y * drawn.width + x;
                bool changed = !bodyPixels[index].Equals(alphaBackground[index]);
                if (source[sy * sprite.texture.width + sx].a == 0) { transparent++; if (changed) changedTransparent++; }
                else { opaque++; if (changed) changedOpaque++; }
            }
            shadow.Surface.enabled = false;
            var noShadow = ReadCamera(); var noShadowPixels = noShadow.GetPixels32(); int shadowPixels = 0;
            for (int i = 0; i < backgroundPixels.Length; i++) if (!backgroundPixels[i].Equals(noShadowPixels[i])) shadowPixels++;
            avatar.Portrait.enabled = true; shadow.Refresh();
            File.WriteAllBytes(Path.Combine(evidence, "lit-sprite-shadow.png"), drawn.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(evidence, "without-sprite.png"), background.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(evidence, "without-contact-shadow.png"), noShadow.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(evidence, "isolated-alpha.png"), alphaDrawn.EncodeToPNG());
            Object.Destroy(drawn); Object.Destroy(background); Object.Destroy(noShadow);
            Object.Destroy(alphaDrawn); Object.Destroy(alphaEmpty);
            var metrics = new RenderEvidence {transparentSamples = transparent, changedTransparentSamples = changedTransparent,
                opaqueSamples = opaque, changedOpaqueSamples = changedOpaque, contactShadowPixels = shadowPixels};
            File.WriteAllText(Path.Combine(evidence, "render-negative-controls.json"), JsonUtility.ToJson(metrics, true));
            Debug.Log($"[BILLBOARD-RENDER] transparent={transparent} changedTransparent={changedTransparent} opaque={opaque} changedOpaque={changedOpaque} contactShadowPixels={shadowPixels}");
            Assert.That(transparent, Is.GreaterThan(100));
            Assert.That((float)changedTransparent / transparent, Is.LessThan(.01f), "Transparent texels must preserve the rendered background.");
            Assert.That(changedOpaque, Is.GreaterThan(500), "The actual sprite must render opaque pixels.");
            Assert.That(shadowPixels, Is.GreaterThan(20), "Removing the contact shadow must change the rendered floor.");
        }
        private Texture2D ReadCamera()
        {
            var previous = RenderTexture.active;
            try
            {
                output.Render(); var target = output.targetTexture; Assert.That(target, Is.Not.Null);
                RenderTexture.active = target;
                var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply(false, false);
                return image;
            }
            finally { RenderTexture.active = previous; }
        }
        [System.Serializable] private sealed class RenderEvidence
        { public int transparentSamples, changedTransparentSamples, opaqueSamples, changedOpaqueSamples, contactShadowPixels; }
        [System.Serializable] private sealed class PixelGridEvidence
        { public int width, height, logicalWidth, logicalHeight, integerScale, unequalPixels, sourcePixelsPerTexel, frame; }
    }
}
#endif
