using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.Build.Reporting;using Edrath.Character;
namespace Edrath.Editor {
 public static class ShareableWindowsBuild {
  [Serializable]class Receipt {public bool success;public string result,utc,unityVersion,output;public string[] scenes,packedOutfitAssets;public int errors,warnings;public long bytes;public double seconds;}
  public static void Build()=>BuildCore(false);
  public static void UpdateScripts()=>BuildCore(true);
  public static void Rebuild()=>BuildCore(false,true);
  static void BuildCore(bool scriptsOnly,bool updateExisting=false){string evidence=Environment.GetEnvironmentVariable("EDRATH_SHARE_EVIDENCE"),output=Environment.GetEnvironmentVariable("EDRATH_SHARE_OUTPUT");try{
   if(Application.unityVersion!="6000.5.5f1"||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Pinned, compiled Editor required");
   if(string.IsNullOrEmpty(evidence)||string.IsNullOrEmpty(output)||(!scriptsOnly&&!updateExisting&&File.Exists(output))||((scriptsOnly||updateExisting)&&!File.Exists(output)))throw new IOException("Explicit fresh output or existing scripts-only target required");
   if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))throw new InvalidOperationException("Windows x64 module missing");
   var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(scenes.Length==0||scenes[0]!="Assets/Scenes/Boot.unity"||!scenes.Contains("Assets/Scenes/VeldrathReference.unity"))throw new InvalidOperationException("Normal cumulative campaign flow required");
   var outfits=CompleteOutfitLibrary.Load();if(outfits==null||CompleteOutfitLibrary.Ids.Any(id=>id!="original"&&!outfits.TrySet(id,out _))||outfits.sets.Any(s=>s.frames.Length!=944))throw new InvalidOperationException("Latest complete outfit assets required");
   Directory.CreateDirectory(evidence);Directory.CreateDirectory(Path.GetDirectoryName(output));const string services="ProjectSettings/UnityConnectSettings.asset";byte[] originalServices=File.ReadAllBytes(services);BuildReport report;
   try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.CompressWithLz4|BuildOptions.DetailedBuildReport|(scriptsOnly?BuildOptions.BuildScriptsOnly:BuildOptions.None)});}
   finally{var after=File.ReadAllBytes(services);if(!after.SequenceEqual(originalServices)){File.WriteAllBytes(Path.Combine(evidence,"UnityConnect-build-generated.asset"),after);File.WriteAllBytes(services,originalServices);}}
   File.WriteAllLines(Path.Combine(evidence,"PackedAssets.txt"),report.packedAssets.SelectMany(p=>p.contents).Select(p=>p.sourceAssetPath).Where(p=>!string.IsNullOrEmpty(p)).Distinct().OrderBy(p=>p));
   var packed=report.packedAssets.SelectMany(p=>p.contents).Select(p=>p.sourceAssetPath).Where(p=>p!=null&&(p.Contains("CompleteOutfits_20261210/")||p.EndsWith("/CompleteOutfitLibrary.asset"))).Distinct().OrderBy(p=>p).ToArray();
   var r=new Receipt{success=report.summary.result==BuildResult.Succeeded&&report.summary.totalErrors==0&&File.Exists(output),result=report.summary.result.ToString(),utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,output=output,scenes=scenes,packedOutfitAssets=packed,errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,seconds=report.summary.totalTime.TotalSeconds};
   File.WriteAllText(Path.Combine(evidence,"Build.json"),JsonUtility.ToJson(r,true));File.WriteAllLines(Path.Combine(evidence,"BuildMessages.txt"),report.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content));EditorApplication.Exit(r.success?0:2);
  }catch(Exception e){Directory.CreateDirectory(evidence);File.WriteAllText(Path.Combine(evidence,"BuildError.txt"),e.ToString());Debug.LogException(e);EditorApplication.Exit(2);}}
 }
}
