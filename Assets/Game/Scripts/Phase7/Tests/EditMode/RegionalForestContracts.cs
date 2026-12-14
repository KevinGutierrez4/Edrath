using System;
using System.Linq;
using Edrath.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalForestContracts
    {
        static float Distance(Vector2 p,Vector2 a,Vector2 b)
        {var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.00001f,d.sqrMagnitude)));}
        [Test]public void ForestKeepsProtectedFootprintAndRoadsClearWithBoundedCounts()
        {
            var forest=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");Assert.That(forest,Is.Not.Null);forest.Validate();Assert.That(forest.Seed,Is.EqualTo(94201));
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var grid=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>().RegionalSurface;var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");
            foreach(var p in forest.Placements)
            {
                var point=new Vector2(p.Position.x,p.Position.z);Assert.That(grid.TrySample(point,out float y),Is.True);Assert.That(p.Position.y,Is.EqualTo(y).Within(.001f));
                float distance=float.MaxValue;foreach(var route in roads.Routes)for(int n=1;n<route.Points.Length;n++)distance=Mathf.Min(distance,Distance(point,new Vector2(route.Points[n-1].x,route.Points[n-1].z),new Vector2(route.Points[n].x,route.Points[n].z)));
                Assert.That(distance,Is.GreaterThanOrEqualTo(p.Solid?8.499f:3.899f),"No trunks/canopies or foliage inside the walk corridor");
                for(int i=0;i<4;i++)Assert.That(Vector2.Distance(point,VeldrathRegionalLocations.ExteriorXZ(i)),Is.GreaterThanOrEqualTo(23.99f),"Entrances, rest and quest sources remain clear");
            }
            var invalid=ScriptableObject.CreateInstance<VeldrathRegionalForest>();try{invalid.Placements=forest.Placements.ToArray();invalid.Placements[0]=new VeldrathRegionalForest.Placement{Family="DryTree",Position=new Vector3(0,0,40),Solid=true};Assert.Throws<ArgumentException>(()=>invalid.Validate());}finally{UnityEngine.Object.DestroyImmediate(invalid);}
        }
        [Test]public void SceneUsesSharedFoliageInBatchesWithOriginalTrunkProxiesAndCompleteBounds()
        {
            var scene=SceneManager.GetSceneByPath(PhaseSevenScenes.Reference);bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var root=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="VeldrathRegionalForest");var forest=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");var renderers=root.GetComponentsInChildren<VeldrathGrassBatch>();Assert.That(renderers.Length,Is.EqualTo(2));
                Assert.That(root.GetComponentsInChildren<VeldrathPlantView>().Length,Is.Zero,"No per-instance Update scripts");Assert.That(renderers.Sum(r=>r.TotalInstances),Is.EqualTo(forest.Placements.Length));var colliders=root.GetComponentsInChildren<Collider>();Assert.That(colliders.Length,Is.EqualTo(forest.Placements.Count(p=>p.Solid)));
                foreach(var collider in colliders){Assert.That(collider,Is.TypeOf<CapsuleCollider>());var c=(CapsuleCollider)collider;Assert.That(c.radius,Is.EqualTo(.42f));Assert.That(c.height,Is.EqualTo(2.8f));Assert.That(c.isTrigger,Is.False);}
                foreach(var renderer in renderers)
                {
                    Assert.That(renderer.Shadows,Is.EqualTo(renderer.name=="TreeInstances"?ShadowCastingMode.TwoSided:ShadowCastingMode.Off));
                    foreach(var batch in renderer.Batches)
                    {
                        Assert.That(batch.Matrices.Length,Is.InRange(1,400));Assert.That(batch.Material.enableInstancing,Is.True);Assert.That(batch.Material.GetFloat("_GpuBillboard"),Is.EqualTo(1));Assert.That(batch.Material.GetFloat("_Cutoff"),Is.EqualTo(.5f));
                        var entry=library.Entries.Single(e=>ReferenceEquals(e.Sprite.texture,batch.Material.GetTexture("_MainTex")));float ppu=entry.Sprite.pixelsPerUnit;
                        Assert.That(batch.Mesh.vertices.Min(p=>p.y),Is.EqualTo(-entry.Sprite.pivot.y/ppu).Within(.0001f));Assert.That(batch.Mesh.vertices.Max(p=>p.y),Is.EqualTo((entry.Sprite.rect.height-entry.Sprite.pivot.y)/ppu).Within(.0001f));
                        bool rootContact=renderer.name=="TreeInstances";Assert.That(batch.Mesh.triangles.Length,Is.EqualTo(rootContact?4608:6));if(rootContact){Assert.That(batch.Material.shader.name,Is.EqualTo("Edrath/VeldrathRootContactV2"));Assert.That(batch.Mesh.uv2.Length,Is.EqualTo(batch.Mesh.vertexCount));var heights=batch.Material.GetTexture("_GroundHeights") as Texture2D;Assert.That(heights,Is.Not.Null);var grid=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>().RegionalSurface;for(int x=0;x<=grid.CellsX;x+=31)for(int z=0;z<=grid.CellsZ;z+=29)Assert.That(heights.GetPixel(x,z).r,Is.EqualTo(grid.Height(x,z)).Within(.00001f),"Actual physical samples, not approximate support normal");}foreach(var matrix in batch.Matrices){Vector3 p=matrix.GetColumn(3);Assert.That(batch.Bounds.Contains(p),Is.True);Assert.That(batch.Bounds.Contains(p+Vector3.up*entry.Sprite.bounds.size.y),Is.True,"Culling retains crowns");}
                    }
                }
                var legacy=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VeldrathGrassBatch>(true)).Single(r=>r.name=="VeldrathGrass");Assert.That(legacy.Shadows,Is.EqualTo(ShadowCastingMode.Off),"Old grass behavior unchanged");
            }
            finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
