using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.InputSystem;
using Edrath.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Tests
{
    public sealed class PixelArtProbeConfigurationTests
    {
        private const string ScenePath = "Assets/Scenes/ArtTests/Phase2PixelArtProbe.unity";

        [Test]
        public void DirectionalPngsHaveExactPaletteBinaryAlphaAndRegisteredFeet()
        {
            var palette = Regex.Matches(File.ReadAllText("ART_DIRECTION.md"), @"#[0-9A-Fa-f]{6}")
                .Cast<Match>().Select(m => m.Value.ToUpperInvariant()).Distinct().ToArray();
            Assert.That(palette.Length, Is.EqualTo(32));
            string[] paths = Directory.GetFiles("Assets/Game/Art/Phase2PixelProbe/Sprites", "*.png");
            Assert.That(paths.Length, Is.EqualTo(8));
            foreach (string path in paths)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.That(sprite, Is.Not.Null, path);
                Assert.That(texture.width, Is.EqualTo(96)); Assert.That(texture.height, Is.EqualTo(128));
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
                Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
                Assert.That(sprite.pivot.x, Is.EqualTo(48).Within(.001f));
                Assert.That(sprite.pivot.y, Is.EqualTo(4).Within(.001f));
                int minY = 128, maxY = -1, count = 0;
                var pixels = texture.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    var p = pixels[i];
                    Assert.That(p.a == 0 || p.a == 255, Is.True, "Soft alpha in " + path);
                    if (p.a == 0) continue;
                    string hex = "#" + p.r.ToString("X2") + p.g.ToString("X2") + p.b.ToString("X2");
                    Assert.That(palette, Does.Contain(hex));
                    minY = Mathf.Min(minY, i / 96); maxY = Mathf.Max(maxY, i / 96); count++;
                }
                Assert.That(count, Is.GreaterThan(1500));
                Assert.That(minY, Is.InRange(4, 5)); Assert.That(maxY, Is.InRange(118, 119));
            }
        }

        [Test]
        public void DiagnosticSceneRetainsOneInputMotorAndThirdPersonCameraOutsideTheGameFlow()
        {
            var old = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)).ToArray();
                var avatar = all.OfType<PixelArtProbeAvatar>().Single();
                Assert.That(all.OfType<CharacterController>().Count(), Is.EqualTo(1));
                Assert.That(all.OfType<GameplayInputReader>().Count(), Is.EqualTo(1));
                Assert.That(all.OfType<ProtagonistController>().Count(), Is.EqualTo(1));
                var rig = all.OfType<ThirdPersonCameraRig>().Single();
                Assert.That(rig.Target, Is.EqualTo(avatar.Actor.CameraReference));
                Assert.That(rig.Output.orthographic, Is.False);
                Assert.That(rig.Output.allowMSAA, Is.False);
                Assert.That(avatar.Portrait.sharedMaterial.shader.isSupported, Is.True);
                Assert.That(AssetDatabase.GetAssetPath(rig.Settings), Is.EqualTo("Assets/Game/Data/Camera/ThirdPersonCameraSettings.asset"));
                Assert.That(EditorBuildSettings.scenes.Any(s => s.path == ScenePath), Is.False);
                Assert.That(all.OfType<Animator>().Any(a => a.applyRootMotion), Is.False);
            }
            finally { EditorSceneManager.CloseScene(scene, true); if (old.IsValid() && old.isLoaded) SceneManager.SetActiveScene(old); }
        }
    }
}
