using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using UnityEngine;
namespace Edrath.Atlas
{
    public sealed class RegionalVisualCorrectionNativeVerification:MonoBehaviour
    {
        [Serializable]sealed class Check{public string name;public bool passed;}
        [Serializable]sealed class Result{public string utc,error,scope;public bool completed,awaitingReview;public int passed,failed,runtimeErrors,width,height;public List<Check> checks=new List<Check>();}
        string folder;readonly Result result=new Result();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-visual-corrections-verify");if(i<0)return;string path=Path.GetFullPath(args[i+1]);Directory.CreateDirectory(path);if(File.Exists(path+"/result.json"))throw new IOException("Fresh native visual evidence required");Bootstrap.PersistenceRootOverride=path+"/isolated-campaign";var go=new GameObject("RegionalVisualCorrectionVerification_ExplicitOptIn");DontDestroyOnLoad(go);go.AddComponent<RegionalVisualCorrectionNativeVerification>().folder=path;
        }
        void Record(bool ok,string label){result.checks.Add(new Check{name=label,passed=ok});if(ok)result.passed++;else result.failed++;}
        IEnumerator Combined()
        {
            yield return new RegionalUrbanAcceptance(folder+"/Urban",Record).Run();yield return new CitySliceAcceptance(folder+"/Residents",Record).Run();yield return new RegionalUrbanRenderProof(folder+"/RenderControls",Record).Run();yield return new RegionalAccessAcceptance(folder+"/Access",Record).Run();yield return new RegionalEnvironmentAcceptance(folder+"/Environment",Record).Run();yield return new RegionalGroundContactAcceptance(folder+"/Contact",Record,true,true).Run();
            var world=UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>();var ground=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>();world.Host.Arena.Player.Teleport(ground.At(new Vector2(249.6f,15))+Vector3.up*.04f,Quaternion.identity);world.Host.Arena.Binding.CameraRig.SnapToTarget();for(int i=0;i<4;i++)yield return null;yield return VeldrathCapture.WaitForCaptureFrame();var shot=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(folder+(Application.isBatchMode?"/CurrentCampaign-camera-batch.png":"/CurrentCampaign-window.png"),shot.EncodeToPNG());Destroy(shot);
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;result.utc=DateTime.UtcNow.ToString("O");result.scope=Application.isBatchMode?"Native graphics batch, camera controls separately labelled":"Actual native player window; isolated campaign and virtual diagnostic drivers, no physical-controller or human-art approval";Application.logMessageReceived+=Log;var stack=new Stack<IEnumerator>();stack.Push(Combined());
            while(stack.Count>0){object current=null;bool moved=false;try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}catch(Exception e){result.error=e.ToString();result.failed++;Debug.LogException(e);break;}if(!moved){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}
            result.completed=result.error==null;result.width=Screen.width;result.height=Screen.height;bool hold=Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-review-hold")>=0&&result.completed;result.awaitingReview=hold;File.WriteAllText(folder+"/result.json",JsonUtility.ToJson(result,true));
            if(hold){float end=Time.realtimeSinceStartup+600;while(!File.Exists(folder+"/ReviewComplete.flag")&&Time.realtimeSinceStartup<end)yield return null;result.awaitingReview=false;}
            Application.logMessageReceived-=Log;File.WriteAllText(folder+"/result.json",JsonUtility.ToJson(result,true));
#if !UNITY_EDITOR
            Application.Quit(result.completed&&result.failed==0&&result.runtimeErrors==0?0:1);
#endif
        }
        void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)result.runtimeErrors++;}
    }
}
