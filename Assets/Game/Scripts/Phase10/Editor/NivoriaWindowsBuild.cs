using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Edrath.Nivoria.Editor
{
    public static class NivoriaWindowsBuild
    {
        [Serializable]sealed class Source{public string path,sha256;}
        [Serializable]sealed class Gate{public bool success;public Source[] sources;}
        [Serializable]sealed class Receipt{public string utc,path,result;public int errors,warnings;public long bytes;public double seconds;}
        public static void Build()=>BuildToEvidence("ArtDirection/candidates/NivoriaExpansion_v001/Evidence");
        public static void BuildMapPolish()=>BuildToEvidence("ArtDirection/candidates/NivoriaMapPolish_v001/Evidence");
        public static void BuildRegionalCompletion()=>BuildToEvidence("ArtDirection/candidates/NivoriaRegionalCompletion_v001/Evidence");
        public static void BuildFinish()=>BuildToEvidence("ArtDirection/candidates/NivoriaFinish_v001/Evidence");
        static void BuildToEvidence(string evidence)
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-edrath-build-id");string id=index>=0&&index+1<args.Length?args[index+1]:"";
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^edrath-f10-cumulative-[0-9]{8}-[0-9]{2}$"))throw new ArgumentException("Fresh F10 cumulative build ID required");
            var gate=JsonUtility.FromJson<Gate>(File.ReadAllText(evidence+"/BuildGate.json"));
            if(gate==null||!gate.success||gate.sources==null||gate.sources.Length==0||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Current successful source gate required");
            using(var sha=SHA256.Create())foreach(var s in gate.sources)using(var file=File.OpenRead(s.path))if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=s.sha256)throw new InvalidDataException("Source changed after QA: "+s.path);
            string folder="Builds/Windows/"+id;if(Directory.Exists(folder))throw new IOException("Preserve older builds");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(scenes[0]!=PhaseOneScenes.Boot||!scenes.Contains(PhaseSevenScenes.Reference))throw new InvalidOperationException("Cumulative Boot/reference scenes required");
            Directory.CreateDirectory(folder);var preloaded=PlayerSettings.GetPreloadedAssets();BuildReport report;try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});}finally{PlayerSettings.SetPreloadedAssets(preloaded);}
            var receipt=new Receipt{utc=DateTime.UtcNow.ToString("O"),path=folder+"/Edrath.exe",result=report.summary.result.ToString(),errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,seconds=report.summary.totalTime.TotalSeconds};File.WriteAllText(evidence+"/"+id+".json",JsonUtility.ToJson(receipt,true));File.WriteAllText(evidence+"/"+id+".messages.txt",string.Join("\n",report.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content)));
            EditorApplication.Exit(report.summary.result==BuildResult.Succeeded?0:2);
        }
    }
}
