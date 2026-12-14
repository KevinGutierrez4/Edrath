using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Tests
{
    public sealed class WorldPolishContracts
    {
        WorldPolishPresentation state;VeldrathGround ground;
        [SetUp]public void Open(){EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);state=Object.FindAnyObjectByType<WorldPolishPresentation>();ground=Object.FindAnyObjectByType<VeldrathGround>();}
        [Test]public void GroundBlendCompilesAndDecorDoesNotCreateHiddenFloors()
        {Assert.That(state,Is.Not.Null);var shader=Shader.Find("Edrath/WorldPolishGroundBlend");Assert.That(shader!=null&&shader.isSupported&&!ShaderUtil.ShaderHasError(shader),Is.True);Assert.That(state.DetailRoot.GetComponentsInChildren<Collider>(true).Length,Is.Zero);Assert.That(state.DetailTriangles,Is.InRange(1,100000));Assert.That(state.AccentInstances,Is.InRange(1,1600));Assert.That(state.GardenInstances,Is.InRange(1,1000));}
        [Test]public void TerrainContoursRestOnExistingSamples()
        {
            int checkedVertices=0;foreach(var f in state.DetailRoot.GetComponentsInChildren<MeshFilter>())
            {var m=f.sharedMesh;var v=m.vertices;var colors=m.colors;for(int i=0;i<v.Length;i++){if(colors.Length!=v.Length||colors[i].a<.5f)continue;var p=f.transform.TransformPoint(v[i]);Assert.That(ground.RegionalSurface.TrySample(new Vector2(p.x,p.z),out float y),Is.True);Assert.That(p.y-y,Is.EqualTo(.028f).Within(.001f));checkedVertices++;}}
            Assert.That(checkedVertices,Is.GreaterThan(100));
        }
        [Test]public void NonmetalVariantsPreserveOriginalAlbedoNormalAndOcclusion()
        {
            Assert.That(state.MaterialBindings.Length,Is.GreaterThan(25));int count=0;foreach(var b in state.MaterialBindings)for(int i=0;i<b.before.Length;i++)
            {var a=b.before[i];var c=b.after[i];if(ReferenceEquals(a,c))continue;count++;Assert.That(AssetDatabase.GetAssetPath(c),Does.Contain("/WorldPolish/"));Assert.That(c.GetFloat("_Metallic"),Is.Zero);Assert.That(c.GetFloat("_Smoothness"),Is.InRange(.12f,.26f));Assert.That(c.GetTexture("_MetallicGlossMap"),Is.Null);foreach(var key in new[]{"_BaseMap","_BumpMap","_OcclusionMap"})Assert.That(c.GetTexture(key),Is.SameAs(a.GetTexture(key)));Assert.That(c.GetColor("_BaseColor"),Is.EqualTo(a.GetColor("_BaseColor")));}
            Assert.That(count,Is.GreaterThan(25));
        }
        [Test]public void RegionalRibbonsDoNotOverpaintExistingCityPaving()
        {
            var towns=new[]{new Vector2(249.6f,21.6f),new Vector2(297.6f,357.6f)};var content=Resources.Load<VeldrathSettlementContent>("F9Settlements");int samples=0;
            foreach(var f in state.DetailRoot.GetComponentsInChildren<MeshFilter>()){var mesh=f.sharedMesh;var v=mesh.vertices;var colors=mesh.colors;for(int k=0;k<v.Length;k++){var p=f.transform.TransformPoint(v[k]);for(int i=0;i<towns.Length;i++)if(Vector2.Distance(new Vector2(p.x,p.z),towns[i])<content.BoundaryRadius(i)+2){Assert.That(colors[k].a,Is.Zero);samples++;}}}Assert.That(samples,Is.GreaterThan(100));
        }
        [Test]public void MovedTreesRetainAuthoredCountsAndMatchingProxies()
        {
            var data=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");Assert.That(data.Placements.Count(p=>p.Solid),Is.EqualTo(3500));Assert.That(data.Placements.Count(p=>!p.Solid),Is.EqualTo(11821));Assert.That(state.TreeShifts.Length,Is.GreaterThan(0));
            foreach(var s in state.TreeShifts){Assert.That(Vector3.Distance(s.before,s.after),Is.LessThan(5));Assert.That(s.target.position,Is.EqualTo(s.after));Assert.That(s.target.GetComponent<CapsuleCollider>().radius,Is.EqualTo(.42f));Assert.That(data.Placements.Any(p=>p.Solid&&(p.Position-s.after).sqrMagnitude<.0001f),Is.True);}
            foreach(var b in state.InstanceBindings){Assert.That(b.before.Sum(x=>x.Matrices.Length),Is.EqualTo(b.after.Sum(x=>x.Matrices.Length)));Assert.That(b.after.All(x=>x.Matrices.Length<=400),Is.True);}
        }
        [Test]public void ComparisonRestoresCurrentMaterialsTreesAndColliderFlags()
        {
            var colliders=Object.FindObjectsByType<Collider>();var enabled=colliders.Select(c=>c.enabled).ToArray();try{state.SetDetailed(false);Assert.That(state.DetailRoot.activeSelf,Is.False);Assert.That(colliders.Select(c=>c.enabled),Is.EqualTo(enabled));Assert.That(state.TreeShifts.All(s=>(s.target.position-s.before).sqrMagnitude<.0001f),Is.True);}finally{state.SetDetailed(true);}
            Assert.That(state.MaterialBindings.All(b=>b.target.sharedMaterials.SequenceEqual(b.after)),Is.True);Assert.That(state.TreeShifts.All(s=>(s.target.position-s.after).sqrMagnitude<.0001f),Is.True);
        }
    }
}
