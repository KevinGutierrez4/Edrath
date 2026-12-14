using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using Edrath.StudioMap.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.StudioMap.Tests
{
    public sealed class FirstLamentArchitectureTests
    {
        FirstLamentArchitecture state;
        [SetUp]public void Load(){EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);state=Object.FindAnyObjectByType<FirstLamentArchitecture>();Assert.That(state,Is.Not.Null);}
        [Test]public void LegacyCollisionIsPreservedButCannotDoubleTheNewShell(){Assert.That(state.SupersededColliders.Length,Is.GreaterThan(200));Assert.That(state.SupersededColliders.All(c=>c!=null&&!c.enabled),Is.True);Assert.That(state.SupersededRenderers.All(r=>r!=null&&!r.enabled),Is.True);Assert.That(state.Presentation.GetComponentsInChildren<Collider>().Length,Is.Zero);Assert.That(state.Collision.GetComponentsInChildren<Renderer>().Length,Is.Zero);}
        [Test]public void CoverageIncludesActualVaultsAndAllFourRooms(){Assert.That(state.RoofPanels,Is.GreaterThan(500));Assert.That(state.Triangles,Is.LessThan(120000));foreach(string room in new[]{"Entry","Mural","Sap","Guardian"}){Assert.That(state.Presentation.transform.Find(room+"_Vault"),Is.Not.Null);Assert.That(state.Presentation.transform.Find(room+"_Masonry"),Is.Not.Null);}Assert.That(AssetDatabase.GetAssetPath(Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>().navMeshData),Is.EqualTo(FirstLamentArchitectureAuthor.Navigation));}
        [Test]public void CanonicalInteractionApproachesAreNotInsideNewWalls(){Physics.SyncTransforms();var data=VeldrathDungeonDefinition.Load(0);var points=data.MechanismPositions.Select(p=>p+Vector3.back*1.3f).Concat(new[]{data.MuralPosition+Vector3.back*1.3f,data.SecretPosition+Vector3.forward*1.3f,new Vector3(0,0,4),new Vector3(0,0,77)});foreach(var p in points)foreach(var c in state.Collision.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled))Assert.That(Vector3.Distance(c.ClosestPoint(p+Vector3.up),p+Vector3.up),Is.GreaterThan(.4f),p+" "+c.name);}
        [Test]public void NewWallsActuallyStopCapsulesAndRemovingOneExposesTheBreak(){Physics.SyncTransforms();var wall=state.Collision.GetComponentsInChildren<BoxCollider>().First(c=>c.enabled&&c.name=="Entry_ClosedWallProxy"&&c.transform.position.z< -5.9f);var point=wall.transform.position;point.y=1;var a=point+Vector3.forward*1.2f;var b=point+Vector3.back*1.2f;Assert.That(wall.Raycast(new Ray(a,(b-a).normalized),out _,3),Is.True);wall.enabled=false;Assert.That(wall.Raycast(new Ray(a,(b-a).normalized),out _,3),Is.False);wall.enabled=true;}
        [Test]public void NewCollectionUsesSixUniqueUnscaledRootsAndSharedUrpPbr(){Assert.That(state.CollectionPieces,Is.EqualTo(6));Assert.That(state.CollectionTriangles,Is.EqualTo(113390));var group=state.Presentation.transform.Find("CollectionDetails");Assert.That(group.childCount,Is.EqualTo(6));foreach(Transform root in group){Assert.That(root.localScale,Is.EqualTo(Vector3.one));Assert.That(root.GetComponentsInChildren<Collider>().Length,Is.Zero);var mesh=root.GetComponentInChildren<MeshFilter>().sharedMesh;Assert.That(mesh.isReadable,Is.False);Assert.That(mesh.GetIndexCount(0)/3,Is.InRange(500,30000));var material=root.GetComponentInChildren<Renderer>().sharedMaterial;Assert.That(material.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));foreach(string map in new[]{"_BaseMap","_BumpMap","_OcclusionMap","_MetallicGlossMap"})Assert.That(material.GetTexture(map),Is.Not.Null,map);}}
        [Test]public void GateGalleryHasASolidSideWallInsteadOfAnExitIntoVoid(){Physics.SyncTransforms();Assert.That(Physics.Raycast(new Vector3(0,1,44.7f),Vector3.left,out var hit,4,~0,QueryTriggerInteraction.Ignore),Is.True,"Left wall at the gate gallery must exist");Assert.That(hit.collider.transform.IsChildOf(state.Collision.transform),Is.True);}
        [Test]public void SecretDoorOpeningDoesNotRemoveWallBeyondItsFourMetreFloor(){Physics.SyncTransforms();Assert.That(Physics.Raycast(new Vector3(-12,1,29),Vector3.left,out var hit,4,~0,QueryTriggerInteraction.Ignore),Is.True);Assert.That(hit.collider.transform.IsChildOf(state.Collision.transform),Is.True);}
    }
}
