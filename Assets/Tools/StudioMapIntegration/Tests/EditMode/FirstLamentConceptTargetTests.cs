using System;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using Edrath.StudioMap.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Tests
{
    public sealed class FirstLamentConceptTargetTests
    {
        [SetUp]public void Load()=>EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);
        [Test]public void RootSurfaceIsClosedWithoutTheCandidateOneRingCracks()
        {
            var mesh=Object.FindAnyObjectByType<FirstLamentArchitecture>().Presentation.transform.Find("ApprovedConceptPresentation/SculpturalRootMasses").GetComponent<MeshFilter>().sharedMesh;var vertices=mesh.vertices;var triangles=mesh.triangles;var ids=new Dictionary<Vector3,int>();int next=0;foreach(var v in vertices)if(!ids.ContainsKey(v))ids.Add(v,next++);var edges=new Dictionary<(int,int),int>();
            for(int i=0;i<triangles.Length;i+=3)for(int e=0;e<3;e++){int a=ids[vertices[triangles[i+e]]],b=ids[vertices[triangles[i+(e+1)%3]]];Assert.That(a,Is.Not.EqualTo(b),"Degenerate edge");var edge=(Math.Min(a,b),Math.Max(a,b));if(!edges.ContainsKey(edge))edges[edge]=0;edges[edge]++;}
            int open=edges.Count(p=>p.Value!=2);Assert.That(open,Is.Zero,"Every closed root ring/cap edge must be shared by exactly two triangles; exposed edges="+open);
        }
        [TestCase(0,2,false)][TestCase(0,5.5f,false)][TestCase(0,6.3f,true)][TestCase(2.4f,5.4f,true)]
        public void ActualArchSurfaceHasCurvedClearanceInsteadOfRectangularLintel(float x,float y,bool blocked)
        {
            var go=new GameObject("Transient arched-surface query");try{var c=go.AddComponent<MeshCollider>();c.sharedMesh=Object.FindAnyObjectByType<FirstLamentArchitecture>().Presentation.transform.Find("ApprovedConceptPresentation/CompleteArchedThresholds").GetComponent<MeshFilter>().sharedMesh;Physics.SyncTransforms();var ray=new Ray(new Vector3(x,y,40.0f),Vector3.forward);Assert.That(c.Raycast(ray,out _,3.2f),Is.EqualTo(blocked));if(blocked){c.enabled=false;Assert.That(c.Raycast(ray,out _,3.2f),Is.False,"Negative control must expose removal");}}finally{Object.DestroyImmediate(go);}
        }
        [Test]public void TargetIsOnlyPresentationAndUsesReadableInteriorLighting()
        {
            var shell=Object.FindAnyObjectByType<FirstLamentArchitecture>();var group=shell.Presentation.transform.Find("ApprovedConceptPresentation");Assert.That(group,Is.Not.Null);Assert.That(group.GetComponentsInChildren<Collider>(true).Length,Is.Zero);Assert.That(RenderSettings.ambientLight.grayscale,Is.InRange(.17f,.26f));Assert.That(Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Single(l=>l.name=="VeldrathSoftFill").enabled,Is.False);
            foreach(var renderer in group.GetComponentsInChildren<MeshRenderer>()){Assert.That(renderer.sharedMaterial,Is.Not.Null);Assert.That(renderer.sharedMaterial.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));}
            foreach(string name in new[]{"WeatheredAshlar","WornFlagstone","RidgedRootBark"}){var material=AssetDatabase.LoadAssetAtPath<Material>(FirstLamentArchitectureAuthor.TargetArt+"/"+name+".mat");Assert.That(material.GetTexture("_BumpMap"),Is.Not.Null);Assert.That(material.GetTextureScale("_BumpMap"),Is.EqualTo(material.GetTextureScale("_BaseMap")),"Derived normal must align with its source colour map");}
        }
        [Test]public void RoomBatchesRetainAllSourceGeometryWithoutDungeonWideLightingBounds()
        {
            var group=Object.FindAnyObjectByType<FirstLamentArchitecture>().Presentation.transform.Find("ApprovedConceptPresentation");
            foreach(var entry in new[]{("StoneRoomChunk","BevelledMasonryCourses"),("RootRoomChunk","SculpturalRootMasses")}){var chunks=group.GetComponentsInChildren<MeshFilter>().Where(m=>m.name.StartsWith(entry.Item1)&&m.GetComponent<Renderer>().enabled).ToArray();Assert.That(chunks.Length,Is.EqualTo(4));var source=group.Find(entry.Item2).GetComponent<MeshFilter>();Assert.That(chunks.Sum(m=>(int)m.sharedMesh.GetIndexCount(0)),Is.EqualTo((int)source.sharedMesh.GetIndexCount(0)));Assert.That(source.GetComponent<Renderer>().enabled,Is.False);foreach(var chunk in chunks)Assert.That(chunk.sharedMesh.bounds.size.z,Is.LessThan(38),"Room-local bounds keep point-light selection local");}
        }
        [Test]public void RaisedVaultCollisionUsesTheSameRoofSurfaceAndTheFloorStaysBelowIt()
        {
            var shell=Object.FindAnyObjectByType<FirstLamentArchitecture>();var roofs=shell.Presentation.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.EndsWith("_Vault")&&f.GetComponent<Renderer>().enabled).ToArray();Assert.That(roofs.Length,Is.EqualTo(10));foreach(var roof in roofs){var proxy=shell.Collision.GetComponentsInChildren<MeshCollider>().Single(c=>c.enabled&&c.name==roof.name+"Proxy");Assert.That(proxy.sharedMesh,Is.SameAs(roof.sharedMesh));Assert.That(roof.sharedMesh.bounds.min.y,Is.GreaterThan(6.4f));}
        }
        [TestCase(0,3.5f,false)][TestCase(0,5.5f,false)][TestCase(0,6.3f,true)][TestCase(2.4f,5.4f,true)]
        public void SimplifiedPhysicalArchPreservesTheVisibleCurvedClearance(float x,float y,bool expected)
        {
            var shell=Object.FindAnyObjectByType<FirstLamentArchitecture>();var c=shell.Collision.GetComponentsInChildren<MeshCollider>().Single(c=>c.name=="ArchCameraProxy2");var ray=new Ray(new Vector3(x,y,40),Vector3.forward);Physics.SyncTransforms();Assert.That(c.Raycast(ray,out _,3.2f),Is.EqualTo(expected));Assert.That(c.sharedMesh.GetIndexCount(0)/3,Is.LessThan(120),"Collision arch excludes render bevel detail");if(expected){c.enabled=false;try{Assert.That(c.Raycast(ray,out _,3.2f),Is.False);}finally{c.enabled=true;}}
        }
        [Test]public void VisibleRootTrunksHaveSmoothPhysicalContactInsteadOfOnlyPaintedStumps()
        {
            var shell=Object.FindAnyObjectByType<FirstLamentArchitecture>();var contacts=shell.Collision.GetComponentsInChildren<CapsuleCollider>().Where(c=>c.name.StartsWith("RootContact_")).ToArray();Assert.That(contacts.Length,Is.EqualTo(90));Assert.That(contacts.All(c=>c.enabled&&!c.isTrigger&&c.radius>.05f&&c.height>=2*c.radius),Is.True);Physics.SyncTransforms();var collider=contacts[0];var ray=new Ray(collider.bounds.center+Vector3.forward*4,Vector3.back);Assert.That(collider.Raycast(ray,out _,8),Is.True);collider.enabled=false;try{Assert.That(collider.Raycast(ray,out _,8),Is.False,"Negative control removes physical root contact");}finally{collider.enabled=true;}
        }
    }
}
