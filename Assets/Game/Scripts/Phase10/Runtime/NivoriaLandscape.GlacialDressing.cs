using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        // These are presentation materials. Collision, puzzle ice and navigation keep their owners.
        readonly Dictionary<int, Material> glacialSurfaces = new Dictionary<int, Material>();

        Material GlacialSurface(int id, int role)
        {
            int key = id * 10 + role;
            if (glacialSurfaces.TryGetValue(key, out var found)) return found;
            var shader = Resources.Load<Shader>("Nivoria/DungeonExpansion/GlacialArchitecture");
            if (shader == null) throw new InvalidOperationException("Glacial architecture shader missing");
            var material = new Material(shader) { name = "NivoriaGlacial_" + id + "_" + role };
            // role 0: walking surface; 1: enclosure; 2: crystalline accretion; 3: exposed ship timber.
            var deep = id == 0 ? new Color(.055f, .18f, .24f) : id == 1 ? new Color(.075f, .17f, .25f)
                : id == 2 ? new Color(.06f, .23f, .31f) : new Color(.075f, .105f, .21f);
            var frost = id == 3 ? new Color(.57f, .66f, .82f) : id == 1 ? new Color(.65f, .83f, .91f)
                : new Color(.52f, .79f, .87f);
            material.SetColor("_BaseColor", deep);
            material.SetColor("_FrostColor", frost);
            material.SetColor("_SubstrateColor", id == 0 ? new Color(.21f, .24f, .25f) : new Color(.16f, .2f, .27f));
            material.SetFloat("_IceCoverage", role == 2 ? .94f : role == 3 ? .42f : role == 0 ? (id == 0 ? .28f : id == 1 ? .32f : .5f) : .84f);
            material.SetFloat("_Substrate", id == 0 && (role == 0 || role == 3) ? 1 : role == 0 || id == 1 && role == 1 ? 2 : 0);
            material.SetFloat("_Smoothness", role == 2 ? .7f : role == 0 ? .4f : .56f);
            material.SetFloat("_VeinScale", id == 2 ? .72f : id == 3 ? .9f : 1.15f);
            material.SetFloat("_Cull", 2);
            materials.Add(material); glacialSurfaces.Add(key, material); return material;
        }

        Material SpatialFloorMaterial(int id) => id == 2 ? DungeonSurfaceMaterial(Ice, id) : GlacialSurface(id, 0);
        Material SpatialWallMaterial(int id) => id == 2 ? DungeonSurfaceMaterial(Ice, id) : GlacialSurface(id, 1);

        // A closed irregular crystal, not a billboard or a rescaled gameplay prop. No collider.
        void GlacialSpire(string name, Vector3 bottom, Vector3 tip, float radius, Material material, int seed)
        {
            var axis = (tip - bottom).normalized;
            var right = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.forward : Vector3.up).normalized;
            var forward = Vector3.Cross(axis, right);
            const int sides = 7;
            var vertices = new List<Vector3>(); var indices = new List<int>();
            for (int ring = 0; ring < 3; ring++)
            {
                float t = ring == 0 ? 0 : ring == 1 ? .36f : .78f;
                float taper = ring == 0 ? 1 : ring == 1 ? .83f : .36f;
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2 / sides;
                    float r = radius * taper * (1 + .17f * Mathf.Sin(seed + s * 2.3f + ring));
                    vertices.Add(Vector3.Lerp(bottom, tip, t) + (right * Mathf.Cos(a) + forward * Mathf.Sin(a)) * r);
                }
            }
            vertices.Add(tip); vertices.Add(bottom);
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                indices.AddRange(new[] { 22, next, s, 14 + s, 14 + next, 21 });
                for (int ring = 0; ring < 2; ring++)
                {
                    int a = ring * sides + s, b = ring * sides + next;
                    indices.AddRange(new[] { a, b, a + sides, b, b + sides, a + sides });
                }
            }
            // The ring basis has clockwise outward winding; separate faces preserve icy facets.
            var faceted = new Vector3[indices.Count]; var triangles = new int[indices.Count];
            for (int i = 0; i < indices.Count; i++) { faceted[i] = vertices[indices[i]]; triangles[i] = i; }
            Geometry(name, Vector3.zero, faceted, triangles, material, false);
        }

        void GlacialRoomDressing(Vector3 p, NivoriaSpatialPlans.Node node, int id, List<Vector3> exits)
        {
            int first = transform.childCount;
            var ice = GlacialSurface(id, 2); var polygon = NivoriaSpatialPlans.Polygon(node);
            float spacing = id == 2 ? 9 : 4;
            for (int edge = 0; edge < polygon.Length; edge++)
            {
                var a = polygon[edge]; var b = polygon[(edge + 1) % polygon.Length];
                int count = Mathf.Max(1, Mathf.FloorToInt(Vector3.Distance(a, b) / spacing));
                // Round/ice polygons have short edges. Select separated sectors instead of decorating all of them.
                if (polygon.Length > 16 && edge % (id == 2 ? 5 : 3) != 0) continue;
                for (int n = 0; n < count; n++)
                {
                    var q = Vector3.Lerp(a, b, (n + .5f) / count); var inward = -q.normalized;
                    bool doorway = false;
                    foreach (var exit in exits)
                    {
                        var direction = Vector3.ProjectOnPlane(exit, Vector3.up).normalized;
                        float along = Vector3.Dot(q, direction);
                        if (along > 0 && (q - direction * along).magnitude < 6) { doorway = true; break; }
                    }
                    if (doorway) continue; // Includes main links, optional wings and unlocked returns.
                    int seed = edge * 19 + n * 7 + id * 31;
                    var contact = p + q + inward * .18f;
                    float length = (id == 2 ? 1 : 2.8f) + .7f * Mathf.Sin(seed * 1.13f);
                    // Keep the lower decoration against the wall and overhead tips above player clearance.
                    GlacialSpire("GlacialWallAccretion_" + id, contact + Vector3.up * 1.1f,
                        contact + Vector3.up * (id == 3 ? 6.8f : 5.4f) + inward * .22f, id == 2 ? .24f : .65f, ice, seed);
                    for (int tooth = 0; tooth < (id == 2 ? 1 : 3); tooth++)
                    {
                        var tangent = (b - a).normalized * (tooth - 1) * .62f;
                        var top = contact + tangent + inward * .4f + Vector3.up * 7.8f;
                        GlacialSpire("GlacialPendant_" + id, top, top + Vector3.down * (length + tooth * .22f),
                            .2f + .08f * tooth, ice, seed + tooth);
                    }
                    if (id == 1 || id == 3)
                    {
                        // Mineral fans / blue burial ice at the base, away from the usable door sectors.
                        var foot = contact + Vector3.up * .04f;
                        for (int shard = 0; shard < 3; shard++)
                            GlacialSpire(id == 1 ? "AstralRimeFan" : "SepulchralBlueIce", foot,
                                foot + inward * (.3f + shard * .12f) + Vector3.up * (.65f + shard * .42f), .36f, ice, seed + shard);
                    }
                }
            }
            // Group only newly authored trim. Existing collision and presentation clocks are untouched.
            var root = new GameObject("GlacialRoomDressing_" + id + "_" + node.key);
            root.transform.SetParent(transform, false);
            for (int i = transform.childCount - 2; i >= first; i--) transform.GetChild(i).SetParent(root.transform, true);
        }

        void FrostNewShipDetails(int first)
        {
            // Only details made by this spatial gallery call; never edits the package or exterior ships.
            var timber = GlacialSurface(0, 3);
            for (int i = first; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                foreach (var renderer in child.GetComponentsInChildren<MeshRenderer>())
                    if (renderer.name == "FrozenNauticalFloorboard" || renderer.name.Contains("SideDeck")
                        || renderer.name.Contains("Hoist") || renderer.name.Contains("CaptainAnchorStock"))
                        renderer.sharedMaterial = timber;
            }
        }
    }
}
