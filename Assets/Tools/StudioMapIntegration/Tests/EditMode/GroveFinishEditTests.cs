using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;
using Edrath.Core;
using Edrath.Veldrath;

namespace Edrath.StudioMap.Tests
{
    public sealed class GroveFinishEditTests
    {
        [Test]public void FinishPreservesPhysicalOwnersAndHasBoundedCost()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Single);
            var f=Object.FindAnyObjectByType<GroveFinishPresentation>();Assert.That(f,Is.Not.Null);
            Assert.That(f.GetComponentsInChildren<Collider>(true),Is.Empty);Assert.That(f.GetComponentsInChildren<NavMeshSurface>(true),Is.Empty);
            Assert.That(f.ZoneRoots.Length,Is.EqualTo(4));Assert.That(f.AddedTriangles,Is.InRange(10000,100000));Assert.That(f.RockGroups,Is.GreaterThan(15));Assert.That(f.Leaves,Is.GreaterThan(700));Assert.That(f.Ferns,Is.GreaterThan(20));
            Assert.That(f.CanopyLights.Length,Is.EqualTo(4));Assert.That(f.CanopyLights.All(l=>l.shadows==LightShadows.None&&l.type==LightType.Spot&&l.range<=17),Is.True);
            Assert.That(AssetDatabase.GetAssetPath(Object.FindAnyObjectByType<NavMeshSurface>().navMeshData),Does.EndWith("GroveSurfaceRoots.asset"));
            Assert.That(f.GroundMaterial.shader.isSupported,Is.True);Assert.That(f.GetComponentsInChildren<Camera>(true),Is.Empty);
        }
        [Test]public void DecorativeMotionAudioAndWaterStayPresentationOnly()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Single);var f=Object.FindAnyObjectByType<GroveFinishPresentation>();
            Assert.That(f.Effects.Length,Is.EqualTo(8));Assert.That(f.Effects.All(p=>!p.main.useUnscaledTime&&p.main.maxParticles<=14),Is.True);
            Assert.That(f.LocalAudio.Length,Is.EqualTo(2));Assert.That(f.LocalAudio.All(a=>a.clip!=null&&a.clip.channels==1&&a.spatialBlend==1&&!a.playOnAwake&&a.maxDistance<=11&&a.volume<=.04f),Is.True);
            Assert.That(f.HiddenBanks.Length,Is.GreaterThan(15));Assert.That(f.HiddenBanks.All(r=>!r.enabled),Is.True);
            var ground=Object.FindAnyObjectByType<GroveGroundPresentation>();Assert.That(ground.CollisionRoot.GetComponentsInChildren<Collider>().Length,Is.EqualTo(6));Assert.That(ground.RootBranches,Is.EqualTo(64));
            Assert.That(f.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("RainPools")),Is.EqualTo(4));
        }
        [Test]public void BoundaryUsesTexturedSourceMeshesAndCanYieldTheView()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Single);var f=Object.FindAnyObjectByType<GroveFinishPresentation>();
            Assert.That(f.OpaqueEdgeRocks.Length,Is.GreaterThanOrEqualTo(29));Assert.That(f.ImportedTriangles,Is.InRange(100000,450000));
            foreach(var r in f.OpaqueEdgeRocks)
            {
                var mesh=r.GetComponent<MeshFilter>().sharedMesh;Assert.That(mesh.triangles.Length/3,Is.LessThanOrEqualTo(30000));
                Assert.That(AssetDatabase.GetAssetPath(mesh),Does.Contain("Phase9FirstLamentKit_v001"));
                Assert.That(r.sharedMaterials.All(m=>m!=null&&m.shader.isSupported&&m.GetTexture("_BaseMap")!=null),Is.True);
            }
        }
    }
}
