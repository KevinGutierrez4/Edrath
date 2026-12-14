using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    public static class EnemyAbilityImpactBuild
    {
        [Serializable]sealed class Source{public string path,sha256;}
        [Serializable]sealed class Gate{public bool success;public Source[] sources;}
        [Serializable]sealed class Result{public bool success;public string path,result;public int errors,warnings;public long bytes;public double seconds;}
        const string Doc="Docs/EnemyAbilitiesImpact_20261206/";
        public static void Run()
        {
            try
            {
                var gate=JsonUtility.FromJson<Gate>(File.ReadAllText(Doc+"BuildGate.json"));if(!gate.success||gate.sources==null||gate.sources.Length==0||EditorUtility.scriptCompilationFailed)throw new IOException("Fresh source/test gate required");
                using(var sha=SHA256.Create())foreach(var source in gate.sources)using(var file=File.OpenRead(source.path))if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=source.sha256)throw new IOException("Changed after QA: "+source.path);
                const string folder="Builds/Windows/edrath-f10-cumulative-20261206-13";if(Directory.Exists(folder))throw new IOException("Preserve earlier builds");
                var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(scenes[0]!=Edrath.Core.PhaseOneScenes.Boot||!scenes.Contains(Edrath.Core.PhaseSevenScenes.Reference))throw new IOException("Cumulative scene flow required");
                var preloaded=PlayerSettings.GetPreloadedAssets();BuildReport report;Directory.CreateDirectory(folder);
                try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});}finally{PlayerSettings.SetPreloadedAssets(preloaded);}
                var r=new Result{success=report.summary.result==BuildResult.Succeeded&&report.summary.totalErrors==0,path=folder+"/Edrath.exe",result=report.summary.result.ToString(),errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,seconds=report.summary.totalTime.TotalSeconds};
                File.WriteAllText(Doc+"BuildResult.json",JsonUtility.ToJson(r,true));File.WriteAllLines(Doc+"BuildMessages.txt",report.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content));EditorApplication.Exit(r.success?0:2);
            }
            catch(Exception e){File.WriteAllText(Doc+"BuildFailure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(2);}
        }
    }
}


