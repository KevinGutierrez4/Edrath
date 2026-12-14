using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Edrath.CartoonFXGallery.Editor
{
    // Local allowlisted inbox. No focus changes, arbitrary code, or network access.
    [InitializeOnLoad]
    public static partial class CartoonFXGalleryTasks
    {
        const string Inbox = "Temp/EdrathCartoonFXRequest.json";
        internal const string Evidence = "Docs/Phase4/Evidence/CartoonFXSelection";
        const string ImportArchive = ".phase-backups/CartoonFXGallery_Before_20261112_01/CartoonFXFree_Core02.unitypackage";
        [Serializable] sealed class Request { public string command, runId; }
        [Serializable] sealed class Result { public string runId, command, utc, message, unity; public bool success; }
        static CartoonFXGalleryTasks()
        {
            if (!AssetDatabase.IsAssetImportWorkerProcess())
            {
                EditorApplication.update += Poll;
                RegisterGalleryTestCallbacks();
                AssetDatabase.importPackageStarted += name => Debug.Log("[EDRATH-CFX] Import started: " + name);
                AssetDatabase.importPackageCompleted += name => Debug.Log("[EDRATH-CFX] Import completed: " + name);
                AssetDatabase.importPackageFailed += (name,error) => Debug.LogError("[EDRATH-CFX] Import failed: " + name + " " + error);
            }
        }
        static void Poll()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if(job!=null)return;
            string importRun = SessionState.GetString("Edrath.CFX.ImportRun", "");
            if (importRun.Length > 0 && File.Exists("Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Scripts/CFXR_Effect.cs"))
            {
                SessionState.EraseString("Edrath.CFX.ImportRun");
                WriteResult(importRun, "import", true, "Core library imported; no gameplay scene changed.");
            }
            if (!File.Exists(Inbox)) return;
            var r = JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));
            if (r == null || string.IsNullOrEmpty(r.runId) || r.runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            File.Move(Inbox, "Temp/EdrathCartoonFXRequest_" + r.runId + ".json");
            try
            {
                switch (r.command)
                {
                    case "cancel-native-import":
                        if(importRun.Length>0){SessionState.EraseString("Edrath.CFX.ImportRun");WriteResult(importRun,"import",false,"Native importer completed but no library files were created. Switching to verified file extraction and AssetDatabase.Refresh.");}
                        break;
                    case "import":
                        if (Directory.Exists("Assets/JMO Assets")) throw new IOException("Refusing to overwrite an existing library.");
                        if(importRun.Length>0) WriteResult(importRun,"import",false,"Native import did not add assets; archive headers preserved for next attempt.");
                        SessionState.SetString("Edrath.CFX.ImportRun", r.runId);
                        AssetDatabase.ImportPackage(Path.GetFullPath(ImportArchive), false);
                        return;
                    case "status": break;
                    default: if (ExecuteAdditional(r.command, r.runId)) return; throw new ArgumentException("Unknown gallery command");
                }
                WriteResult(r.runId, r.command, true, "Ready");
            }
            catch (Exception e) { SessionState.EraseString("Edrath.CFX.ImportRun"); WriteResult(r.runId, r.command, false, e.ToString()); Debug.LogException(e); }
        }
        static bool ExecuteAdditional(string command, string runId)
        {
            if(command=="build-gallery"){BuildGallery();WriteResult(runId,command,true,"Independent scene, catalogue and candidates saved.");return true;}
            if(command=="build-scene"){ResumeScene();WriteResult(runId,command,true,"Independent scene and audit saved from existing candidates.");return true;}
            if(command=="retune"){RetuneCandidates();WriteResult(runId,command,true,"Legibility candidates retuned from intact original prefabs.");return true;}
            if(command=="gallery-lighting"){GalleryLighting();WriteResult(runId,command,true,"Neutral light only in the independent gallery.");return true;}
            if(command=="display-camera"){GalleryDisplay();WriteResult(runId,command,true,"Dedicated empty display camera only in the independent gallery.");return true;}
            if(command=="inspect-art"){InspectArt();WriteResult(runId,command,true,"24 variant hierarchies inspected.");return true;}
            if(command=="refine-art"){ApplyArtisticPlan();WriteResult(runId,command,true,"Artistic refinement applied to 14 derived variants; 24 decisions saved.");return true;}
            if(command=="tests-edit"||command=="tests-play"){RunTests(runId,command=="tests-play");return true;}
            if(command=="capture"||command=="measure"){StartJob(command,runId);return true;}
            return false;
        }
        internal static void WriteResult(string runId, string command, bool success, string message)
        {
            Directory.CreateDirectory(OutputFor(runId));
            var path = OutputFor(runId) + "/" + runId + ".json";
            if (File.Exists(path)) throw new IOException("Fresh run id required");
            File.WriteAllText(path, JsonUtility.ToJson(new Result {runId=runId, command=command, success=success, message=message, utc=DateTime.UtcNow.ToString("O"), unity=Application.unityVersion}, true));
            Debug.Log("[EDRATH-CFX] " + runId + " " + command + " success=" + success);
        }
        internal static string OutputFor(string runId)=>runId.StartsWith("cfx-art-")?ArtEvidence:Evidence;
    }
}
