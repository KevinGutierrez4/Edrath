using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    public static class CombatDemoBuild
    {
        public static void Windows()
        {
            string id="phase4-demo-20261109-03";
            var args=Environment.GetCommandLineArgs();int idIndex=Array.IndexOf(args,"-edrath-build-id");
            if(idIndex>=0)
            {
                if(idIndex+1>=args.Length||!System.Text.RegularExpressions.Regex.IsMatch(args[idIndex+1],"^[a-z0-9-]+$"))
                    throw new ArgumentException("Validated fresh build id required.");
                id=args[idIndex+1];
            }
            WindowsWithId(id);
        }
        public static void WindowsWithId(string id)
        {
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^[a-z0-9-]+$"))throw new ArgumentException("Validated fresh build id required.");
            string folder="Builds/Windows/"+id;
            string evidence=id.StartsWith("phase4-coordination")?"Docs/Phase4/Evidence/AdvancedCoordination/"+id+".json":id.StartsWith("phase4-balance")?"Docs/Phase4/Evidence/CombatBalance/"+id+".json":id.StartsWith("phase4-visuals")?"Docs/Phase4/Evidence/EnemyVisuals/"+id+".json":id.StartsWith("phase4-attacks")?"Docs/Phase4/Evidence/AdvancedAttacks/"+id+".json":id=="phase4-demo-20261109-03"?"Docs/Phase4/Evidence/windows-build-20261109-03.json":"Docs/Phase4/Evidence/AdvancedAI/"+id+".json";
            const string service="ProjectSettings/UnityConnectSettings.asset";
            if(Directory.Exists(folder)||File.Exists(evidence))throw new IOException("Fresh build id required.");
            if(EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Compilation failed.");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
            if(scenes[0]!="Assets/Scenes/Boot.unity"||!scenes.Contains("Assets/Scenes/Phase4CombatDemo.unity"))throw new InvalidOperationException("Required scenes missing.");
            Directory.CreateDirectory(folder);byte[] original=File.ReadAllBytes(service);
            const string settings="ProjectSettings/ProjectSettings.asset";byte[] settingsBefore=File.ReadAllBytes(settings);
            var preloadedBefore=PlayerSettings.GetPreloadedAssets();BuildReport report;
            try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});}
            finally
            {
                PlayerSettings.SetPreloadedAssets(preloadedBefore);
                if(!settingsBefore.SequenceEqual(File.ReadAllBytes(settings)))File.WriteAllBytes(settings,settingsBefore);
                if(!original.SequenceEqual(File.ReadAllBytes(service)))File.WriteAllBytes(service,original);
            }
            var result=new Result{utc=DateTime.UtcNow.ToString("O"),success=report.summary.result==BuildResult.Succeeded,errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,output=folder+"/Edrath.exe"};
            File.WriteAllText(evidence,JsonUtility.ToJson(result,true));if(!result.success)throw new InvalidOperationException("Windows build failed.");
        }
        [Serializable]class Result{public string utc,output;public bool success;public int errors,warnings;public long bytes;}
    }
}