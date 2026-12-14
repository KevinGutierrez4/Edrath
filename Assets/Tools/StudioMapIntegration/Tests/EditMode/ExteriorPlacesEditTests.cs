using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Edrath.Core;
using Edrath.Veldrath;

namespace Edrath.StudioMap.Tests
{
    public sealed class ExteriorPlacesEditTests
    {
        [Test]public void StairSupportIsWalkableGroundRatherThanASealedOpening()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var p=Object.FindAnyObjectByType<DungeonExteriorPlacePresentation>();Assert.That(p.EntranceRamp,Is.Not.Null);Assert.That(p.EntranceRamp.transform.IsChildOf(p.Collision),Is.True);Assert.That(p.EntranceRamp.GetComponent<UnityEngine.AI.NavMeshObstacle>(),Is.Null);Assert.That(p.EntranceRamp.sharedMesh.triangles.Length/3,Is.LessThan(500));Assert.That(p.EntranceRamp.sharedMesh.normals.All(n=>n.y>.9f),Is.True);Assert.That(p.EntranceRamp.sharedMesh.bounds.max.y,Is.InRange(.2f,1.9f));
        }
        [Test]public void RegionalEnemySpawnsResourcesAndServicesRemainClear()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);Physics.SyncTransforms();var p=Object.FindAnyObjectByType<DungeonExteriorPlacePresentation>();var content=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");var services=Resources.Load<VeldrathSettlementContent>("F9Settlements");Assert.That(content,Is.Not.Null);Assert.That(services,Is.Not.Null);var points=content.Zones.SelectMany(z=>z.Enemies.Select(e=>e.Position)).Concat(content.Resources.Select(r=>r.Position)).Concat(services.Services.Select(s=>s.Position)).ToArray();Assert.That(points.Length,Is.GreaterThan(10));
            foreach(var point in points)foreach(var c in p.Collision.GetComponentsInChildren<Collider>()){var query=new Vector3(point.x,c.bounds.center.y,point.z);var q=c is MeshCollider?c.bounds.ClosestPoint(query):c.ClosestPoint(query);Assert.That(Vector2.Distance(new Vector2(point.x,point.z),new Vector2(q.x,q.z)),Is.GreaterThan(.8f),c.name+" overlaps regional spawn/resource/service "+point);}
        }
        [Test]public void FourEntrancesHaveCoveredDepthAndConnectedArchitecture()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var p=Object.FindAnyObjectByType<DungeonExteriorPlacePresentation>();var threshold=Object.FindAnyObjectByType<DungeonThresholdPresentation>();Assert.That(p.Sites.Length,Is.EqualTo(4));
            Assert.IsTrue(p.SupportsGrounded);foreach(var s in p.Sites){Assert.That(s.Portal,Is.EqualTo(threshold.Entries[s.Index].Portal));Assert.That(s.Roof,Is.Not.Null);Assert.That(s.BackWall,Is.Not.Null);Assert.That(s.Roof.GetComponent<MeshFilter>().sharedMesh.bounds.size.z,Is.GreaterThanOrEqualTo(10));Assert.That(s.Roof.GetComponent<MeshFilter>().sharedMesh.bounds.max.y,Is.GreaterThan(5));Assert.That(s.Props,Is.GreaterThanOrEqualTo(4));Assert.That(s.Triangles,Is.InRange(3000,450000));}
            Assert.That(p.Sites.Sum(s=>s.Triangles),Is.LessThan(1500000));Assert.That(p.GetComponentsInChildren<Camera>(),Is.Empty);
        }
        [Test]public void NewSolidsPreserveAllApproachesRestStonesAndIngredients()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);Physics.SyncTransforms();var p=Object.FindAnyObjectByType<DungeonExteriorPlacePresentation>();var ground=Object.FindAnyObjectByType<VeldrathGround>();var threshold=Object.FindAnyObjectByType<DungeonThresholdPresentation>();var solids=p.Collision.GetComponentsInChildren<Collider>().Where(c=>c!=p.EntranceRamp).ToArray();Assert.That(solids.Length,Is.GreaterThan(30));
            foreach(var e in threshold.Entries)
            {
                var xz=VeldrathRegionalLocations.ExteriorXZ(e.Index);var points=e.Approach.Concat(new[]{e.Portal+e.Outward*1.4f,ground.At(xz+new Vector2(-6,-5)),ground.At(xz+new Vector2(-8.4f,-5))});if(e.Index<3)points=points.Append(ground.At(VeldrathRegionalLocations.ApothecaryIngredientXZ(e.Index)));
                foreach(var point in points)foreach(var c in solids){var q=c.ClosestPoint(new Vector3(point.x,c.bounds.center.y,point.z));Assert.That(Vector2.Distance(new Vector2(point.x,point.z),new Vector2(q.x,q.z)),Is.GreaterThan(.9f),c.name+" blocks "+point);}
            }
            Assert.That(p.GetComponentsInChildren<Collider>().All(c=>c.transform.IsChildOf(p.Collision)),Is.True);Assert.That(p.Collision.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>().Length,Is.EqualTo(solids.Length));
        }
        [Test]public void TexturedArchitectureHasSupportedMaterialsAndBoundedLights()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var p=Object.FindAnyObjectByType<DungeonExteriorPlacePresentation>();Assert.That(p.GetComponentsInChildren<Renderer>(true).All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader.isSupported)),Is.True);Assert.That(p.GetComponentsInChildren<Light>().Length,Is.EqualTo(4));Assert.That(p.GetComponentsInChildren<Light>().All(l=>l.shadows==LightShadows.None&&l.range<=7),Is.True);
            foreach(var s in p.Sites)Assert.That(s.BackWall.transform.InverseTransformPoint(s.BackWall.bounds.center).z,Is.LessThan(-9));
        }
    }
}
