using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using Edrath.Core;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor
{
 public static partial class DungeonCompositionAuthor
 {
  public const string Doc="Docs/Phase9/DungeonComposition_20261205_01",Art="Assets/Game/Art/Phase9DungeonComposition_v001";
  static readonly string[] Paths={PhaseSevenScenes.FirstLament,PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary};
  [Serializable]sealed class Receipt{public bool success;public string action,id,utc,error;}
  public static void RunBatch()
  {
   string Arg(string k){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,k);return i>=0&&i+1<a.Length?a[i+1]:null;}
   var r=new Receipt{action=Arg("-living-action"),id=Arg("-living-id"),utc=DateTime.UtcNow.ToString("O")};
   try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Pinned Editor required");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve dirty scenes");if(r.action=="audit")Audit(r.id);else if(r.action=="pilot")Apply(true);else if(r.action=="apply")Apply(false);else if(r.action=="refine")Refine();else if(r.action=="finish")FinishDressing();else if(r.action=="seal")ExitPhysics();else if(r.action=="materials")MaterialFinish();else if(r.action=="clearance")RootClearance();else throw new IOException("Unknown action");r.success=true;}
   catch(Exception e){r.error=e.ToString();Debug.LogError(r.error);}Directory.CreateDirectory(Doc+"/Runs");File.WriteAllText(Doc+"/Runs/"+r.id+".json",JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:1);
  }
  static T[] All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
  [Serializable]sealed class LightRow{public string name,type,mode,shadows;public Vector3 angles;public float intensity,range;}
  [Serializable]sealed class RenderRow{public string name,parent,material;public Vector3 center,size;public int triangles;public bool enabled;}
  [Serializable]sealed class AuditRow{public string scene,ambientMode,nav;public Color ambient;public float fogDensity;public int colliders;public LightRow[] lights;public RenderRow[] renderers;}
  [Serializable]sealed class AuditData{public AuditRow[] scenes;public string pipeline,portraitMaterial;}
  static void Audit(string id)
  {
   var rows=new List<AuditRow>();
   foreach(var p in Paths){var s=EditorSceneManager.OpenScene(p,OpenSceneMode.Additive);SceneManager.SetActiveScene(s);try{rows.Add(new AuditRow{scene=p,ambientMode=RenderSettings.ambientMode.ToString(),ambient=RenderSettings.ambientLight,fogDensity=RenderSettings.fogDensity,nav=AssetDatabase.GetAssetPath(All<NavMeshSurface>(s).Single().navMeshData),colliders=All<Collider>(s).Length,lights=All<Light>(s).Select(l=>new LightRow{name=l.name,type=l.type.ToString(),mode=l.lightmapBakeType.ToString(),shadows=l.shadows.ToString(),angles=l.transform.eulerAngles,intensity=l.intensity,range=l.range}).ToArray(),renderers=All<MeshRenderer>(s).Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&r.GetComponent<MeshFilter>()!=null).Select(r=>{var m=r.GetComponent<MeshFilter>()?.sharedMesh;return new RenderRow{name=r.name,parent=r.transform.parent?.name,material=AssetDatabase.GetAssetPath(r.sharedMaterial),center=r.bounds.center,size=r.bounds.size,enabled=r.enabled,triangles=m==null?0:Enumerable.Range(0,m.subMeshCount).Sum(k=>(int)m.GetIndexCount(k)/3)};}).ToArray()});}finally{EditorSceneManager.CloseScene(s,true);}}
   File.WriteAllText(Doc+"/"+id+"-Audit.json",JsonUtility.ToJson(new AuditData{scenes=rows.ToArray(),pipeline=AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline),portraitMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase2PixelMotion/PixelBillboardLit.mat").shader.name},true));
  }
 }
}
