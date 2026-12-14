#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.UI;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class WeaponBalanceAndVisualJourneyTests : WeaponJourneyFixture
    {
        [Serializable] private sealed class Comparison { public string weapon; public float defense, seconds, damage, dps, staminaUsed, manaUsed, range; public int activations, hits, arrowsUsed, defenseBreaks; }
        [Serializable] private sealed class Comparisons { public string utc; public bool provisional = true; public List<Comparison> samples = new List<Comparison>(); }
        [UnityTest] public IEnumerator SixSecondBasicTrialsCompareRealUnarmoredAndDefendedThroughputAndResources()
        {
            var report = new Comparisons { utc = DateTime.UtcNow.ToString("O") };
            foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind))) foreach (float defense in new[] { 0f, 50f })
            {
                Equip(kind); var target = Target(Vector3.forward * (kind == WeaponKind.Axe || kind == WeaponKind.Rapier ? 1.3f : 3), defense);
                int startActivations = combat.Activations, startArrows = combat.Ammunition.Count;
                float started = Time.time, deadline = started + 6;
                while (Time.time < deadline)
                { if (!actions.Busy) Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True, combat.LastMessage); yield return null; }
                float seconds = Time.time - started, damage = 5000 - target.Vitals.Health.Value;
                report.samples.Add(new Comparison { weapon = kind.ToString(), defense = defense, seconds = seconds, damage = damage, dps = damage / seconds, staminaUsed = 100 - vitals.Stamina.Value, manaUsed = 80 - vitals.Mana.Value,
                    activations = combat.Activations - startActivations, hits = target.Hits, arrowsUsed = startArrows - combat.Ammunition.Count, defenseBreaks = target.DefenseBreaks, range = combat.Definition.Basic.Range });
                target.gameObject.SetActive(false); yield return Complete(); combat.Ammunition.Add(99);
            }
            var free = report.samples.Where(s => s.defense == 0).ToArray(); Assert.That(free.All(s => s.dps > 20 && s.dps < 45), Is.True, JsonUtility.ToJson(report));
            var armored = report.samples.Where(s => s.defense == 50).ToArray(); Assert.That(armored.Single(s => s.weapon == "Axe").damage, Is.GreaterThan(armored.Single(s => s.weapon == "Rapier").damage));
            Assert.That(free.Single(s => s.weapon == "Staff").manaUsed, Is.GreaterThan(0)); Assert.That(free.Single(s => s.weapon == "Bow").arrowsUsed, Is.GreaterThan(0));
            Assert.That(combat.Catalogue.Get(WeaponKind.Bow).Basic.Range, Is.GreaterThan(combat.Catalogue.Get(WeaponKind.Staff).Basic.Range));
            string file = "Docs/Verification/Phase3/balance-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff") + ".json"; Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, JsonUtility.ToJson(report, true));
            Debug.Log("[WEAPON-BALANCE] Actual 8x6s runs; no regeneration, default P0 branches, fixed ranges and 50 defense; " + file);
        }
        [Serializable] private sealed class Shot { public string weapon, state, image; public int width, height, logicalWidth, logicalHeight, integerScale, unequalPixels, frame; }
        [Serializable] private sealed class Gallery { public string utc; public List<Shot> shots = new List<Shot>(); }
        [UnityTest] public IEnumerator FourWeaponsAtFourRealGameViewResolutionsKeepUniformWorldPixelsAndFullHud()
        {
            actor.GetComponent<CharacterAppearance>().Apply(new CharacterIdentity{HairStyle=8,HairColor=5,Upper=4,Lower=3,Cape=2,Footwear=2,Scarf=1,Belt=2,Gloves=3,Shoulders=3,HeadShape=1});
            string folder = "Docs/Verification/Phase3/captures-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff"); Directory.CreateDirectory(folder); var gallery = new Gallery { utc = DateTime.UtcNow.ToString("O") };
            var assembly = typeof(UnityEditor.Editor).Assembly; var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var catalog = sizesType.BaseType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null); var group = sizesType.GetProperty("currentGroup").GetValue(catalog); var groupType = group.GetType();
            int first = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null), added = 0;
            var windowType = assembly.GetType("UnityEditor.GameView"); var window = EditorWindow.GetWindow(windowType); var selection = windowType.GetProperty("selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            int previous = (int)selection.GetValue(window); float previousScale = Time.timeScale;
            var sizeType = assembly.GetType("UnityEditor.GameViewSize"); var modeType = assembly.GetType("UnityEditor.GameViewSizeType");
            var presentation = rig.Output.GetComponent<IntegerPixelPresentation>(); var hud = Object.FindAnyObjectByType<WeaponPrototypeHud>();
            var overlays = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).Where(c => c != presentation.PresentationCanvas && c.enabled).ToArray();
            try
            {
                foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
                {
                    hud.Arena.Enter(kind == WeaponKind.Staff || kind == WeaponKind.Bow); actor.BindInput(null, null); Equip(kind);
                    var move = kind == WeaponKind.Staff ? WeaponMove.Special : WeaponMove.Strong;
                    Assert.That(combat.TryUse(move, Vector3.forward, Time.time), Is.True); while (actions.NormalizedTime < .32f) yield return null;
                    Time.timeScale = 0;
                    foreach (var size in new[] { new Vector2Int(1280, 960), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080), new Vector2Int(900, 1600) })
                    {
                        var entry = Activator.CreateInstance(sizeType, new object[] { Enum.Parse(modeType, "FixedResolution"), size.x, size.y, "Edrath Phase 3 temporary verification" });
                        groupType.GetMethod("AddCustomSize").Invoke(group, new[] { entry }); selection.SetValue(window, first + added++); window.Focus(); window.Repaint();
                        float deadline = Time.realtimeSinceStartup + 25; while (Screen.width != size.x || Screen.height != size.y || ShaderUtil.anythingCompiling) { Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline)); yield return null; }
                        yield return null; rig.SnapToTarget(); avatar.Present(0); foreach (var canvas in overlays) canvas.enabled = false; yield return new WaitForEndOfFrame();
                        var world = ScreenCapture.CaptureScreenshotAsTexture(); var pixels = world.GetPixels32(); var viewport = presentation.Viewport; int scale = presentation.IntegerScale, unequal = 0;
                        for (int y = viewport.yMin; y < viewport.yMax; y += scale) for (int x = viewport.xMin; x < viewport.xMax; x += scale)
                        { var pixel = pixels[y * world.width + x]; for (int dy = 0; dy < scale; dy++) for (int dx = 0; dx < scale; dx++) if (!pixel.Equals(pixels[(y + dy) * world.width + x + dx])) unequal++; }
                        string name = kind + "-" + size.x + "x" + size.y; File.WriteAllBytes(folder + "/world-" + name + ".png", world.EncodeToPNG()); Object.Destroy(world);
                        foreach (var canvas in overlays) canvas.enabled = true; yield return new WaitForEndOfFrame(); var screen = ScreenCapture.CaptureScreenshotAsTexture();
                        Assert.That(screen.width, Is.EqualTo(size.x)); Assert.That(screen.height, Is.EqualTo(size.y)); File.WriteAllBytes(folder + "/" + name + ".png", screen.EncodeToPNG()); Object.Destroy(screen);
                        gallery.shots.Add(new Shot { weapon = kind.ToString(), state = avatar.CurrentState, image = name + ".png", width = size.x, height = size.y, logicalWidth = presentation.Buffer.width, logicalHeight = presentation.Buffer.height, integerScale = scale, unequalPixels = unequal, frame = Time.frameCount });
                        Assert.That(unequal, Is.Zero, name); Assert.That(avatar.CurrentState, Does.StartWith(kind.ToString()));
                    }
                    Time.timeScale = previousScale; yield return Complete();
                }
            }
            finally
            {
                Time.timeScale = previousScale; selection.SetValue(window, previous);
                for (int i = added - 1; i >= 0; i--) groupType.GetMethod("RemoveCustomSize").Invoke(group, new object[] { first + i });
                foreach (var canvas in overlays) if (canvas != null) canvas.enabled = true; window.Repaint();
                File.WriteAllText(folder + "/gallery.json", JsonUtility.ToJson(gallery, true));
            }
            Assert.That(gallery.shots.Count, Is.EqualTo(16)); Debug.Log("[WEAPON-VISUAL] Actual GameView 4 weapons x 4 resolutions, uniform world grids; " + folder);
        }
    }
}
#endif
