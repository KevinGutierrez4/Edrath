using System.Linq;
using Edrath.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
namespace Edrath.Veldrath.Tests
{
    public sealed class FirstLamentRouteTests
    {
        FirstLamentRoute route;VeldrathExteriorContent data;
        [SetUp]public void Open(){EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);route=Object.FindAnyObjectByType<FirstLamentRoute>();data=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");Assert.IsNotNull(route);}
        [Test]public void RoadKeepsItsLengthAndJoinsExistingCurvedApproach()
        {Assert.That(route.Length,Is.InRange(350,430));Assert.That(route.Path.Length,Is.GreaterThan(180));var approach=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==0);Assert.That(route.Path.Last(),Is.EqualTo(approach.WalkPoints.Last()));Assert.That(route.Beats[3].Distance-route.Beats[1].Distance,Is.GreaterThan(80));}
        [Test]public void EncountersKeepCanonicalFamiliesCountsLevelsAndExperience()
        {data.Validate();Assert.That(data.Zones.Length,Is.EqualTo(8));Assert.That(data.Profiles.Length,Is.EqualTo(6));for(int i=0;i<2;i++){var z=data.Zones[i];Assert.That(z.Id,Is.EqualTo("campaign:f9:exterior:"+i));Assert.That(z.Enemies.Length,Is.EqualTo(i+1));Assert.That(z.SuggestedLevel,Is.EqualTo(i+1));Assert.That(z.CompletionExperience,Is.EqualTo(i==0?80:120));}Assert.That(Vector3.Distance(data.Zones[1].Enemies[0].Position,data.Zones[1].Enemies[1].Position),Is.InRange(7,15));}
        [Test]public void GatheringFollowsEachFightWithoutChangingOneTimeRewards()
        {for(int i=0;i<2;i++){Assert.That(route.Beats[i*2+2].Distance-route.Beats[i*2+1].Distance,Is.InRange(15,25));Assert.That(data.Resources[i].Id,Is.EqualTo("campaign:f9:resource:"+i));Assert.That(data.Resources[i].Experience,Is.EqualTo(70));Assert.That(data.Resources[i].Position,Is.EqualTo(route.GatheringPositions[i]));var p=new NavMeshPath();Assert.IsTrue(NavMesh.CalculatePath(route.EncounterCentres[i],route.GatheringPositions[i],NavMesh.AllAreas,p)&&p.status==NavMeshPathStatus.PathComplete);}}
        [Test]public void GuidesUseOneSharedSmallArrowAndBoundedLabels()
        {Assert.That(route.Signs.Length,Is.EqualTo(3));var shared=UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Art/Phase9FirstLamentRoute_v001/DirectionArrow.asset");Assert.IsNotNull(shared);foreach(var s in route.Signs){Assert.That(s.text,Does.Contain("Primer Lamento"));Assert.That(s.characterSize,Is.GreaterThanOrEqualTo(.1f));Assert.IsTrue(s.GetComponent<CanonicalWorldLabel>().KeepInGameplayFrame);var arrow=s.transform.parent.GetComponentsInChildren<MeshFilter>().Single(f=>f.sharedMesh==shared);Assert.That(arrow.sharedMesh.vertexCount,Is.EqualTo(10));Assert.That(arrow.GetComponentsInChildren<Collider>().Length,Is.Zero);}}
        [Test]public void AddedRootsAreExistingTwoDimensionalDecorationOnly()
        {var roots=route.GetComponentsInChildren<VeldrathPlantView>();Assert.That(route.RootDetails,Is.InRange(6,8));Assert.That(roots.Length,Is.EqualTo(route.RootDetails));Assert.IsTrue(roots.All(p=>p.GetComponentInChildren<SpriteRenderer>()!=null&&p.GetComponentsInChildren<Collider>().Length==0));Assert.That(route.GetComponentsInChildren<Camera>().Length,Is.Zero);}
    }
}
