using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using Edrath.Core;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor
{
 public static partial class LivingDungeonAuthor
 {
  static void Solids()
  {
   foreach(var path in new[]{PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary})
   {
    var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
    try
    {
     var marker=All<LivingDungeonAmbience>(scene).Single();if(marker.PresentationRevision>=4)throw new IOException("Solids pass already integrated");
     var visual=marker.transform.Find("Environment");var collision=marker.CollisionRoot;
     void Post(Vector3 p,float radius,float height){var g=new GameObject("ImportedArchitectureProxy");g.transform.SetParent(collision,false);g.transform.position=p;var c=g.AddComponent<CapsuleCollider>();c.radius=radius;c.height=height;c.center=Vector3.up*(height*.5f);}
     var items=visual.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Env_")&&t.gameObject.activeInHierarchy).ToArray();
     if(marker.Dungeon==2)
     {
      foreach(var t in items.Where(t=>t.name.StartsWith("Env_03_")))foreach(float side in new[]{-1f,1})Post(t.position+t.right*(side*2.25f),.3f,5.8f);
      foreach(var t in items.Where(t=>t.name.StartsWith("Env_04_"))){var g=new GameObject("FallenTrunkProxy");g.transform.SetParent(collision,false);g.transform.SetPositionAndRotation(t.position+Vector3.up*.48f,t.rotation);g.AddComponent<BoxCollider>().size=new Vector3(2.35f,.96f,.72f);}
     }
     if(marker.Dungeon==3)
     {
      // Keep the real valve bays and the newly opened pockets visually open.
      foreach(var t in items.Where(t=>t.name.StartsWith("Env_07_")||t.name.StartsWith("Env_09_")))
      {
       bool bay=BlackPollenLayout.Valves.Any(v=>Mathf.Sign(v.x)==Mathf.Sign(t.position.x)&&Mathf.Abs(v.z-t.position.z)<3.2f);
       bool pocket=t.position.x>8&&(Mathf.Abs(t.position.z-24)<3.2f||Mathf.Abs(t.position.z-92)<3.2f);
       if(bay||pocket)t.gameObject.SetActive(false);
      }
     }
     if(marker.Dungeon==4)
     {
      foreach(var t in items.Where(t=>t.name.StartsWith("Env_16_")))Post(t.position,.43f,5.6f);
      foreach(var t in items.Where(t=>t.name.StartsWith("Env_13_")))foreach(float side in new[]{-1f,1})Post(t.position+Vector3.right*(side*2.8f),.42f,7);
     }
     marker.AddedCollisionCount=collision.GetComponentsInChildren<Collider>().Length;marker.ImportedInstances=visual.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Env_")&&t.gameObject.activeInHierarchy);
     var surface=All<NavMeshSurface>(scene).Single();surface.BuildNavMesh();var fresh=surface.navMeshData;if(fresh==null)throw new IOException("Empty refined navigation");surface.RemoveData();AssetDatabase.CreateAsset(fresh,Art+"/Navigation/D"+marker.Dungeon+"_SolidsV4.asset");surface.navMeshData=fresh;surface.AddData();marker.PresentationRevision=4;
     EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    finally{EditorSceneManager.CloseScene(scene,true);}
   }
   AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Solids.json","{\"success\":true,\"revision\":4,\"intent\":\"Architecture proxies and clear valve/pocket approaches; original campaign mechanisms preserved\"}");
  }
 }
}
