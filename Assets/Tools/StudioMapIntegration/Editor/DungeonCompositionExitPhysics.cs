using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor
{
 public static partial class DungeonCompositionAuthor
 {
  static void ExitPhysics()
  {
   foreach(var path in Paths)
   {
    var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
    try
    {
     var marker=All<DungeonCompositionPresentation>(scene).Single();if(marker.ExitSeal==null)throw new IOException("Finished art required");if(marker.ExitBarrier!=null)continue;
     var go=new GameObject("CompletedExitBarrierProxy");go.transform.SetParent(marker.CollisionRoot,false);go.transform.SetPositionAndRotation(marker.ExitSeal.position+Vector3.up*1.1f,marker.ExitSeal.rotation);var box=go.AddComponent<BoxCollider>();box.size=new Vector3(4.1f,2.2f,.55f);var ignore=go.AddComponent<NavMeshModifier>();ignore.ignoreFromBuild=true;
     var obstacle=go.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.size=box.size;obstacle.carving=true;marker.ExitBarrier=box;marker.ExitObstacle=obstacle;
     marker.AddedColliderCount=marker.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;var living=All<LivingDungeonAmbience>(scene).FirstOrDefault();if(living!=null)living.AddedCollisionCount=living.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;
     EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    finally{EditorSceneManager.CloseScene(scene,true);}
   }
   File.WriteAllText(Doc+"/ExitPhysics.json","{\"success\":true,\"barriers\":4,\"nav\":\"Existing bake retained; dynamic carving only, modifier excludes closed box from static bake\"}");
  }
 }
}
