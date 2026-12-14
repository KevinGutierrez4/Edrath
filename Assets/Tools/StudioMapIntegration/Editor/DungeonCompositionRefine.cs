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
 public static partial class DungeonCompositionAuthor
 {
  static void Refine()
  {
   var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.BlackPollen,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
   try
   {
    var marker=All<DungeonCompositionPresentation>(scene).Single();if(marker.WalkSites.Length==8&&marker.WalkSites[6].z<105){marker.WalkSites[6]=new Vector3(0,0,105.5f);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}if(marker.Revision>=2)return;var visual=marker.transform.Find("ArchitectureAndDressing");var cut=marker.Cutaway.ToList();
    var stone=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/C3_Limestone.mat");var bark=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/C3_RootBark.mat");bark.SetColor("_BaseColor",new Color(.65f,.61f,.49f));EditorUtility.SetDirty(bark);
    int count=0;
    foreach(var spec in new[]{new Vector3(-5.6f,0,57),new Vector3(5.6f,0,65)})
    {
     float start=spec.x>0?-90:90;
     for(int i=0;i<8;i++)
     {
      float angle=(start+(i+.5f)*180/8)*Mathf.Deg2Rad;var p=spec+new Vector3(Mathf.Cos(angle)*1.85f,.74f,Mathf.Sin(angle)*1.85f);var rot=Quaternion.Euler(0,-angle*Mathf.Rad2Deg,0);var shape=new Geo();shape.Box(p,new Vector3(.42f,1.48f,.80f),Color.white*(.87f+.1f*Noise(i,spec.z)),rot);
      var g=shape.Save("C3_FuneraryApse"+count++,visual,stone);cut.Add(g.GetComponent<Renderer>());var proxy=new GameObject("FuneraryApseProxy");proxy.transform.SetParent(marker.CollisionRoot,false);proxy.transform.SetPositionAndRotation(p,rot);proxy.AddComponent<BoxCollider>().size=new Vector3(.42f,1.48f,.80f);
     }
    }
    foreach(float z in new[]{16f,44,76,106})
    {
     var shell=new Geo();for(int i=0;i<15;i++)
     {
      float a=i*Mathf.PI/15,b=(i+1)*Mathf.PI/15;Vector3 At(float t,float depth)=>new Vector3(Mathf.Cos(t)*3.8f,3.1f+Mathf.Sin(t)*2.65f,z+depth);
      foreach(float side in new[]{-1f,1}){var x=At(a,side*.425f);var y=At(b,side*.425f);var topA=new Vector3(x.x,6.15f,x.z);var topB=new Vector3(y.x,6.15f,y.z);shell.Quad(x,y,topB,topA,Color.white*.91f);}
     }
     var go=shell.Save("C3_ArchSpandrel"+(int)z,visual,stone);cut.Add(go.GetComponent<Renderer>());
    }
    marker.Cutaway=cut.ToArray();marker.AddedColliderCount=marker.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;marker.AuthoredTriangles=visual.GetComponentsInChildren<MeshFilter>().Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(i=>(int)f.sharedMesh.GetIndexCount(i)/3));marker.Revision=2;
    var living=All<LivingDungeonAmbience>(scene).Single();living.AddedCollisionCount=living.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;var nav=All<NavMeshSurface>(scene).Single();nav.BuildNavMesh();var data=nav.navMeshData;if(data==null)throw new IOException("Refined navigation empty");nav.RemoveData();AssetDatabase.CreateAsset(data,Art+"/Navigation/D3_Refined.asset");nav.navMeshData=data;nav.AddData();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   }
   finally{EditorSceneManager.CloseScene(scene,true);}
   AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Refined.json","{\"success\":true,\"apsisBlocks\":16,\"spandrels\":4,\"newGeneration\":false}");
  }
 }
}
