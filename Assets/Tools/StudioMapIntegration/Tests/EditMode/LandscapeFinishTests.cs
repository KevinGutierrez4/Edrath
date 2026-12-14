using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.StudioMap.Tests
{
    public sealed class LandscapeFinishTests
    {
        VeldrathLandscapeFinish finish;
        [SetUp]public void Open(){EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);finish=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();Assert.IsNotNull(finish);}
        [Test]public void FourSectorsHaveTwoOptionalWalkableConnectionsEach()
        {
            Assert.That(finish.RegionalRoutes,Is.EqualTo(6));Assert.That(finish.Vistas.Length,Is.EqualTo(4));Assert.That(finish.Loops.Length,Is.EqualTo(8));
            foreach(var group in finish.Loops.GroupBy(l=>l.Dungeon)){Assert.That(group.Count(),Is.EqualTo(2));var sector=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==group.Key);foreach(var loop in group){Assert.That(loop.Points.Length,Is.GreaterThan(8));Assert.That(sector.WalkPoints.Any(p=>Vector3.Distance(p,loop.Points[0])<.05f),Is.True);Assert.That(sector.WalkPoints.Any(p=>Vector3.Distance(p,loop.Points.Last())<.05f),Is.True);}}
        }
        [Test]public void AdditionalGreenCoverAndTreesReuseSharedPixelQuadsWithinCullBudgets()
        {
            var draws=finish.GetComponentsInChildren<VeldrathGrassBatch>();Assert.That(draws.Length,Is.EqualTo(2));Assert.That(draws.Sum(d=>d.TotalInstances),Is.EqualTo(finish.GroundcoverInstances+finish.BillboardTreeInstances));Assert.That(finish.GroundcoverInstances,Is.GreaterThan(1500));
            foreach(var draw in draws){Assert.That(draw.RenderDistance,Is.LessThanOrEqualTo(draw.name=="BillboardCanopy"?105:48));foreach(var batch in draw.Batches){Assert.That(batch.Mesh.vertexCount,Is.EqualTo(4));Assert.That(batch.Material.enableInstancing,Is.True);Assert.That(batch.Matrices.Length,Is.LessThan(400));Assert.That(batch.Material.GetTexture("_MainTex"),Is.Not.Null);}}
            Assert.That(finish.GetComponentsInChildren<VeldrathPlantView>().Length,Is.Zero,"Additional dense vegetation has no per-instance Update");
        }
        [Test]public void EmbankmentsHaveUpwardFacesAndGroundContactAtTheirEdges()
        {
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var banks=finish.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.Contains("RootedBank")||f.name.Contains("BuriedComplexBackdrop")).ToArray();Assert.That(banks.Length,Is.GreaterThanOrEqualTo(2));
            foreach(var bank in banks){Assert.That(bank.sharedMesh.normals.Average(n=>n.y),Is.GreaterThan(0));foreach(var v in bank.sharedMesh.vertices.Skip(bank.sharedMesh.vertexCount-41)){var p=bank.transform.TransformPoint(v);Assert.That(Mathf.Abs(p.y-ground.At(new Vector2(p.x,p.z)).y),Is.LessThan(.02f),"Embankment border must join existing ground");}Assert.IsNotNull(finish.GetComponentsInChildren<MeshCollider>().FirstOrDefault(c=>c.sharedMesh==bank.sharedMesh));}
        }
        [Test]public void RouteMarkersAndScenicStructuresAreBoundedAndUseExistingKits()
        {
            Assert.That(finish.NewArchitectureInstances,Is.InRange(20,40));var labels=finish.GetComponentsInChildren<TextMesh>();Assert.That(labels.Length,Is.GreaterThanOrEqualTo(16));Assert.That(labels.All(t=>t.characterSize>=.1f),Is.True);
            foreach(var f in finish.GetComponentsInChildren<MeshFilter>().Where(f=>f.transform.parent!=null&&f.transform.parent.name.StartsWith("ConnectedKit_")))Assert.That(AssetDatabase.GetAssetPath(f.sharedMesh),Does.StartWith("Assets/Game/Art/DungeonExteriorSectors_v001/"));
            Assert.That(Object.FindObjectsByType<Transform>().Count(t=>t.name.StartsWith("RegionalSite_veldrath.dungeon.")&&t.childCount==0),Is.EqualTo(4),"Canonical campaign still populates entrances at runtime");
        }
        [Test]public void DenseNewUnderstoryLeavesTheActualCurvedAndLateralPathsReadable()
        {
            var paths=finish.Loops.Select(l=>l.Points).Concat(Object.FindObjectsByType<DungeonExteriorSector>().Select(s=>s.WalkPoints)).ToArray();
            foreach(var batch in finish.GetComponentsInChildren<VeldrathGrassBatch>().Where(d=>d.name!="BillboardCanopy").SelectMany(d=>d.Batches))foreach(var matrix in batch.Matrices)
            {var v=matrix.GetColumn(3);var p=new Vector2(v.x,v.z);foreach(var line in paths)for(int i=1;i<line.Length;i++){var a=new Vector2(line[i-1].x,line[i-1].z);var b=new Vector2(line[i].x,line[i].z);var d=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude));Assert.That(Vector2.Distance(p,a+d*t),Is.GreaterThanOrEqualTo(2.89f),"New foliage conceals the walk corridor");}}
        }
    }
}
