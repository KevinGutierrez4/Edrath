using System;
using System.IO;
using System.Linq;
using Edrath.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Edrath.Atlas.Editor
{
    public static class AtlasWindowsBuilder
    {
        public static void Build()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-edrath-build-id");string id=at<0?"":args[at+1];if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^phase8-atlas-[0-9]{8}-[0-9]{2}$"))throw new ArgumentException("Fresh F8 build id");
            string folder="Builds/Windows/"+id,receipt="Docs/Phase8/Evidence/Implementation-20261116-01/"+id+".json";if(Directory.Exists(folder)||File.Exists(receipt))throw new IOException("Preserve earlier build");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(scenes[0]!=PhaseOneScenes.Boot||!scenes.Contains(PhaseSevenScenes.Reference))throw new InvalidOperationException("Preserve original Boot and reference build scenes");
            var paths=new[]{"ProjectSettings/ProjectSettings.asset","ProjectSettings/UnityConnectSettings.asset","ProjectSettings/TimeManager.asset"};var original=paths.Select(File.ReadAllBytes).ToArray();var preloaded=PlayerSettings.GetPreloadedAssets();BuildReport report;
            Directory.CreateDirectory(folder);Directory.CreateDirectory(Path.GetDirectoryName(receipt));try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});}finally{PlayerSettings.SetPreloadedAssets(preloaded);for(int i=0;i<paths.Length;i++)if(!original[i].SequenceEqual(File.ReadAllBytes(paths[i])))File.WriteAllBytes(paths[i],original[i]);}
            File.WriteAllText(receipt,JsonUtility.ToJson(new Receipt{utc=DateTime.UtcNow.ToString("O"),result=report.summary.result.ToString(),output=folder+"/Edrath.exe",errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,seconds=report.summary.totalTime.TotalSeconds},true));File.WriteAllText(receipt+".messages.txt",string.Join("\n",report.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content)));if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Atlas build failed");
        }
        [Serializable]sealed class Receipt{public string utc,result,output;public int errors,warnings;public long bytes;public double seconds;}
    }
}
