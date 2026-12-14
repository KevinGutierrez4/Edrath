using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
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
  [Serializable] sealed class AuditRow {public int dungeon,revision,activeInstances,activeSourceTriangles,addedColliders,openedSections,lights,particles,motion,audio;public string nav;public string[] nearBlockedPoint;}
  [Serializable] sealed class AuditRows {public bool success=true;public AuditRow[] scenes;}
  static void Audit()
  {
   var rows=new List<AuditRow>();
   foreach(var path in new[]{PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary})
   {
    var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
    try
    {
     var m=All<LivingDungeonAmbience>(scene).Single();Physics.SyncTransforms();
     var point=new Vector3(8.37f,.8f,60.69f);
     rows.Add(new AuditRow{dungeon=m.Dungeon,revision=m.PresentationRevision,activeInstances=m.ImportedInstances,
      activeSourceTriangles=m.GetComponentsInChildren<MeshFilter>().Where(f=>f.GetComponent<Renderer>().enabled).Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(i=>(int)f.sharedMesh.GetIndexCount(i)/3)),
      addedColliders=m.AddedCollisionCount,openedSections=m.OpenedBoundarySections.Length,lights=m.GetComponentsInChildren<Light>().Length,particles=m.GetComponentsInChildren<ParticleSystem>().Length,motion=m.Motion.Length,audio=m.LocalAudio.Length,
      nav=AssetDatabase.GetAssetPath(All<NavMeshSurface>(scene).Single().navMeshData),
      nearBlockedPoint=All<Collider>(scene).Where(c=>c.enabled&&c.gameObject.activeInHierarchy&&Vector3.Distance(c.bounds.ClosestPoint(point),point)<3).Select(c=>c.name+" parent="+c.transform.parent?.name+" bounds="+c.bounds+" trigger="+c.isTrigger).ToArray()});
    }
    finally{EditorSceneManager.CloseScene(scene,true);}
   }
   File.WriteAllText(Doc+"/FinalSceneAudit.json",JsonUtility.ToJson(new AuditRows{scenes=rows.ToArray()},true));
  }
 }
}
