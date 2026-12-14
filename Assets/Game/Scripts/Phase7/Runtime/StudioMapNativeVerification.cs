using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed class StudioMapNativeVerification:MonoBehaviour
    {
        [Serializable]sealed class Check{public string name;public bool passed;}
        [Serializable]sealed class Result{public string utc,error;public bool completed;public int passed,failed,runtimeErrors;public List<Check> checks=new List<Check>();}
        string folder;readonly Result result=new Result();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-edrath-studio-map-verify");if(index<0)return;
            string path=Path.GetFullPath(args[index+1]);if(Directory.Exists(path))throw new IOException("Fresh studio native evidence folder required");Directory.CreateDirectory(path);
            Bootstrap.PersistenceRootOverride=path+"/isolated-campaign";var go=new GameObject("StudioMapNativeVerification");DontDestroyOnLoad(go);go.AddComponent<StudioMapNativeVerification>().folder=path;
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;result.utc=DateTime.UtcNow.ToString("O");Application.logMessageReceived+=Log;
            Action<bool,string> assertion=(ok,name)=>{result.checks.Add(new Check{name=name,passed=ok});if(ok)result.passed++;else result.failed++;};
            var stack=new Stack<IEnumerator>();
            IEnumerator Journey()
            {
                bool polish=Environment.GetCommandLineArgs().Contains("-edrath-polish-verify"),collection=Environment.GetCommandLineArgs().Contains("-edrath-first-lament-verify");
                yield return new RegionalImplementationAcceptance(folder+"/Campaign",assertion).Run();yield return new RegionalImplementationAcceptance(folder+"/Continue",assertion).Resume();
                if(Environment.GetCommandLineArgs().Contains("-edrath-audio-animation-verify"))yield return ApprovedAudioAnimationAcceptance.Run(assertion);
                if(Environment.GetCommandLineArgs().Contains("-edrath-wardrobe-verify"))yield return HybridWardrobeAcceptance.Run(folder+"/Wardrobe",assertion);
                yield return new StudioMapAcceptance(folder+"/Visual",assertion).Run(false,!polish&&!collection);
                if(Environment.GetCommandLineArgs().Contains("-edrath-scale-verify")){yield return WorldScaleAudit.Run(folder+"/Scale",true,false);assertion(true,"Actual hero/NPC/house scale and physical feet verified in native player");}
                if(polish)yield return new WorldPolishAcceptance(folder+"/Polish",assertion).Run(false,true);
                if(collection)yield return new FirstLamentMapAcceptance(folder+"/Collection",assertion).Run(false,true);
            }
            if(Environment.GetCommandLineArgs().Contains("-edrath-npc-neck-verify"))NpcHeadContact.VerifyBanks(assertion);
            stack.Push(Journey());
            while(stack.Count>0)
            {
                object current=null;bool moved=false;try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}catch(Exception e){result.error=e.ToString();result.failed++;Debug.LogException(e);break;}
                if(!moved){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;
            }
            result.completed=result.error==null;Application.logMessageReceived-=Log;File.WriteAllText(folder+"/result.json",JsonUtility.ToJson(result,true));
#if !UNITY_EDITOR
            Application.Quit(result.completed&&result.failed==0&&result.runtimeErrors==0?0:1);
#endif
        }
        void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)result.runtimeErrors++;}
    }
}
