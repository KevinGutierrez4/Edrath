using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;
using NUnit.Framework;
using Edrath.Core;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Tests
{
 public sealed class DungeonCompositionEditTests
 {
  [Serializable]sealed class Row{public string scene;public int colliders;}
  [Serializable]sealed class Before{public Row[] scenes;}
  [TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)]
  public void CompositionKeepsOnePhysicsOwnerAndValidArt(int dungeon)
  {
   string[] paths={PhaseSevenScenes.FirstLament,PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary};var path=paths[dungeon-1];var before=JsonUtility.FromJson<Before>(File.ReadAllText("Docs/Phase9/DungeonComposition_20261205_01/composition-before-audit-02-Audit.json"));
   var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();var marker=UnityEngine.Object.FindAnyObjectByType<DungeonCompositionPresentation>();var nav=UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None);
   Assert.That(marker,Is.Not.Null);Assert.That(marker.Dungeon,Is.EqualTo(dungeon));Assert.That(nav.Length,Is.EqualTo(1));Assert.That(marker.CollisionRoot.IsChildOf(nav[0].transform),Is.True);Assert.That(AssetDatabase.GetAssetPath(nav[0].navMeshData),Does.StartWith(UnityEngine.Object.FindAnyObjectByType<GroveGroundPresentation>()!=null?"Assets/Game/Art/Phase9GroveGround_v001/Navigation/":"Assets/Game/Art/Phase9DungeonComposition_v001/Navigation/"));
   Assert.That(roots.Sum(r=>r.GetComponentsInChildren<Collider>(true).Length),Is.EqualTo(before.scenes.Single(r=>r.scene==path).colliders+marker.AddedColliderCount));Assert.That(marker.AddedColliderCount,Is.InRange(1,100));Assert.That(marker.AuthoredTriangles,Is.InRange(100,15000));Assert.That(marker.GetComponentsInChildren<Collider>(true),Is.Empty);Assert.That(marker.GetComponentsInChildren<Camera>(true),Is.Empty);Assert.That(marker.GetComponentsInChildren<Light>(true),Is.Empty);
   foreach(var r in marker.GetComponentsInChildren<Renderer>()){Assert.That(r.sharedMaterial.shader.isSupported,Is.True);Assert.That(ShaderUtil.ShaderHasError(r.sharedMaterial.shader),Is.False);}
   Assert.That(marker.Cutaway.All(r=>r!=null&&r.sharedMaterial.HasProperty("_Visibility")),Is.True);Assert.That(marker.ReplacedSurfaces.Length,Is.GreaterThan(0));Assert.That(EditorBuildSettings.scenes.Any(s=>s.path==path&&s.enabled),Is.True);
   var ti=(TextureImporter)AssetImporter.GetAtPath("Assets/Game/Art/Phase9DungeonComposition_v001/Textures/WornFuneraryStone.png");Assert.That(ti.isReadable,Is.False);Assert.That(ti.mipmapEnabled,Is.True);Assert.That(ti.maxTextureSize,Is.EqualTo(1024));Assert.That(ti.wrapMode,Is.EqualTo(TextureWrapMode.Mirror));
   Assert.That(marker.ExitSeal,Is.Not.Null);Assert.That(marker.ImportedTriangles,Is.InRange(10000,60000));
   if(dungeon==2)Assert.That(UnityEngine.Object.FindObjectsByType<GroveHiddenPath>(FindObjectsSortMode.None).Select(g=>g.Crossing).Distinct().Count(),Is.EqualTo(3));
   if(dungeon==3){Assert.That(marker.Revision,Is.EqualTo(2));Assert.That(marker.WalkSites[6].z,Is.GreaterThan(VeldrathDungeonDefinition.Load(2).GatePosition.z+1),"This arch fixture starts beyond the still-closed original gate; actual unlock is covered separately");}
   if(dungeon==4){Assert.That(marker.GateConnectors,Is.Not.Null);Assert.That(marker.GateRootMaterial,Is.Not.Null);}
  }
 }
}
