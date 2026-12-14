using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Edrath.Core;
using Edrath.Veldrath;

namespace Edrath.StudioMap.Tests
{
    public sealed class DungeonEntranceEditTests
    {
        [Test]public void FourThresholdsRetainCanonicalSitesAndOriginalApproaches()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var p=Object.FindAnyObjectByType<DungeonThresholdPresentation>();var sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();Assert.That(p.Entries.Length,Is.EqualTo(4));
            for(int i=0;i<4;i++){Assert.That(p.Entries[i].Index,Is.EqualTo(i));Assert.That(p.Entries[i].Portal,Is.EqualTo(sectors[i].transform.position));Assert.That(p.Entries[i].Approach,Is.EqualTo(sectors[i].WalkPoints));Assert.That(Vector3.Dot(p.Entries[i].Root.forward,p.Entries[i].Outward),Is.GreaterThan(.999f));}
            foreach(var e in p.Entries.Where(e=>e.Index>0)){Assert.That(e.LegacyLandmark.activeSelf,Is.True);Assert.That(e.AlignedLandmark.activeSelf,Is.False);Assert.That(Vector3.Distance(e.AlignedLandmark.transform.position,e.Portal),Is.LessThan(.05f));Assert.That(e.AlignedLandmark.GetComponentsInChildren<Collider>(true),Is.Empty);}
            Assert.That(p.AuthoredTriangles,Is.InRange(500,20000));Assert.That(p.ReusedTriangles,Is.LessThan(300000));Assert.That(p.GetComponentsInChildren<Light>().Length,Is.EqualTo(4));Assert.That(p.GetComponentsInChildren<Light>().All(l=>l.shadows==LightShadows.None&&l.range<=8),Is.True);
        }
        [Test]public void NewSolidsClearRoadsInteractionRestAndIngredients()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);Physics.SyncTransforms();var p=Object.FindAnyObjectByType<DungeonThresholdPresentation>();var ground=Object.FindAnyObjectByType<VeldrathGround>();var colliders=p.CollisionRoot.GetComponentsInChildren<Collider>();Assert.That(colliders.Length,Is.EqualTo(13));
            foreach(var e in p.Entries)
            {
                // D1-D3 have ingredients; D4 keeps the same reserved forecourt offset without inventing a pickup.
                var rest=VeldrathRegionalLocations.ExteriorXZ(e.Index)+new Vector2(-6,-5);var ingredient=VeldrathRegionalLocations.ExteriorXZ(e.Index)+new Vector2(8,-10);
                var points=e.Approach.Concat(new[]{e.Portal+e.Outward*1.4f,ground.At(rest),ground.At(ingredient)});
                foreach(var point in points)foreach(var c in colliders){var q=c.ClosestPoint(new Vector3(point.x,c.bounds.center.y,point.z));Assert.That(Vector2.Distance(new Vector2(point.x,point.z),new Vector2(q.x,q.z)),Is.GreaterThan(.8f),c.name+" intrudes into approach "+point);}
            }
            Assert.That(p.GetComponentsInChildren<Collider>().All(c=>c.transform.IsChildOf(p.CollisionRoot)),Is.True);Assert.That(p.GetComponentsInChildren<Camera>(),Is.Empty);
        }
        [Test]public void SanctuaryVeilIsVisualStateAndCollisionHasOneOwner()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var p=Object.FindAnyObjectByType<DungeonThresholdPresentation>();Assert.That(p.SanctuaryVeil,Is.Not.Null);Assert.That(p.SanctuaryBarrier,Is.Not.Null);Assert.That(p.SanctuaryObstacle,Is.Not.Null);Assert.That(p.SanctuaryVeil.GetComponentsInChildren<Collider>(),Is.Empty);Assert.That(p.CollisionRoot.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>().Length,Is.EqualTo(13));
            Assert.That(p.GetComponentsInChildren<MeshRenderer>().All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader.isSupported)),Is.True);
        }
    }
}
