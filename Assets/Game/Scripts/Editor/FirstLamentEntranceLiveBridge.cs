using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    // Local fixed-scope actions for this authorized task. No network, arbitrary eval or focus changes.
    [InitializeOnLoad]public static class FirstLamentEntranceLiveBridge
    {
        const string Doc="Docs/Phase9/FirstLamentEntranceImplementation_20261129_02",Queue="Temp/FirstLamentEntranceImplementationRequest.json",Key="Edrath.FirstLamentEntrance.Live";
        [Serializable]sealed class Request{public string id,action,filter;}
        [Serializable]sealed class Counts{public int passed,failed,skipped,inconclusive,total;public string result;}
        [Serializable]sealed class Result{public string id,action,utc,error,detail;public bool success,editorApiCompleted,playing;public int editorPid;public Counts counts;}
        static TestRunnerApi api;
        static FirstLamentEntranceLiveBridge()
        {
            // This bridge owns requests from an interactive Editor only. A CLI
            // test/build already has its own runner and must not consume queued
            // live requests or register a second test-result callback.
            if(Application.isBatchMode||AssetDatabase.IsAssetImportWorkerProcess())return;
            api=ScriptableObject.CreateInstance<TestRunnerApi>();api.hideFlags=HideFlags.HideAndDontSave;api.RegisterCallbacks(new Callbacks());
            EditorApplication.update+=Poll;
        }
        static string Folder(string id)=>Doc+"/Processes/"+id;
        static void Done(Result result)
        {result.utc=DateTime.UtcNow.ToString("O");result.editorPid=System.Diagnostics.Process.GetCurrentProcess().Id;Directory.CreateDirectory(Folder(result.id));File.WriteAllText(Folder(result.id)+"/LiveResult.json",JsonUtility.ToJson(result,true));}
        static void PreserveDirtyScenes()
        {for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Unsaved scene must be preserved: "+SceneManager.GetSceneAt(i).name);}
        static object Invoke(string type,string method,string id)
        {var target=Type.GetType("Edrath.StudioMap.Editor."+type+", Edrath.StudioMapIntegration.Editor",true);return target.GetMethod(method,BindingFlags.Public|BindingFlags.Static).Invoke(null,new object[]{id});}
        static void Poll()
        {
            if(!string.IsNullOrEmpty(SessionState.GetString(Key,""))&&EditorApplication.isPlaying){Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();}
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Queue))return;
            var q=JsonUtility.FromJson<Request>(File.ReadAllText(Queue));if(q==null||!System.Text.RegularExpressions.Regex.IsMatch(q.id??"","^[A-Za-z0-9_-]+$"))return;
            if(q.action!="probe"&&(EditorApplication.isPlayingOrWillChangePlaymode||!string.IsNullOrEmpty(SessionState.GetString(Key,""))))return;
            var consumed="Temp/FirstLamentEntranceImplementationConsumed-"+q.id+".json";if(File.Exists(consumed))return;File.Move(Queue,consumed);
            var result=new Result{id=q.id,action=q.action,playing=EditorApplication.isPlaying};
            try
            {
                if(Application.unityVersion!="6000.5.5f1")throw new IOException("Preserve Unity version");
                if(q.action=="probe")result.detail=string.Join(";",Enumerable.Range(0,SceneManager.sceneCount).Select(i=>SceneManager.GetSceneAt(i).name+":dirty="+SceneManager.GetSceneAt(i).isDirty));
                else
                {
                    PreserveDirtyScenes();
                    if(q.action=="attach")result.detail=(string)Invoke("FirstLamentArchitectureAuthor","AttachEntranceInEditor",q.id);
                    else if(q.action=="inspect")result.detail=(string)Invoke("FirstLamentArchitectureAuthor","InspectEntranceInEditor",q.id);
                    else if(q.action=="refine")result.detail=(string)Invoke("FirstLamentArchitectureAuthor","RefineEntranceInEditor",q.id);
                    else if(q.action=="vista")result.detail=(string)Invoke("FirstLamentArchitectureAuthor","FinishEntranceVistaInEditor",q.id);
                    else if(q.action=="back")result.detail=(string)Invoke("FirstLamentArchitectureAuthor","CloseEntranceRearInEditor",q.id);
                    else if(q.action=="outside-inspect")result.detail=(string)Invoke("FirstLamentArchitectureAuthor","InspectExteriorInEditor",q.id);
                    else if(q.action=="outside")result.detail=(string)Invoke("FirstLamentArchitectureAuthor","CreateExteriorInEditor",q.id);
                    else if(q.action=="outside-dress")result.detail=(string)Invoke("FirstLamentArchitectureAuthor","DressExteriorInEditor",q.id);
                    else if(q.action=="outside-natural")result.detail=(string)Invoke("FirstLamentArchitectureAuthor","NaturalizeExteriorInEditor",q.id);
                    else if(q.action=="outside-build")Invoke("StudioMapIntegrationAuthor","BuildFirstLamentExterior",q.id);
                    else if(q.action=="build")Invoke("StudioMapIntegrationAuthor","BuildFirstLamentEntrance",q.id);
                    else if(q.action=="edit"||q.action=="play")
                    {
                        if(File.Exists(Folder(q.id)+"/results.xml"))throw new IOException("Fresh tests required");
                        Directory.CreateDirectory(Folder(q.id));SessionState.SetString(Key,q.id);SessionState.SetString(Key+".action",q.action);
                        SessionState.SetString(Key+".startScene",EditorSceneManager.playModeStartScene==null?"":AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));EditorSceneManager.playModeStartScene=null;
                        var filter=new Filter{testMode=q.action=="play"?TestMode.PlayMode:TestMode.EditMode,groupNames=q.filter.Split(';').Select(p=>"^"+System.Text.RegularExpressions.Regex.Escape(p)+"(?:\\.|$)").ToArray()};
                        api.Execute(new ExecutionSettings(filter));return;
                    }
                    else throw new ArgumentException("Unknown scoped action: "+q.action);
                }
                result.success=true;result.editorApiCompleted=true;
            }
            catch(Exception e){result.error=e.ToString();}
            Done(result);
        }
        sealed class Callbacks:ICallbacks
        {
            public void RunStarted(ITestAdaptor test){}
            public void TestStarted(ITestAdaptor test){}
            public void TestFinished(ITestResultAdaptor result){}
            public void RunFinished(ITestResultAdaptor result)
            {
                string id=SessionState.GetString(Key,"");if(string.IsNullOrEmpty(id))return;
                var action=SessionState.GetString(Key+".action","");Directory.CreateDirectory(Folder(id));TestRunnerApi.SaveResultToFile(result,Path.GetFullPath(Folder(id)+"/results.xml"));
                var start=SessionState.GetString(Key+".startScene","");EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(start)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(start);
                SessionState.EraseString(Key);
                var c=new Counts{passed=result.PassCount,failed=result.FailCount,skipped=result.SkipCount,inconclusive=result.InconclusiveCount,result=result.ResultState};c.total=c.passed+c.failed+c.skipped+c.inconclusive;
                Done(new Result{id=id,action=action,editorApiCompleted=true,counts=c,success=c.passed>0&&c.failed==0&&c.skipped==0&&c.inconclusive==0});
            }
        }
    }
}
