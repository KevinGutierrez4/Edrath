using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.StudioMap.Tests
{
    public sealed class DungeonInteriorPolishTests
    {
        [TestCase(2,348)] [TestCase(3,317)] [TestCase(4,18)]
        public void ExistingPhysicsNavigationAndCampaignRemainTheOwners(int dungeon,int colliders)
        {
            string path=dungeon==2?PhaseSevenScenes.WhisperGrove:dungeon==3?PhaseSevenScenes.BlackPollen:PhaseSevenScenes.Sanctuary;
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
            var roots=scene.GetRootGameObjects();var marker=roots.SelectMany(g=>g.GetComponentsInChildren<DungeonInteriorPresentation>()).Single();
            Assert.That(marker.Dungeon,Is.EqualTo(dungeon));Assert.That(marker.VisualRoot,Is.Not.Null);
            Assert.That(marker.GetComponentsInChildren<Collider>(true),Is.Empty,"Presentation must not add gameplay solids");
            Assert.That(roots.Sum(g=>g.GetComponentsInChildren<Collider>(true).Length),Is.EqualTo(colliders+(Object.FindAnyObjectByType<LivingDungeonAmbience>()?.AddedCollisionCount??0)),"Original solids plus explicitly authorized layout proxies");
            Assert.That(roots.SelectMany(g=>g.GetComponentsInChildren<NavMeshSurface>()).Single().navMeshData,Is.Not.Null);
            Assert.That(EditorBuildSettings.scenes.Any(s=>s.path==path&&s.enabled),Is.True,"Existing cumulative campaign scene remains registered");
            Assert.That(marker.HiddenLegacy.All(r=>r!=null&&!r.enabled),Is.True,"Prototype presentation remains recoverable and hidden");
            if(dungeon==2)
            {
                var crossings=roots.SelectMany(g=>g.GetComponentsInChildren<GroveHiddenPath>()).ToArray();
                Assert.That(crossings.Select(g=>g.Crossing).Distinct().Count(),Is.EqualTo(3));
                Assert.That(crossings.All(g=>!marker.HiddenLegacy.Contains(g.GetComponent<Renderer>())),Is.True,"Invisible paths retain their own visibility owner");
                Assert.That(marker.Gates.Length,Is.EqualTo(3));
            }
            if(dungeon<4)VeldrathDungeonDefinition.Load(dungeon-1).Validate();
        }
        [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void AuthoredArtHasBoundedGeometryValidShadersAndNoExtraShadowMaps(int dungeon)
        {
            EditorSceneManager.OpenScene(dungeon==2?PhaseSevenScenes.WhisperGrove:dungeon==3?PhaseSevenScenes.BlackPollen:PhaseSevenScenes.Sanctuary,OpenSceneMode.Single);
            var marker=Object.FindAnyObjectByType<DungeonInteriorPresentation>();
            Assert.That(marker.AuthoredTriangles,Is.InRange(10000,220000));Assert.That(marker.SourceTriangles,Is.LessThanOrEqualTo(1200000));
            Assert.That(marker.LocalLights.Length,Is.InRange(4,18));Assert.That(marker.LocalLights.All(l=>l.type==LightType.Point&&l.shadows==LightShadows.None),Is.True);
            var meshes=marker.VisualRoot.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh).Concat(marker.Gates.Select(g=>g.Mesh)).Distinct().ToArray();
            foreach(var mesh in meshes){Assert.That(mesh,Is.Not.Null);Assert.That(mesh.vertexCount,Is.LessThanOrEqualTo(220000));Assert.That(AssetDatabase.GetAssetPath(mesh),Is.Not.Empty);}
            foreach(var material in marker.VisualRoot.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Concat(marker.Gates.Select(g=>g.Material)).Where(m=>m!=null).Distinct())
            {Assert.That(material.shader.isSupported,Is.True);Assert.That(ShaderUtil.ShaderHasError(material.shader),Is.False,material.name);}
            foreach(var gate in marker.Gates){Assert.That(gate.RootName,Is.Not.Empty);Assert.That(gate.Mesh,Is.Not.Null);}
        }
    }
}
