using System;
using System.IO;
using System.Reflection;
using Edrath.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Enemies.Editor
{
    [InitializeOnLoad] public static partial class PhaseFourEditorTasks
    {
        private const string Inbox="Temp/EdrathPhase4Request.json",Evidence="Docs/Phase4/Evidence",PreviousRun="animation-redesign-axe05-play-20261109-01",OldKey="Edrath.Billboard.Run";
        [Serializable] private sealed class Request { public string command,runId; }
        [Serializable] private sealed class Result
        {
            public string utc,runId,command,unityVersion,scene,message,trackedPreviousRun,previousGuid;
            public bool success,playing,compiling,testFrameworkActive,previousJobRunning,candidateEnabled,previousBackground,background;
            public int editorProcess;
        }
        static PhaseFourEditorTasks(){if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.update+=Poll;}
        private static bool FrameworkState(string method,params object[] args)
        {
            var m=typeof(TestRunnerApi).GetMethod(method,BindingFlags.Static|BindingFlags.NonPublic);
            if(m==null)throw new InvalidOperationException("Installed Test Framework diagnostic API unavailable: "+method);
            return (bool)m.Invoke(null,args);
        }
        private static void Poll()
        {
            if(!File.Exists(Inbox)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            Request request;try{request=JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));}catch(IOException){return;}
            if(request==null||string.IsNullOrEmpty(request.runId)||request.runId.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return;
            Directory.CreateDirectory(Evidence);string resultPath=Evidence+"/"+request.runId+".json";
            if(File.Exists(resultPath))throw new IOException("Unique Phase4 run id required.");
            File.Move(Inbox,"Temp/EdrathPhase4Request_"+request.runId+".json");
            var result=new Result{utc=DateTime.UtcNow.ToString("O"),runId=request.runId,command=request.command,unityVersion=Application.unityVersion,scene=SceneManager.GetActiveScene().path,editorProcess=System.Diagnostics.Process.GetCurrentProcess().Id,playing=EditorApplication.isPlaying,compiling=EditorApplication.isCompiling};
            try
            {
                result.testFrameworkActive=FrameworkState("IsRunActive");result.trackedPreviousRun=SessionState.GetString(OldKey,"");result.previousGuid=SessionState.GetString(OldKey+".Guid","");
                result.previousJobRunning=result.previousGuid.Length>0&&FrameworkState("IsRunning",result.previousGuid);
                var library=Resources.Load<WeaponPresentationLibrary>("WeaponPresentationLibrary");if(library!=null)foreach(var bundle in library.Bundles)result.candidateEnabled|=bundle.EnabledForPrototype;
                result.previousBackground=SessionState.GetBool(OldKey+".Background",false);result.background=PlayerSettings.runInBackground;
                switch(request.command)
                {
                    case "coordination-configure":EnemyCoordinationTasks.Configure();break;
                    case "coordination-edit-tests":CombatBalanceTasks.Tests("edit",request.runId);break;
                    case "coordination-tests":CombatBalanceTasks.Tests("coordination",request.runId);break;
                    case "coordination-regression":CombatBalanceTasks.Tests("regression",request.runId);break;
                    case "coordination-build":CombatDemoBuild.WindowsWithId(request.runId);break;
                    case "balance-configure":CombatBalanceTasks.Configure();break;
                    case "balance-edit-tests":CombatBalanceTasks.Tests("edit",request.runId);break;
                    case "balance-focused-tests":CombatBalanceTasks.Tests("focused",request.runId);break;
                    case "balance-regression":CombatBalanceTasks.Tests("regression",request.runId);break;
                    case "balance-build":CombatDemoBuild.WindowsWithId(request.runId);break;
                    case "attack-focused-tests":AdvancedAttackTasks.Tests(true,request.runId,true);break;
                    case "attack-build":CombatDemoBuild.WindowsWithId(request.runId);break;
                    case "attack-configure":AdvancedAttackTasks.Configure();break;
                    case "attack-edit-tests":AdvancedAttackTasks.Tests(false,request.runId);break;
                    case "attack-play-tests":AdvancedAttackTasks.Tests(true,request.runId);break;
                    case "visual-build":CombatDemoBuild.WindowsWithId(request.runId);break;
                    case "visual-setup":EnemyVisualTasks.Setup();break;
                    case "visual-tests":EnemyVisualTasks.Tests(false,request.runId);break;
                    case "visual-regression":EnemyVisualTasks.Tests(true,request.runId);break;
                    case "status":result.message="Read-only live Editor and installed Test Framework audit.";break;
                    case "recover-canceled-tracker":
                        if(EditorApplication.isPlayingOrWillChangePlaymode||result.testFrameworkActive||result.previousJobRunning||result.trackedPreviousRun!=PreviousRun||result.candidateEnabled)throw new InvalidOperationException("Only the stopped, inactive, known canceled animation run with disabled candidate can be retired.");
                        string cancellation=File.ReadAllText("Docs/Verification/Phase2Billboard/runs/animation-redesign-user-stop-20261109-01.json");
                        if(!cancellation.Contains("Cancellation requested for "+PreviousRun))throw new InvalidDataException("The user's accepted cancellation evidence is missing.");
                        string settings="ProjectSettings/ProjectSettings.asset";File.Copy(settings,Evidence+"/"+request.runId+"-settings-before.asset",false);
                        PlayerSettings.runInBackground=result.previousBackground;
                        string priorScene=SessionState.GetString(OldKey+".StartScene","");EditorSceneManager.playModeStartScene=priorScene.Length==0?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(priorScene);
                        SessionState.EraseString(OldKey);SessionState.EraseString(OldKey+".Guid");
                        result.message="Retired only the proven inactive canceled run tracker; no JSON/XML final exists, so prior run remains incomplete/unapproved. Previous run-in-background/start-scene restored. No animation or scene saved.";break;
                    default:throw new ArgumentException("Unknown or not yet implemented Phase4 command.");
                }
                result.success=true;
            }
            catch(Exception e){result.message=e.ToString();Debug.LogException(e);}
            File.WriteAllText(resultPath,JsonUtility.ToJson(result,true));
        }
    }
}
