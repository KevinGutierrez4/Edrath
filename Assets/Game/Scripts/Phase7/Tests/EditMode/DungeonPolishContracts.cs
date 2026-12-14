using System.Linq;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
namespace Edrath.Veldrath.Tests
{
    public sealed class DungeonPolishContracts
    {
        [TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)]
        public void FourProductionDressingBanksKeepPhysicsPresentationAndMechanismsSeparated(int dungeon)
        {
            var prefab=Resources.Load<GameObject>("VeldrathDungeonPolish/D"+dungeon);Assert.That(prefab,Is.Not.Null);
            var content=prefab.GetComponent<DungeonPolishContent>();Assert.That(content,Is.Not.Null);Assert.That(content.Dungeon,Is.EqualTo(dungeon));
            Assert.That(content.AuthoredProps,Is.GreaterThan(5));Assert.That(content.AuthoredCutaway.Length,Is.GreaterThan(5));
            Assert.That(content.TabletPrefab,Is.Not.Null);Assert.That(content.TotemPrefab,Is.Not.Null);
            Assert.That(content.TabletPrefab.GetComponentsInChildren<Collider>(),Is.Empty,"Ground tablets do not occlude the existing interaction ray");
            Assert.That(content.TotemPrefab.GetComponentsInChildren<Collider>(),Is.Empty,"Mechanism retains its original capsule collider");
            foreach(var collider in prefab.GetComponentsInChildren<BoxCollider>())
            {Assert.That(collider.transform.IsChildOf(prefab.transform.Find("Collision")),Is.True);Assert.That(collider.GetComponent<NavMeshObstacle>().carving,Is.True);Assert.That(collider.GetComponent<NavMeshObstacle>().size,Is.EqualTo(collider.size));}
            Assert.That(prefab.GetComponentsInChildren<Camera>(),Is.Empty);Assert.That(prefab.GetComponentsInChildren<AudioSource>(),Is.Empty);
            Assert.That(prefab.GetComponentsInChildren<Light>().Length,Is.InRange(1,3));
            foreach(var renderer in content.AuthoredCutaway){Assert.That(renderer.sharedMaterials.All(m=>m!=null&&m.shader!=null&&m.shader.isSupported),Is.True);Assert.That(renderer.name,Does.Not.Contain("RootArchPillar"));}
            foreach(var surface in content.Surfaces){Assert.That(surface.Replacement.GetFloat("_Smoothness"),Is.EqualTo(.12f));Assert.That(surface.Replacement.IsKeywordEnabled("_SPECULARHIGHLIGHTS_OFF"),Is.True);Assert.That(surface.Replacement.GetTexture("_BaseMap"),Is.SameAs(surface.Original.GetTexture("_BaseMap")),"Original retained albedo reused");}
        }
    }
}
