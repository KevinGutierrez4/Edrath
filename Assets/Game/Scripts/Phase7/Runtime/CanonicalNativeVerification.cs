using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using Edrath.SceneFlow;
using UnityEngine;
namespace Edrath.Veldrath
{
    // Exists in the cumulative executable, dormant unless explicitly launched with the verification flag.
    public sealed class CanonicalNativeVerification:MonoBehaviour
    {
        [Serializable]sealed class Check{public string name;public bool passed;}
        [Serializable]sealed class Result{public string utc,error;public bool completed;public int passed,failed,runtimeErrors;public List<Check> checks=new List<Check>();}
        string folder;bool resume;Result result=new Result();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-edrath-canonical-verify");bool reopen=false;if(index<0){index=Array.IndexOf(args,"-edrath-canonical-resume");reopen=index>=0;}if(index<0)return;
            string path=Path.GetFullPath(args[index+1]);Directory.CreateDirectory(path);if(File.Exists(Path.Combine(path,"result.json")))throw new IOException("Fresh canonical player evidence required");
            int root=Array.IndexOf(args,"-edrath-campaign-root");if(reopen&&root<0)throw new ArgumentException("Explicit isolated campaign required for reopen");
            Bootstrap.PersistenceRootOverride=reopen?Path.GetFullPath(args[root+1]):Path.Combine(path,"isolated-campaign");
            var go=new GameObject("CanonicalNativeVerification");DontDestroyOnLoad(go);var verifier=go.AddComponent<CanonicalNativeVerification>();verifier.folder=path;verifier.resume=reopen;
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;result.utc=DateTime.UtcNow.ToString("O");Application.logMessageReceived+=Log;
            var journey=new CanonicalAcceptanceJourney(folder,(ok,name)=>{result.checks.Add(new Check{name=name,passed=ok});if(ok)result.passed++;else{result.failed++;throw new InvalidOperationException(name);}},historicalSliceFixture:true);
            var stack=new Stack<IEnumerator>();stack.Push(resume?journey.Resume():journey.Run());
            while(stack.Count>0)
            {
                object current=null;bool moved=false;
                try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}catch(Exception e){result.error=e.ToString();result.failed++;Debug.LogException(e);break;}
                if(!moved){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;
            }
            result.completed=result.error==null;Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(folder,"result.json"),JsonUtility.ToJson(result,true));
#if !UNITY_EDITOR
            Application.Quit(result.completed&&result.failed==0&&result.runtimeErrors==0?0:1);
#endif
        }
        void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)result.runtimeErrors++;}
    }
}
