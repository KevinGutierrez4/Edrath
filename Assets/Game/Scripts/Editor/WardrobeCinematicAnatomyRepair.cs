using System;using System.IO;using System.Linq;using Edrath.Character;using UnityEditor;using UnityEngine;
namespace Edrath.Editor {
public static class WardrobeCinematicAnatomyRepair {
 [Serializable]sealed class Row{public string key;public int cut;public float[] neck,left,right,shoulderLeft,shoulderRight;}
 [Serializable]sealed class Survey{public Row[] rows;}
 public static void Run()=>Repair("ModularAppearanceLibrary.asset");
 public static void Refine()=>Repair("AnatomyShoulders.asset");
 public static void FinalizeAnatomy()=>Repair("AnatomyFinal.asset");
 static void Repair(string name){try{
  var lib=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");string path=AssetDatabase.GetAssetPath(lib),backup=".phase-backups/WardrobeVisualRework_20261210/"+name;
  if(File.Exists(backup))throw new IOException("Preserve previous repair");
  File.Copy(path,backup);var survey=JsonUtility.FromJson<Survey>(File.ReadAllText(".phase-evidence/WardrobeVisualRework_20261210/CinematicAnatomy.json"));if(survey.rows.Length!=48)throw new Exception("48 measured originals required");
  foreach(var row in survey.rows){var s=lib.Sources.Single(x=>x.Sprite.name==row.key);if(!s.HeadPose.Enabled||s.HeadPose.Reference!=s.Sprite)throw new Exception("Cinematic source guard");
   var neck=new Vector2(row.neck[0],row.neck[1]);s.Cut=row.cut;s.Neck=neck;s.LeftHand=new Vector2(row.left[0],row.left[1]);s.RightHand=new Vector2(row.right[0],row.right[1]);s.ShoulderLeft=new Vector2(row.shoulderLeft[0],row.shoulderLeft[1]);s.ShoulderRight=new Vector2(row.shoulderRight[0],row.shoulderRight[1]);
   s.Torso=new Rect(s.Torso.x,s.Torso.y,s.Torso.width,Mathf.Max(8,row.cut-s.Torso.y));var pose=s.HeadPose;pose.ReferenceCut=row.cut;pose.Pivot=pose.ReferencePivot=Vector2Int.RoundToInt(neck);s.HeadPose=pose;
  }
  lib.InvalidateLookup();EditorUtility.SetDirty(lib);AssetDatabase.SaveAssets();WardrobeVisualReview.Dump();
 }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}}
}}
