using System;
using System.IO;
using Edrath.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    // Narrow, local task inbox. It never accepts arbitrary code or network requests.
    [InitializeOnLoad]
    public static partial class PhaseOneEditorTasks
    {
        private const string RequestPath = "Temp/EdrathPhase1Request.json";
        private static double nextPoll;

        [Serializable] private sealed class Request { public string command; public string runId; }
        [Serializable] private sealed class Result
        {
            public string command, runId, unityVersion, logPath, message;
            public bool success;
            public string utc;
            public string buildTarget, playModeStartScene;
            public bool isPlaying, isCompiling;
        }

        static PhaseOneEditorTasks()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess()) return;
            EditorApplication.update += Poll;
            RegisterTestCallbacks();
        }

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(RequestPath)) return;
            if (!string.IsNullOrEmpty(SessionState.GetString("Edrath.Phase1.TestRun", ""))) return;
            Request request;
            try
            {
                request = JsonUtility.FromJson<Request>(File.ReadAllText(RequestPath));
                if (request == null || string.IsNullOrEmpty(request.runId) ||
                    request.runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new InvalidDataException("Invalid task request.");
                File.Move(RequestPath, "Temp/EdrathPhase1Request_" + request.runId + ".json");
            }
            catch (Exception error) { Debug.LogException(error); return; }
            Run(request.command, request.runId);
        }

        private static void Run(string command, string runId)
        {
            try
            {
                switch (command)
                {
                    case "status": break;
                    case "scenes": CreateScenes(); break;
                    case "camera": ConfigureCamera(); break;
                    case "input": ConfigureInput(); break;
                    case "flow": ConfigureFlow(); break;
                    case "save": ConfigureSave(); break;
                    case "edit-tests": StartTests(false, runId); return;
                    case "play-tests": StartTests(true, runId); return;
                    case "refresh": AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate); break;
                    default: throw new InvalidOperationException("Unknown Phase 1 task: " + command);
                }
                WriteResult(command, runId, true, "Completed");
            }
            catch (Exception error)
            {
                WriteResult(command, runId, false, error.ToString());
                Debug.LogException(error);
            }
        }

        private static void WriteResult(string command, string runId, bool success, string message)
        {
            Directory.CreateDirectory("Docs/Verification/Phase1");
            var result = new Result {command=command, runId=runId, success=success, message=message,
                unityVersion=Application.unityVersion, logPath=Application.consoleLogPath,
                utc=DateTime.UtcNow.ToString("O"), buildTarget=EditorUserBuildSettings.activeBuildTarget.ToString(),
                playModeStartScene=EditorSceneManager.playModeStartScene == null ? "" : AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
                isPlaying=EditorApplication.isPlaying, isCompiling=EditorApplication.isCompiling};
            File.WriteAllText("Docs/Verification/Phase1/" + runId + ".json", JsonUtility.ToJson(result, true));
            Debug.Log("[EDRATH-PHASE1] " + command + " success=" + success + " run=" + runId);
        }

        private static void CreateScenes()
        {
            var original = SceneManager.GetActiveScene();
            foreach (string path in new[] {PhaseOneScenes.Boot, PhaseOneScenes.MainMenu, PhaseOneScenes.PrototypeRoom})
            {
                if (File.Exists(path)) throw new IOException("Refusing to overwrite existing scene: " + path);
            }
            try
            {
                CreateEmpty(PhaseOneScenes.Boot, "Services");
                CreateEmpty(PhaseOneScenes.MainMenu, "MainMenu");
                CreateEmpty(PhaseOneScenes.PrototypeRoom, "PrototypeRoom");
            }
            finally { if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
            AssetDatabase.SaveAssets();
        }

        private static void CreateEmpty(string path, string rootName)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            new GameObject(rootName);
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Scene save failed: " + path);
            if (!EditorSceneManager.CloseScene(scene, true)) throw new IOException("Scene close failed: " + path);
        }
    }
}
