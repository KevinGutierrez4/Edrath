using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    [InitializeOnLoad]public static class AxeQRearPoseTasks
    {
        private const string Inbox="Temp/EdrathAxeQPoseRequest.json",Root="Docs/Verification/AxeQPose";
        [Serializable]private sealed class Request{public string command,runId;}
        [Serializable]private sealed class Result{public string utc,message;public bool success;public int clips,keys;}
        static AxeQRearPoseTasks(){if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.update+=Poll;}
        private static void Poll()
        {
            if(!File.Exists(Inbox)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!string.IsNullOrEmpty(SessionState.GetString("Edrath.Billboard.Run","")))return;
            var r=JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));if(r==null||string.IsNullOrEmpty(r.runId)||r.runId.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return;string folder=Root+"/"+r.runId;if(Directory.Exists(folder))throw new IOException("Fresh rear-pose task id required");File.Move(Inbox,"Temp/EdrathAxeQPoseRequest_"+r.runId+".json");Directory.CreateDirectory(folder);var result=new Result{utc=DateTime.UtcNow.ToString("O")};
            try{
                if(r.command!="adopt-rear-order"||SceneManager.GetActiveScene().isDirty||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Explicit adoption in clean stopped compiled Editor required");
                var binding=EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite");var rows=new[]{"BackLeft","Back","BackRight"};int[] oldOrder={0,6,7,7,7,2,2,0},nextOrder={0,3,4,4,4,2,2,0};
                // Validate every original before writing any clip, including the exact
                // verified disk backup. Keep all times/settings/GUIDs and other curves.
                foreach(string view in rows){string p="Assets/Game/Art/Phase3Weapons_v001/Clips/Axe_Special_"+view+".anim";if(!File.ReadAllBytes(p).SequenceEqual(File.ReadAllBytes(".phase-backups/AxeQRearClipsBefore_20261107_01/"+p)))throw new InvalidOperationException("Original clip changed: "+view);var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(p);var keys=AnimationUtility.GetObjectReferenceCurve(clip,binding);if(keys.Length!=8||AnimationUtility.GetObjectReferenceCurveBindings(clip).Length!=1)throw new InvalidOperationException("Unexpected curve shape");for(int i=0;i<8;i++)if(keys[i].value.name!="Axe_"+view+"_"+oldOrder[i])throw new InvalidOperationException("Unexpected old pose "+view);}
                foreach(string view in rows){string p="Assets/Game/Art/Phase3Weapons_v001/Clips/Axe_Special_"+view+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(p);File.WriteAllText(folder+"/"+view+"-before.json",EditorJsonUtility.ToJson(clip,true));var keys=AnimationUtility.GetObjectReferenceCurve(clip,binding);var times=keys.Select(k=>k.time).ToArray();float length=clip.length;for(int i=0;i<8;i++)keys[i].value=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Phase3Weapons_v001/Poses/Axe_"+view+"_"+nextOrder[i]+".png");AnimationUtility.SetObjectReferenceCurve(clip,binding,keys);var read=AnimationUtility.GetObjectReferenceCurve(clip,binding);if(clip.length!=length||!read.Select(k=>k.time).SequenceEqual(times)||read.Any(k=>k.value==null))throw new InvalidOperationException("Clip timing or references changed unexpectedly");EditorUtility.SetDirty(clip);AssetDatabase.SaveAssetIfDirty(clip);File.WriteAllText(folder+"/"+view+"-after.json",EditorJsonUtility.ToJson(clip,true));result.clips++;result.keys+=read.Where((k,i)=>oldOrder[i]!=nextOrder[i]).Count();}
                result.success=true;result.message="Three rear Axe Special curves only:12 sprite-reference changes. All8 key times, clip lengths, settings, states, original PNGs and mechanical rules preserved.";
            }catch(Exception e){result.message=e.ToString();Debug.LogException(e);}File.WriteAllText(folder+"/result.json",JsonUtility.ToJson(result,true));
        }
    }
}
