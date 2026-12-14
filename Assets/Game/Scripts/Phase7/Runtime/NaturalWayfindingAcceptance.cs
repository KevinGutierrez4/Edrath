using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Edrath.Veldrath
{
    // Opt-in verification only. No normal-game Update, movement owner or save service.
    public static class NaturalWayfindingAcceptance
    {
        public static IEnumerator CaptureGuide(VeldrathWorldDirector world, VeldrathNaturalWayfinding.Marker marker, string path, Action<bool, string> check)
        {
            yield return RouteSignAcceptance.Observe(world,marker.Label,path,check);
            check(Vector3.Dot(marker.Label.transform.parent.right,marker.Forward)>.99f,"Direction arrow still follows the road");
        }

        public static IEnumerator Run(VeldrathWorldDirector world, string folder, Action<bool, string> check)
        {
            var owner = Object.FindAnyObjectByType<VeldrathLandscapeFinish>(); var view = owner?.Wayfinding;
            check(view?.Root != null, "Natural wayfinding is integrated in the existing campaign presentation");
            if (view?.Root == null) yield break;
            check(view.RoutesInspected == 4 && view.Omissions.Count == 0, "All four destinations inspected without missing placements");
            check(view.Markers.Count >= 3 && view.Markers.Count <= 24, "New roadside confirmation markers remain bounded");
            check(view.Root.GetComponentsInChildren<Collider>(true).Length == 0, "Visual wayfinding adds no collision or navigation blockers");
            check(view.Root.GetComponentsInChildren<Camera>(true).Length == 0, "Wayfinding reuses the existing camera");
            check(!view.Markers.Any(m => m.Dungeon == 0), "Three verified First Lament guides remain sufficient and are not duplicated");
            var actor = world.Host.Arena.Player; var rig = world.Host.Arena.Binding.CameraRig;
            var previousPosition = actor.transform.position; var previousRotation = actor.transform.rotation;
            bool enabled = actor.enabled, free = rig.IsFreeOrbit, automatic = world.AutomaticEncounters, regional = world.Canonical.AutomaticEncounters;
            float yaw = rig.RenderedYaw, pitch = rig.RenderedPitch;
            int xp = world.Host.Actor.Session.Experience; int clears = world.Canonical.Facts.PreviousDungeonsCompleted;
            var ground = Object.FindAnyObjectByType<VeldrathGround>(); var roads = Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");
            var sectors = Object.FindObjectsByType<DungeonExteriorSector>(); int setups = 0;
            Directory.CreateDirectory(folder);
            try
            {
                actor.enabled = false; world.AutomaticEncounters = false; world.Canonical.AutomaticEncounters = false;
                foreach (int index in new[] { 1, 2, 3 })
                {
                    var marker = view.Markers.FirstOrDefault(m => m.Dungeon == index);
                    check(marker != null, "Existing destination receives missing route confirmations: " + index);
                    if (marker == null) continue;
                    var road = roads.Routes.Single(r => r.Destination == Edrath.Core.VeldrathRegionalLocations.SiteId(index));
                    var path = VeldrathWayfindingPlan.JoinApproach(road.Points, sectors.Single(s => s.DungeonIndex == index).WalkPoints);
                    var sample = VeldrathWayfindingPlan.At(path, Mathf.Max(0, marker.Distance - 12));
                    actor.Teleport(ground.At(new Vector2(sample.Position.x, sample.Position.z)) + Vector3.up * .04f, Quaternion.LookRotation(sample.Forward)); setups++; yield return null;
                    yield return CaptureGuide(world, marker, folder + "/Guide-" + (index + 1), check);
                }
                check(world.Host.Actor.Session.Experience == xp && world.Canonical.Facts.PreviousDungeonsCompleted == clears, "Wayfinding observation cannot grant XP or complete dungeons");
            }
            finally
            {
                File.WriteAllText(folder + "/Scope.txt", "Offscreen production-camera observations after " + setups + " explicit setup teleports. No claim of walking between these viewpoints; local road walks are a separate PlayMode test. No human navigation/readability approval. Markers=" + view.Markers.Count + "; omissions=" + string.Join(";", view.Omissions));
                actor.Teleport(previousPosition, previousRotation); actor.enabled = enabled; world.AutomaticEncounters = automatic; world.Canonical.AutomaticEncounters = regional;
                if (free) rig.SetOrbitAngles(yaw, pitch); else rig.UseAutomaticFollow();
            }
        }
    }
}
