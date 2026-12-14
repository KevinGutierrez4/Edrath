using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed class CitySliceNativeVerification:MonoBehaviour
    {
        [Serializable]sealed class Check{public string name;public bool passed;}
        [Serializable]sealed class Result{public string utc,error;public bool completed;public int passed,failed,runtimeErrors;public List<Check> checks=new List<Check>();}
        string folder;readonly Result result=new Result();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-city-slice-verify");if(i<0)return;string path=Path.GetFullPath(args[i+1]);Directory.CreateDirectory(path);if(File.Exists(path+"/result.json"))throw new IOException("Preserve previous quality-reference evidence.");Bootstrap.PersistenceRootOverride=path+"/isolated-campaign";var go=new GameObject("CitySliceVerification_ExplicitOptIn");DontDestroyOnLoad(go);go.AddComponent<CitySliceNativeVerification>().folder=path;
        }
        void Record(bool ok,string label){result.checks.Add(new Check{name=label,passed=ok});if(ok)result.passed++;else result.failed++;}
        IEnumerator Combined(){yield return new RegionalUrbanAcceptance(folder+"/Regression",Record).Run();yield return new CitySliceAcceptance(folder+"/Reference",Record).Run();yield return new RegionalUrbanRenderProof(folder+"/VisualControls",Record).Run();}
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;result.utc=DateTime.UtcNow.ToString("O");Application.logMessageReceived+=Log;var stack=new Stack<IEnumerator>();stack.Push(Combined());
            while(stack.Count>0){object current=null;bool moved=false;try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}catch(Exception e){result.error=e.ToString();result.failed++;Debug.LogException(e);break;}if(!moved){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}
            result.completed=result.error==null;Application.logMessageReceived-=Log;File.WriteAllText(folder+"/result.json",JsonUtility.ToJson(result,true));
#if !UNITY_EDITOR
            Application.Quit(result.completed&&result.failed==0&&result.runtimeErrors==0?0:1);
#endif
        }
        void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)result.runtimeErrors++;}
    }
}
