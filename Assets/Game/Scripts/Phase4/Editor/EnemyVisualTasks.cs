using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Edrath.Enemies.Editor
{
    [InitializeOnLoad] public static class EnemyVisualTasks
    {
        private const string Key="Edrath.EnemyVisuals.Run",Output="Docs/Phase4/Evidence/EnemyVisuals";
        private static readonly TestRunnerApi Api;
        static EnemyVisualTasks(){Api=ScriptableObject.CreateInstance<TestRunnerApi>();Api.hideFlags=HideFlags.HideAndDontSave;Api.RegisterCallbacks(new Callbacks());}
        public static void Setup()
        {
            const string path="Assets/Game/Resources/EnemyVisualLibrary.asset";
            if(File.Exists(path))throw new IOException("Inspect the existing visual library instead of overwriting it.");
            var library=ScriptableObject.CreateInstance<EnemyVisualLibrary>();
            library.Styles=Enum.GetValues(typeof(EnemyRole)).Cast<EnemyRole>().Select(EnemyVisualLibrary.Default).ToArray();
            library.Validate();AssetDatabase.CreateAsset(library,path);AssetDatabase.SaveAssets();Directory.CreateDirectory(Output);
            var persisted=AssetDatabase.LoadAssetAtPath<EnemyVisualLibrary>(path);persisted.Validate();
            Debug.Log("[ENEMY-VISUALS] Eight presentation styles persisted. Existing sprites, profiles, scene and simulation retained.");
        }
        public static void Tests(bool regression,string id)
        {
            if(SessionState.GetString(Key,"").Length>0)throw new InvalidOperationException("Visual test run already active.");
            Directory.CreateDirectory(Output);if(File.Exists(Output+"/"+id+".xml"))throw new IOException("Fresh run id required.");
            SessionState.SetString(Key,id);
            EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
            Api.Execute(new ExecutionSettings(new Filter{testMode=TestMode.PlayMode,
                groupNames=regression?new[]{"^Edrath.Enemies.Tests.","^Edrath.Tests.WeaponCollisionJourneyTests","^Edrath.Tests.WeaponInputJourneyTests","^Edrath.Tests.PhaseOneJourneyTests"}:new[]{"^Edrath.Enemies.Tests.EnemyVisualJourneyTests"}}));
        }
        private sealed class Callbacks:ICallbacks
        {
            public void RunStarted(ITestAdaptor t){}public void TestStarted(ITestAdaptor t){}public void TestFinished(ITestResultAdaptor r){}
            public void RunFinished(ITestResultAdaptor result)
            {
                string id=SessionState.GetString(Key,"");if(id.Length==0)return;
                TestRunnerApi.SaveResultToFile(result,Path.GetFullPath(Output+"/"+id+".xml"));SessionState.EraseString(Key);
                Debug.Log("[ENEMY-VISUALS] "+id+" passed="+result.PassCount+" failed="+result.FailCount);
            }
        }
    }
}
