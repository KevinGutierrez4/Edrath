using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.StudioMap.Tests
{
    public sealed class NaturalFinishTests
    {
        NaturalEnvironmentFinish finish;
        [SetUp]public void Open(){EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);finish=Object.FindAnyObjectByType<NaturalEnvironmentFinish>();Assert.IsNotNull(finish);}
        static Texture2D Load(string p){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(p));return t;}
        [Test]public void RefinedGroundIsDarkerButPreservesEveryRoadAndRiverMaskPixel()
        {
            foreach(var r in finish.GroundSurfaces){var before=Load("Assets/Game/Art/Phase9SectorGround_v001/"+r.name+".png");var after=Load(AssetDatabase.GetAssetPath(r.sharedMaterial.GetTexture("_BaseMap")));try{var a=before.GetPixels32();var b=after.GetPixels32();Assert.That(b.Length,Is.EqualTo(a.Length));Assert.That(a.Select(c=>c.a),Is.EqualTo(b.Select(c=>c.a)));float oldLight=a.Where(c=>c.a>0).Average(c=>(c.r+c.g+c.b)/3f),newLight=b.Where(c=>c.a>0).Average(c=>(c.r+c.g+c.b)/3f);Assert.That(newLight,Is.LessThan(oldLight*.90f));Assert.IsTrue(r.sharedMaterial.IsKeywordEnabled("_ALPHATEST_ON"));}finally{Object.DestroyImmediate(before);Object.DestroyImmediate(after);}}
        }
        [Test]public void FourVisibleWaterMeshesKeepAllOriginalProfileLevelsAndCoreCoverage()
        {
            var river=Object.FindAnyObjectByType<VeldrathGround>().RegionalSurface.RiverTerrain;Assert.That(finish.Water.Length,Is.EqualTo(4));
            foreach(var arm in river.Arms){var r=finish.Water.Single(r=>r.name=="River_"+arm.Id);Assert.That(r.sharedMaterial.shader.name,Is.EqualTo("Edrath/NaturalRiverFlow"));Assert.IsFalse(ShaderUtil.ShaderHasError(r.sharedMaterial.shader));Assert.That(r.shadowCastingMode,Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));var mesh=r.GetComponent<MeshFilter>().sharedMesh;Assert.That(mesh.vertexCount,Is.EqualTo(arm.Points.Length*2));var v=mesh.vertices;for(int i=0;i<arm.Points.Length;i++)foreach(int j in new[]{0,1}){Assert.That(v[i*2+j].y,Is.EqualTo(arm.Points[i].y).Within(.002f));Assert.That(Vector2.Distance(new Vector2(v[i*2+j].x,v[i*2+j].z),new Vector2(arm.Points[i].x,arm.Points[i].z)),Is.InRange(river.WaterHalfWidth-.01f,9.01f));}}
        }
        [Test]public void AddedRubbleAndBankPlantsUseBoundedSharedBatchesWithoutNewColliders()
        {
            Assert.That(finish.GetComponentsInChildren<Collider>().Length,Is.Zero);var draws=finish.GetComponentsInChildren<VeldrathGrassBatch>();Assert.That(draws.Length,Is.EqualTo(2));Assert.That(draws.Sum(d=>d.TotalInstances),Is.EqualTo(finish.RubbleInstances+finish.BankPlantInstances));Assert.That(finish.RubbleInstances,Is.InRange(20,800));Assert.That(finish.BankPlantInstances,Is.InRange(20,1800));
            foreach(var d in draws){Assert.That(d.RenderDistance,Is.LessThanOrEqualTo(65));foreach(var b in d.Batches){Assert.IsTrue(b.Material.enableInstancing);Assert.That(b.Matrices.Length,Is.InRange(1,800));Assert.That(b.Mesh.vertexCount,Is.LessThanOrEqualTo(42));if(d.name.Contains("Vegetation"))Assert.That(b.Mesh.vertexCount,Is.EqualTo(4),"Vegetation remains 2D");}}
        }
        [Test]public void FirstLamentAndAllGameplayOwnersRemainPresentAfterTheSceneryPass()
        {
            var entry=Object.FindObjectsByType<FirstLamentEntrancePresentation>().Single(p=>p.Exterior);Assert.That(Vector3.Dot(entry.transform.forward,Vector3.right),Is.GreaterThan(.999f));Assert.That(entry.GetComponentsInChildren<Collider>().Length,Is.EqualTo(19));Assert.That(Object.FindObjectsByType<DungeonExteriorSector>().Length,Is.EqualTo(4));Assert.That(Object.FindAnyObjectByType<VeldrathLandscapeFinish>().Loops.Length,Is.EqualTo(8));Assert.That(Object.FindAnyObjectByType<VeldrathGround>().RegionalSurface.RiverTerrain.Bridges.Length,Is.EqualTo(6));
        }
    }
}
