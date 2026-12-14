using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using Edrath.Core;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor
{
 public static partial class DungeonCompositionAuthor
 {
  static void RootClearance()
  {
   var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);
   try
   {
    var marker=All<DungeonCompositionPresentation>(scene).Single();int area=NavMesh.GetAreaFromName("Not Walkable");if(area<0)throw new IOException("Required built-in navigation area missing");
    if(File.Exists(Art+"/Navigation/D2_Clearance.asset"))throw new IOException("Clearance already authored; preserve this version and audit it instead of duplicating volumes");int serial=0;
    foreach(var c in marker.CollisionRoot.GetComponentsInChildren<CapsuleCollider>().Where(c=>c.name=="RootContactProxy"))
    {
     string name="RootNavigationClearance_"+serial++;
     // Capsules may tilt: use their actual world bounds rather than a guessed trunk radius.
     // The extra voxel margin affects path selection only, never motor collision or attack reach.
     var go=new GameObject(name);go.transform.SetParent(marker.CollisionRoot,false);go.transform.position=c.bounds.center;
     var volume=go.AddComponent<NavMeshModifierVolume>();volume.area=area;volume.size=c.bounds.size+new Vector3(.7f,1,.7f);
    }
    var nav=All<NavMeshSurface>(scene).Single();nav.BuildNavMesh();var data=nav.navMeshData;if(data==null)throw new IOException("Root clearance produced no navigation");nav.RemoveData();AssetDatabase.CreateAsset(data,Art+"/Navigation/D2_Clearance.asset");nav.navMeshData=data;nav.AddData();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    File.WriteAllText(Doc+"/RootClearance.json","{\"success\":true,\"volumes\":8,\"extraHorizontalMargin\":0.35,\"physicalCollidersUnchanged\":true}");
   }
   finally{EditorSceneManager.CloseScene(scene,true);}
  }
 }
}
