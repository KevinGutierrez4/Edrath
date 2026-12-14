using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Edrath.Core;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor
{
 public static partial class LivingDungeonAuthor
 {
  static void Finish()
  {
   catalogue=JsonUtility.FromJson<Models>(File.ReadAllText(Doc+"/ImportedModels.json")).models.ToDictionary(m=>int.Parse(m.id.Substring(0,2)));
   var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
   try
   {
    var marker=All<LivingDungeonAmbience>(scene).Single();if(marker.PresentationRevision!=2)throw new IOException("Expected reviewed revision two");var visual=marker.transform.Find("Environment");movement=marker.Motion.ToList();instances=0;
    var corners=new[]{new Vector3(-13.8f,0,18.2f),new Vector3(13.8f,0,18.2f),new Vector3(14.2f,0,50.2f),new Vector3(33.8f,0,73.8f),new Vector3(-13.8f,0,82.2f),new Vector3(13.8f,0,105.8f),new Vector3(2.2f,0,114.2f),new Vector3(29.8f,0,141.8f)};
    for(int i=0;i<corners.Length;i++)Prop(visual,2,corners[i],4.4f,i%4*90);
    marker.ImportedInstances=visual.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Env_")&&t.gameObject.activeInHierarchy);marker.PresentationRevision=3;
    EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   }
   finally{EditorSceneManager.CloseScene(scene,true);}
   AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Finished.json","{\"success\":true,\"curvedCornerModules\":8,\"newColliders\":0}");
  }
  static void Refine()
  {
   string[] paths={PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary};
   foreach(var path in paths)
   {
    var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
    try
    {
     var marker=All<LivingDungeonAmbience>(scene).Single();var visual=marker.transform.Find("Environment");int dungeon=marker.Dungeon;
     if(marker.PresentationRevision>=2)throw new IOException("Visual refinement already present; preserve");
     if(dungeon==2)
     {
      var banks=visual.GetComponentsInChildren<Transform>().Where(t=>t.name=="Env_01_RootBankStraight").ToArray();
      foreach(var bank in banks)if(Mathf.Abs(bank.position.x+14.8f)<.3f&&(Mathf.Abs(bank.position.z-24)<2.2f||Mathf.Abs(bank.position.z-92)<2.2f))bank.gameObject.SetActive(false);
      var groups=banks.Where(t=>t.gameObject.activeSelf&&Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y,Mathf.Round(t.eulerAngles.y/90)*90))<.1f).GroupBy(t=>
      {int yaw=(Mathf.RoundToInt(t.eulerAngles.y/90)+4)%4;float cross=yaw%2==0?t.position.z:t.position.x;return(yaw,Mathf.RoundToInt(cross*10));});
      foreach(var group in groups)
      {
       var sorted=group.OrderBy(t=>group.Key.yaw%2==0?t.position.x:t.position.z).ToArray();
       for(int i=0;i+1<sorted.Length;i++)
       {
        var a=sorted[i];var b=sorted[i+1];if(Mathf.Abs(Vector3.Distance(a.position,b.position)-4)>.05f)continue;
        a.position=(a.position+b.position)*.5f;a.GetChild(0).localScale*=8.6f/4.6f;a.GetComponent<LODGroup>().RecalculateBounds();b.gameObject.SetActive(false);i++;
       }
      }
      int tree=0,stump=0;
      foreach(var t in visual.GetComponentsInChildren<Transform>().Where(t=>t.name=="Env_05_TwistedDeadTree").ToArray())if(tree++%3==1)t.gameObject.SetActive(false);
      var protectedRoots=new[]{new Vector3(-10,0,30),new Vector3(32,0,62),new Vector3(-10,0,88),new Vector3(27,0,129)};
      foreach(var t in visual.GetComponentsInChildren<Transform>().Where(t=>t.name=="Env_06_RootStump").ToArray())if(!protectedRoots.Any(p=>Vector3.Distance(p,t.position)<.1f)&&stump++%2==0)t.gameObject.SetActive(false);
      var old=All<DungeonInteriorPresentation>(scene).Single();
      foreach(var r in old.VisualRoot.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.Contains("ForestBackdrop")))
      {
       var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="ForestHorizonV2"};mat.SetTexture("_BaseMap",r.sharedMaterial.GetTexture("_BaseMap"));mat.SetColor("_BaseColor",new Color(.28f,.39f,.30f));mat.SetFloat("_Cull",0);AssetDatabase.CreateAsset(mat,Art+"/Materials/ForestHorizonV2.mat");r.sharedMaterial=mat;r.enabled=true;
      }
      var floor=new Shape();floor.Quad(new Vector3(-44,-4,-18),new Vector3(-44,-4,160),new Vector3(60,-4,160),new Vector3(60,-4,-18));
      var fog=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="DeepForestRavineV2"};fog.SetColor("_BaseColor",new Color(.065f,.105f,.085f));AssetDatabase.CreateAsset(fog,Art+"/Materials/DeepForestRavineV2.mat");floor.Save("D2_DeepRavineBedV2",visual,fog);
      var wet=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/D2_WetStone.mat");wet.SetFloat("_Smoothness",.28f);wet.SetColor("_BaseColor",new Color(.17f,.22f,.18f));EditorUtility.SetDirty(wet);
      foreach(var filter in visual.GetComponentsInChildren<MeshFilter>().Where(m=>m.name.StartsWith("D2_WetPatch")))
      {
       var mesh=filter.sharedMesh;var center=mesh.bounds.center;var points=mesh.vertices;
       for(int n=0;n<points.Length;n++){var delta=points[n]-center;float a=Mathf.Atan2(delta.z,delta.x);float scale=.92f+.16f*Mathf.Sin(a*3)+.1f*Mathf.Cos(a*5);points[n]=center+new Vector3(delta.x*scale,0,delta.z*scale);points[n].y=.009f;}
       mesh.vertices=points;mesh.RecalculateBounds();mesh.RecalculateNormals();EditorUtility.SetDirty(mesh);
      }
      foreach(var r in visual.GetComponentsInChildren<Renderer>().Where(r=>r.name=="D2_FallenLeaves"))r.enabled=false;
      var litter=new Shape();int seed=0;
      foreach(var p in new[]{new Vector3(-6,.011f,12),new Vector3(30,.011f,62),new Vector3(-7,.011f,88),new Vector3(23,.011f,128)})for(int n=0;n<65;n++)
      {
       float a=n*2.399f,r=1.5f+Noise(n,seed)*2.8f;var q=p+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r*.65f);var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.16f;var side=Vector3.Cross(Vector3.up,dir)*.32f;
       litter.Quad(q-dir,q+side,q+dir,q-side);seed++;
      }
      var leaf=Surface("D2_DryLeafLitterV2",null,new Color(.25f,.23f,.12f));litter.Save("D2_LeafLitterNaturalV2",visual,leaf);
     }
     if(dungeon==3)
     {
      foreach(var t in visual.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Env_07_")||t.name.StartsWith("Env_09_")||t.name.StartsWith("Env_11_")))t.rotation=Quaternion.Euler(0,t.position.x>0?-90:90,0);
      foreach(var t in visual.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Env_10_")))t.rotation=Quaternion.Euler(0,t.position.x>0?225:45,0);
      var wear=new Shape();foreach(float z in new[]{31f,60,88,124})
      {
       Vector3 At(float n,float side){float along=z-8+n;return new Vector3(Mathf.Sin(n*.22f+z)*1.1f+side*(1.5f+Mathf.Sin(n*.7f)*.2f),.009f,along);}
       for(int i=0;i<16;i++)wear.Quad(At(i,-1),At(i+1,-1),At(i+1,1),At(i,1));
      }
      var mat=Surface("D3_WornFuneralPassageV2","Assets/Game/Art/Phase9FirstLamentRooms_v001/DampEarth.mat",new Color(.25f,.28f,.22f));wear.Save("D3_WornFuneralPassageV2",visual,mat);
     }
     if(dungeon==4)
     {
      foreach(var t in visual.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Env_13_")))t.rotation=Quaternion.Euler(0,180,0);
      foreach(var t in visual.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Env_17_")))t.rotation=Quaternion.Euler(0,-90,0);
     }
     foreach(var l in All<Light>(scene).Where(l=>l.name=="VeldrathSoftFill")){l.intensity=.38f;l.transform.rotation=Quaternion.Euler(45,35,0);}
     marker.ImportedInstances=visual.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Env_")&&t.gameObject.activeInHierarchy);marker.PresentationRevision=2;
     EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    finally{EditorSceneManager.CloseScene(scene,true);}
   }
   AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Refined.json","{\"success\":true,\"revision\":2,\"changes\":\"orientation, paired boundary modules, density, noncircular damp patches, leaf shapes, forest depth and soft key\"}");
  }
 }
}
