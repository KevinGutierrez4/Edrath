using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Edrath.Core;
using Edrath.Veldrath;
using Edrath.Persistence;
namespace Edrath.StudioMap.Tests
{
    public sealed class ExteriorDetailEditTests
    {
        ExteriorDetailPresentation Open(){EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);return Object.FindAnyObjectByType<ExteriorDetailPresentation>();}
        [Test]public void FourDecorationsAddNoCollisionOrGameplayOwners()
        {
            var p=Open();Assert.That(p.Sites.Length,Is.EqualTo(4));Assert.That(p.GetComponentsInChildren<Collider>(true),Is.Empty);Assert.That(p.GetComponentsInChildren<Camera>(true),Is.Empty);Assert.That(p.GetComponentsInChildren<RestPoint>(true),Is.Empty);Assert.That(p.Sites.Sum(s=>s.Triangles),Is.InRange(4000,30000));
            foreach(var s in p.Sites){Assert.That(s.Visual.GetComponentsInChildren<MeshFilter>(true).Length,Is.EqualTo(8));Assert.That(s.Visual.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).All(m=>m!=null&&m.shader.isSupported),Is.True);}
        }
        [Test]public void SoilKeepsGeometryAndReducesUnbrokenOpaqueCoverage()
        {
            var p=Open();foreach(var s in p.Sites){Assert.AreNotSame(s.BeforeMesh,s.AfterMesh);Assert.That(s.AfterMesh.vertices,Is.EqualTo(s.BeforeMesh.vertices));Assert.That(s.AfterMesh.triangles,Is.EqualTo(s.BeforeMesh.triangles));Assert.That(s.AfterMesh.colors.Average(c=>c.a),Is.LessThan(s.BeforeMesh.colors.Average(c=>c.a)*.8f));Assert.That(s.AfterGround.GetFloat("_ZWrite"),Is.EqualTo(0));Assert.That(s.AfterGround.renderQueue,Is.EqualTo(3000));}
        }
        [Test]public void RestDetailUsesCanonicalStonePositionsAndBoundedRealtimeLighting()
        {
            var p=Open();Assert.That(p.TextMaterial.shader.isSupported,Is.True);Assert.That(p.TextMaterial.renderQueue,Is.EqualTo(3010));var ground=Object.FindAnyObjectByType<VeldrathGround>();var old=Object.FindAnyObjectByType<ExteriorIntegrationPresentation>();Assert.That(p.GetComponentsInChildren<Light>(true).Length,Is.EqualTo(4));var rock=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="RestStone_0").GetComponentInChildren<MeshFilter>().sharedMesh;var colors=rock.isReadable?rock.colors:new Color[0];System.IO.File.WriteAllText("Docs/Phase9/ExteriorDetail_20261206_01/RestBodyVertexAudit.txt",rock.name+" | vertexColorCount="+colors.Length+" | average="+(colors.Length>0?new Vector3(colors.Average(c=>c.r),colors.Average(c=>c.g),colors.Average(c=>c.b)).ToString():"not CPU readable")+" | Body weathered shader ignores auxiliary vertex tint; world mapped texture");
            foreach(var s in p.Sites){var expected=ground.At(VeldrathRegionalLocations.ExteriorXZ(s.Index)+new Vector2(-8.4f,-5));Assert.That(Vector3.Distance(expected,s.RestPosition),Is.LessThan(.01f));Assert.That(Vector3.Distance(s.LabelPosition,s.RestPosition),Is.LessThan(.9f));Assert.AreSame(old.Sites[s.Index].Lights[0],s.Key);Assert.IsTrue(s.RestMaterial.shader.isSupported);Assert.That(s.RestMaterial.shader.name,Is.EqualTo("Edrath/Veldrath/RestWeatheredSurface"));Assert.That(s.RestLamp.range,Is.LessThanOrEqualTo(3.2f));Assert.That(s.RestLamp.shadows,Is.EqualTo(LightShadows.None));Assert.That(s.RestLamp.lightmapBakeType,Is.EqualTo(LightmapBakeType.Realtime));}
        }
        [Test]public void DecorationRemainsLowAndOutsideTheCentralEntranceCorridor()
        {
            var p=Open();foreach(var s in p.Sites){var roots=s.Visual.Find("D"+(s.Index+1)+"_BuriedRootTips").GetComponent<MeshFilter>().sharedMesh;foreach(var v in roots.vertices)Assert.That(Mathf.Abs(v.x),Is.GreaterThan(4));var fern=s.Visual.Find("D"+(s.Index+1)+"_SupportFerns").GetComponent<MeshFilter>().sharedMesh;var ground=Object.FindAnyObjectByType<VeldrathGround>();foreach(var v in fern.vertices){var wp=s.Visual.TransformPoint(v);Assert.That(wp.y-ground.At(new Vector2(wp.x,wp.z)).y,Is.InRange(-.05f,.6f));}Assert.That(s.Visual.Find("D"+(s.Index+1)+"_RestLanternFrame"),Is.Not.Null);}
        }
    }
}
