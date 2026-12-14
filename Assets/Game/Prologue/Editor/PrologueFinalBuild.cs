using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Edrath.Prologue.Editor
{
    public static class PrologueFinalBuild
    {
        public static void Build()
        {
            const string folder="Builds/Edrath-Prologue-20261209";
            try
            {
                if(Directory.Exists(folder))throw new Exception("Preserve existing player build");
                var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
                if(!scenes.Contains(PrologueScenes.Village)||!scenes.Contains(PrologueScenes.Ruins))throw new Exception("Prologue scenes not registered");
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
                bool success=report.summary.result==BuildResult.Succeeded;
                File.WriteAllText(".phase-evidence/PrologueProduction_20261208/PrologueFinalBuild.json","{\"succeeded\":"+success.ToString().ToLowerInvariant()+",\"scenes\":"+scenes.Length+",\"bytes\":"+report.summary.totalSize+",\"errors\":"+report.summary.totalErrors+",\"warnings\":"+report.summary.totalWarnings+",\"executable\":\"Builds/Edrath-Prologue-20261209/Edrath.exe\"}");
                EditorApplication.Exit(success?0:1);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(".phase-evidence/PrologueProduction_20261208/Completion/BuildFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
    }
}
