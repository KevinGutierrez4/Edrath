using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Edrath.Enemies.Editor
{
    [InitializeOnLoad] public static class CombatFxEditorTasks
    {
        public const string Evidence="Docs/Phase4/Evidence/CartoonFXCombatIntegration";
        const string Inbox="Temp/EdrathCombatFxRequest.json",Key="Edrath.CombatFX.Tests";
        static TestRunnerApi api;
        static bool scriptedLane;
        [Serializable] class Request{public string command,runId;}
        [Serializable] class Result{public string runId,command,utc,message;public bool success;}
        [Serializable] class Approval{public Approved[] effects;}
        [Serializable] class Approved{public string id,title;public float duration;public FileHash[] files;}
        [Serializable] class FileHash{public string path,sha256;}
        [Serializable] class SettingsPlan{public string expectedSha256;}
        static string Digest(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
        static CombatFxEditorTasks(){if(AssetDatabase.IsAssetImportWorkerProcess())return;scriptedLane=Application.isBatchMode&&Environment.GetCommandLineArgs().Contains("-edrath-cfx-lane");api=ScriptableObject.CreateInstance<TestRunnerApi>();api.hideFlags=HideFlags.HideAndDontSave;api.RegisterCallbacks(new Callbacks());EditorApplication.update+=Poll;if(scriptedLane)UnityEngine.SceneManagement.SceneManager.sceneLoaded+=LoadedForScriptedLane;}
        static void LoadedForScriptedLane(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            // Isolated scripted combat tests own virtual input. Preserve the real camera rig,
            // and suspend only its OS-focus/input adapter without claiming physical focus QA.
            var arena=UnityEngine.Object.FindAnyObjectByType<ArenaDirector>();if(arena?.Binding?.OrbitControl!=null)arena.Binding.OrbitControl.enabled=false;
        }
        static void Write(string id,string command,bool success,string message)
        {Directory.CreateDirectory(Evidence);File.WriteAllText(Evidence+"/"+id+".json",JsonUtility.ToJson(new Result{runId=id,command=command,success=success,message=message,utc=DateTime.UtcNow.ToString("O")},true));}
        static void Poll()
        {
            if(scriptedLane&&EditorApplication.isPlaying)
            {
                // Binding creates this adapter in Start, after sceneLoaded. Keep checking
                // readiness instead of relying on an early callback or a fixed sleep.
                var arena=UnityEngine.Object.FindAnyObjectByType<ArenaDirector>();
                if(arena?.Binding?.OrbitControl!=null&&arena.Binding.OrbitControl.enabled)arena.Binding.OrbitControl.enabled=false;
            }
            if(SessionState.GetString(Key,"").Length>0&&EditorApplication.isPlaying)
            {
                // Advance an unfocused Editor without activating Game View or fabricating OS focus.
                Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();
                if(EditorApplication.isPaused)EditorApplication.isPaused=false;
            }
            if(!File.Exists(Inbox)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            var r=JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));if(r==null||!System.Text.RegularExpressions.Regex.IsMatch(r.runId??"","^[a-z0-9-]+$"))return;
            if(File.Exists(Evidence+"/"+r.runId+".json"))return;
            File.Move(Inbox,"Temp/EdrathCombatFxRequest_"+r.runId+".json");
            try
            {
                if(r.command=="status"){Write(r.runId,r.command,!EditorUtility.scriptCompilationFailed,"playing="+EditorApplication.isPlaying+"; paused="+EditorApplication.isPaused+"; frame="+Time.frameCount+"; timeScale="+Time.timeScale+"; compilationFailed="+EditorUtility.scriptCompilationFailed);return;}
                if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stopped Editor required.");
                if(r.command=="restore-background")
                {
                    const string path="ProjectSettings/ProjectSettings.asset";
                    var plan=JsonUtility.FromJson<SettingsPlan>(File.ReadAllText(Evidence+"/SettingsRestorePlan.json"));
                    byte[] before=File.ReadAllBytes(path);string text=System.Text.Encoding.UTF8.GetString(before);
                    byte[] proposed=new System.Text.UTF8Encoding(false).GetBytes(text.Replace("  runInBackground: 1","  runInBackground: 0"));
                    if(Digest(proposed)!=plan.expectedSha256)throw new InvalidOperationException("Unexpected settings differences; preserve user changes.");
                    File.WriteAllBytes(Evidence+"/"+r.runId+"-before.asset",before);PlayerSettings.runInBackground=false;
                    foreach(var settings in Resources.FindObjectsOfTypeAll<PlayerSettings>())EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
                    if(PlayerSettings.runInBackground||Digest(File.ReadAllBytes(path))!=plan.expectedSha256)throw new InvalidOperationException("Settings not restored exactly.");
                }
                else if(r.command=="recover")
                {
                    var method=typeof(TestRunnerApi).GetMethod("IsRunActive",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
                    if(method==null||(bool)method.Invoke(null,null))throw new InvalidOperationException("Test Framework must confirm inactive before retiring our incomplete run.");
                    string old=SessionState.GetString(Key,"");if(old.Length==0)throw new InvalidOperationException("No own run to retire.");
                    Write(old,"tests",false,"Stopped after frozen frame 2; no final XML and no passed test claim. Frame probes and stop evidence preserved.");
                    SessionState.EraseString(Key);PlayerSettings.runInBackground=SessionState.GetBool(Key+".Background",false);
                }
                else if(r.command=="configure")Configure();
                else if(r.command=="build")
                {
                    CombatDemoBuild.WindowsWithId(r.runId);
                    string report="Docs/Phase4/Evidence/AdvancedAI/"+r.runId+".json";
                    File.Copy(report,Evidence+"/"+r.runId+"-build.json");
                }
                else if(r.command=="edit"||r.command=="play"||r.command=="regression")
                {
                    if(SessionState.GetString(Key,"").Length>0)throw new InvalidOperationException("Test run already active.");
                    SessionState.SetString(Key,r.runId);SessionState.SetBool(Key+".Paused",EditorApplication.isPaused);EditorApplication.isPaused=false;SessionState.SetBool(Key+".Background",PlayerSettings.runInBackground);PlayerSettings.runInBackground=true;
                    api.Execute(new ExecutionSettings(new Filter{testMode=r.command=="edit"?TestMode.EditMode:TestMode.PlayMode,groupNames=r.command=="play"?new[]{"^Edrath.Enemies.Tests.CombatFxJourneyTests"}:r.command=="edit"?new[]{"^Edrath.Enemies.Tests."}:new[]{"^Edrath.Enemies.Tests.","^Edrath.Tests.WeaponCollisionJourneyTests","^Edrath.Tests.WeaponInputJourneyTests","^Edrath.Tests.PhaseOneJourneyTests"}}));return;
                }
                else throw new ArgumentException("Unknown combat FX command.");
                Write(r.runId,r.command,true,"Completed.");
            }
            catch(Exception e){Write(r.runId,r.command,false,e.ToString());Debug.LogException(e);}
        }
        static void Configure()
        {
            const string path="Assets/Game/Resources/CombatFxApproved.asset";
            if(File.Exists(path))throw new IOException("Approval library already exists; preserve it.");
            var approval=JsonUtility.FromJson<Approval>(File.ReadAllText(Evidence+"/HumanArtisticApproval.json"));if(approval.effects.Length!=20)throw new InvalidDataException("Explicit approval of twenty required.");
            var data=ScriptableObject.CreateInstance<CombatFxLibrary>();data.ApprovalEvidence=Evidence+"/HumanArtisticApproval.json";
            data.Entries=approval.effects.Select(e=>
            {
                foreach(var f in e.files){using(var sha=SHA256.Create()){string actual=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(f.path))).Replace("-","").ToLowerInvariant();if(actual!=f.sha256)throw new InvalidDataException("Approved appearance changed: "+f.path);}}
                return new CombatFxLibrary.Entry{Id=e.id,Title=e.title,Prefab=AssetDatabase.LoadAssetAtPath<GameObject>(e.files[0].path),PrefabSha256=e.files[0].sha256,EmissionSeconds=e.duration};
            }).ToArray();data.Validate();AssetDatabase.CreateAsset(data,path);AssetDatabase.SaveAssetIfDirty(data);
            File.WriteAllText(Evidence+"/ApprovedRuntimeLibrary.json",JsonUtility.ToJson(data,true));
        }
        sealed class Callbacks:ICallbacks
        {
            public void RunStarted(ITestAdaptor t){}public void TestStarted(ITestAdaptor t){if(scriptedLane)Debug.Log("[CFX-LANE-TEST] "+t.FullName);}public void TestFinished(ITestResultAdaptor r){}
            public void RunFinished(ITestResultAdaptor result)
            {
                string id=SessionState.GetString(Key,"");if(id.Length==0)return;SessionState.EraseString(Key);
                TestRunnerApi.SaveResultToFile(result,Path.GetFullPath(Evidence+"/"+id+".xml"));PlayerSettings.runInBackground=SessionState.GetBool(Key+".Background",false);
                EditorApplication.isPaused=SessionState.GetBool(Key+".Paused",false);
                Write(id,"tests",result.FailCount==0&&result.PassCount>0&&result.SkipCount==0,"passed="+result.PassCount+" failed="+result.FailCount+" skipped="+result.SkipCount+" inconclusive="+result.InconclusiveCount);
            }
        }
    }
}
