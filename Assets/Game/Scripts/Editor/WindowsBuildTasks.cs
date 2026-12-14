using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    // Existing local Editor task mechanism; no external build dependency.
    [InitializeOnLoad]
    public static class WindowsBuildTasks
    {
        private const string Inbox = "Temp/EdrathWindowsBuildRequest.json";
        private const string Evidence = "Docs/Verification/WindowsBuilds";
        private static double nextPoll;
        [Serializable] private sealed class Request { public string command, runId; public bool development; }
        [Serializable] private sealed class Result
        {
            public string runId, command, utc, unityVersion, project, scene, output, message, duration;
            public string[] scenes;
            public int processId, errors, warnings;
            public long bytes;
            public bool success, playing, compiling, dirty, windowsSupported, sourceServiceSettingsRestored;
        }
        static WindowsBuildTasks()
        {
            if (!AssetDatabase.IsAssetImportWorkerProcess()) EditorApplication.update += Poll;
        }
        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            nextPoll = EditorApplication.timeSinceStartup + 1;
            if (!File.Exists(Inbox)) return;
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));
            if (request == null || string.IsNullOrEmpty(request.runId) || request.runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            Directory.CreateDirectory(Evidence);
            if (File.Exists(Evidence + "/" + request.runId + ".json")) throw new IOException("Use a new build id.");
            File.Move(Inbox, "Temp/EdrathWindowsBuildRequest_" + request.runId + ".json");
            var result = Snapshot(request);
            try
            {
                if (request.command == "status") result.success = true;
                else if(request.command == "restore-r1-build-settings")
                {
                    if(result.playing||result.dirty)throw new InvalidOperationException("R1 settings cleanup requires clean stopped Editor.");
                    const string settings="ProjectSettings/ProjectSettings.asset",original=".phase-backups/R1Before_20261108_01/ProjectSettings/ProjectSettings.asset";
                    string before=File.ReadAllText(original),current=File.ReadAllText(settings);
                    if(!before.Contains("  runInBackground: 0")||!before.Contains("  preloadedAssets: []"))throw new InvalidOperationException("Unexpected original R1 settings.");
                    if(current!=before&&current!=before.Replace("  runInBackground: 0","  runInBackground: 1"))throw new InvalidOperationException("Unexpected settings differences; preserving user changes.");
                    if(PlayerSettings.GetPreloadedAssets().Length!=0)throw new InvalidOperationException("Restore known build preloads first.");
                    File.WriteAllText(Evidence+"/"+request.runId+"-before.asset",current);
                    PlayerSettings.runInBackground=false;
                    foreach(var settingsObject in Resources.FindObjectsOfTypeAll<PlayerSettings>())EditorUtility.SetDirty(settingsObject);
                    AssetDatabase.SaveAssets();
                    if(PlayerSettings.runInBackground||!File.ReadAllBytes(settings).SequenceEqual(File.ReadAllBytes(original)))throw new InvalidOperationException("R1 original source settings not restored exactly.");
                    result.success=true;result.message="Original R1 runInBackground=false restored through Editor API; complete original ProjectSettings bytes checked. No other setting changed.";
                }
                else if (request.command == "build-windows")
                {
                    if (EditorUtility.scriptCompilationFailed) throw new InvalidOperationException("Compilation failed. Refusing to build a previous assembly.");
                    if (!string.IsNullOrEmpty(SessionState.GetString("Edrath.Billboard.Run", ""))) throw new InvalidOperationException("Wait for the active verification run before building.");
                    if (result.playing || result.dirty) throw new InvalidOperationException("The Editor must be stopped and the open scenes saved before building.");
                    if (!result.windowsSupported) throw new InvalidOperationException("Windows standalone support is not installed.");
                    result.output = Path.GetFullPath("Builds/Windows/" + request.runId + "/Edrath.exe");
                    if (Directory.Exists(Path.GetDirectoryName(result.output))) throw new IOException("Refusing to overwrite a previous build.");
                    result.scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
                    if (result.scenes.Length == 0 || result.scenes[0] != "Assets/Scenes/Boot.unity") throw new InvalidOperationException("Boot must be the first enabled build scene.");
                    File.WriteAllText(Evidence + "/" + request.runId + "-started.json", JsonUtility.ToJson(result, true));
                    Directory.CreateDirectory(Path.GetDirectoryName(result.output));
                    const string serviceSettings = "ProjectSettings/UnityConnectSettings.asset";
                    byte[] originalServices = File.ReadAllBytes(serviceSettings);
                    BuildReport report;
                    try
                    {
                        report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                            scenes = result.scenes, locationPathName = result.output, target = BuildTarget.StandaloneWindows64,
                            options = request.development ? BuildOptions.Development : BuildOptions.None
                        });
                    }
                    finally
                    {
                        byte[] generatedServices = File.ReadAllBytes(serviceSettings);
                        if (!originalServices.SequenceEqual(generatedServices))
                        {
                            File.WriteAllBytes(Evidence + "/" + request.runId + "-UnityConnect-build-generated.asset", generatedServices);
                            File.WriteAllBytes(serviceSettings, originalServices); result.sourceServiceSettingsRestored = true;
                        }
                    }
                    result.errors = (int)report.summary.totalErrors; result.warnings = (int)report.summary.totalWarnings;
                    result.bytes = (long)report.summary.totalSize; result.duration = report.summary.totalTime.ToString();
                    result.success = report.summary.result == BuildResult.Succeeded && File.Exists(result.output);
                    result.message = report.summary.result.ToString();
                    File.WriteAllLines(Evidence + "/" + request.runId + "-messages.txt", report.steps.SelectMany(step => step.messages).Select(message => message.type + ": " + message.content));
                }
                else throw new InvalidOperationException("Unknown Windows build task.");
            }
            catch (Exception exception) { result.success = false; result.message = exception.ToString(); Debug.LogException(exception); }
            result.utc = DateTime.UtcNow.ToString("O");
            File.WriteAllText(Evidence + "/" + request.runId + ".json", JsonUtility.ToJson(result, true));
        }
        private static Result Snapshot(Request request) => new Result {
            runId = request.runId, command = request.command, utc = DateTime.UtcNow.ToString("O"),
            unityVersion = Application.unityVersion, project = Path.GetFullPath("."),
            scene = SceneManager.GetActiveScene().path, playing = EditorApplication.isPlayingOrWillChangePlaymode,
            compiling = EditorApplication.isCompiling,
            dirty = Enumerable.Range(0, SceneManager.sceneCount).Any(index => SceneManager.GetSceneAt(index).isDirty),
            windowsSupported = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64),
            processId = System.Diagnostics.Process.GetCurrentProcess().Id
        };
    }
}
