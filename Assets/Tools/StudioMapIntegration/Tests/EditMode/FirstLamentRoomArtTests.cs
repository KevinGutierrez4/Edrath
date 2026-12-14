using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.StudioMap.Tests
{
    public sealed class FirstLamentRoomArtTests
    {
        FirstLamentRoomArt art;
        [SetUp]public void Load(){EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);art=Object.FindAnyObjectByType<FirstLamentRoomArt>();Assert.That(art,Is.Not.Null);}
        [Test]public void FinishIsScopedToEntryMuralAndDoesNotDuplicateFloorPresentation(){Assert.That(art.Polished,Is.True);Assert.That(art.FloorCells,Is.EqualTo(FirstLamentLayout.Cells().Count(c=>c.y<=10)));Assert.That(art.LegacyRenderers.All(r=>!r.enabled&&r.transform.position.z<=42),Is.True);bool modern=Object.FindAnyObjectByType<FirstLamentArchitecture>()!=null;Assert.That(Object.FindObjectsByType<Renderer>().Where(r=>r.name=="RootboundFlagstone"&&r.transform.position.z>42).All(r=>r.enabled!=modern),Is.True);}
        [Test]public void PresentationComparisonRestoresOriginalsWithoutTouchingPhysics(){var colliders=Object.FindObjectsByType<Collider>();var states=colliders.Select(c=>c.enabled).ToArray();art.SetPolished(false);Assert.That(art.LegacyRenderers.All(r=>r.enabled),Is.True);Assert.That(art.VisualRoot.activeSelf,Is.False);art.SetPolished(true);Assert.That(colliders.Select((c,i)=>c.enabled==states[i]).All(b=>b),Is.True);Assert.That(art.VisualRoot.GetComponentsInChildren<Collider>(true).Length,Is.Zero);}
        [Test]public void ArtHasBoundedGeometryAndRealtimeLightsWithoutShadowMaps(){Assert.That(art.AuthoredTriangles,Is.InRange(1000,60000));Assert.That(art.ReusedTriangles,Is.LessThanOrEqualTo(180000));var lights=art.VisualRoot.GetComponentsInChildren<Light>();Assert.That(lights.Length,Is.EqualTo(5));Assert.That(lights.Count(l=>l.enabled),Is.EqualTo(3));Assert.That(lights.All(l=>l.lightmapBakeType==LightmapBakeType.Realtime&&l.shadows==LightShadows.None),Is.True);Assert.That(art.VisualRoot.GetComponentsInChildren<MeshRenderer>().All(r=>r.sharedMaterial.shader.name=="Universal Render Pipeline/Lit"),Is.True);}
        [Test]public void CanonicalReliefAndSapArePresentWithoutNewInteractionOrNavOwners(){Assert.That(art.VisualRoot.transform.Find("MuralSequenceInlay"),Is.Not.Null);Assert.That(art.VisualRoot.transform.Find("SapPools"),Is.Not.Null);var spot=art.VisualRoot.transform.Find("MuralReadingSpot");Assert.That(spot,Is.Not.Null);Assert.That(Vector3.Distance(spot.GetComponent<MeshFilter>().sharedMesh.bounds.center,VeldrathDungeonDefinition.Load(0).MuralPosition+Vector3.up*.007f),Is.LessThan(.001f));Assert.That(art.GetComponentsInChildren<Unity.AI.Navigation.NavMeshSurface>().Length,Is.Zero);Assert.That(Object.FindObjectsByType<VeldrathWorldDirector>().Length,Is.EqualTo(1));}
    }
}
