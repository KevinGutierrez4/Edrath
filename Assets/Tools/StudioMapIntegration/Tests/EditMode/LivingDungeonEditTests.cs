using System.IO;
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
 public sealed class LivingDungeonEditTests
 {
  const string Art="Assets/Game/Art/Phase9LivingDungeons_v001";
  [Test] public void ImportedModelsPreserveTheirFaceBudgetsAndPbrSetup()
  {
   var paths=AssetDatabase.FindAssets("t:Prefab",new[]{Art+"/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();Assert.That(paths.Length,Is.EqualTo(18));
   foreach(var path in paths)
   {
    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);Assert.That(prefab.transform.localScale,Is.EqualTo(Vector3.one));Assert.That(prefab.GetComponentsInChildren<Collider>(true),Is.Empty);
    int tris=0;foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>(true)){var mesh=filter.sharedMesh;tris+=Enumerable.Range(0,mesh.subMeshCount).Sum(i=>(int)mesh.GetIndexCount(i)/3);Assert.That(mesh.isReadable,Is.False,"No retained CPU mesh copy");}
    Assert.That(tris,Is.InRange(1000,30000),path);
    foreach(var mat in prefab.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Distinct())
    {
     Assert.That(mat.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));Assert.That(ShaderUtil.ShaderHasError(mat.shader),Is.False);Assert.That(mat.GetTexture("_BaseMap"),Is.Not.Null);Assert.That(mat.GetTexture("_BumpMap"),Is.Not.Null);Assert.That(mat.GetTexture("_MetallicGlossMap"),Is.Not.Null);
     foreach(var name in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"}){var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(mat.GetTexture(name)));Assert.That(importer.isReadable,Is.False);Assert.That(importer.mipmapEnabled,Is.True);Assert.That(importer.anisoLevel,Is.GreaterThanOrEqualTo(4));Assert.That(importer.maxTextureSize,Is.LessThanOrEqualTo(2048));if(name!="_BaseMap")Assert.That(importer.sRGBTexture,Is.False);}
    }
   }
  }
  [TestCase(2,348)] [TestCase(3,317)] [TestCase(4,18)]
  public void LayoutAdditionsRemainOnTheExistingNavigationOwner(int dungeon,int oldColliderCount)
  {
   string path=dungeon==2?PhaseSevenScenes.WhisperGrove:dungeon==3?PhaseSevenScenes.BlackPollen:PhaseSevenScenes.Sanctuary;
   var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();var marker=Object.FindAnyObjectByType<LivingDungeonAmbience>();var surfaces=Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None);
   Assert.That(marker,Is.Not.Null);Assert.That(marker.Dungeon,Is.EqualTo(dungeon));Assert.That(surfaces.Length,Is.EqualTo(1));Assert.That(marker.CollisionRoot.IsChildOf(surfaces[0].transform),Is.True);var composition=Object.FindAnyObjectByType<DungeonCompositionPresentation>();string expectedNavigation=Object.FindAnyObjectByType<GroveGroundPresentation>()!=null?"Assets/Game/Art/Phase9GroveGround_v001/Navigation/":composition!=null?"Assets/Game/Art/Phase9DungeonComposition_v001/Navigation/":Art+"/Navigation/";Assert.That(AssetDatabase.GetAssetPath(surfaces[0].navMeshData),Does.StartWith(expectedNavigation));
   Assert.That(roots.Sum(r=>r.GetComponentsInChildren<Collider>(true).Length),Is.EqualTo(oldColliderCount+marker.AddedCollisionCount));Assert.That(marker.OpenedBoundarySections.All(c=>!c.enabled),Is.True);Assert.That(marker.OpenedBoundarySections.Length,Is.EqualTo(dungeon==4?0:2));
   Assert.That(marker.JourneyWaypoints.Length,Is.EqualTo(dungeon==4?3:6));Assert.That(marker.GetComponentsInChildren<Collider>(true),Is.Empty,"Rendering root carries no gameplay solids");
   Assert.That(marker.ImportedInstances,Is.GreaterThan(10));Assert.That(marker.LocalAudio.All(a=>a.spatialBlend==1&&a.clip!=null&&a.clip.channels==1&&a.dopplerLevel==0),Is.True);
   foreach(var p in marker.GetComponentsInChildren<ParticleSystem>())Assert.That(p.main.maxParticles,Is.LessThanOrEqualTo(128));
   foreach(var l in marker.GetComponentsInChildren<Light>())Assert.That(l.shadows,Is.EqualTo(LightShadows.None));
   Assert.That(EditorBuildSettings.scenes.Any(s=>s.path==path&&s.enabled),Is.True);
   if(dungeon==2)Assert.That(Object.FindObjectsByType<GroveHiddenPath>(FindObjectsSortMode.None).Select(p=>p.Crossing).Distinct().Count(),Is.EqualTo(3));
   if(dungeon==3){Assert.That(marker.Airflow.Length,Is.EqualTo(3));Assert.That(marker.AirflowCloth.Length,Is.EqualTo(3));}
  }
 }
}
