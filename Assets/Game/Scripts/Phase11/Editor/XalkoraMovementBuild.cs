using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Edrath.Xalkora.Editor
{
    public static class XalkoraMovementBuild
    {
        public static void PrepareSupport()
        {
            const string folder="Assets/Game/Resources/Phase11/CreatureSupport";Directory.CreateDirectory(folder);int frames=0;
            foreach(string id in new[]{"Hunter","Insect","Priest","Mimic","Chimera","Herald","Devorarramas","Matriarch","Oracle","Mother02"})
            {
                string prefix="Assets/Game/Resources/Phase11/Creatures/"+id;var source=new Texture2D(2,2);if(!ImageConversion.LoadImage(source,File.ReadAllBytes(prefix+".png")))throw new InvalidDataException(id);var pixels=source.GetPixels32();var metrics=JsonUtility.FromJson<XalkoraAtlasMetrics>(File.ReadAllText(prefix+"-metrics.json"));var data=new XalkoraCreatureMotion.SupportData{frames=new XalkoraCreatureMotion.SupportFrame[64]};
                for(int f=0;f<64;f++){var c=metrics.cells[f];var points=new System.Collections.Generic.List<float>();for(int y=0;y<c.h;y++){int left=c.w,right=-1;for(int x=0;x<c.w;x++)if(pixels[(c.y+y)*source.width+c.x+x].a>=128){left=Math.Min(left,x);right=x;}if(right<left)continue;points.Add((left+.5f)/c.w*40);points.Add((y+.5f)/c.h*40);points.Add((right+.5f)/c.w*40);points.Add((y+.5f)/c.h*40);}if(points.Count<4)throw new InvalidDataException("Empty support "+id+"/"+f);data.frames[f]=new XalkoraCreatureMotion.SupportFrame{points=points.ToArray()};frames++;}
                File.WriteAllText(folder+"/"+id+".json",JsonUtility.ToJson(data));UnityEngine.Object.DestroyImmediate(source);
            }
            AssetDatabase.Refresh();AssetDatabase.SaveAssets();string result="{\"success\":true,\"frames\":"+frames+",\"scope\":\"Opaque support contours derived read-only from ten original atlases; image pixels unchanged\"}";File.WriteAllText(".phase-evidence/XalkoraMovementPolish_20261208/SupportMasksPrepared.json",result);File.WriteAllText("Docs/Phase11/Verification/Prepared.json",result);EditorApplication.Exit(0);
        }
        public static void Run()
        {
            const string folder="Builds/Windows/edrath-f11-archipelago-cumulative-20261208-04";if(Directory.Exists(folder)&&(!File.Exists(folder+"/.motion-unpublished.json")||File.Exists(folder+"/LEEME-XALKORA.md")))throw new IOException("Never overwrite a delivered build");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/.motion-unpublished.json","{\"scope\":\"F11 movement candidate\"}");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();if(!scenes.Contains("Assets/Scenes/VeldrathReference.unity"))throw new InvalidOperationException("Cumulative scene required");var previous=PlayerSettings.GetPreloadedAssets();BuildReport report;try{report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});}finally{PlayerSettings.SetPreloadedAssets(previous);AssetDatabase.SaveAssets();}
            var result=new Receipt{success=report.summary.result==BuildResult.Succeeded,errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,bytes=(long)report.summary.totalSize,path=folder+"/Edrath.exe"};File.WriteAllText(Environment.GetEnvironmentVariable("EDRATH_F11_BUILD_RESULT")??".phase-evidence/XalkoraMovementPolish_20261208/BuildResult.json",JsonUtility.ToJson(result,true));EditorApplication.Exit(result.success?0:2);
        }
        [Serializable]sealed class Receipt{public bool success;public int errors,warnings;public long bytes;public string path;}
    }
}
