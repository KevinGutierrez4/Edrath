using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Weapons;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    [InitializeOnLoad]public static class WeaponNeckRegistrationTasks
    {
        [Serializable]private sealed class Request{public string command,runId;}
        [Serializable]private sealed class Source{public string path,weaponNeckRegistration;public int cut;public float[] head,neck;public HeadPoseMetadata headPose;}
        [Serializable]private sealed class Metadata{public Source[] sources;}
        [Serializable]private sealed class Result{public string utc,message;public bool success;public int sources;}
        private const string Inbox="Temp/EdrathNeckRequest.json";
        static WeaponNeckRegistrationTasks(){if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.update+=Poll;}
        private static void Poll()
        {
            if(!File.Exists(Inbox)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!string.IsNullOrEmpty(SessionState.GetString("Edrath.Billboard.Run","")))return;
            var request=JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));if(request==null||string.IsNullOrEmpty(request.runId)||request.runId.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return;
            string folder="Docs/Verification/NeckIntegrity/"+request.runId;if(Directory.Exists(folder))throw new IOException("Fresh task id required");Directory.CreateDirectory(folder);File.Move(Inbox,"Temp/EdrathNeckRequest_"+request.runId+".json");var result=new Result{utc=DateTime.UtcNow.ToString("O")};
            try{
                if(request.command!="sync-heads"||EditorUtility.scriptCompilationFailed||SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Clean stopped compiled Editor required");
                var sources=JsonUtility.FromJson<Metadata>(File.ReadAllText("Assets/Game/Art/ModularAppearance_v001/parts.json")).sources.Where(s=>!string.IsNullOrEmpty(s.weaponNeckRegistration)).ToArray();if(sources.Length!=55)throw new InvalidDataException("Exactly55 registered source rows required");
                var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var visuals=Resources.Load<WeaponVisualSet>("WeaponVisualSet");
                foreach(var s in sources){var source=library.Sources.Single(v=>AssetDatabase.GetAssetPath(v.Sprite)==s.path);HeadPoseAuthoring.Build(s.headPose,source.Sprite);if(Array.IndexOf(visuals.Poses,source.Sprite)<0)throw new InvalidDataException("Not a weapon pose");}
                File.WriteAllText(folder+"/modular-before.json",EditorJsonUtility.ToJson(library,true));File.WriteAllText(folder+"/visuals-before.json",EditorJsonUtility.ToJson(visuals,true));
                foreach(var s in sources){var source=library.Sources.Single(v=>AssetDatabase.GetAssetPath(v.Sprite)==s.path);source.Head=new Vector2(s.head[0],s.head[1]);source.Neck=new Vector2(s.neck[0],s.neck[1]);source.Cut=s.cut;source.HeadPose=HeadPoseAuthoring.Build(s.headPose,source.Sprite);visuals.HeadLandmarks[Array.IndexOf(visuals.Poses,source.Sprite)]=source.Head;result.sources++;}
                library.InvalidateLookup();EditorUtility.SetDirty(library);EditorUtility.SetDirty(visuals);AssetDatabase.SaveAssetIfDirty(library);AssetDatabase.SaveAssetIfDirty(visuals);File.WriteAllText(folder+"/modular-after.json",EditorJsonUtility.ToJson(library,true));File.WriteAllText(folder+"/visuals-after.json",EditorJsonUtility.ToJson(visuals,true));result.success=true;result.message="Only55 Head/Cut/Neck/HeadPose registrations and matching visual head landmarks synchronized; all hand/body anchors, clips, controller, scene and camera retained.";
            }catch(Exception e){result.message=e.ToString();Debug.LogException(e);}File.WriteAllText(folder+"/result.json",JsonUtility.ToJson(result,true));
        }
    }
}
