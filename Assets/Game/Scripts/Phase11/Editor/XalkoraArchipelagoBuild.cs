using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Edrath.Xalkora.Editor
{
    public static class XalkoraArchipelagoBuild
    {
        public static void Run()
        {
            const string folder="Builds/Windows/edrath-f11-archipelago-cumulative-20261208-03";if(Directory.Exists(folder)&&(Environment.GetEnvironmentVariable("EDRATH_F11_ITERATE_UNPUBLISHED")!="1"||!File.Exists(folder+"/.xalkora-unpublished-review.json")||File.Exists(folder+"/LEEME-XALKORA.md")))throw new IOException("Never overwrite a delivered or unmarked build");Directory.CreateDirectory(folder);
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(!scenes.Contains("Assets/Scenes/VeldrathReference.unity"))throw new InvalidOperationException("Cumulative campaign required");
            var originalPreloads=PlayerSettings.GetPreloadedAssets();BuildReport report;try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});}finally{PlayerSettings.SetPreloadedAssets(originalPreloads);AssetDatabase.SaveAssets();}
            var receipt=new Receipt{success=report.summary.result==BuildResult.Succeeded,path=folder+"/Edrath.exe",errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,scope="Existing cumulative campaign: four Xal'Kora dungeons, own enemy art, encounters, mechanisms, guardians, progression and Germination core. Compilation does not grant artistic acceptance or close Phase11."};File.WriteAllText(Environment.GetEnvironmentVariable("EDRATH_F11_BUILD_RESULT")??"Docs/Phase11/Verification/BuildResult.json",JsonUtility.ToJson(receipt,true));EditorApplication.Exit(receipt.success?0:2);
        }
        [Serializable]sealed class Receipt{public bool success;public string path,scope;public int errors,warnings;public long bytes;}
    }
}
