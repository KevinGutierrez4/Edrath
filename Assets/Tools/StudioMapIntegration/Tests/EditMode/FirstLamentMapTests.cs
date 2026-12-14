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
 public sealed class FirstLamentMapTests
 {
  FirstLamentMapIntegration state;
  [SetUp]public void Load(){EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);state=Object.FindAnyObjectByType<FirstLamentMapIntegration>();Assert.That(state,Is.Not.Null);}
  [Test]public void AllSourcePartsArePlacedOnceInsideTheFirstDungeon(){Assert.That(state.Placements.Length,Is.EqualTo(33));Assert.That(state.Placements.Select(p=>p.PartId).Distinct().Count(),Is.EqualTo(33));Assert.That(state.Placements.Sum(p=>p.Triangles),Is.EqualTo(884932));Assert.That(state.Placements.All(p=>p.Root.transform.localScale==Vector3.one),Is.True);}
  [Test]public void SourceUvNormalsAndUrpMaterialSurvive(){foreach(var p in state.Placements){var f=p.Root.GetComponentInChildren<MeshFilter>();Assert.That(f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0),Is.True);Assert.That(f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal),Is.True);Assert.That(f.sharedMesh.isReadable,Is.False);Assert.That(f.GetComponent<MeshRenderer>().sharedMaterial.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));}}
  [Test]public void ProxiesAreSimpleAndComparisonDoesNotChangePhysics(){var c=state.GetComponentsInChildren<Collider>(true);Assert.That(c.Length,Is.EqualTo(33));Assert.That(c.All(x=>x is BoxCollider),Is.True);Assert.That(state.Presentation.GetComponentsInChildren<Collider>().Length,Is.Zero);state.SetPresentation(false);Assert.That(c.All(x=>x.enabled&&x.gameObject.activeInHierarchy),Is.True);state.SetPresentation(true);}
  [Test]public void InteractableApproachesAndMainAxisRemainOutsideAllNewSolids(){var definition=VeldrathDungeonDefinition.Load(0);var points=definition.MechanismPositions.Select(p=>p+Vector3.back*1.3f).Concat(new[]{new Vector3(-9,0,24.7f),new Vector3(-20,0,33.3f),new Vector3(0,0,4),new Vector3(0,0,77)}).Concat(Enumerable.Range(0,105).Select(z=>new Vector3(0,0,z)));foreach(var p in points)foreach(var c in state.GetComponentsInChildren<Collider>()){var b=c.bounds;b.Expand(new Vector3(.7f,0,.7f));Assert.That(b.Contains(p+Vector3.up*.6f),Is.False,p+" "+c.name);}}
  [Test]public void OriginalFloorAndCampaignServicesRemainWithInteriorNavigation(){Assert.That(Object.FindObjectsByType<VeldrathWorldDirector>().Length,Is.EqualTo(1));var surface=Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>();bool modern=Object.FindAnyObjectByType<FirstLamentArchitecture>()!=null;Assert.That(AssetDatabase.GetAssetPath(surface.navMeshData),Is.EqualTo(modern?FirstLamentArchitectureAuthor.Navigation:FirstLamentMapAuthor.DungeonNavigation));Assert.That(Object.FindObjectsByType<Transform>().Count(t=>t.name=="FloorCollision"),Is.EqualTo(FirstLamentLayout.Cells().Count));EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);Assert.That(Object.FindAnyObjectByType<FirstLamentMapIntegration>(),Is.Null);var old=Object.FindAnyObjectByType<StudioEnvironmentIntegration>();Assert.That(old.Placements.Length,Is.EqualTo(100));Assert.That(old.Bridges.Length,Is.EqualTo(6));}
 }
}
