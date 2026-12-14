#if UNITY_EDITOR
using System;
using System.IO;
using NUnit.Framework.Interfaces;
using UnityEngine;
using UnityEngine.TestRunner;
[assembly:TestRunCallback(typeof(Edrath.Enemies.Tests.StatusHarnessCallbacks))]
namespace Edrath.Enemies.Tests
{
    public sealed class StatusHarnessCallbacks:ITestRunCallback
    {
        internal static string Active;
        static string Folder=>Environment.GetEnvironmentVariable("EDRATH_STATUS_DIAGNOSTICS_ROOT");
        internal static void Record(string kind,string name,string result="")
        {if(string.IsNullOrEmpty(Folder))return;Directory.CreateDirectory(Folder);File.AppendAllText(Folder+"/TestProgress.jsonl",JsonUtility.ToJson(new Snapshot{kind=kind,name=name,result=result,frame=Time.frameCount,time=Time.time,scale=Time.timeScale,utc=DateTime.UtcNow.ToString("o")})+"\n");}
        [Serializable]class Snapshot{public string kind,name,result,utc;public int frame;public float time,scale;}
        public void RunStarted(ITest test)=>Record("run-start",test.FullName);
        public void RunFinished(ITestResult result)=>Record("run-finish",result.Test.FullName,result.ResultState.ToString());
        public void TestStarted(ITest test){if(!test.IsSuite)Active=test.FullName;Record("test-start",test.FullName);}
        public void TestFinished(ITestResult result)=>Record("test-finish",result.Test.FullName,result.ResultState.ToString());
    }
    public sealed class StatusHarnessHeartbeat:MonoBehaviour
    {
        float next;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Attach()
        {if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EDRATH_STATUS_DIAGNOSTICS_ROOT")))return;var root=new GameObject("Read-only test clock probe");DontDestroyOnLoad(root);root.AddComponent<StatusHarnessHeartbeat>();}
        void Update(){if(Time.realtimeSinceStartup<next)return;next=Time.realtimeSinceStartup+2;StatusHarnessCallbacks.Record("clock",StatusHarnessCallbacks.Active);}
    }
}
#endif
