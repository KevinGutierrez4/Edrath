using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathDensityTests
    {
        [Test]public void ClusteredGrassHasBoundedBatchesClearRoutesAndExistingTextures()
        {
            var scene=SceneManager.GetSceneByPath(VeldrathLayout.ScenePath);bool opened=!scene.IsValid()||!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(VeldrathLayout.ScenePath,OpenSceneMode.Additive);
            try
            {
                foreach(var root in scene.GetRootGameObjects())foreach(var node in root.GetComponentsInChildren<Transform>(true)){Assert.That(UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject),Is.Zero,"Missing script: "+node.name);Assert.That(node.GetComponents<Component>().Any(c=>c==null),Is.False,"Orphan script type: "+node.name);}
                var grass=scene.GetRootGameObjects().Select(g=>g.GetComponent<VeldrathGrassBatch>()).Single(g=>g!=null);Assert.That(grass.TotalInstances,Is.InRange(2000,8000));Assert.That(grass.IndividualDrawDiagnostic,Is.False);var terrain=scene.GetRootGameObjects().Select(g=>g.GetComponent<VeldrathGround>()).Single(g=>g!=null);
                foreach(var b in grass.Batches)
                {
                    Assert.That(b.Matrices.Length,Is.InRange(1,400));Assert.That(b.Material.enableInstancing,Is.True);Assert.That(b.Material.GetFloat("_GpuBillboard"),Is.EqualTo(1));Assert.That(b.Material.GetTexture("_MainTex"),Is.Not.Null);Assert.That(b.Mesh.triangles.Length,Is.EqualTo(6));
                    foreach(var matrix in b.Matrices){var p=matrix.MultiplyPoint3x4(Vector3.zero);Assert.That(VeldrathLayout.NearestRoute(new Vector2(p.x,p.z)),Is.GreaterThanOrEqualTo(1.849f));Assert.That(b.Bounds.Contains(p),Is.True);Assert.That(p.y-terrain.At(new Vector2(p.x,p.z)).y,Is.EqualTo(.005f).Within(.003f));}
                }
            }
            finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
