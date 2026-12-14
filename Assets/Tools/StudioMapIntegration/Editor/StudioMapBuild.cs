using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {
        [Serializable]sealed class TestedFile{public string path,sha256;}
        [Serializable]sealed class Gate{public bool passed;public TestedFile[] sources;}
        [Serializable]sealed class BuildReceipt{public string utc,output,result;public int errors,warnings;public long bytes;public double seconds;}
        static void BuildIntegratedCampaign(string id,string gateFolder=Doc,BuildOptions extraOptions=BuildOptions.None)
        {
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^edrath-f9-cumulative-[0-9]{8}-[0-9]{2}$"))throw new ArgumentException("Fresh cumulative build id required");
            string gatePath=gateFolder+"/BuildGate.json";if(gateFolder==ScaleDoc&&File.Exists(gateFolder+"/BuildGateFinal.json"))gatePath=gateFolder+"/BuildGateFinal.json";
            var gate=JsonUtility.FromJson<Gate>(File.ReadAllText(gatePath));if(gate==null||!gate.passed||gate.sources==null||gate.sources.Length==0)throw new InvalidOperationException("Executed current integration test gate required");
            using(var hash=SHA256.Create())foreach(var source in gate.sources)using(var stream=File.OpenRead(source.path))if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!=source.sha256)throw new IOException("Source changed after tests: "+source.path);
            string folder="Builds/Windows/"+id;if(Directory.Exists(folder))throw new IOException("Preserve existing build");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(scenes[0]!=PhaseOneScenes.Boot||!scenes.Contains(PhaseSevenScenes.Reference))throw new InvalidDataException("Normal cumulative campaign scenes required");
            var paths=new[]{"ProjectSettings/ProjectSettings.asset","ProjectSettings/UnityConnectSettings.asset","ProjectSettings/TimeManager.asset"};var before=paths.Select(File.ReadAllBytes).ToArray();var preloaded=PlayerSettings.GetPreloadedAssets();BuildReport report;
            Directory.CreateDirectory(folder);
            try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development|extraOptions});}
            finally{PlayerSettings.SetPreloadedAssets(preloaded);for(int i=0;i<paths.Length;i++)if(!before[i].SequenceEqual(File.ReadAllBytes(paths[i])))File.WriteAllBytes(paths[i],before[i]);}
            File.WriteAllText(Doc+"/Runs/"+id+"-build.json",JsonUtility.ToJson(new BuildReceipt{utc=DateTime.UtcNow.ToString("O"),output=folder+"/Edrath.exe",result=report.summary.result.ToString(),errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,seconds=report.summary.totalTime.TotalSeconds},true));
            File.WriteAllText(Doc+"/Runs/"+id+"-messages.txt",string.Join("\n",report.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content)));
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Integration build failed");
        }
    }
}
