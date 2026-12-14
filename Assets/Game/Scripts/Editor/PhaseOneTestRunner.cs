using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Edrath.Editor
{
    public static partial class PhaseOneEditorTasks
    {
        private static TestRunnerApi testApi;
        private static void RegisterTestCallbacks()
        {
            testApi = ScriptableObject.CreateInstance<TestRunnerApi>();
            testApi.hideFlags = HideFlags.HideAndDontSave;
            testApi.RegisterCallbacks(new TestCallbacks());
        }

        private static void StartTests(bool playMode, string runId)
        {
            if (!string.IsNullOrEmpty(SessionState.GetString("Edrath.Phase1.TestRun", "")))
                throw new InvalidOperationException("A Phase 1 test run is already active.");
            SessionState.SetString("Edrath.Phase1.TestRun", runId);
            SessionState.SetString("Edrath.Phase1.TestCommand", playMode ? "play-tests" : "edit-tests");
            SessionState.SetBool("Edrath.Phase1.RunInBackground", PlayerSettings.runInBackground);
            SessionState.SetString("Edrath.Phase1.PlayStart", EditorSceneManager.playModeStartScene == null ? "" : AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = null;
            testApi.Execute(new ExecutionSettings(new Filter {
                testMode = playMode ? TestMode.PlayMode : TestMode.EditMode,
                assemblyNames = new[] {playMode ? "Edrath.PlayModeTests" : "Edrath.EditModeTests"}
            }));
        }

        [MenuItem("Tools/El Ultimo Mandato/Fase 1/Verificar EditMode")]
        private static void EditTestsMenu() => StartTests(false, "manual-edit-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmss"));
        [MenuItem("Tools/El Ultimo Mandato/Fase 1/Verificar PlayMode")]
        private static void PlayTestsMenu() => StartTests(true, "manual-play-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmss"));

        private sealed class TestCallbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor test) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
            public void RunFinished(ITestResultAdaptor result)
            {
                string runId = SessionState.GetString("Edrath.Phase1.TestRun", "");
                if (string.IsNullOrEmpty(runId)) return;
                string command = SessionState.GetString("Edrath.Phase1.TestCommand", "");
                Directory.CreateDirectory("Docs/Verification/Phase1");
                TestRunnerApi.SaveResultToFile(result, Path.GetFullPath("Docs/Verification/Phase1/" + runId + ".xml"));
                PlayerSettings.runInBackground = SessionState.GetBool("Edrath.Phase1.RunInBackground", false);
                string start = SessionState.GetString("Edrath.Phase1.PlayStart", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(start) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(start);
                SessionState.EraseString("Edrath.Phase1.TestRun");
                bool success = result.PassCount > 0 && result.FailCount == 0 && result.InconclusiveCount == 0 && result.SkipCount == 0;
                WriteResult(command, runId, success,
                    "passed=" + result.PassCount + " failed=" + result.FailCount + " skipped=" + result.SkipCount + " inconclusive=" + result.InconclusiveCount);
            }
        }
    }
}
