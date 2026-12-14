using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.StudioMap.Tests
{
    public sealed class FirstLamentExteriorTests
    {
        const string Art="Assets/Game/Art/Phase9FirstLamentExterior_v001";
        FirstLamentEntrancePresentation owner;
        [SetUp]public void Open()
        {EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);owner=Object.FindObjectsByType<FirstLamentEntrancePresentation>().Single(p=>p.Exterior);}
        [Test]public void ExteriorUsesTheCanonicalSiteAndLeavesTheOtherThreeAnchorsUnpopulated()
        {
            var ground=Object.FindAnyObjectByType<VeldrathGround>();
            Assert.That(owner.transform.position,Is.EqualTo(ground.At(VeldrathRegionalLocations.ExteriorXZ(0))));
            var sector=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==0);var approach=Vector3.ProjectOnPlane(sector.WalkPoints.Last()-owner.transform.position,Vector3.up).normalized;
            Assert.That(Vector3.Dot(owner.transform.forward,approach),Is.GreaterThan(.999f),"Facade must face its actual route, not the obsolete global south axis");
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(owner.gameObject),Is.EqualTo(Art+"/FirstLamentExteriorEntrance.prefab"));
            for(int i=0;i<4;i++)Assert.That(Object.FindObjectsByType<Transform>().Single(t=>t.name=="RegionalSite_"+VeldrathRegionalLocations.SiteId(i)).childCount,Is.Zero,"Canonical director still owns populating each anchor");
            Assert.That(owner.Triangles,Is.EqualTo(owner.Architecture.GetComponentsInChildren<MeshFilter>().Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(int)f.sharedMesh.GetIndexCount(s)/3))));
            Assert.That(owner.Triangles,Is.InRange(1000,26000));Assert.That(owner.GetComponentsInChildren<ParticleSystem>().Length,Is.EqualTo(2));
            Assert.That(owner.Architecture.GetComponentsInChildren<Collider>().Length,Is.Zero,"Collision proxies have one separate owner");
        }
        [Test]public void NewPhysicsKeepsApproachAndReturnRestClearAndThePassageClosedAtItsFarEnd()
        {
            var colliders=owner.GetComponentsInChildren<Collider>();Assert.That(colliders.Length,Is.EqualTo(19));
            var shell=owner.transform.Find("Collision");Assert.That(shell.GetComponentsInChildren<NavMeshObstacle>().All(o=>o.carving),Is.True);
            Physics.SyncTransforms();
            foreach(var p in new[]{new Vector3(0,1,2.2f),new Vector3(0,1,3),new Vector3(0,1,5),new Vector3(6,1,5)})
            {
                var at=owner.transform.TransformPoint(p);
                Assert.That(colliders.Any(c=>c.bounds.Contains(at)),Is.False,"New collision occupies canonical E/rest approach: "+p);
            }
            var ray=new Ray(owner.transform.TransformPoint(new Vector3(0,1.8f,-2)),owner.transform.TransformDirection(Vector3.back));
            Assert.That(colliders.Any(c=>c.Raycast(ray,out _,2)),Is.True,"Deep passage must not allow walking through the mound");
        }
        [Test]public void MoundEdgesMeetTheExistingGroundAndWoodlandReusesApprovedFamilies()
        {
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var mound=owner.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="GroundJoinedWoodedMound");
            var edge=mound.sharedMesh.vertices.Where(v=>Mathf.Abs(v.x)>8.99f||v.z< -11.99f).ToArray();Assert.That(edge.Length,Is.GreaterThan(20));
            foreach(var v in edge){var p=mound.transform.TransformPoint(v);Assert.That(Mathf.Abs(p.y-ground.At(new Vector2(p.x,p.z)).y),Is.LessThan(.15f),"Mound edge floats above regional terrain");}
            Assert.That(owner.Architecture.transform.Find("ThresholdWoodland").childCount,Is.EqualTo(12));
            var earth=owner.Architecture.transform.Find("EarthTrackToThreshold").GetComponent<Renderer>().sharedMaterial;
            Assert.IsTrue(earth.IsKeywordEnabled("_ALPHATEST_ON"));Assert.That(earth.GetFloat("_AlphaClip"),Is.EqualTo(1));
            var texture=(Texture2D)earth.GetTexture("_BaseMap");Assert.That(AssetDatabase.GetAssetPath(texture),Does.StartWith(Art+"/"));
            var pixels=texture.GetPixels32();Assert.IsTrue(pixels.Any(p=>p.a==0)&&pixels.Any(p=>p.a==255),"Own road cutout has soil and grass-revealing gaps");
            foreach(var r in owner.Architecture.GetComponentsInChildren<MeshRenderer>())Assert.That(r.sharedMaterial,Is.Not.Null);
            Assert.That(owner.GetComponentsInChildren<Light>().All(l=>l.shadows==LightShadows.None&&l.range<=4.5f),Is.True);
        }
    }
}
