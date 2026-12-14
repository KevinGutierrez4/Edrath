using System;
using System.IO;
using System.Linq;
using System.Collections;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class NaturalWayfindingJourney
    {
        sealed class Driver : IGameplayInputSource
        {
            public GameplayInputFrame Frame => new GameplayInputFrame(Vector2.zero, Vector3.forward, InputCommand.None);
            public InputCommand ConsumePressed() => InputCommand.None;
        }
        string oldSave, oldAppearance;
        InputSettings oldSettings, settings;
        RenderTexture target, oldTarget;
        Camera camera;
        float oldAspect;

        IEnumerator Wait(Func<bool> ready, string label)
        {
            float end = Time.realtimeSinceStartup + 120;
            while (!ready()) { Assert.Less(Time.realtimeSinceStartup, end, label); yield return null; }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator FourDestinationsUseProtectedReusableCuesWithoutOwningCampaignState()
        {
            string folder = "Docs/Phase9/NaturalWayfinding_20261201_01/Play/" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(folder);
            oldSave = Bootstrap.TestPersistenceRoot; oldAppearance = AppearanceProfileStore.TestRoot;
            Bootstrap.TestPersistenceRoot = Path.GetFullPath(folder); AppearanceProfileStore.TestRoot = Path.GetFullPath(folder);
            oldSettings = UnityEngine.InputSystem.InputSystem.settings;
            settings = Object.Instantiate(oldSettings); settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            UnityEngine.InputSystem.InputSystem.settings = settings;
            Time.timeScale = 1; CanonicalVeldrathContent.UseHistoricalReferenceHarness = false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot, new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(() => Bootstrap.Instance != null && !Bootstrap.Instance.Scenes.IsLoading && Bootstrap.Instance.Scenes.CurrentContentPath == PhaseOneScenes.MainMenu, "Boot menu");
            Assert.IsTrue(Bootstrap.Instance.BeginCampaign()); VeldrathWorldDirector world = null;
            yield return Wait(() => { world = Object.FindAnyObjectByType<VeldrathWorldDirector>(); return world != null && world.Ready && world.Canonical != null && !Bootstrap.Instance.Scenes.IsLoading; }, "Campaign ready");
            var owner = Object.FindAnyObjectByType<VeldrathLandscapeFinish>();
            yield return Wait(() => owner != null && owner.LabelsBound && owner.Wayfinding?.Root != null, "Existing presentation owner builds wayfinding");
            var view = owner.Wayfinding;
            File.WriteAllText(folder + "/Placement.txt", "Inspected routes: " + view.RoutesInspected + "\nMarkers: " + view.Markers.Count + "\n" + string.Join("\n", view.Markers.Select(m => "D" + (m.Dungeon + 1) + " distance=" + m.Distance + " remaining=" + m.Remaining + " position=" + m.Position)) + "\nOmissions: " + string.Join("; ", view.Omissions));
            Assert.That(view.RoutesInspected, Is.EqualTo(4)); Assert.That(view.Omissions, Is.Empty);
            Assert.That(view.Markers.Count, Is.InRange(3, 24));
            Assert.That(view.Root.GetComponentsInChildren<Collider>(true).Length, Is.Zero);
            Assert.That(view.Root.GetComponentsInChildren<Camera>(true).Length, Is.Zero);
            Assert.That(view.Markers.Count(m => m.Dungeon == 0), Is.Zero, "Preserved three first-route guides already cover this route");
            foreach (int index in new[] { 1, 2, 3 }) Assert.That(view.Markers.Any(m => m.Dungeon == index), Is.True);

            world.AutomaticEncounters = false; world.Canonical.AutomaticEncounters = false;
            var actor = world.Host.Arena.Player; var rig = world.Host.Arena.Binding.CameraRig;
            var orbit = world.Host.Arena.Binding.OrbitControl;
            orbit.UseFreeMode(); orbit.ApplyApplicationFocus(true); orbit.ResumeWorld(); orbit.enabled = false;
            actor.BindInput(new Driver(), null); yield return Wait(() => !actor.InputSuspended, "Existing input owner released");
            camera = rig.Output; oldTarget = camera.targetTexture; oldAspect = camera.aspect;
            target = new RenderTexture(1280, 720, 24); camera.targetTexture = target; camera.aspect = 16f / 9f;
            actor.enabled = false; int xp = world.Host.Actor.Session.Experience;
            int cleared = world.Canonical.Facts.PreviousDungeonsCompleted;
            var ground = Object.FindAnyObjectByType<VeldrathGround>();
            var roads = Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");
            var sectors = Object.FindObjectsByType<DungeonExteriorSector>(); int steps = 0;
            foreach (int index in new[] { 1, 2, 3 })
            {
                var routeMarkers = view.Markers.Where(m => m.Dungeon == index).OrderBy(m => m.Distance).ToArray();
                var marker = routeMarkers[routeMarkers.Length / 2];
                var road = roads.Routes.Single(r => r.Destination == VeldrathRegionalLocations.SiteId(index));
                var path = VeldrathWayfindingPlan.JoinApproach(road.Points, sectors.Single(s => s.DungeonIndex == index).WalkPoints);
                var start = VeldrathWayfindingPlan.At(path, Mathf.Max(0, marker.Distance - 20));
                actor.Teleport(ground.At(new Vector2(start.Position.x, start.Position.z)) + Vector3.up * .04f, Quaternion.LookRotation(start.Forward));
                // Walk along the actual authored path, no straight shortcut through a bend.
                for (float distance = start.Distance + .25f; distance <= marker.Distance - 12; distance += .25f)
                {
                    var next = VeldrathWayfindingPlan.At(path, distance); int budget = 120;
                    while (Vector3.ProjectOnPlane(next.Position - actor.transform.position, Vector3.up).magnitude > .12f && budget-- > 0)
                    {
                        var delta = next.Position - actor.transform.position;
                        actor.Step(new Vector2(delta.x, delta.z).normalized, 1f / 90);
                        if (++steps % 3 == 0) yield return null;
                    }
                    Assert.Greater(budget, 0, "Motor blocked beside route " + index);
                }
                actor.Step(Vector2.zero, 1f / 90);
                yield return NaturalWayfindingAcceptance.CaptureGuide(world, marker, folder + "/Destination-" + (index + 1), (ok, label) => Assert.IsTrue(ok, label));
            }
            Time.timeScale = 0; var positions = view.Markers.Select(m => m.Label.transform.parent.position).ToArray();
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(view.Markers.Select(m => m.Label.transform.parent.position), Is.EqualTo(positions)); Time.timeScale = 1;
            owner.enabled = false; Assert.IsFalse(view.Root.activeSelf); owner.enabled = true; yield return null;
            Assert.IsTrue(view.Root.activeSelf); Assert.That(owner.Wayfinding, Is.SameAs(view));
            Assert.That(world.Host.Actor.Session.Experience, Is.EqualTo(xp));
            Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted, Is.EqualTo(cleared));
            File.WriteAllText(folder + "/Scope.txt", "Fresh isolated campaign. Three setup teleports, then local route walks using production motor; offscreen 16:9 camera renders. No human navigation success or readability approval. No combat wins injected by this test. Steps=" + steps);
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (camera != null) { camera.targetTexture = oldTarget; camera.aspect = oldAspect; }
            if (target != null) { target.Release(); Object.Destroy(target); }
            if (Bootstrap.Instance != null && !Bootstrap.Instance.Scenes.IsLoading)
            { Bootstrap.Instance.Scenes.TryLoadMenu(); yield return Wait(() => !Bootstrap.Instance.Scenes.IsLoading, "Menu cleanup"); }
            if (oldSettings != null) UnityEngine.InputSystem.InputSystem.settings = oldSettings;
            if (settings != null) Object.Destroy(settings);
            Bootstrap.TestPersistenceRoot = oldSave; AppearanceProfileStore.TestRoot = oldAppearance;
        }
    }
}
