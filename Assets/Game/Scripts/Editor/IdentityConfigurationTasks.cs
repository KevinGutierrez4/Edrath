using System;
using System.IO;
using System.Linq;
using Edrath.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    [InitializeOnLoad] public static class IdentityConfigurationTasks
    {
        private const string Inbox="Temp/EdrathIdentityRequest.json";
        [Serializable] private sealed class Request { public string command,runId; }
        [Serializable] private sealed class Result
        {
            public string utc,runId,command,unityVersion,before,after,company,applicationPath,stablePath,message;
            public int processId; public bool success;
        }
        static IdentityConfigurationTasks(){if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.update+=Poll;}
        private static void Poll()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Inbox))return;
            var r=JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));
            if(r==null||string.IsNullOrEmpty(r.runId)||r.runId.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return;
            string file="Docs/DevelopmentRoadmap/Evidence/"+r.runId+".json";
            if(File.Exists(file))throw new IOException("Fresh identity run required.");
            File.Move(Inbox,"Temp/EdrathIdentityRequest_"+r.runId+".json");
            var result=new Result{utc=DateTime.UtcNow.ToString("O"),runId=r.runId,command=r.command,unityVersion=Application.unityVersion,processId=System.Diagnostics.Process.GetCurrentProcess().Id,before=PlayerSettings.productName};
            try
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode||!string.IsNullOrEmpty(SessionState.GetString("Edrath.Billboard.Run","")))throw new InvalidOperationException("Wait for stopped Editor and completed tests.");
                if(r.command=="apply-official-title")
                {
                    if(Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Do not persist unrelated dirty scenes.");
                    if(PlayerSettings.productName!="EDRARH"&&PlayerSettings.productName!=GameIdentity.Title)throw new InvalidOperationException("Unexpected product identity; do not overwrite another decision.");
                    PlayerSettings.productName=GameIdentity.Title;AssetDatabase.SaveAssets();
                }
                else if(r.command!="audit")throw new InvalidOperationException("Unknown identity command.");
                result.after=PlayerSettings.productName;result.company=PlayerSettings.companyName;
                result.applicationPath=Application.persistentDataPath;result.stablePath=GameIdentity.PersistentRoot;
                result.success=true;result.message="Storage paths only resolved; no user save or scene written.";
            }
            catch(Exception e){result.success=false;result.message=e.ToString();}
            Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file,JsonUtility.ToJson(result,true));
        }
    }
}
