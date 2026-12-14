using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using Edrath.Core;

namespace Edrath.StudioMap.Editor
{
    public static class ExteriorIntegrationBuild
    {
        [Serializable]sealed class Source{public string path,sha256;}
        [Serializable]sealed class Gate{public bool success;public Source[] sources;}
        [Serializable]sealed class Receipt{public string path,result;public int errors,warnings;public long bytes;public double seconds;}
        public static void Build(string id)
        {
            var gate=JsonUtility.FromJson<Gate>(File.ReadAllText(ExteriorIntegrationAuthor.Doc+"/BuildGate.json"));
            if(gate==null||!gate.success||gate.sources==null||gate.sources.Length==0||EditorUtility.scriptCompilationFailed)throw new IOException("Fresh passed QA/source gate required");
            using(var sha=SHA256.Create())foreach(var source in gate.sources)using(var file=File.OpenRead(source.path))if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=source.sha256)throw new IOException("Source changed after QA: "+source.path);
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^edrath-f10-cumulative-[0-9]{8}-[0-9]{2}$"))throw new IOException("Explicit cumulative build ID required");
            var folder="Builds/Windows/"+id;if(Directory.Exists(folder))throw new IOException("Preserve previous build");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(scenes[0]!=PhaseOneScenes.Boot||!scenes.Contains(PhaseSevenScenes.Reference)||!scenes.Contains(PhaseSevenScenes.WhisperGrove))throw new IOException("Existing cumulative flow required");
            Directory.CreateDirectory(folder);var preloaded=PlayerSettings.GetPreloadedAssets();BuildReport report;
            try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});}
            finally{PlayerSettings.SetPreloadedAssets(preloaded);}
            File.WriteAllText(ExteriorIntegrationAuthor.Doc+"/BuildResult.json",JsonUtility.ToJson(new Receipt{path=folder+"/Edrath.exe",result=report.summary.result.ToString(),errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,seconds=report.summary.totalTime.TotalSeconds},true));
            File.WriteAllText(ExteriorIntegrationAuthor.Doc+"/BuildMessages.txt",string.Join("\n",report.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content)));
            if(report.summary.result!=BuildResult.Succeeded||report.summary.totalErrors!=0)throw new IOException("Cumulative build failed");
        }
    }
}
