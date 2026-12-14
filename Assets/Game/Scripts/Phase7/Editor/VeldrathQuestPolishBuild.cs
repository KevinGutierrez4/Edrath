using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Edrath.Veldrath.Editor
{
    public static class VeldrathQuestPolishBuild
    {
        [Serializable]class Source{public string path,sha256;}
        [Serializable]class Gate{public bool success;public Source[] sources;public string outputFolder;}
        [Serializable]class Result{public bool success;public string path,result;public int errors,warnings;public long bytes;public double seconds;}
        public static void Build()
        {
            const string evidence=".phase-evidence/VeldrathQuestPolish_20261209";var gate=JsonUtility.FromJson<Gate>(File.ReadAllText(evidence+"/BuildGate.json"));
            if(!gate.success||gate.sources==null||gate.sources.Length==0||EditorUtility.scriptCompilationFailed)throw new IOException("Fresh source-stable QA gate required");
            using(var sha=SHA256.Create())foreach(var row in gate.sources)using(var stream=File.OpenRead(row.path))if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!=row.sha256)throw new IOException("Changed since tests: "+row.path);
            string folder=gate.outputFolder;var builds=Path.GetFullPath("Builds/Windows")+Path.DirectorySeparatorChar;if(folder==null||!folder.StartsWith("Builds/Windows/edrath-cumulative-quests-20261209-",StringComparison.Ordinal)||!Path.GetFullPath(folder).StartsWith(builds,StringComparison.OrdinalIgnoreCase)||Directory.Exists(folder))throw new IOException("Fresh task-owned build required; keep old builds");
            if(new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder))).AvailableFreeSpace<7L*1024*1024*1024)throw new IOException("Need 7GB headroom for cumulative build");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(scenes.Length==0||scenes[0]!=Edrath.Core.PhaseOneScenes.Boot||!scenes.Contains(Edrath.Core.PhaseSevenScenes.Reference))throw new IOException("Cumulative campaign scene list required");
            var original=PlayerSettings.GetPreloadedAssets();BuildReport report;Directory.CreateDirectory(folder);
            try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});}finally{PlayerSettings.SetPreloadedAssets(original);}
            var result=new Result{success=report.summary.result==BuildResult.Succeeded&&report.summary.totalErrors==0,path=folder+"/Edrath.exe",result=report.summary.result.ToString(),errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,seconds=report.summary.totalTime.TotalSeconds};File.WriteAllText(evidence+"/BuildResult.json",JsonUtility.ToJson(result,true));File.WriteAllLines(evidence+"/BuildMessages.txt",report.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content));
        }
    }
}
