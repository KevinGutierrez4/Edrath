using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    public static class IgnarothStartBuild
    {
        [Serializable]class Source{public string path,sha256;}
        [Serializable]class Gate{public bool success;public Source[] sources;public string outputFolder;}
        [Serializable]class Result{public bool success;public string path,result;public int errors,warnings;public long bytes;public double seconds;}
        public static void Build()
        {
            const string doc=".phase-evidence/IgnarothStart_20261208/";
            var gate=JsonUtility.FromJson<Gate>(File.ReadAllText(doc+"BuildGate.json"));if(!gate.success||gate.sources==null||gate.sources.Length==0||EditorUtility.scriptCompilationFailed)throw new IOException("Fresh tested source gate required");
            using(var sha=SHA256.Create())foreach(var row in gate.sources)using(var stream=File.OpenRead(row.path))if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!=row.sha256)throw new IOException("Source changed since QA: "+row.path);
            string folder=gate.outputFolder;
            bool owned=folder!=null&&(folder.StartsWith("Builds/Windows/edrath-f12-ignaroth-start-20261208-",StringComparison.Ordinal)
                ||folder.StartsWith("Builds/Windows/edrath-f12-ignaroth-dungeons-20261209-",StringComparison.Ordinal));
            if(!owned||!Path.GetFullPath(folder).StartsWith(Path.GetFullPath("Builds/Windows")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException("Task-owned build output required");
            if(Directory.Exists(folder))throw new IOException("Preserve previous build");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(scenes.Length==0||scenes[0]!=Edrath.Core.PhaseOneScenes.Boot||!scenes.Contains(Edrath.Core.PhaseSevenScenes.Reference))throw new IOException("Cumulative campaign required");
            var original=PlayerSettings.GetPreloadedAssets();BuildReport report;Directory.CreateDirectory(folder);
            try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});}finally{PlayerSettings.SetPreloadedAssets(original);}
            var result=new Result{success=report.summary.result==BuildResult.Succeeded&&report.summary.totalErrors==0,path=folder+"/Edrath.exe",result=report.summary.result.ToString(),errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,seconds=report.summary.totalTime.TotalSeconds};
            File.WriteAllText(doc+"BuildResult.json",JsonUtility.ToJson(result,true));File.WriteAllLines(doc+"BuildMessages.txt",report.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content));
        }
    }
}
