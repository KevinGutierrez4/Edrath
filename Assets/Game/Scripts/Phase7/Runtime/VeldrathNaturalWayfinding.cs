using System;
using System.Collections.Generic;
using System.Linq;
using Edrath.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Edrath.Veldrath
{
    // Presentation owned by the existing LandscapeFinish lifecycle; no Update or save state.
    public sealed class VeldrathNaturalWayfinding
    {
        public sealed class Marker
        {
            public int Dungeon;
            public float Distance, Remaining;
            public Vector3 Position, Forward;
            public TextMesh Label;
        }
        readonly List<Marker> markers = new List<Marker>();
        readonly List<string> omissions = new List<string>();
        public IReadOnlyList<Marker> Markers => markers;
        public IReadOnlyList<string> Omissions => omissions;
        public GameObject Root { get; private set; }
        public int RoutesInspected { get; private set; }

        public void Build(VeldrathLandscapeFinish owner, VeldrathWorldDirector world)
        {
            if (Root != null) return;
            var roads = Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");
            var first = owner.gameObject.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<FirstLamentRoute>()).FirstOrDefault();
            var ground = owner.gameObject.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<VeldrathGround>()).FirstOrDefault();
            if (roads == null || first == null || first.Signs == null || first.Signs.Length != 3 || ground == null)
            { omissions.Add("Existing road/guide/ground owner unavailable."); return; }
            roads.Validate();
            var template = first.Signs[0].transform.parent;
            var arrow = template.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.sharedMesh != null && f.sharedMesh.vertexCount == 10 && f.sharedMesh.triangles.Length == 48)?.sharedMesh;
            if (arrow == null || template.GetComponentsInChildren<Collider>(true).Length != 0)
            { omissions.Add("Preserved collision-free direction-arrow template unavailable."); return; }
            Root = new GameObject("NaturalWayfinding_v001"); Root.SetActive(false); Root.transform.SetParent(owner.transform, false);
            var oldLabels = owner.GetComponentsInChildren<TextMesh>(true).Where(t => t.transform.parent != null && t.transform.parent.name.StartsWith("Wayfinding_")).ToArray();
            var sectors = owner.gameObject.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DungeonExteriorSector>()).ToArray();
            for (int index = 0; index < 4; index++)
            {
                var route = roads.Routes.Single(r => r.Destination == VeldrathRegionalLocations.SiteId(index));
                var sector = sectors.Single(s => s.DungeonIndex == index);
                Vector3[] path = index == 0 ? first.Path : VeldrathWayfindingPlan.JoinApproach(route.Points, sector.WalkPoints);
                float length = VeldrathWayfindingPlan.Length(path); string keyword = index == 1 ? "susurros" : index == 2 ? "polen" : "santuario";
                var existing = index == 0 ? first.Signs : oldLabels.Where(t => t.text.ToLowerInvariant().Contains(keyword)).ToArray();
                var anchors = existing.Select(t => VeldrathWayfindingPlan.Project(path, t.transform.position)).Where(p => p.LateralDistance <= 10).Select(p => p.Distance).ToArray();
                RoutesInspected++;
                foreach (float wanted in VeldrathWayfindingPlan.MissingGuides(length, anchors, owner.MaximumGuideGap))
                {
                    var occupied = anchors.Concat(markers.Where(m => m.Dungeon == index).Select(m => m.Distance)).ToArray();
                    if (!TryPlacement(path, wanted, occupied, roads, world.Canonical.ExteriorContent, ground, out var sample, out var position))
                    { omissions.Add("No clear roadside placement for " + route.Destination + " at " + Mathf.RoundToInt(wanted)); continue; }
                    var sign = Object.Instantiate(template.gameObject, Root.transform, false);
                    sign.name = "Direction_" + route.Destination + "_" + Mathf.RoundToInt(sample.Distance);
                    sign.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.Cross(sample.Forward, Vector3.up)));
                    sign.transform.localScale = Vector3.one;
                    var board = sign.GetComponentsInChildren<MeshFilter>(true).Where(f => f.GetComponent<TextMesh>() == null).OrderByDescending(f => f.transform.localPosition.y).First();
                    board.sharedMesh = arrow;
                    var label = sign.GetComponentInChildren<TextMesh>(true);
                    label.text = Title(index) + "\n" + Mathf.RoundToInt(length - sample.Distance) + " m";
                    label.characterSize = .105f; label.GetComponent<Renderer>().enabled = true;
                    var visibility = label.GetComponent<CanonicalWorldLabel>(); visibility.KeepInGameplayFrame = true; visibility.MaximumCameraDistance = 24;
                    markers.Add(new Marker { Dungeon = index, Distance = sample.Distance, Remaining = length - sample.Distance, Position = position, Forward = sample.Forward, Label = label });
                }
            }
            Root.SetActive(owner.isActiveAndEnabled);
        }

        static string Title(int index) => index == 0 ? "Raíces del\nPrimer Lamento" : index == 1 ? "La Arboleda de\nlos Susurros" : index == 2 ? "Catacumbas del\nPolen Negro" : "Santuario de\nlas Raíces";

        static bool TryPlacement(Vector3[] path, float wanted, float[] occupied, VeldrathRegionalRoadNetwork roads,
            VeldrathExteriorContent encounters, VeldrathGround ground, out VeldrathWayfindingPlan.Sample sample, out Vector3 position)
        {
            float length = VeldrathWayfindingPlan.Length(path);
            foreach (float along in new[] { 0f, -18f, 18f, -30f, 30f })
            {
                float distance = wanted + along;
                if (distance < 12 || distance > length - 12) continue;
                if (occupied.Any(p => Mathf.Abs(p - distance) < 24)) continue;
                var at = VeldrathWayfindingPlan.At(path, distance); var right = Vector3.Cross(Vector3.up, at.Forward);
                foreach (float lateral in new[] { 5.6f, -5.6f, 7.2f, -7.2f })
                {
                    var requested = at.Position + right * lateral; var p = ground.At(new Vector2(requested.x, requested.z));
                    if (roads.Routes.Any(r => VeldrathWayfindingPlan.Project(r.Points, p).LateralDistance < r.Width * .5f + 1)) continue;
                    if (encounters != null && encounters.Zones.Any(z => Vector3.ProjectOnPlane(p - z.Centre, Vector3.up).sqrMagnitude < 18 * 18)) continue;
                    if (Physics.CheckCapsule(p + Vector3.up, p + Vector3.up * 2.6f, .55f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    sample = at; position = p; return true;
                }
            }
            sample = default; position = default; return false;
        }

        public void SetActive(bool active) { if (Root != null) Root.SetActive(active); }
        public void Dispose() { if (Root != null) Object.Destroy(Root); Root = null; }
    }
}
