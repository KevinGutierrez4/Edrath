#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class AnimationRedesignConfigurationTests
    {
        [Serializable] private sealed class Row { public string path, pngSha256; }
        [Serializable] private sealed class Sources { public Row[] rows; }
        private static string Hash(string file) { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(file))).Replace("-", "").ToLowerInvariant(); }
        private static string Drawing(Sprite sprite) { using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(sprite.texture.EncodeToPNG())); }
        [Test] public void The185PreviousAnatomicalCorrectionsRemainExactDuringRedesign()
        {
            var original = JsonUtility.FromJson<Sources>(File.ReadAllText("Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/Evidence/NativeSourceCases-02.json"));
            Assert.That(original.rows.Length, Is.EqualTo(185));
            foreach (var row in original.rows) Assert.That(Hash(row.path), Is.EqualTo(row.pngSha256), row.path);
        }
        [Test] public void AnUnconfiguredOrDisabledBundleCannotReplaceTheExistingController()
        {
            var library = ScriptableObject.CreateInstance<WeaponPresentationLibrary>();
            var controller = new AnimatorOverrideController();
            try
            {
                library.Bundles = new[] { new WeaponPresentationBundle { Kind = WeaponKind.Axe, Controller = controller } };
                Assert.That(library.ControllerFor(WeaponKind.Axe), Is.Null, "A generated candidate is not active merely because data exists.");
                library.Bundles[0].EnabledForPrototype = true;
                Assert.That(library.ControllerFor(WeaponKind.Axe), Is.Null, "An override without a real base controller is incomplete.");
                Assert.That(library.GuardState(WeaponKind.Axe, 0), Is.Null);
            }
            finally { UnityEngine.Object.DestroyImmediate(library); UnityEngine.Object.DestroyImmediate(controller); }
        }
        [Test] public void RegisteredAxeCarryPreservesBaseBindingsAndExactCanonicalHeadPixels()
        {
            var library = Resources.Load<WeaponPresentationLibrary>("WeaponPresentationLibrary");
            Assert.That(library, Is.Not.Null);
            Assert.That(library.Sources.Length, Is.EqualTo(192));
            Assert.That(library.HandFrames.Length, Is.EqualTo(192));
            var bundle = library.Bundles.Single(b => b.Kind == WeaponKind.Axe);
            Assert.That(bundle.EnabledForPrototype, Is.False, "Candidate art remains opt-in during review.");
            Assert.That(library.ControllerFor(WeaponKind.Axe), Is.Null);
            for(int direction=0;direction<8;direction++)
            {
                string prefix="Idle_"+Edrath.ArtTests.PixelMotionSet.Views[direction]+"_";
                var old=Resources.Load<Edrath.Character.ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Where(s=>s.Sprite.name.StartsWith(prefix)).Select(s=>Drawing(s.Sprite)).Distinct().Count();
                int current=library.Sources.Where(s=>s.Direction==direction&&s.Sprite.name.StartsWith("Idle_Axe_")).Select(s=>Drawing(s.Sprite)).Distinct().Count();
                Assert.That(current,Is.GreaterThanOrEqualTo(old),"Do not collapse the approved breathing cycle into repeated static slots, view "+direction);
            }
            Assert.That(bundle.Controller.runtimeAnimatorController, Is.SameAs(Resources.Load<WeaponVisualSet>("WeaponVisualSet").Controller));
            var pairs = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip,AnimationClip>>();
            bundle.Controller.GetOverrides(pairs);
            Assert.That(pairs.Count, Is.EqualTo(168));
            Assert.That(pairs.Count(p => p.Value != null && p.Value != p.Key), Is.EqualTo(24));
            foreach (var pair in pairs)
            {
                if (pair.Value == null || pair.Value == pair.Key) continue;
                Assert.That(pair.Key.name.StartsWith("Idle_") || pair.Key.name.StartsWith("Walk_") || pair.Key.name.StartsWith("Run_"), Is.True);
                Assert.That(pair.Value.length, Is.EqualTo(pair.Key.length).Within(.0001f));
                Assert.That(AnimationUtility.GetAnimationEvents(pair.Value), Is.Empty);
                Assert.That(AnimationUtility.GetObjectReferenceCurve(pair.Value, EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite")).Length, Is.EqualTo(8));
            }
            foreach (var row in library.Sources)
            {
                Assert.That(row.EmbeddedWeapon && row.HeadPose.Enabled, Is.True, row.Sprite.name);
                Assert.That(row.Sprite.pivot, Is.EqualTo(new Vector2(128,20)));
                Assert.That(row.Sprite.pixelsPerUnit, Is.EqualTo(64));
                Assert.That(row.Sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                var pixels = row.Sprite.texture.GetPixels32();
                Assert.That(pixels.All(p=>p.a==0||p.a==255), Is.True, row.Sprite.name);
                var reference = row.HeadPose.Reference; var canonical = reference.texture.GetPixels32();
                int rw=(int)reference.rect.width,rh=(int)reference.rect.height,w=(int)row.Sprite.rect.width,h=(int)row.Sprite.rect.height,checkedPixels=0;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {
                    var q=row.HeadPose.ReferencePixel(x,y);
                    if(q.x<0||q.x>=rw||q.y<row.HeadPose.ReferenceCut||q.y>=rh)continue;
                    var expected=canonical[q.y*rw+q.x];if(expected.a==0)continue;
                    Assert.That(pixels[y*w+x],Is.EqualTo(expected),row.Sprite.name+" head at "+x+","+y);checkedPixels++;
                }
                Assert.That(checkedPixels,Is.GreaterThan(400),row.Sprite.name);
                Assert.That(library.TryHandFrame(row.Sprite,out var hand),Is.True);
                Assert.That(hand.Embedded,Is.True);
                Assert.That(hand.Left,Is.EqualTo(row.LeftHand));Assert.That(hand.Right,Is.EqualTo(row.RightHand));
            }
        }
    }
}
#endif
