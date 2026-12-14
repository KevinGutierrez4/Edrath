using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;
using Edrath.Core;
using Edrath.StudioMap.Editor;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Tests
{
 public sealed class GroveGroundEditTests
 {
  [Test]public void GroundReplacesFlatSolidsWithoutOwningBridgesOrTheMotor()
  {
   EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Single);var marker=Object.FindAnyObjectByType<GroveGroundPresentation>();Assert.That(marker,Is.Not.Null);
   Assert.That(marker.GetComponentsInChildren<Collider>(true),Is.Empty);Assert.That(marker.GetComponentsInChildren<Camera>(true),Is.Empty);Assert.That(marker.GetComponentsInChildren<Light>(true),Is.Empty);
   Assert.That(marker.ReplacedFloorSolids.Length,Is.GreaterThan(150));Assert.That(marker.ReplacedFloorSolids.All(c=>!c.enabled),Is.True);Assert.That(marker.ReplacedFloors.All(r=>!r.enabled),Is.True);
   var surface=Object.FindObjectsByType<NavMeshSurface>();Assert.That(surface.Length,Is.EqualTo(1));Assert.That(marker.CollisionRoot.IsChildOf(surface[0].transform),Is.True);Assert.That(AssetDatabase.GetAssetPath(surface[0].navMeshData),Does.StartWith(GroveGroundAuthor.Art+"/Navigation/"));
   var bridges=Object.FindObjectsByType<GroveHiddenPath>();Assert.That(bridges.Select(b=>b.Crossing).Distinct().Count(),Is.EqualTo(3));
   var bridgeFloors=Object.FindObjectsByType<BoxCollider>().Where(c=>c.name=="GroveGround"&&WhisperGroveLayout.HiddenCrossing(new Vector2Int(Mathf.RoundToInt(c.bounds.center.x/4),Mathf.RoundToInt(c.bounds.center.z/4)))>=0).ToArray();Assert.That(bridgeFloors.Length,Is.GreaterThan(0));Assert.That(bridgeFloors.All(c=>c.enabled),Is.True);
  }
  [Test]public void ReliefHasMeasuredSlopeAndGroundedLogScale()
  {
   EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Single);var marker=Object.FindAnyObjectByType<GroveGroundPresentation>();var mesh=marker.CollisionGround;var v=mesh.vertices;var t=mesh.triangles;float maximum=0;
   for(int i=0;i<t.Length;i+=3){var n=Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]).normalized;maximum=Mathf.Max(maximum,Vector3.Angle(n,Vector3.up));}
   Assert.That(maximum,Is.LessThan(25),"Authored triangle slope must stay well below unchanged motor45deg");Assert.That(mesh.bounds.size.y,Is.InRange(.3f,.8f));Assert.That(t.Length/3,Is.LessThan(30000));Assert.That(marker.VisualGround.vertices,Is.EqualTo(v));Assert.That(marker.VisualGround.triangles,Is.EqualTo(t));
   Assert.That(marker.RootBranches,Is.EqualTo(64));Assert.That(marker.SupportedLogs.Length,Is.EqualTo(4));foreach(var log in marker.SupportedLogs){var b=log.GetComponentInChildren<Renderer>().bounds;Assert.That(b.size.y,Is.LessThan(2.1f));Assert.That(b.min.y,Is.LessThan(.1f));}
   Assert.That(marker.CollisionRoot.GetComponentsInChildren<Collider>().Length,Is.EqualTo(6));Assert.That(marker.TerrainCollider.sharedMesh,Is.SameAs(marker.CollisionGround));Assert.That(marker.LowRootCollider,Is.Not.Null);Assert.That(marker.LowRootCollider.gameObject.GetComponent<Renderer>(),Is.Null);Assert.That(marker.GetComponentsInChildren<ParticleSystem>().All(p=>!p.main.useUnscaledTime&&p.main.maxParticles<=18),Is.True);
  }
 }
}
