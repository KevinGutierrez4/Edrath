using System;using System.IO;using System.Linq;using System.Security.Cryptography;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.AI;using Unity.AI.Navigation;using Edrath.Core;
namespace Edrath.StudioMap.Editor {
 public static class PlayerMasterNicheNavigation {
  [Serializable]sealed class Report {public bool success;public string error,scene,previousData,newData,sourceGeometry;public int excludedPlinths;public float radius,climb,seconds;public Vector3[] beforeCorners,afterCorners;}
  static string Hash(string p){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(p)));}
  static NavMeshPath Route(){if(!NavMesh.SamplePosition(new Vector3(-15.08f,.04f,32.92f),out var from,1,NavMesh.AllAreas)||!NavMesh.SamplePosition(new Vector3(0,.02f,51),out var to,1,NavMesh.AllAreas))throw new IOException("Route endpoints need existing floor");var path=new NavMeshPath();NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path);if(path.status!=NavMeshPathStatus.PathComplete)throw new IOException("Route is not complete: "+path.status);return path;}
  public static void Apply(){string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);var report=new Report{scene=PhaseSevenScenes.BlackPollen};var timer=System.Diagnostics.Stopwatch.StartNew();
   try {
    var scene=EditorSceneManager.OpenScene(report.scene,OpenSceneMode.Additive);string original=Hash(report.scene);
    try {
     var all=scene.GetRootGameObjects();var surface=all.SelectMany(g=>g.GetComponentsInChildren<NavMeshSurface>(true)).Single();report.previousData=AssetDatabase.GetAssetPath(surface.navMeshData);var settings=surface.GetBuildSettings();report.radius=settings.agentRadius;report.climb=settings.agentClimb;report.sourceGeometry=surface.useGeometry.ToString();report.beforeCorners=Route().corners;
     int area=NavMesh.GetAreaFromName("Not Walkable");if(area<0)throw new IOException("Built-in area missing");
     foreach(var c in all.SelectMany(g=>g.GetComponentsInChildren<BoxCollider>(true)).Where(c=>c.enabled&&c.name=="EmbeddedNichePlinthProxy")){
      if(c.transform.Find("NicheNavigationClearance_Master20261212")!=null)throw new IOException("Inspect existing clearance instead of duplicating it");
      var go=new GameObject("NicheNavigationClearance_Master20261212");go.transform.SetParent(c.transform,false);go.transform.position=c.bounds.center;go.transform.rotation=Quaternion.identity;var volume=go.AddComponent<NavMeshModifierVolume>();volume.area=area;volume.center=Vector3.zero;volume.size=c.bounds.size+new Vector3(.2f,1,.2f);report.excludedPlinths++;
     }
     if(report.excludedPlinths==0)throw new IOException("No exact authored plinths found");
     // One existing surface gets a new recoverable revision. Never overwrite the old nav asset.
     surface.BuildNavMesh();if(surface.navMeshData==null)throw new IOException("Navigation bake failed");report.afterCorners=Route().corners;
     foreach(var c in all.SelectMany(g=>g.GetComponentsInChildren<BoxCollider>(true)).Where(c=>c.enabled&&c.name=="EmbeddedNichePlinthProxy")){
      var footprint=c.bounds;footprint.Expand(new Vector3(.78f,1,.78f));for(int i=1;i<report.afterCorners.Length;i++){var a=report.afterCorners[i-1];var b=report.afterCorners[i];a.y=b.y=footprint.center.y;var delta=b-a;if(delta.magnitude>.001f&&footprint.IntersectRay(new Ray(a,delta.normalized),out float distance)&&distance<=delta.magnitude)throw new IOException("New route still crosses a plinth's physical clearance: "+c.transform.position);}
     }
     string folder="Assets/Game/Data/Navigation/PlayerMaster_20261212";Directory.CreateDirectory(folder);AssetDatabase.Refresh();string id=new DirectoryInfo(Path.GetDirectoryName(root)).Name;report.newData=folder+"/BlackPollenClearance-"+id+".asset";if(File.Exists(report.newData))throw new IOException("Preserve previous revision");
     var data=surface.navMeshData;surface.RemoveData();AssetDatabase.CreateAsset(data,report.newData);surface.navMeshData=data;surface.AddData();
     if(Hash(report.scene)!=original)throw new IOException("Scene changed externally while authoring; refusing overwrite");EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");AssetDatabase.SaveAssets();report.success=true;
    }finally{EditorSceneManager.CloseScene(scene,true);}
   }catch(Exception e){report.error=e.ToString();Debug.LogException(e);}report.seconds=(float)timer.Elapsed.TotalSeconds;File.WriteAllText(root+"/NicheNavigation.json",JsonUtility.ToJson(report,true));File.WriteAllText(root+"/Prepared.json",JsonUtility.ToJson(report,true));EditorApplication.Exit(report.success?0:1);
  }
 }
}
