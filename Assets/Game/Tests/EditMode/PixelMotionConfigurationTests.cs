using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.InputSystem;
using Edrath.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Tests
{
    public sealed class PixelMotionConfigurationTests
    {
        [Test]
        public void EveryMotionFrameUsesApprovedPaletteBinaryAlphaAndOneRegisteredCanvas()
        {
            var palette = Regex.Matches(File.ReadAllText("ART_DIRECTION.md"), @"#[0-9A-Fa-f]{6}")
                .Cast<Match>().Select(m => m.Value.ToUpperInvariant()).Distinct().ToArray();
            Assert.That(palette.Length, Is.EqualTo(32));
            var set = AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");
            Assert.That(set, Is.Not.Null); Assert.That(set.Frames.Length, Is.EqualTo(192));
            foreach (var sprite in set.Frames)
            {
                Assert.That(sprite, Is.Not.Null);
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(160, 160)));
                Assert.That(sprite.pivot, Is.EqualTo(new Vector2(80, 20))); Assert.That(sprite.pixelsPerUnit, Is.EqualTo(64));
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point)); Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
                int occupied = 0;
                var pixels = sprite.texture.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    var p = pixels[i]; Assert.That(p.a == 0 || p.a == 255, Is.True, sprite.name);
                    if (p.a == 0) continue;
                    occupied++;
                    Assert.That(palette, Does.Contain("#" + p.r.ToString("X2") + p.g.ToString("X2") + p.b.ToString("X2")));
                    Assert.That(i % 160, Is.InRange(2, 157), "Horizontal crop: " + sprite.name);
                    Assert.That(i / 160, Is.InRange(2, 157), "Vertical crop: " + sprite.name);
                }
                Assert.That(occupied, Is.GreaterThan(1500));
            }
        }

        [Test]
        public void AnimatorContainsTwentyFourLoopingSpriteOnlyClipsWithoutRootMotion()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.controller");
            Assert.That(controller.layers[0].stateMachine.states.Length, Is.EqualTo(24));
            foreach (var state in controller.layers[0].stateMachine.states)
            {
                var clip = (AnimationClip)state.state.motion;
                Assert.That(AnimationUtility.GetAnimationClipSettings(clip).loopTime, Is.True);
                Assert.That(AnimationUtility.GetCurveBindings(clip), Is.Empty);
                var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                Assert.That(bindings.Length, Is.EqualTo(1)); Assert.That(bindings[0].propertyName, Is.EqualTo("m_Sprite"));
                var frames = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
                Assert.That(frames.Length, Is.EqualTo(8));
                Assert.That(clip.length, Is.EqualTo(8f / clip.frameRate).Within(.0001f));
                Assert.That(frames.Take(8).Select(f => f.value).Distinct().Count(), Is.EqualTo(8));
            }
        }

        [TestCase(1920, 1080)] [TestCase(1280, 960)] [TestCase(2560, 1080)] [TestCase(900, 1600)] [TestCase(1365, 767)]
        public void PresentationUsesWholePixelsAndCenteredIntegerViewport(int width, int height)
        {
            var layout = IntegerPixelPresentation.CalculateLayout(width, height);
            Assert.That(layout.Scale, Is.GreaterThanOrEqualTo(1));
            Assert.That(layout.Viewport.width, Is.EqualTo(layout.Width * layout.Scale));
            Assert.That(layout.Viewport.height, Is.EqualTo(layout.Height * layout.Scale));
            Assert.That(layout.Viewport.xMin, Is.GreaterThanOrEqualTo(0)); Assert.That(layout.Viewport.yMin, Is.GreaterThanOrEqualTo(0));
            Assert.That(layout.Viewport.xMax, Is.LessThanOrEqualTo(width)); Assert.That(layout.Viewport.yMax, Is.LessThanOrEqualTo(height));
            Assert.That(width - layout.Viewport.width, Is.LessThan(layout.Scale), "Avoid a large horizontal letterbox.");
            Assert.That(height - layout.Viewport.height, Is.LessThan(layout.Scale), "Avoid a large vertical letterbox.");
            Assert.That(Mathf.Abs((float)layout.Width / layout.Height - (float)width / height), Is.LessThan(.002f));
        }

        [Test]
        public void AnimatedDiagnosticSceneRetainsExistingInputMotorAndCinemachineAndKeepsV001Recoverable()
        {
            var old = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/ArtTests/Phase2PixelMotionProbe.unity", OpenSceneMode.Additive);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)).ToArray();
                var avatar = all.OfType<PixelMotionAvatar>().Single();
                Assert.That(all.OfType<CharacterController>().Count(), Is.EqualTo(1));
                Assert.That(all.OfType<GameplayInputReader>().Count(), Is.EqualTo(1));
                Assert.That(all.OfType<ProtagonistController>().Count(), Is.EqualTo(1));
                Assert.That(all.OfType<PixelArtProbeAvatar>().Single().enabled, Is.False);
                Assert.That(avatar.Animator.applyRootMotion, Is.False);
                var rig = all.OfType<ThirdPersonCameraRig>().Single(); Assert.That(rig.Target, Is.EqualTo(avatar.Actor.CameraReference));
                Assert.That(rig.Output.orthographic, Is.False); Assert.That(all.OfType<IntegerPixelPresentation>().Count(), Is.EqualTo(1));
                Assert.That(all.OfType<PixelContactShadow>().Single().GetComponent<Collider>(), Is.Null);
                Assert.That(EditorBuildSettings.scenes.Any(s => s.path == scene.path), Is.False);
                Assert.That(File.Exists("Assets/Scenes/ArtTests/Phase2PixelArtProbe.unity"), Is.True);
            }
            finally { EditorSceneManager.CloseScene(scene, true); if (old.IsValid() && old.isLoaded) SceneManager.SetActiveScene(old); }
        }
    }
}
