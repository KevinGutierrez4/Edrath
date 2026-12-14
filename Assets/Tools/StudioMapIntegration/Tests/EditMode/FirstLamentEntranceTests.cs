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
    public sealed class FirstLamentEntranceTests
    {
        [SetUp]public void Open()=>EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);
        [Test]public void EntranceIsAReusableScenePrefabWithBoundedGeometryAndOriginalPhysicsOwnership()
        {
            var p=Object.FindObjectsByType<FirstLamentEntrancePresentation>().Single();
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(p.gameObject),Does.EndWith("FirstLamentReturnEntrance.prefab"));
            Assert.That(p.transform.position,Is.EqualTo(new Vector3(0,0,1)));Assert.That(p.Architecture,Is.Not.Null);
            Assert.That(p.GetComponentsInChildren<Collider>().Length,Is.Zero);
            int actual=p.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);
            Assert.That(actual,Is.EqualTo(p.Triangles));Assert.That(actual,Is.InRange(1000,12000));
            var flames=p.GetComponentsInChildren<ParticleSystem>();Assert.That(flames.Length,Is.EqualTo(2));Assert.That(flames.All(f=>f.main.maxParticles<=12&&!f.main.useUnscaledTime),Is.True);
            foreach(var f in p.GetComponentsInChildren<MeshFilter>())Assert.That(AssetDatabase.GetAssetPath(f.sharedMesh),Does.StartWith("Assets/Game/Art/Phase9FirstLamentEntrance_v002/"));
        }
        [Test]public void StructuralJambsKeepTheCentralApproachOpenAndDoNotUseUnlitFlatPlaceholders()
        {
            var p=Object.FindAnyObjectByType<FirstLamentEntrancePresentation>();
            var vertices=p.GetComponentsInChildren<MeshFilter>().Where(f=>new[]{"HandCutJambsAndLintel","LayeredStoneMoldings","FloorConnectedDoorRoots"}.Contains(f.name)).SelectMany(f=>f.sharedMesh.vertices).ToArray();
            Assert.That(vertices.Any(v=>Mathf.Abs(v.x)<1.30f&&v.y>.1f&&v.y<2.5f&&v.z>-.9f),Is.False,"Masonry/roots may not occupy the original body approach");
            foreach(var r in p.GetComponentsInChildren<Renderer>())Assert.That(r.sharedMaterial.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));
            var lamps=p.GetComponentsInChildren<Light>();Assert.That(lamps.Length,Is.EqualTo(3));Assert.That(lamps.Count(l=>l.name.StartsWith("ExitAmber")),Is.EqualTo(2));Assert.That(lamps.All(l=>l.shadows==LightShadows.None&&l.range<=5),Is.True);
            foreach(var materialName in new[]{"DistantMutedForest","WarmSconceEmbers"})Assert.That(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9FirstLamentEntrance_v002/"+materialName+".mat").IsKeywordEnabled("_EMISSION"),Is.True,"Emission survives URP validation");
        }
        [Test]public void DistantVistaUsesBoundedOwnTextureAndPreservesAThreeDimensionalPassage()
        {
            var p=Object.FindAnyObjectByType<FirstLamentEntrancePresentation>();var card=p.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="QuietTransitionBackdrop");var texture=card.GetComponent<Renderer>().sharedMaterial.GetTexture("_EmissionMap");
            Assert.That(texture,Is.Not.Null);Assert.That(AssetDatabase.GetAssetPath(texture),Does.StartWith("Assets/Game/Art/Phase9FirstLamentEntrance_v002/"));Assert.That(Mathf.Max(texture.width,texture.height),Is.LessThanOrEqualTo(1024));
            Assert.That(card.sharedMesh.uv.Distinct().Count(),Is.EqualTo(4));Assert.That(card.transform.TransformPoint(card.sharedMesh.bounds.center).z,Is.LessThan(p.transform.position.z-3));
            Assert.That(p.GetComponentsInChildren<MeshFilter>().Any(f=>f.name=="RecessedReturnPassage"&&f.sharedMesh.bounds.size.z>3),Is.True);
        }
        [Test]public void RearIsOpaqueAcrossStoneAndMortarWhileTheForestRemainsInFront()
        {
            var p=Object.FindAnyObjectByType<FirstLamentEntrancePresentation>();
            var rear=p.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="RearMasonryClosure").sharedMesh;
            var vista=p.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="QuietTransitionBackdrop").sharedMesh;
            Assert.That(rear.bounds.max.z,Is.LessThan(vista.bounds.min.z),"Rear cap must stay behind the forest and original approach");
            for(int row=0;row<=16;row++)for(int col=0;col<=18;col++)
            {
                var ray=new Ray(new Vector3(-2.65f+col*5.3f/18,.03f+row*4.96f/16,-6),Vector3.forward);
                Assert.That(FirstFacingHit(rear,ray),Is.InRange(1.8f,2.5f),"Reverse ray must encounter opaque stone, including mortar joints: "+ray.origin);
            }
            var front=new Ray(new Vector3(0,1.8f,0),Vector3.back);
            Assert.That(FirstFacingHit(vista,front),Is.LessThan(FirstFacingHit(rear,front)),"The new wall may not cover the forest from the front");
        }
        static float FirstFacingHit(Mesh mesh,Ray ray)
        {
            float nearest=float.PositiveInfinity;var v=mesh.vertices;var t=mesh.triangles;
            for(int i=0;i<t.Length;i+=3)
            {
                var a=v[t[i]];var e1=v[t[i+1]]-a;var e2=v[t[i+2]]-a;
                var h=Vector3.Cross(ray.direction,e2);float det=Vector3.Dot(e1,h);if(det<=.000001f)continue;
                var s=ray.origin-a;float u=Vector3.Dot(s,h)/det;if(u<0||u>1)continue;
                var q=Vector3.Cross(s,e1);float w=Vector3.Dot(ray.direction,q)/det;if(w<0||u+w>1)continue;
                float distance=Vector3.Dot(e2,q)/det;if(distance>=0)nearest=Mathf.Min(nearest,distance);
            }
            return nearest;
        }
    }
}
