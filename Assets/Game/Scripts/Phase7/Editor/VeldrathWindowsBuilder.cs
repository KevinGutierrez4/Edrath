using System;
using System.IO;
using System.Linq;
using Edrath.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Edrath.Veldrath.Editor
{
    public static class VeldrathWindowsBuilder
    {
        [Serializable] sealed class Receipt{public string utc,output,result;public int errors,warnings;public long bytes;public double seconds;}
        public static void Build()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-edrath-build-id");string id=at>=0?args[at+1]:"";if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^phase7-veldrath-[0-9]{8}-[0-9]{2}$"))throw new ArgumentException("Fresh F7 build id");
            BuildAt(id,"Docs/Phase7/Evidence/20261116-01/"+id+".json");
        }
        public static void BuildCanonical(string id)
        {
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^edrath-f7-integrated-[0-9]{8}-[0-9]{2}$"))throw new ArgumentException("Fresh integrated milestone id required");
            if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stopped, compiled main Editor required");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scene before build");
            BuildAt(id,"Docs/Architecture/Evidence/Consolidation_20261117_01/"+id+".json");
        }
        public static void BuildCanonicalCompletion(string id)
        {
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^edrath-f7-canonical-[0-9]{8}-[0-9]{2}$"))throw new ArgumentException("Fresh canonical completion build id required");
            if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stopped, compiled main Editor required");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scene before build");
            if(!EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==PhaseSevenScenes.Sanctuary))throw new InvalidOperationException("Registered Sanctuary required");
            BuildAt(id,CanonicalContentAuthor.Evidence+"/"+id+".json");
        }
        static void BuildAt(string id,string receipt)
        {
            string folder="Builds/Windows/"+id;if(Directory.Exists(folder)||File.Exists(receipt))throw new IOException("Preserve earlier build");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(scenes[0]!=PhaseOneScenes.Boot||!scenes.Contains(PhaseSevenScenes.Reference))throw new InvalidOperationException("Boot/reference build scenes");
            var paths=new[]{"ProjectSettings/ProjectSettings.asset","ProjectSettings/UnityConnectSettings.asset","ProjectSettings/TimeManager.asset"};var original=paths.Select(File.ReadAllBytes).ToArray();var preloaded=PlayerSettings.GetPreloadedAssets();BuildReport report;
            Directory.CreateDirectory(folder);Directory.CreateDirectory(Path.GetDirectoryName(receipt));try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});}
            finally{PlayerSettings.SetPreloadedAssets(preloaded);for(int i=0;i<paths.Length;i++)if(!original[i].SequenceEqual(File.ReadAllBytes(paths[i])))File.WriteAllBytes(paths[i],original[i]);}
            var r=new Receipt{utc=DateTime.UtcNow.ToString("O"),output=folder+"/Edrath.exe",result=report.summary.result.ToString(),errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,seconds=report.summary.totalTime.TotalSeconds};
            File.WriteAllText(receipt,JsonUtility.ToJson(r,true));File.WriteAllText(receipt+".messages.txt",string.Join("\n",report.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content)));if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("F7 build failed");
        }
        public static void BuildRegionalImplementation()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-edrath-build-id");string id=at>=0&&at+1<args.Length?args[at+1]:"";
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^edrath-f9-cumulative-[0-9]{8}-[0-9]{2}$"))throw new ArgumentException("Fresh cumulative F9 id required.");
            const string qa="Docs/Phase9/Evidence/FreeImplementation_20261121_01/BuildGate.json";
            var gate=File.Exists(qa)?JsonUtility.FromJson<RegionalBuildGate>(File.ReadAllText(qa)):null;
            if(gate==null||!gate.passed||gate.sources==null||gate.sources.Length==0)throw new InvalidOperationException("Current regional test gate required.");
            using(var hash=System.Security.Cryptography.SHA256.Create())foreach(var source in gate.sources)
            {
                if(!File.Exists(source.path))throw new IOException("Tested source missing: "+source.path);
                using(var stream=File.OpenRead(source.path))if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!=source.sha256)throw new IOException("Source changed after test gate: "+source.path);
            }
            if(EditorApplication.isPlaying||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stopped compiled project required.");
            BuildAt(id,"Docs/Phase9/Evidence/FreeImplementation_20261121_01/"+id+".json");EditorApplication.Exit(0);
        }
        public static void BuildUrbanRevision()
        {
            const string evidence="Docs/Phase9/Evidence/UrbanRevision_20261122_01";
            var gate=JsonUtility.FromJson<RegionalBuildGate>(File.ReadAllText(evidence+"/BuildGate.json"));
            if(gate==null||!gate.passed||gate.sources==null||gate.sources.Length==0)throw new InvalidOperationException("Current urban QA gate required.");
            using(var hash=System.Security.Cryptography.SHA256.Create())foreach(var source in gate.sources)
            {using(var stream=File.OpenRead(source.path))if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!=source.sha256)throw new IOException("Source changed after urban QA gate: "+source.path);}
            if(EditorApplication.isPlaying||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stopped compiled Editor required.");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve edited scene before building.");
            BuildAt("edrath-f9-cumulative-20261122-02",evidence+"/edrath-f9-cumulative-20261122-02.json");
        }
        public static void BuildCityQualitySlice()
        {
            const string evidence="Docs/Phase9/Evidence/CitySlice_20261122_01";
            var gate=JsonUtility.FromJson<RegionalBuildGate>(File.ReadAllText(evidence+"/BuildGate.json"));
            if(gate==null||!gate.passed||gate.sources==null||gate.sources.Length==0)throw new InvalidOperationException("Current city-slice QA gate required.");
            using(var hash=System.Security.Cryptography.SHA256.Create())foreach(var source in gate.sources)
            {using(var stream=File.OpenRead(source.path))if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!=source.sha256)throw new IOException("Source changed after city-slice tests: "+source.path);}
            if(EditorApplication.isPlaying||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stopped compiled Editor required.");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve edited scene before building.");
            BuildAt("edrath-f9-cumulative-20261122-03",evidence+"/edrath-f9-cumulative-20261122-03.json");
        }
        public static void BuildUrbanPaving()
        {
            const string evidence="Docs/Phase9/Evidence/UrbanPaving_20261122_01";
            var gate=JsonUtility.FromJson<RegionalBuildGate>(File.ReadAllText(evidence+"/BuildGate.json"));
            if(gate==null||!gate.passed||gate.sources==null||gate.sources.Length==0)throw new InvalidOperationException("Current paving QA gate required.");
            using(var hash=System.Security.Cryptography.SHA256.Create())foreach(var source in gate.sources)
            {using(var stream=File.OpenRead(source.path))if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!=source.sha256)throw new IOException("Source changed after paving tests: "+source.path);}
            if(EditorApplication.isPlaying||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stopped compiled Editor required.");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve edited scene before building.");
            BuildAt("edrath-f9-cumulative-20261122-04",evidence+"/edrath-f9-cumulative-20261122-04.json");
        }
        public static void BuildVisualCorrections()
        {
            const string evidence="Docs/Phase9/Evidence/VisualGameplayCorrections_20261125_01";var gate=JsonUtility.FromJson<RegionalBuildGate>(File.ReadAllText(evidence+"/BuildGate.json"));if(gate==null||!gate.passed||gate.sources==null||gate.sources.Length==0)throw new InvalidOperationException("Executed current visual/gameplay QA gate required");
            using(var hash=System.Security.Cryptography.SHA256.Create())foreach(var source in gate.sources){using(var stream=File.OpenRead(source.path))if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!=source.sha256)throw new IOException("Source changed after visual correction QA: "+source.path);}
            if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stopped compiled Editor required");for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scenes");BuildAt("edrath-f9-cumulative-20261125-01",evidence+"/edrath-f9-cumulative-20261125-01.json");
        }
        [Serializable]sealed class RegionalBuildGate{public bool passed;public RegionalBuildSource[] sources;}
        [Serializable]sealed class RegionalBuildSource{public string path,sha256;}
    }
}
