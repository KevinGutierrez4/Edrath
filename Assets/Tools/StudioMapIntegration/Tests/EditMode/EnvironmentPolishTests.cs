using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.StudioMap.Tests
{
    public sealed class EnvironmentPolishTests
    {
        EnvironmentPolish polish;VeldrathGround ground;
        [SetUp]public void Open(){EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);polish=Object.FindAnyObjectByType<EnvironmentPolish>();ground=Object.FindAnyObjectByType<VeldrathGround>();Assert.IsNotNull(polish);}
        [Test]public void ReliefJoinsRealTerrainAndKeepsWalkingRoutesClear()
        {
            var paths=Object.FindAnyObjectByType<VeldrathLandscapeFinish>().Loops.Select(l=>l.Points).Concat(Object.FindObjectsByType<DungeonExteriorSector>().Select(s=>s.WalkPoints)).ToArray();var meshes=polish.GetComponentsInChildren<MeshFilter>();Assert.That(meshes.Length,Is.EqualTo(polish.ReliefCount));Assert.That(meshes.Length,Is.GreaterThanOrEqualTo(8));
            foreach(var filter in meshes){var mesh=filter.sharedMesh;Assert.That(mesh.vertexCount,Is.LessThan(200));Assert.IsNotNull(filter.GetComponent<MeshCollider>());Assert.That(mesh.normals.Average(n=>n.y),Is.GreaterThan(.7f));foreach(var p in mesh.vertices.Skip(mesh.vertexCount-25))Assert.That(Mathf.Abs(p.y-ground.At(new Vector2(p.x,p.z)).y),Is.LessThan(.01f));foreach(var p in mesh.vertices)foreach(var line in paths)for(int i=1;i<line.Length;i++)Assert.That(Gap(p,line[i-1],line[i]),Is.GreaterThan(4.7f));}
        }
        static float Gap(Vector3 p,Vector3 a,Vector3 b){var v=new Vector2(p.x,p.z);var x=new Vector2(a.x,a.z);var d=new Vector2(b.x-a.x,b.z-a.z);return Vector2.Distance(v,x+d*Mathf.Clamp01(Vector2.Dot(v-x,d)/Mathf.Max(.001f,d.sqrMagnitude)));}
        [Test]public void ExistingUndergrowthLeavesFiveViewsOpen()
        {
            var natural=Object.FindAnyObjectByType<NaturalEnvironmentFinish>();var sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();var draws=Object.FindObjectsByType<VeldrathGrassBatch>();
            Assert.That(polish.ClearViewPoints.Length,Is.EqualTo(5));Assert.That(polish.ClearedPlants,Is.GreaterThan(0));
            Assert.That(polish.RegionalPlantsRepositioned,Is.GreaterThan(0));Assert.That(polish.SoftenedBanks,Is.GreaterThan(0));
            Assert.That(polish.IndividualPlantsRepositioned,Is.GreaterThan(0));
            foreach(var batch in draws.SelectMany(d=>d.Batches).Where(b=>b.Mesh.vertexCount==4&&!b.Material.name.Contains("Tree")))foreach(var matrix in batch.Matrices)
            {var p=(Vector3)matrix.GetColumn(3);for(int i=0;i<5;i++){var view=polish.ClearViewPoints[i];var target=i<4?sectors[i].transform.position:natural.RiverViewTarget;var forward=Vector3.ProjectOnPlane(target-view,Vector3.up).normalized;Assert.That(Gap(p,view-forward*12,view+forward*2),Is.GreaterThanOrEqualTo(3.79f));}}
            var textures=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary").Entries.Where(e=>!e.Id.Contains("Tree")&&e.Sprite!=null).Select(e=>e.Sprite.texture).ToHashSet();
            foreach(var plant in Object.FindObjectsByType<VeldrathPlantView>().Where(p=>p.Surface!=null&&p.Surface.sprite!=null&&textures.Contains(p.Surface.sprite.texture)&&p.GetComponentsInChildren<Collider>().Length==0))for(int i=0;i<5;i++){var view=polish.ClearViewPoints[i];var target=i<4?sectors[i].transform.position:natural.RiverViewTarget;var forward=Vector3.ProjectOnPlane(target-view,Vector3.up).normalized;Assert.That(Gap(plant.transform.position,view-forward*12,view+forward*2),Is.GreaterThanOrEqualTo(4.49f));}
        }
        [Test]public void FourDistinctSignatureGroupsReuseSmallMeshesAndPixelPlants()
        {
            var draws=polish.GetComponentsInChildren<VeldrathGrassBatch>();Assert.That(draws.Length,Is.EqualTo(4));Assert.That(polish.SignatureDetails,Is.GreaterThanOrEqualTo(12));foreach(var draw in draws){Assert.IsTrue(draw.name.StartsWith("D"));Assert.That(draw.GetComponentsInChildren<Collider>().Length,Is.Zero);Assert.That(draw.RenderDistance,Is.LessThanOrEqualTo(48));Assert.That(draw.TotalInstances,Is.InRange(12,60));foreach(var b in draw.Batches){Assert.That(b.Mesh.vertexCount,Is.LessThanOrEqualTo(42));Assert.That(b.Matrices.Length,Is.LessThan(100));Assert.IsTrue(b.Material.enableInstancing);}}
        }
        [Test]public void TreesRemainTwoDimensionalWithTheirOriginalTrunkProxies()
        {
            Assert.That(polish.RecomposedTrees,Is.GreaterThan(120));foreach(var s in Object.FindObjectsByType<DungeonExteriorSector>())foreach(var tree in s.transform.Find("Visuals").Cast<Transform>().Where(t=>t.name.StartsWith("BillboardTree_"))){Assert.IsNotNull(tree.GetComponentInChildren<SpriteRenderer>());var proxy=s.transform.Find("Collision/BillboardTrunk_"+tree.name.Substring("BillboardTree_".Length));Assert.IsNotNull(proxy);Assert.That(Vector2.Distance(new Vector2(tree.position.x,tree.position.z),new Vector2(proxy.position.x,proxy.position.z)),Is.LessThan(.01f));}
            foreach(var b in Object.FindAnyObjectByType<VeldrathLandscapeFinish>().GetComponentsInChildren<VeldrathGrassBatch>().SelectMany(d=>d.Batches).Where(b=>b.Material.name.Contains("Tree")))Assert.That(b.Mesh.vertexCount,Is.EqualTo(4));
        }
    }
}
