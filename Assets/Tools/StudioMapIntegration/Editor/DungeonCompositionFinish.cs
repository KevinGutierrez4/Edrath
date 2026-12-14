using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor
{
 public static partial class DungeonCompositionAuthor
 {
  static void FinishDressing()
  {
   FolderSetup();string loam=Art+"/Textures/ForestLoam.png";if(!File.Exists(loam)){File.Copy("ArtDirection/raw/textures/DungeonComposition_v001/ForestLoam.png",loam,false);AssetDatabase.ImportAsset(loam,ImportAssetOptions.ForceSynchronousImport);var ti=(TextureImporter)AssetImporter.GetAtPath(loam);ti.maxTextureSize=1024;ti.mipmapEnabled=true;ti.wrapMode=TextureWrapMode.Mirror;ti.filterMode=FilterMode.Trilinear;ti.anisoLevel=4;ti.sRGBTexture=true;ti.isReadable=false;ti.SaveAndReimport();}
   var fernSource=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9LandscapeFinish_v001/WitheredFern.mat");var fern=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/C2_TexturedFern.mat");bool createFern=fern==null;if(createFern)fern=new Material(fernSource){name="C2_TexturedFern",enableInstancing=true};fern.SetFloat("_GpuBillboard",0);fern.SetFloat("_WindStrength",.018f);fern.SetColor("_Color",new Color(.8f,.9f,.65f,1));if(createFern)AssetDatabase.CreateAsset(fern,Art+"/Materials/C2_TexturedFern.mat");else EditorUtility.SetDirty(fern);
   var fernMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Art/Phase9LandscapeFinish_v001/WitheredFern_Quad.asset");
   var frame=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Phase9LivingDungeons_v001/Prefabs/13_RootStonePortal.prefab");var barrier=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Phase9LivingDungeons_v001/Prefabs/14_RootBarrier.prefab");
   if(frame==null||barrier==null||fernMesh==null||fernSource==null)throw new IOException("Required existing prefab/fern asset missing; no scene mutation authorized without inputs");
   for(int d=1;d<=4;d++)
   {
    var scene=EditorSceneManager.OpenScene(Paths[d-1],OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
    try
    {
     var marker=All<DungeonCompositionPresentation>(scene).Single();if(marker.ExitSeal!=null){if(marker.ImportedTriangles<=0)throw new IOException("Incomplete finish metadata");continue;}var visual=marker.transform.Find("ArchitectureAndDressing");
     if(d==2)
     {
      foreach(var name in new[]{"C2_ForestLoam","C2_PathEarth"}){var mat=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/"+name+".mat");mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(loam));mat.SetFloat("_TextureStrength",1);mat.SetColor("_BaseColor",name.Contains("Path")?new Color(1.1f,1.05f,.86f):new Color(.94f,1,.9f));mat.SetFloat("_WorldScale",.28f);EditorUtility.SetDirty(mat);}
      var replaced=marker.ReplacedSurfaces.ToList();foreach(var r in All<MeshRenderer>(scene).Where(r=>r.name.Contains("ClusteredCanopyLeaves")||r.name.EndsWith("_ForestFerns")||r.name=="D2_FernUnderstory"||r.name=="D2_LeafLitterNaturalV2")){r.enabled=false;replaced.Add(r);}marker.ReplacedSurfaces=replaced.Distinct().ToArray();marker.Cutaway=marker.Cutaway.Where(r=>r.enabled).ToArray();
      var plants=new List<Transform>();foreach(var p in new[]{new Vector3(-10.7f,0,23),new Vector3(10.7f,0,36),new Vector3(17.5f,0,56),new Vector3(30.5f,0,70),new Vector3(-10.7f,0,87),new Vector3(10.7f,0,101),new Vector3(7.7f,0,121),new Vector3(27.5f,0,136)})
      for(int n=0;n<4;n++)
      {
       float side=Mathf.Sign(p.x);var q=n==3?p+new Vector3(-side*2.4f,2.28f,.4f):p+new Vector3((n-1)*.65f,.015f,.65f*n);var g=new GameObject(n==3?"BranchAttachedFrond":"GroundFernCluster");g.transform.SetParent(visual,false);g.transform.position=q;g.transform.localScale=Vector3.one*((n==3?1.35f:.8f)/Mathf.Max(.01f,fernMesh.bounds.size.y));g.AddComponent<MeshFilter>().sharedMesh=fernMesh;g.AddComponent<MeshRenderer>().sharedMaterial=fern;plants.Add(g.transform);
      }
      marker.Plants=plants.ToArray();marker.PlantsFaceBackward=fernMesh.normals.Length>0&&fernMesh.normals[0].z<0;
     }
     Vector3 at=d==1?new Vector3(0,0,103):d==2?new Vector3(24,0,136.5f):d==3?new Vector3(0,0,133):new Vector3(8.8f,0,76.5f);
     Vector3 opening=d==4?new Vector3(10.4f,0,76.5f):at+Vector3.forward*3;Quaternion rotation=Quaternion.Euler(0,d==4?-90:180,0);marker.ExitAnchor=at;
     var door=(GameObject)PrefabUtility.InstantiatePrefab(frame,scene);door.name="CompletedGuardianExitFrame";door.transform.SetParent(visual,false);door.transform.SetPositionAndRotation(opening,rotation);door.transform.localScale=Vector3.one*4.3f;
     var seal=(GameObject)PrefabUtility.InstantiatePrefab(barrier,scene);seal.name="CompletedGuardianExitSeal";seal.transform.SetParent(visual,false);seal.transform.SetPositionAndRotation(opening,rotation);seal.transform.localScale=Vector3.one*4.1f;marker.ExitSeal=seal.transform;
     foreach(float side in new[]{-1f,1}){var g=new GameObject("ExitFramePostProxy");g.transform.SetParent(marker.CollisionRoot,false);g.transform.position=opening+rotation*Vector3.right*(side*1.7f);var c=g.AddComponent<CapsuleCollider>();c.radius=.28f;c.height=3.5f;c.center=Vector3.up*1.75f;}
     var filters=visual.GetComponentsInChildren<MeshFilter>(true);marker.AuthoredTriangles=filters.Where(f=>AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Art+"/Meshes/")).Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(i=>(int)f.sharedMesh.GetIndexCount(i)/3));marker.ImportedTriangles=filters.Where(f=>!AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Art+"/Meshes/")).Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(i=>(int)f.sharedMesh.GetIndexCount(i)/3));marker.AddedColliderCount=marker.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;
     var living=All<LivingDungeonAmbience>(scene).FirstOrDefault();if(living!=null)living.AddedCollisionCount=living.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;
     var nav=All<NavMeshSurface>(scene).Single();nav.BuildNavMesh();var data=nav.navMeshData;if(data==null)throw new IOException("Finish navigation empty");nav.RemoveData();AssetDatabase.CreateAsset(data,Art+"/Navigation/D"+d+"_Finished.asset");nav.navMeshData=data;nav.AddData();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    finally{EditorSceneManager.CloseScene(scene,true);}
   }
   AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Finished.json","{\"success\":true,\"exits\":4,\"texturedFerns\":32,\"newModelsGenerated\":0}");
  }
 }
}
