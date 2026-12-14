using System.Linq;
using Edrath.Core;
using Edrath.Inventory;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalImplementationContracts
    {
        [Test]public void NewContentKeepsCanonicalFamiliesAndExistingLevelCurve()
        {
            var data=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");Assert.That(data,Is.Not.Null);data.Validate();var original=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");
            foreach(var p in data.Profiles){var prior=original.Find(p.Id);Assert.That(prior,Is.Not.Null);Assert.That(p.DirectionalArt,Is.SameAs(prior.DirectionalArt));Assert.That(p.Role,Is.EqualTo(prior.Role));Assert.That(p.PrototypeOnly,Is.False);Assert.That(p.Attacks.All(a=>a.Windup>=.6f&&a.Recovery>=.65f),Is.True);}
            Assert.That(InventorySaveState.RequiredExperience(10),Is.EqualTo(4500));Assert.That(data.Zones.Select(z=>z.Id).Distinct().Count(),Is.EqualTo(8));Assert.That(data.Resources.Length,Is.EqualTo(8));
        }
        [Test]public void EveryExteriorTriggerAndSpawnHasACompleteActualNavigationPath()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);var data=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");
            foreach(var z in data.Zones)foreach(var spawn in z.Enemies){Assert.That(NavMesh.SamplePosition(z.Centre,out var centre,.5f,NavMesh.AllAreas),Is.True,z.Id);Assert.That(NavMesh.SamplePosition(spawn.Position,out var target,.5f,NavMesh.AllAreas),Is.True,z.Id);var path=new NavMeshPath();Assert.That(NavMesh.CalculatePath(centre.position,target.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,Is.True,z.Id);}
        }
        [Test]public void BothReservedSettlementsHavePhysicalBuildingsAndSixSharedServices()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);var data=Resources.Load<VeldrathSettlementContent>("F9Settlements");data.Validate();Assert.That(data.Services.Length,Is.EqualTo(6));
            for(int town=0;town<2;town++)Assert.That(data.Buildings.Count(b=>b.Settlement==town),Is.GreaterThanOrEqualTo(3));
            foreach(var b in data.Buildings){var go=GameObject.Find(b.Id);Assert.That(go,Is.Not.Null);Assert.That(go.GetComponentsInChildren<Collider>().Any(c=>c.enabled),Is.True,"Solid exterior proxy");Assert.That(go.GetComponentInChildren<LODGroup>(),Is.Not.Null,"Store kit retains authored LODs");foreach(var r in go.GetComponentsInChildren<MeshRenderer>())Assert.That(r.sharedMaterials.All(m=>m!=null&&m.shader.isSupported),Is.True);}
            foreach(var s in data.Services){Assert.That(s.Visual.GetComponentInChildren<Collider>(),Is.Not.Null);Assert.That(s.Visual.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader.isSupported,Is.True);}
        }
    }
}
