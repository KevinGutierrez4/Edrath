using System.Linq;
using Edrath.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalVisualCorrectionContracts
    {
        [SetUp]public void Open()=>EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);
        [Test]public void RoadSoilDoesNotPaintAcrossAnyBridgeDeck()
        {
            var river=Object.FindAnyObjectByType<VeldrathGround>().RegionalSurface.RiverTerrain;int roads=0,samples=0;
            foreach(var f in Object.FindObjectsByType<MeshFilter>().Where(f=>f.name.StartsWith("RegionalRoad_")))
            {
                roads++;var v=f.sharedMesh.vertices;var t=f.sharedMesh.triangles;
                for(int i=0;i<t.Length;i+=3)
                {
                    if(Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]).sqrMagnitude<.00000001f)continue;
                    var p=(v[t[i]]+v[t[i+1]]+v[t[i+2]])/3;
                    Assert.That(river.Bridges.Any(b=>b.TryHeight(new Vector2(p.x,p.z),out _)),Is.False,f.name+" soil over physical bridge at "+p);samples++;
                }
            }
            Assert.That(roads,Is.EqualTo(6));Assert.That(samples,Is.GreaterThan(4000));
            foreach(var b in river.Bridges){var p=(b.Left[b.Left.Length/2]+b.Right[b.Right.Length/2])*.5f;Assert.That(b.TryHeight(new Vector2(p.x,p.z),out _),Is.True,"Positive overlap control");}
        }
        [Test]public void SmallBarrelsRetainAllLodsAndCullBelowTwoTenthsPercent()
        {
            var groups=Object.FindObjectsByType<LODGroup>().Where(g=>g.GetComponentsInParent<Transform>().Any(t=>t.name.Contains("Barrel"))).ToArray();Assert.That(groups.Length,Is.GreaterThan(15));
            foreach(var g in groups)
            {var lod=g.GetLODs();Assert.That(lod.Length,Is.GreaterThanOrEqualTo(3));Assert.That(lod.All(l=>l.renderers.Length>0),Is.True);Assert.That(lod.Last().screenRelativeTransitionHeight,Is.InRange(.001f,.0021f),g.name);Assert.That(g.enabled,Is.True,"Keep LOD optimization enabled");}
        }
        [Test]public void DecksRemainPhysicalAndWaterHasNoSolidCollision()
        {
            Assert.That(Object.FindObjectsByType<MeshFilter>().Count(f=>f.name.StartsWith("VeldrathBridge_")&&f.GetComponent<MeshCollider>()!=null),Is.EqualTo(6));
            var water=Object.FindObjectsByType<MeshFilter>().Where(f=>f.name.StartsWith("River_")).ToArray();Assert.That(water.Length,Is.EqualTo(4));foreach(var f in water)Assert.That(f.GetComponent<Collider>(),Is.Null,"Water visual cannot become a floating floor");
        }
        [Test]public void PorchLandingsRestOnTheVisibleImportedSurface()
        {
            Physics.SyncTransforms();var access=Object.FindAnyObjectByType<VeldrathHouseAccess>();Assert.That(access,Is.Not.Null);Assert.That(access.Landings.Length,Is.GreaterThanOrEqualTo(52));
            foreach(var entry in access.Landings)
            {
                var house=GameObject.Find(entry.BuildingId);var hits=house.GetComponentsInChildren<MeshCollider>().Where(c=>c.enabled&&c.name.StartsWith("PublicPorchMesh_")).Select(c=>{bool hit=c.Raycast(new Ray(entry.Platform+Vector3.up*2,Vector3.down),out var r,5);return (hit,r);}).Where(p=>p.hit&&p.r.normal.y>.65f).Select(p=>p.r.point.y).ToArray();
                Assert.That(hits.Length,Is.GreaterThan(0),entry.Id+" needs a visible surface, not just an invisible ramp");Assert.That(hits.Min(y=>Mathf.Abs(y-entry.Platform.y)),Is.LessThan(.035f),entry.Id+" support and art must agree");
            }
        }
    }
}
