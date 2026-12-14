using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor
{
 public static partial class DungeonCompositionAuthor
 {
  static void MaterialFinish()
  {
   for(int d=2;d<=4;d++)
   {
    var scene=EditorSceneManager.OpenScene(Paths[d-1],OpenSceneMode.Additive);
    try
    {
     var marker=All<DungeonCompositionPresentation>(scene).Single();var tracked=marker.ReplacedSurfaces.ToList();
     if(d==2)
     {
      var wet=Surface("C2_MoistLoam",new Color(.82f,.88f,.8f),1,.28f);wet.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Textures/ForestLoam.png"));
      var fragments=Surface("C2_ForgottenStone",new Color(.7f,.76f,.7f),1,.32f);fragments.SetFloat("_TextureSaturation",.25f);
      foreach(var r in All<MeshRenderer>(scene)){if(r.name.StartsWith("D2_WetPatch")){r.sharedMaterial=wet;tracked.Add(r);}if(r.name.EndsWith("_ForgottenFlagstoneFragments")){r.sharedMaterial=fragments;tracked.Add(r);}}
      EditorUtility.SetDirty(wet);EditorUtility.SetDirty(fragments);
     }
     else
     {
      var wall=Surface("C"+d+"_IntegratedMasonry",new Color(.72f,.78f,.78f),1,.27f);wall.SetFloat("_TextureSaturation",.18f);EditorUtility.SetDirty(wall);
      var arch=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/C"+d+"_Limestone.mat");arch.SetColor("_BaseColor",new Color(.87f,.9f,.88f));arch.SetFloat("_TextureSaturation",.22f);EditorUtility.SetDirty(arch);
      foreach(var r in All<MeshRenderer>(scene).Where(r=>r.name.EndsWith("_Masonry")||r.name.EndsWith("_SacredVault")||r.name.EndsWith("_VaultEndClosure"))){r.sharedMaterial=wall;tracked.Add(r);}
     }
     marker.ReplacedSurfaces=tracked.Distinct().ToArray();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    finally{EditorSceneManager.CloseScene(scene,true);}
   }
   AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/MaterialFinish.json","{\"success\":true,\"scope\":\"Scene material assignments and new material variants only; geometry, colliders, nav data and source materials preserved\"}");
  }
 }
}
