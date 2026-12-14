using System.Linq;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
namespace Edrath.Veldrath.Tests
{
    public sealed class PurposefulEncounterTests
    {
        PurposefulEncounters staging;VeldrathExteriorContent data;
        [SetUp]public void Open(){EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);staging=Object.FindAnyObjectByType<PurposefulEncounters>();data=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");Assert.IsNotNull(staging);}
        [Test]public void EightLayoutsKeepCanonicalCountsLevelsAndRewards()
        {int[] counts={1,2,2,2,2,3,1,3},levels={1,2,3,4,5,6,8,10};Assert.That(staging.Sites.Length,Is.EqualTo(8));Assert.That(staging.Sites.Select(s=>s.Purpose).Distinct().Count(),Is.EqualTo(8));for(int i=0;i<8;i++){Assert.That(data.Zones[i].Id,Is.EqualTo("campaign:f9:exterior:"+i));Assert.That(data.Zones[i].Enemies.Length,Is.EqualTo(counts[i]));Assert.That(data.Zones[i].SuggestedLevel,Is.EqualTo(levels[i]));Assert.That(data.Zones[i].CompletionExperience,Is.EqualTo(80+i*40));}Assert.That(data.Profiles.Length,Is.EqualTo(6));Assert.That(data.Resources.Length,Is.EqualTo(8));}
        [Test]public void SevenSharedLowCostCoversHaveIndependentCollisionAndNavigation()
        {Assert.IsNull(staging.Sites[0].Cover);foreach(var site in staging.Sites.Skip(1)){Assert.IsNotNull(site.Cover);Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(site.Cover.gameObject),Is.EqualTo("Assets/Game/Art/Phase9PurposefulEncounters_v001/WeatheredEncounterCover.prefab"));Assert.That(site.Cover.transform.localScale,Is.EqualTo(Vector3.one));Assert.That(site.Cover.size.y,Is.GreaterThan(1.5f));Assert.IsTrue(site.Cover.GetComponent<NavMeshObstacle>().carving);var filters=site.Cover.GetComponentsInChildren<MeshFilter>();Assert.That(filters.Sum(f=>f.sharedMesh.triangles.Length/3),Is.InRange(1,8000));Assert.IsTrue(filters.All(f=>AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith("Assets/Game/Art/Phase9FirstLamentKit_v001/")));Assert.IsTrue(site.Cover.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader.isSupported)));Assert.That(site.Cover.GetComponentsInChildren<MeshCollider>().Length,Is.Zero);}}
        [Test]public void BothFlanksHaveCompleteNavigationAndStandOutsideTheCover()
        {foreach(var site in staging.Sites)foreach(var goal in new[]{site.LeftFlank,site.RightFlank}){var path=new NavMeshPath();Assert.IsTrue(NavMesh.CalculatePath(site.Approach,goal,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Flank "+site.ZoneIndex);if(site.Cover!=null){var body=goal+Vector3.up*.8f;Assert.That(Vector3.Distance(body,site.Cover.ClosestPoint(body)),Is.GreaterThan(.35f));}}}
        [Test]public void SupportFormationsKeepTheirAlliesWithinExistingHealingRange()
        {foreach(int index in new[]{3,5,7}){var zone=data.Zones[index];var healer=zone.Enemies.Single(e=>e.Role==EnemyRole.Support);var rules=data.Profiles.Single(p=>p.Id==healer.DefinitionId);float range=rules.Attacks.Single(a=>a.Delivery==EnemyDelivery.HealAllies).Range;foreach(var ally in zone.Enemies.Where(e=>e!=healer))Assert.That(Vector3.ProjectOnPlane(ally.Position-healer.Position,Vector3.up).magnitude,Is.LessThanOrEqualTo(range),"Support formation "+index);}}
        [Test]public void FirstRoutePositionsAndExistingGatheringRemainCompatible()
        {var route=Object.FindAnyObjectByType<FirstLamentRoute>();for(int i=0;i<2;i++){Assert.That(data.Zones[i].Centre,Is.EqualTo(route.EncounterCentres[i]));Assert.That(data.Resources[i].Position,Is.EqualTo(route.GatheringPositions[i]));}Assert.That(Vector3.Distance(data.Zones[1].Enemies[0].Position,data.Zones[1].Enemies[1].Position),Is.InRange(7,15));Assert.That(staging.GetComponentsInChildren<Camera>().Length,Is.Zero);}
        [Test]public void SupportLanesRemainClearOfRealSolidCover()
        {foreach(int index in new[]{3,5,7}){var zone=data.Zones[index];var healer=zone.Enemies.Single(e=>e.Role==EnemyRole.Support);var rules=data.Profiles.Single(p=>p.Id==healer.DefinitionId);foreach(var ally in zone.Enemies.Where(e=>e!=healer))Assert.IsTrue(WeaponCollisionQueries.ClearOfSolids(healer.Position+Vector3.up*rules.Height*.7f,ally.Position+Vector3.up,null,Physics.DefaultRaycastLayers),"Support lane blocked in encounter "+index+" toward "+ally.DefinitionId);}}
    }
}
