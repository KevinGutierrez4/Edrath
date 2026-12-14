using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Character;
using Edrath.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    [InitializeOnLoad]public static class ChargedSpecialRepairTasks
    {
        private const string Inbox="Temp/EdrathChargedSpecialRequest.json",Root="Docs/Verification/ChargedSpecial";
        [Serializable]private sealed class Request{public string command,runId;}
        [Serializable]private sealed class PointRow{public float[] head,neck;public int cut;}
        [Serializable]private sealed class Entry{public string name;public PointRow old,next;}
        [Serializable]private sealed class Report{public Entry[] entries;}
        [Serializable]private sealed class Result{public string utc,runId,command,message;public bool success;public int sources,visualLandmarks;}
        static ChargedSpecialRepairTasks(){if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.update+=Poll;}
        private static Vector2 V(float[] v)=>new Vector2(v[0],v[1]);
        private static void Poll()
        {
            if(!File.Exists(Inbox)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!string.IsNullOrEmpty(SessionState.GetString("Edrath.Billboard.Run","")))return;
            var r=JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));if(r==null||string.IsNullOrEmpty(r.runId)||r.runId.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return;
            string folder=Root+"/"+r.runId;if(Directory.Exists(folder))throw new IOException("Fresh repair id required");File.Move(Inbox,"Temp/EdrathChargedSpecialRequest_"+r.runId+".json");Directory.CreateDirectory(folder);
            var result=new Result{utc=DateTime.UtcNow.ToString("O"),runId=r.runId,command=r.command};
            try{
                if(r.command=="recover-test-scene"){
                    var scene=SceneManager.GetActiveScene();const string target="Assets/Scenes/PrototypeRoom.unity";
                    if(EditorUtility.scriptCompilationFailed||SceneManager.sceneCount!=1||!scene.path.StartsWith("Assets/InitTestScene",StringComparison.Ordinal)||!scene.path.EndsWith(".unity",StringComparison.Ordinal)||File.Exists(scene.path))throw new InvalidOperationException("Only one already-deleted generated Test Framework scene may be discarded");
                    string original=scene.path;byte[] beforeBytes=File.ReadAllBytes(target);File.WriteAllText(folder+"/temporary-scene.txt",original+"\nroots="+string.Join(",",scene.GetRootGameObjects().Select(g=>g.name))+"\nNo file exists for this generated test scene; no source scene is saved.");
                    EditorSceneManager.OpenScene(target,OpenSceneMode.Single);
                    if(!beforeBytes.SequenceEqual(File.ReadAllBytes(target))||SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Source scene changed or reopened dirty");
                    result.success=true;result.message="Discarded only the already-deleted generated test scene "+original+"; reopened PrototypeRoom without saving. Source scene bytes unchanged.";
                    File.WriteAllText(folder+"/result.json",JsonUtility.ToJson(result,true));return;
                }
                if(r.command!="sync-registration"||SceneManager.GetActiveScene().isDirty||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Clean stopped compiled Editor and explicit sync required");
                var rows=JsonUtility.FromJson<Report>(File.ReadAllText(Root+"/head-candidate-20261107-02/registration.json")).entries;if(rows.Length!=2)throw new InvalidDataException("Two registered poses required");
                var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var visuals=Resources.Load<WeaponVisualSet>("WeaponVisualSet");
                string before=EditorJsonUtility.ToJson(library,true),beforeVisual=EditorJsonUtility.ToJson(visuals,true);File.WriteAllText(folder+"/appearance-before.json",before);File.WriteAllText(folder+"/visuals-before.json",beforeVisual);
                var indexes=rows.Select(e=>Array.FindIndex(visuals.Poses,s=>s.name==e.name)).ToArray();var oldHeads=indexes.Select(i=>visuals.HeadLandmarks[i]).ToArray();
                for(int n=0;n<rows.Length;n++){var e=rows[n];var s=library.Sources.Single(p=>p.Sprite.name==e.name);if(s.Head!=V(e.old.head)||s.Cut!=e.old.cut||s.Neck!=V(e.old.neck))throw new InvalidOperationException("Registration already modified: "+e.name);s.Head=V(e.next.head);s.Cut=e.next.cut;s.Neck=V(e.next.neck);visuals.HeadLandmarks[indexes[n]]=V(e.next.head);}
                string after=EditorJsonUtility.ToJson(library,true),afterVisual=EditorJsonUtility.ToJson(visuals,true);
                for(int n=0;n<rows.Length;n++){var e=rows[n];var s=library.Sources.Single(p=>p.Sprite.name==e.name);s.Head=V(e.old.head);s.Cut=e.old.cut;s.Neck=V(e.old.neck);visuals.HeadLandmarks[indexes[n]]=oldHeads[n];}
                if(EditorJsonUtility.ToJson(library,true)!=before||EditorJsonUtility.ToJson(visuals,true)!=beforeVisual)throw new InvalidOperationException("Unrelated serialized data changed");
                for(int n=0;n<rows.Length;n++){var e=rows[n];var s=library.Sources.Single(p=>p.Sprite.name==e.name);s.Head=V(e.next.head);s.Cut=e.next.cut;s.Neck=V(e.next.neck);visuals.HeadLandmarks[indexes[n]]=V(e.next.head);}
                library.InvalidateLookup();EditorUtility.SetDirty(library);EditorUtility.SetDirty(visuals);AssetDatabase.SaveAssetIfDirty(library);AssetDatabase.SaveAssetIfDirty(visuals);
                File.WriteAllText(folder+"/appearance-after.json",after);File.WriteAllText(folder+"/visuals-after.json",afterVisual);result.sources=result.visualLandmarks=2;result.success=true;result.message="Only two head/cut/neck registrations and two visual landmarks changed. All704 hand coordinates,32 bindings and remaining serialized data preserved by exact reverse reconstruction.";
            }catch(Exception e){result.message=e.ToString();Debug.LogException(e);}File.WriteAllText(folder+"/result.json",JsonUtility.ToJson(result,true));
        }
    }
}
