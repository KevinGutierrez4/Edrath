using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Edrath.Core;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Tests
{
    public sealed class ExteriorIntegrationEditTests
    {
        ExteriorIntegrationPresentation Open(){EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);return Object.FindAnyObjectByType<ExteriorIntegrationPresentation>();}
        [Test]public void FourSitesHaveReliefForecourtWaymarkersAndMaterialVariants()
        {
            var p=Open();Assert.That(p.Sites.Length,Is.EqualTo(4));foreach(var s in p.Sites){Assert.That(s.Triangles,Is.InRange(2000,60000));Assert.That(s.Banks.Length,Is.GreaterThanOrEqualTo(1));Assert.That(s.BankTops.Length,Is.EqualTo(s.Banks.Length));Assert.That(s.Visual.Find("D"+(s.Index+1)+"_IrregularForecourt"),Is.Not.Null);Assert.That(s.Visual.Find("D"+(s.Index+1)+"_CarvedWaymarker"),Is.Not.Null);Assert.That(s.Surfaces.Length,Is.GreaterThan(3));Assert.That(s.Surfaces.SelectMany(c=>c.After).All(m=>m.shader.name=="Edrath/Veldrath/ExteriorWeatheredSurface"&&m.shader.isSupported),Is.True);Assert.That(s.OldSigns.Length,Is.EqualTo(2));Assert.That(s.Wind.Length,Is.GreaterThan(0));if(s.Index!=1)Assert.That(s.Replaced,Is.Not.Empty);}
            Assert.That(p.Sites.Sum(s=>s.Triangles),Is.LessThan(180000));Assert.That(p.GetComponentsInChildren<Camera>(),Is.Empty);
        }
        [Test]public void BankSurfacesHaveActualSupportedHeightWithoutBlockingApproaches()
        {
            var p=Open();Physics.SyncTransforms();var ground=Object.FindAnyObjectByType<VeldrathGround>();var threshold=Object.FindAnyObjectByType<DungeonThresholdPresentation>();
            foreach(var s in p.Sites)for(int n=0;n<s.Banks.Length;n++){var top=s.BankTops[n];Assert.That(s.Banks[n].Raycast(new Ray(top+Vector3.up*3,Vector3.down),out var hit,6),Is.True);Assert.That(hit.point.y-ground.At(new Vector2(top.x,top.z)).y,Is.GreaterThan(.3f));Assert.That(hit.normal.y,Is.GreaterThan(.8f));}
            var solids=p.Collision.GetComponentsInChildren<Collider>();foreach(var e in threshold.Entries){var xz=VeldrathRegionalLocations.ExteriorXZ(e.Index);var points=e.Approach.Concat(new[]{e.Portal+e.Outward*1.4f,ground.At(xz+new Vector2(-6,-5)),ground.At(xz+new Vector2(-8.4f,-5))});if(e.Index<3)points=points.Append(ground.At(VeldrathRegionalLocations.ApothecaryIngredientXZ(e.Index)));foreach(var point in points)foreach(var c in solids){var query=new Vector3(point.x,c.bounds.center.y,point.z);var q=c is MeshCollider?c.bounds.ClosestPoint(query):c.ClosestPoint(query);Assert.That(Vector2.Distance(new Vector2(point.x,point.z),new Vector2(q.x,q.z)),Is.GreaterThan(.8f),c.name+" intrudes into reserved route "+point);}}
        }
        [Test]public void AmbientHasBoundedParticlesLocalMonoAudioAndNoNewGameplayOwners()
        {
            var p=Open();foreach(var s in p.Sites){Assert.That(s.Effects.Length,Is.EqualTo(2));Assert.That(s.Effects.All(f=>f.main.maxParticles<=24&&!f.main.useUnscaledTime&&!f.useAutoRandomSeed),Is.True);Assert.That(s.Audio.Length,Is.EqualTo(2));Assert.That(s.Audio.All(a=>a.clip!=null&&a.clip.channels==1&&a.spatialBlend==1&&a.maxDistance<=16&&!a.playOnAwake),Is.True);Assert.That(s.Lights.All(l=>l.shadows==UnityEngine.LightShadows.None&&l.range<=9),Is.True);}
            Assert.That(p.Collision.GetComponentsInChildren<Collider>().All(c=>c.transform.IsChildOf(p.Collision)),Is.True);Assert.That(p.GetComponentsInChildren<CharacterController>(),Is.Empty);
        }
        [Test]public void SpawnsResourcesAndServicesStayOutsideNewSolids()
        {
            var p=Open();Physics.SyncTransforms();var ext=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");var services=Resources.Load<VeldrathSettlementContent>("F9Settlements");var points=ext.Zones.SelectMany(z=>z.Enemies.Select(e=>e.Position)).Concat(ext.Resources.Select(r=>r.Position)).Concat(services.Services.Select(s=>s.Position));
            foreach(var point in points)foreach(var c in p.Collision.GetComponentsInChildren<Collider>()){var query=new Vector3(point.x,c.bounds.center.y,point.z);var q=c is MeshCollider?c.bounds.ClosestPoint(query):c.ClosestPoint(query);Assert.That(Vector2.Distance(new Vector2(point.x,point.z),new Vector2(q.x,q.z)),Is.GreaterThan(.8f),c.name+" overlaps spawn/resource "+point);}
        }
    }
}
