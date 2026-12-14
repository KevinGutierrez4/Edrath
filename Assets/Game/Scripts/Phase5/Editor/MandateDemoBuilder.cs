using System;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Mandate;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Edrath.Phase5.Editor
{
    public static class MandateDemoBuilder
    {
        [MenuItem("Tools/Edrath/Fase 5/Preparar demo aislada")]
        public static void Prepare()
        {
            if(EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Compilation must succeed before preparing demo.");
            const string rules="Assets/Game/Resources/MandateP0.asset";
            if(!File.Exists(rules)){Directory.CreateDirectory("Assets/Game/Resources");AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MandateRules>(),rules);}
            AssetDatabase.LoadAssetAtPath<MandateRules>(rules).Validate();
            if(!File.Exists(PhaseFiveScenes.Demo))
            {
                if(!AssetDatabase.CopyAsset(PhaseFourScenes.CombatDemo,PhaseFiveScenes.Demo))throw new IOException("Could not copy existing demo scene.");
                var scene=EditorSceneManager.OpenScene(PhaseFiveScenes.Demo,OpenSceneMode.Additive);
                try {var host=new GameObject("MandateDemoHost");SceneManager.MoveGameObjectToScene(host,scene);host.AddComponent<MandateDemoHost>();EditorSceneManager.SaveScene(scene);}
                finally {EditorSceneManager.CloseScene(scene,true);}
            }
            var settings=EditorBuildSettings.scenes.ToList();if(settings.All(s=>s.path!=PhaseFiveScenes.Demo)){settings.Add(new EditorBuildSettingsScene(PhaseFiveScenes.Demo,true));EditorBuildSettings.scenes=settings.ToArray();}
            AssetDatabase.SaveAssets();Debug.Log("[MANDATE] Isolated scene and P0 config ready.");
        }
        public static void Windows()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-edrath-build-id");
            string id=index<0?"phase5-mandate-build-20261114-01":index+1<args.Length?args[index+1]:"";
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^phase5-mandate-build-[0-9]{8}-[0-9]{2}$"))throw new ArgumentException("Safe fresh Phase5 build id required.");
            string folder="Builds/Windows/"+id;
            string evidence="Docs/Phase5/Evidence/Implementation-20261114-01/"+id+".json";
            if(Directory.Exists(folder)||File.Exists(evidence))throw new IOException("Build and evidence must be fresh.");
            if(EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Compilation failed.");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
            if(scenes.Length==0||scenes[0]!=PhaseOneScenes.Boot||!scenes.Contains(PhaseFiveScenes.Demo))throw new InvalidOperationException("Required Boot and Mandate scenes missing.");
            var paths=new[]{"ProjectSettings/ProjectSettings.asset","ProjectSettings/UnityConnectSettings.asset"};
            var bytes=paths.Select(File.ReadAllBytes).ToArray();var preloaded=PlayerSettings.GetPreloadedAssets();BuildReport report;
            Directory.CreateDirectory(folder);Directory.CreateDirectory(Path.GetDirectoryName(evidence));
            try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});}
            finally{PlayerSettings.SetPreloadedAssets(preloaded);for(int i=0;i<paths.Length;i++)if(!bytes[i].SequenceEqual(File.ReadAllBytes(paths[i])))File.WriteAllBytes(paths[i],bytes[i]);}
            var summary=new BuildEvidence{utc=DateTime.UtcNow.ToString("O"),output=folder+"/Edrath.exe",success=report.summary.result==BuildResult.Succeeded,errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize};
            File.WriteAllText(evidence,JsonUtility.ToJson(summary,true));if(!summary.success)throw new InvalidOperationException("Windows build failed.");
        }
        [Serializable]sealed class BuildEvidence{public string utc,output;public bool success;public int errors,warnings;public long bytes;}
    }
}
