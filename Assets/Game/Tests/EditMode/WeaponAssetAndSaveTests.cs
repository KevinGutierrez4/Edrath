using System;
using System.IO;
using System.Linq;
using Edrath.Persistence;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class WeaponAssetAndSaveTests
    {
        [Test] public void AllWeaponStateFieldsRoundTripWhileAnOldV1SaveStillLoads()
        {
            var store = new SaveStore(Path.GetFullPath("Temp/WeaponSaveTests/" + Guid.NewGuid().ToString("N") + "/rest.json"));
            var data = SaveData.AtRestPoint("fixture-room", "fixture-rest"); data.weapons = WeaponSaveState.New(WeaponKind.Bow, 23);
            data.weapons.Known = new[] { true, true, true, true }; data.weapons.Levels = Enumerable.Range(0, 12).Select(i => i % 4).ToArray();
            data.weapons.Materials = Enumerable.Range(0, 7).Select(i => 42 + i).ToArray(); data.weapons.SpecialCooldownRemaining = new[] { 1f, 2f, 3f, 4f }; data.weapons.TrapCooldownRemaining = 2.5f;
            store.Save(data); var read = store.Load(); Assert.That(read.Success, Is.True); Assert.That(JsonUtility.ToJson(read.Data.weapons), Is.EqualTo(JsonUtility.ToJson(data.weapons)));
            var copy = read.Data.weapons.Copy(); copy.Levels[0] = 4; copy.Materials[0] = 0; Assert.That(read.Data.weapons.Levels[0], Is.Zero); Assert.That(read.Data.weapons.Materials[0], Is.EqualTo(42));
            var old = new SaveStore(Path.GetFullPath("Temp/WeaponSaveTests/" + Guid.NewGuid().ToString("N") + "/old.json"));
            Directory.CreateDirectory(Path.GetDirectoryName(old.FilePath)); File.WriteAllText(old.FilePath, "{\"schemaVersion\":1,\"sceneId\":\"fixture-room\",\"restPointId\":\"fixture-rest\"}");
            Assert.That(old.Load().Success, Is.True);
            // Unity may materialize a missing serializable reference with its field
            // defaults. Both representations must resolve to the same safe profile.
            var legacy = old.Load().Data.weapons ?? new WeaponSaveState(); legacy.Validate();
            Assert.That(legacy.Equipped, Is.Zero); Assert.That(legacy.Arrows, Is.EqualTo(30)); Assert.That(legacy.Levels.All(n => n == 0), Is.True);
        }
        [Test] public void WeaponArtworkHasPointSamplingHardAlphaFixedPivotsAndAllOriginalClipReferences()
        {
            var set = Resources.Load<WeaponVisualSet>("WeaponVisualSet"); Assert.That(set, Is.Not.Null); Assert.That(set.Poses.Length, Is.EqualTo(256)); Assert.That(set.Equipment.Length, Is.EqualTo(32));
            foreach (var sprite in set.Poses.Concat(set.Equipment))
            {
                Assert.That(sprite, Is.Not.Null); var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point)); Assert.That(importer.mipmapEnabled, Is.False); Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(64));
                if (sprite.texture.width == 256) Assert.That(sprite.pivot, Is.EqualTo(new Vector2(128, 20)));
                Assert.That(sprite.texture.GetPixels32().All(pixel => pixel.a == 0 || pixel.a == 255), Is.True, sprite.name);
            }
            var original = AssetDatabase.LoadAssetAtPath<Edrath.ArtTests.PixelActionSet>("Assets/Game/Art/Phase2Actions_v003/PixelActions.asset");
            Assert.That(set.Controller.animationClips.Distinct().Count(), Is.EqualTo(168)); foreach (var clip in original.Controller.animationClips) Assert.That(set.Controller.animationClips, Does.Contain(clip));
        }
        [Test] public void ThirteenImportedWeaponSoundsContainDistinctFinitePcmAndValidUrpMaterials()
        {
            var fx = Resources.Load<WeaponFxLibrary>("WeaponFxLibrary"); Assert.That(fx, Is.Not.Null); Assert.That(fx.Sounds.Length, Is.EqualTo(13));
            var hashes = new System.Collections.Generic.HashSet<string>();
            foreach (var sound in fx.Sounds)
            {
                Assert.That(sound, Is.Not.Null); Assert.That(sound.channels, Is.EqualTo(1)); Assert.That(sound.frequency, Is.EqualTo(22050));
                var samples = new float[sound.samples]; Assert.That(sound.GetData(samples, 0), Is.True); Assert.That(samples.All(n => !float.IsNaN(n) && !float.IsInfinity(n) && Mathf.Abs(n) <= 1), Is.True);
                Assert.That(samples.Max(n => Mathf.Abs(n)), Is.GreaterThan(.01f));
                using (var sha = System.Security.Cryptography.SHA256.Create()) hashes.Add(Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(AssetDatabase.GetAssetPath(sound)))));
            }
            Assert.That(hashes.Count, Is.EqualTo(13)); foreach (var material in fx.Materials) Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Unlit"));
        }
    }
}
