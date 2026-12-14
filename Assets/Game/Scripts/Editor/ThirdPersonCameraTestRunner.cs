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
        private static TestRunnerApi cameraTestApi;
        [MenuItem("Tools/El Ultimo Mandato/Camara/Verificar EditMode")]
        private static void CameraEditMenu() => StartCameraTests(false,"camera-edit-manual-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmss"));
        [MenuItem("Tools/El Ultimo Mandato/Camara/Verificar PlayMode")]
        private static void CameraPlayMenu() => StartCameraTests(true,"camera-play-manual-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmss"));
        [InitializeOnLoadMethod] private static void RegisterCameraTests()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess()) return;
            cameraTestApi = ScriptableObject.CreateInstance<TestRunnerApi>();
            cameraTestApi.hideFlags = HideFlags.HideAndDontSave;
            cameraTestApi.RegisterCallbacks(new CameraTestCallbacks());
        }
        private static void StartCameraTests(bool playMode, string id, string directory="Docs/Verification/ThirdPersonCamera")
        {
            if (!string.IsNullOrEmpty(SessionState.GetString("Edrath.Camera.Tests", ""))) throw new InvalidOperationException("Camera tests already running.");
            Directory.CreateDirectory(directory);
            if (File.Exists(directory+"/"+id+".xml")) throw new IOException("Use a fresh test run id.");
            SessionState.SetString("Edrath.Camera.Tests",id);
            SessionState.SetString("Edrath.Camera.TestDirectory",directory);
            SessionState.SetBool("Edrath.Camera.Background",PlayerSettings.runInBackground);
            SessionState.SetString("Edrath.Camera.PlayStart",EditorSceneManager.playModeStartScene==null?"":AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene=null;
            var gameViewType=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            if(playMode && gameViewType!=null) EditorWindow.GetWindow(gameViewType).Focus();
            cameraTestApi.Execute(new ExecutionSettings(new Filter {
                testMode=playMode?TestMode.PlayMode:TestMode.EditMode,
                assemblyNames=new[]{playMode?"Edrath.PlayModeTests":"Edrath.EditModeTests"} }));
        }
        private sealed class CameraTestCallbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor test) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
            public void RunFinished(ITestResultAdaptor result)
            {
                string id=SessionState.GetString("Edrath.Camera.Tests",""); if(string.IsNullOrEmpty(id))return;
                string directory=SessionState.GetString("Edrath.Camera.TestDirectory","Docs/Verification/ThirdPersonCamera");
                Directory.CreateDirectory(directory);
                TestRunnerApi.SaveResultToFile(result,Path.GetFullPath(directory+"/"+id+".xml"));
                PlayerSettings.runInBackground=SessionState.GetBool("Edrath.Camera.Background",false);
                string start=SessionState.GetString("Edrath.Camera.PlayStart","");
                EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(start)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(start);
                SessionState.EraseString("Edrath.Camera.Tests");
                File.WriteAllText(directory+"/"+id+"-verdict.json",JsonUtility.ToJson(new CameraVerdict {
                    runId=id,passed=result.PassCount,failed=result.FailCount,skipped=result.SkipCount,inconclusive=result.InconclusiveCount,
                    success=result.PassCount>0&&result.FailCount==0&&result.SkipCount==0&&result.InconclusiveCount==0,
                    utc=DateTime.UtcNow.ToString("O")},true));
            }
        }
        [Serializable] private sealed class CameraVerdict { public string runId,utc; public int passed,failed,skipped,inconclusive; public bool success; }
    }
}
