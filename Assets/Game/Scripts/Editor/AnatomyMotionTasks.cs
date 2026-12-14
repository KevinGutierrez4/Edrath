using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    [InitializeOnLoad]
    public static class AnatomyMotionTasks
    {
        private const string Inbox="Temp/EdrathAnatomyMotionRequest.json",Root="Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/Evidence/Editor/";
        [Serializable]private sealed class Request{public string command,runId;}
        [Serializable]private sealed class Source{public HeadPoseMetadata headPose;}
        [Serializable]private sealed class Entry{public string name,path;public Source previous,next;}
        [Serializable]private sealed class Registration{public Entry[] entries;}
        [Serializable]private sealed class Result{public string utc,command,runId,message;public bool success;}
        static AnatomyMotionTasks(){if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.update+=Poll;}
        private static void Poll()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Inbox)||!string.IsNullOrEmpty(SessionState.GetString("Edrath.Billboard.Run","")))return;
            var r=JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));if(r==null||string.IsNullOrEmpty(r.runId)||r.runId.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return;
            string folder=Root+r.runId;if(Directory.Exists(folder))return;
            File.Move(Inbox,"Temp/EdrathAnatomyMotionRequest_"+r.runId+".json");Directory.CreateDirectory(folder);var result=new Result{utc=DateTime.UtcNow.ToString("O"),command=r.command,runId=r.runId};
            try{if(r.command!="sync-foreground")throw new InvalidOperationException("Unknown guarded anatomy command.");SyncForeground(folder);result.success=true;result.message="Only13 foreground arrays changed; complete library reversion verified.";}
            catch(Exception e){result.message=e.ToString();Debug.LogException(e);}File.WriteAllText(folder+"/result.json",JsonUtility.ToJson(result,true));
        }
        private static void SyncForeground(string folder)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Stopped Editor and clean scene required.");
            const string file="Assets/Game/Resources/ModularAppearanceLibrary.asset",backup=".phase-backups/AnatomyMotionBefore_20261108_01/";
            if(!File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(backup+file)))throw new InvalidOperationException("Library changed since verified backup.");
            var data=JsonUtility.FromJson<Registration>(File.ReadAllText("ArtDirection/candidates/Phase2Motion_v002/anatomical-foreground-v001.json"));if(data.entries.Length!=13)throw new InvalidOperationException("Exactly13 registered rows required.");
            var library=AssetDatabase.LoadAssetAtPath<ModularAppearanceLibrary>(file);if(library.Sources.Length!=704||library.Pieces.Length!=288)throw new InvalidOperationException("Unexpected library shape.");
            var sources=data.entries.Select(e=>library.Sources.Single(s=>s.Sprite.name==e.name)).ToArray();var originals=sources.Select(s=>s.HeadPose).ToArray();
            string before=EditorJsonUtility.ToJson(library,true);File.WriteAllText(folder+"/library-before.json",before);
            for(int i=0;i<sources.Length;i++){var expected=HeadPoseAuthoring.Build(data.entries[i].previous.headPose,sources[i].Sprite);if(!originals[i].Foreground.SequenceEqual(expected.Foreground))throw new InvalidOperationException("Original foreground mismatch "+data.entries[i].name);}
            void Apply(){for(int i=0;i<sources.Length;i++){var p=sources[i].HeadPose;p.Foreground=HeadPoseAuthoring.Build(data.entries[i].next.headPose,sources[i].Sprite).Foreground;sources[i].HeadPose=p;}}
            Apply();string after=EditorJsonUtility.ToJson(library,true);for(int i=0;i<sources.Length;i++)sources[i].HeadPose=originals[i];
            if(EditorJsonUtility.ToJson(library,true)!=before)throw new InvalidOperationException("Unrelated library data changed.");
            Apply();if(EditorJsonUtility.ToJson(library,true)!=after)throw new InvalidOperationException("Nondeterministic sync.");
            library.InvalidateLookup();EditorUtility.SetDirty(library);AssetDatabase.SaveAssetIfDirty(library);File.WriteAllText(folder+"/library-after.json",EditorJsonUtility.ToJson(library,true));
            File.WriteAllText(folder+"/preservation.json","{\"changedForegroundArrays\":13,\"unchangedOtherSources\":691,\"unchangedPieces\":288,\"exactReversion\":true,\"headAndNeckPositionsChanged\":false}");
        }
    }
}
