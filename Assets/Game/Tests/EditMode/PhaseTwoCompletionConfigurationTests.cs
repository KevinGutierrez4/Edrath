using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Persistence;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class PhaseTwoCompletionConfigurationTests
    {
        [Test] public void AdditionalActionsHaveEightDirectionsAndPreserveAllOriginalClips()
        {
            var library = AssetDatabase.LoadAssetAtPath<CharacterVisualLibrary>("Assets/Game/Resources/CharacterVisualLibrary.asset");
            Assert.That(library, Is.Not.Null); Assert.That(library.Actions.Frames.Length, Is.EqualTo(256));
            Assert.That(library.Actions.Controller.animationClips.Distinct().Count(), Is.EqualTo(56));
            foreach (var clip in library.Motion.Controller.animationClips) Assert.That(library.Actions.Controller.animationClips, Does.Contain(clip));
            foreach (var sprite in library.Actions.Frames)
            {
                Assert.That(sprite, Is.Not.Null); Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(160, 160))); Assert.That(sprite.pivot, Is.EqualTo(new Vector2(80, 20)));
                Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point)); Assert.That(sprite.texture.mipmapCount, Is.EqualTo(1));
                Assert.That(sprite.texture.GetPixels32().All(p => p.a == 0 || p.a == 255), Is.True, sprite.name);
            }
        }
        [Test] public void DefaultAppearanceUsesTheOriginalObjectsAndOptionsStayWithinTheLockedPalette()
        {
            var library = AssetDatabase.LoadAssetAtPath<CharacterVisualLibrary>("Assets/Game/Resources/CharacterVisualLibrary.asset");
            using (var cache = new CosmeticSpriteCache())
            {
                cache.SetIdentity(new CharacterIdentity());
                foreach (var source in library.Motion.Frames) Assert.That(cache.Resolve(source, 0), Is.SameAs(source));
                var palette = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText("ART_DIRECTION.md"), @"#[0-9A-Fa-f]{6}")
                    .Cast<System.Text.RegularExpressions.Match>().Select(m => { ColorUtility.TryParseHtmlString(m.Value, out var c); return (Color32)c; }).ToArray();
                for (int option = 1; option <= 2; option++)
                {
                    cache.SetIdentity(new CharacterIdentity { Skin = option, Face = option, HairStyle = option, HairColor = option, Eyes = option, Outfit = option, Accessory = option, Mark = option });
                    for (int d = 0; d < 8; d++)
                    {
                        var source = library.Motion.Frame(PixelGait.Idle, d, 0); var variant = cache.Resolve(source, d);
                        Assert.That(variant, Is.Not.SameAs(source)); Assert.That(variant.texture.GetPixels32().SequenceEqual(source.texture.GetPixels32()), Is.False, "Visible cosmetic difference " + d);
                        Assert.That(variant.texture.GetPixels32().Where(p => p.a != 0).All(p => p.a == 255 && palette.Any(c => c.Equals(p))), Is.True, "Only locked palette colours.");
                        Assert.That(cache.Resolve(variant, d), Is.SameAs(variant), "Repeated presentation cannot recursively allocate.");
                    }
                }
            }
        }
        [Test] public void IdentityPersistsWithoutBreakingExistingVersionOneSaves()
        {
            string root = Path.GetFullPath("Temp/IdentitySaveTests/" + System.Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
            var store = new SaveStore(Path.Combine(root, "identity.json"));
            File.WriteAllText(store.FilePath, "{\"schemaVersion\":1,\"sceneId\":\"prototype-room\",\"restPointId\":\"prototype-rest\"}");
            var legacy = store.Load(); Assert.That(legacy.Success, Is.True);
            // JsonUtility may instantiate an absent nested serializable class. Both forms select the approved default.
            Assert.That(legacy.Data.character == null || legacy.Data.character.IsDefault, Is.True);
            var identity = new CharacterIdentity { Name = "Prueba", HairStyle = 2, Outfit = 1, Accessory = 2, Mark = 1, Voice = 2 };
            legacy.Data.character = identity.Copy(); store.Save(legacy.Data); identity.Name = "Otra";
            var loaded = store.Load(); Assert.That(loaded.Data.character.Name, Is.EqualTo("Prueba")); Assert.That(loaded.Data.character.HairStyle, Is.EqualTo(2));
            Assert.That(loaded.Data.character.Accessory, Is.EqualTo(2)); Assert.That(File.Exists(store.BackupPath), Is.True);
            Assert.Throws<System.ArgumentException>(() => new CharacterIdentity { Name = "\n" }.Validate());
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new CharacterIdentity { HairStyle = 9 }.Validate());
        }
        [Test] public void VoiceVariantsAreFiniteNonSilentAndDistinct()
        {
            float[][] samples = new float[3][];
            for (int voice = 0; voice < 3; voice++)
            {
                var clip = CharacterVoice.MakeClip(voice);
                try { samples[voice] = new float[clip.samples]; clip.GetData(samples[voice], 0); Assert.That(samples[voice].All(x => !float.IsNaN(x) && Mathf.Abs(x) <= 1), Is.True); Assert.That(samples[voice].Any(x => Mathf.Abs(x) > .01f), Is.True); }
                finally { Object.DestroyImmediate(clip); }
            }
            Assert.That(samples[0], Is.Not.EqualTo(samples[1])); Assert.That(samples[1], Is.Not.EqualTo(samples[2]));
        }
        [Test] public void EachVisibleCosmeticOptionActuallyChangesThePreviewIndependently()
        {
            var library = AssetDatabase.LoadAssetAtPath<CharacterVisualLibrary>("Assets/Game/Resources/CharacterVisualLibrary.asset");
            var source = library.Motion.Frame(PixelGait.Idle, 0, 0); var original = source.texture.GetPixels32();
            foreach (string field in new[] { "Skin", "Face", "HairStyle", "HairColor", "Eyes", "Outfit", "Accessory" }) for (int choice = 1; choice <= 2; choice++)
            {
                var id = new CharacterIdentity(); typeof(CharacterIdentity).GetField(field).SetValue(id, choice);
                using (var cache = new CosmeticSpriteCache())
                {
                    cache.SetIdentity(id); var variant = cache.Resolve(source, 0);
                    Assert.That(variant.texture.GetPixels32().SequenceEqual(original), Is.False, field + " " + choice + " must be visibly distinct.");
                }
            }
        }
    }
}
