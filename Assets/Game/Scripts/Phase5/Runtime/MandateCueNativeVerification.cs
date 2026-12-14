using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.ArtTests;
using Edrath.Core;
using Edrath.Mandate;
using Edrath.SceneFlow;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Phase5
{
    // Does not execute in normal play. All save writes are redirected before Boot.
    public sealed class MandateCueNativeVerification:MonoBehaviour
    {
        [Serializable]sealed class Check{public string name;public bool passed;}
        [Serializable]sealed class Report
        {public string utc,error,graphics;public bool completed;public int passed,failed,runtimeErrors;public List<Check> checks=new List<Check>();public List<string> errors=new List<string>();}
        [Serializable]sealed class Shot
        {public string name,kind,resource;public int frame,active,particles,reserved,requested,accepted,rejected;public float timeScale,health,accumulation;public long sequence;public int mask;public double dispatchCpuMs;}
        string output;Report report=new Report();MandateDemoHost host;MandateCueBinding cues;MandateSaveState pristine;
        CurseParticleCaptureGate captureGate;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-edrath-c1c2-verify");if(index<0)return;
            if(index+1>=args.Length)throw new ArgumentException("Fresh verification directory required.");string folder=Path.GetFullPath(args[index+1]);Directory.CreateDirectory(folder);
            if(File.Exists(Path.Combine(folder,"result.json")))throw new IOException("Keep previous evidence.");
            Bootstrap.PersistenceRootOverride=Path.Combine(folder,"campaign-test");MandateDemoHost.TrialPersistenceRootOverride=Path.Combine(folder,"trial-test");
            var root=new GameObject("C1C2NativeVerification");Object.DontDestroyOnLoad(root);root.AddComponent<MandateCueNativeVerification>().output=folder;
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;Application.logMessageReceived+=Log;
            report.utc=DateTime.UtcNow.ToString("O");report.graphics=SystemInfo.graphicsDeviceType+" / "+SystemInfo.graphicsDeviceName;
            var stack=new Stack<IEnumerator>();stack.Push(Journey());
            while(stack.Count>0)
            {
                bool moved=false;object current=null;
                try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}
                catch(Exception e){report.error=e.ToString();report.failed++;Debug.LogException(e);break;}
                if(!moved){stack.Pop();continue;}if(current is IEnumerator nested){stack.Push(nested);continue;}yield return current;
            }
            Time.timeScale=1;report.completed=report.error==null;Application.logMessageReceived-=Log;
            File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(report,true));Application.Quit(report.completed&&report.failed==0&&report.runtimeErrors==0?0:1);
        }
        void Log(string message,string trace,LogType type)
        {if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){report.runtimeErrors++;report.errors.Add(message+"\n"+trace);}}
        void CheckThat(bool passed,string name)
        {report.checks.Add(new Check{name=name,passed=passed});if(passed)report.passed++;else report.failed++;Debug.Log("[C1C2] "+passed+" "+name);}
        IEnumerator Wait(Func<bool> ready,string name,float seconds=15)
        {float until=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>until)throw new TimeoutException(name);yield return null;}}
        bool HudContains(CurseEffect effect)
        {var hud=Object.FindAnyObjectByType<MandateHud>();if(hud==null)return false;foreach(var text in hud.GetComponentsInChildren<UnityEngine.UI.Text>())if(text.name=="Status"&&text.text.Contains(MandateRules.Label(effect)))return true;return false;}
        void Reset()
        {host.Actor.Session.Restore(pristine);host.Recover();}
        IEnumerator Journey()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");
            var boot=Bootstrap.Instance;CheckThat(boot.BeginMandateDemo(),"Existing F5 demo entry");
            yield return Wait(()=>{host=Object.FindAnyObjectByType<MandateDemoHost>();if(host==null||!host.Ready)return false;cues=host.Actor.GetComponent<MandateCueBinding>();return cues!=null&&cues.Ready;},"F5 actor and cue pool");
            if(host.Arena.Binding.OrbitControl!=null)host.Arena.Binding.OrbitControl.enabled=false;host.Arena.Player.BindInput(null,null);
            CheckThat(host.AcquireFragment(),"Fragment acquired through real actor binding");pristine=host.Actor.Session.Capture();
            var session=host.Actor.Session;var vitals=host.Actor.Vitals;
            foreach(CurseEffect kind in Enum.GetValues(typeof(CurseEffect)))
            {
                Reset();int requested=cues.Requested,activation=cues.ActivationAccepted;float health=vitals.Health.Value;
                CheckThat(host.Cause(kind),kind+" accepted by gameplay");
                yield return Wait(()=>cues.ActivationAccepted==activation+1&&cues.LastTransition.Kind==CurseTransitionKind.Activated&&cues.Pool.LiveParticles>0&&cues.Pool.SimulationClock-cues.LastAcceptedPoolClock>=.35f&&HudContains(kind),kind+" live particles and HUD");
                CheckThat(cues.Requested==requested+1&&cues.LastTransition.Includes(kind),kind+" one corresponding C1 signal");
                CheckThat(Mathf.Abs(health-vitals.Health.Value-(kind==CurseEffect.ObediencePain?session.Rules.Get(kind).Intensity:0))<.001f,kind+" presentation adds no health change");
                CapturePair("c1-"+kind);
                host.Cause(kind);host.Actor.Notify(MandateDemoHost.EventId("hud"),"ENSAYO");yield return null;
                CheckThat(cues.ActivationAccepted==activation+1,kind+" refresh and HUD do not reactivate C1");
            }
            Reset();int expired=cues.ExpiryAccepted;host.Cause(CurseEffect.ObediencePain);
            yield return Wait(()=>cues.Pool.LiveParticles>0,"Pain activation");cues.Clear(); // Isolate C2 from the previous C1 tail for the comparison.
            yield return Wait(()=>cues.ExpiryAccepted==expired+1&&cues.Pool.LiveParticles>0&&cues.Pool.SimulationClock-cues.LastAcceptedPoolClock>=.4f,"Natural expiry");
            CheckThat(!session.Has(CurseEffect.ObediencePain)&&cues.LastTransition.Kind==CurseTransitionKind.Expired,"Natural expiry is real and distinct");CapturePair("c2-natural-expiry");
            Reset();host.Cause(CurseEffect.NumbHands);yield return Wait(()=>cues.Pool.LiveParticles>0,"Hands activation");cues.Clear();
            float before=session.PhysicalMultiplier,healthBefore=vitals.Health.Value;int mitigation=cues.MitigationAccepted;
            CheckThat(host.Actor.Mitigate("native-mitigation",.3f),"Mitigation gameplay accepted");
            yield return Wait(()=>cues.MitigationAccepted==mitigation+1&&cues.Pool.LiveParticles>0&&cues.Pool.SimulationClock-cues.LastAcceptedPoolClock>=.4f,"Mitigation cue");
            CheckThat(session.PhysicalMultiplier>before&&session.Has(CurseEffect.NumbHands)&&vitals.Health.Value==healthBefore,"Mitigation reduces penalty without expiry or healing");CapturePair("c2-real-mitigation");
            int requestedBefore=cues.Requested;host.Actor.Mitigate("same-mitigation",.3f);host.Actor.Apply("small-level",10);host.Actor.Purify("purification");yield return null;
            CheckThat(cues.Requested==requestedBefore&&session.Has(CurseEffect.NumbHands),"Same mitigation and lower accumulation create no false C2");
            CheckThat(host.SaveTrial(),"Isolated trial save accepted");host.Cause(CurseEffect.BrokenVision);yield return Wait(()=>cues.Pool.LiveParticles>0,"Particles before load");CapturePair("before-load");
            int accepted=cues.Accepted;CheckThat(host.LoadTrial(),"Trial load accepted");yield return null;
            CheckThat(cues.Pool.Active==0&&cues.PendingCount==0&&cues.Accepted==accepted&&session.Has(CurseEffect.NumbHands)&&!session.Has(CurseEffect.BrokenVision),"Load cleans visuals without replaying C1/C2");CapturePair("after-load-no-replay");
            Reset();host.Cause(CurseEffect.NumbHands);yield return Wait(()=>cues.Pool.LiveParticles>0,"Pause cue ready");
            float clock=cues.Pool.SimulationClock,remaining=session.Remaining(CurseEffect.NumbHands);Time.timeScale=0;yield return null;yield return null;
            CheckThat(clock==cues.Pool.SimulationClock&&remaining==session.Remaining(CurseEffect.NumbHands),"Pause freezes both particles and state");CheckThat(!host.Cause(CurseEffect.BrokenVision),"Pause rejects activation");CapturePair("pause");Time.timeScale=1;
            vitals.ApplyInternalDamage(9999,Time.time);CheckThat(cues.Pool.Active==0&&cues.PendingCount==0,"Death clears pending and live particles");accepted=cues.Accepted;host.Recover();yield return null;
            CheckThat(vitals.Alive&&session.Has(CurseEffect.NumbHands)&&cues.Accepted==accepted,"Respawn keeps curse without new signal");
            host.Actor.Configure(session,true);host.Actor.Configure(session,true);requestedBefore=cues.Requested;host.Cause(CurseEffect.BrokenVision);yield return Wait(()=>cues.Accepted>accepted,"Rebound cue");
            CheckThat(cues.Requested==requestedBefore+1&&Object.FindObjectsByType<MandateCueContext>().Length==1,"Reconfiguration keeps one subscriber and one scene pool");
            Reset();requestedBefore=cues.Requested;accepted=cues.Accepted;int rejected=cues.Rejected;
            host.Actor.Apply("six-in-one-frame",0,(CurseEffect[])Enum.GetValues(typeof(CurseEffect)));
            yield return Wait(()=>cues.PendingCount==0&&cues.Pool.LiveParticles>0,"Simultaneous cues");
            CheckThat(cues.Requested-requestedBefore==6&&cues.Accepted-accepted==5&&cues.Rejected-rejected==1,"Six same-frame states honor five-start limit without retry");
            yield return Wait(()=>cues.Pool.SimulationClock-cues.LastAcceptedPoolClock>=.35f&&HudContains(CurseEffect.ExposedMark),"Developed simultaneous cues and HUD");
            CapturePair("multiple-states");
            Reset();yield return null;
            bool allFiftyAccepted=true;
            for(int i=0;i<5;i++)
            {
                if(i==4)yield return null;
                allFiftyAccepted&=cues.Pool.PlayFollowing(CurseParticleLibrary.ActivationId,host.Actor.transform.position,host.Actor.gameObject);
            }
            yield return null;
            CheckThat(allFiftyAccepted&&cues.Pool.Active==5&&cues.Pool.Reserved==250,"Five fifty-mote cues fit the existing 256-particle budget");
            CheckThat(!cues.Pool.PlayFollowing(CurseParticleLibrary.ActivationId,host.Actor.transform.position,host.Actor.gameObject)&&cues.Pool.Active==5&&cues.Pool.Reserved==250,"Sixth fifty-mote cue respects budget on a fresh frame");
            cues.Pool.Clear();Reset();
            for(int i=0;i<12;)
            {for(int k=0;k<4&&i<12;k++,i++)CheckThat(cues.Pool.Play(CurseParticleLibrary.MitigationId,host.Arena.Player.transform.position,host.gameObject),"Fill configured cue pool slot "+i);yield return null;}
            rejected=cues.Rejected;int played=cues.Pool.Played;host.Cause(CurseEffect.NumbHands);
            yield return Wait(()=>cues.Rejected>rejected&&HudContains(CurseEffect.NumbHands),"Rejected request and live HUD");
            CheckThat(cues.Pool.Played==played&&session.Has(CurseEffect.NumbHands)&&cues.Pool.Active==12&&cues.Pool.Reserved<=256,"Full pool rejects cosmetic request without altering state or HUD");CapturePair("full-pool-rejected");cues.Pool.Clear();Reset();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-c1c2-custom-gallery")>=0)
                yield return CurseParticleGallery.Run(host,cues,output,Reset,CaptureAtLate,CheckThat);
            yield return MandateCuePerformance.Run(cues,output,CheckThat);
            CheckThat(boot.Scenes.TryLoadMenu(),"Return to menu");yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu ready");yield return null;
            CheckThat(Object.FindAnyObjectByType<MandateCueBinding>()==null&&Object.FindAnyObjectByType<MandateCueContext>()==null,"Scene exit destroys cue owners and pool");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-c1c2-quit-active")>=0)
            {
                CheckThat(boot.BeginMandateDemo(),"Reenter demo for active-cue application exit");
                yield return Wait(()=>{host=Object.FindAnyObjectByType<MandateDemoHost>();if(host==null||!host.Ready)return false;cues=host.Actor.GetComponent<MandateCueBinding>();return cues!=null&&cues.Ready;},"Exit actor ready");
                host.AcquireFragment();host.Cause(CurseEffect.NumbHands);
                yield return Wait(()=>cues.Pool!=null&&cues.Pool.LiveParticles>0,"Live cue at application exit");
                CheckThat(cues.Pool.Active==1&&host.Actor.Session.Has(CurseEffect.NumbHands),"Application exits with a real active cue and scene");
            }
        }
        IEnumerator CaptureAtLate(string name,Action snapshot)
        {
            if(captureGate==null)captureGate=gameObject.AddComponent<CurseParticleCaptureGate>();
            if(captureGate.Pending!=null)throw new InvalidOperationException("One capture in flight.");
            captureGate.Error=null;captureGate.Pending=()=>{Capture(name);snapshot();};
            yield return Wait(()=>captureGate.Pending==null,"Late frame capture");
            if(captureGate.Error!=null)throw new InvalidOperationException("Gallery render failed",captureGate.Error);
        }
        void CapturePair(string name)
        {
            var renderers=cues.Pool.GetComponentsInChildren<Renderer>(true);var states=new bool[renderers.Length];
            Color32[] baseline=null,control=null;
            try{for(int i=0;i<renderers.Length;i++){states[i]=renderers[i].enabled;renderers[i].enabled=false;}control=Capture(name+"-control-without-cues");baseline=Capture(name+"-without-cues");}
            finally{for(int i=0;i<renderers.Length;i++)if(renderers[i]!=null)renderers[i].enabled=states[i];}
            var candidate=Capture(name+"-with-cues");int changed=0,maxControlNoise=0;
            for(int i=0;i<baseline.Length;i++)maxControlNoise=Math.Max(maxControlNoise,Delta(control[i],baseline[i]));
            int threshold=Math.Max(2,maxControlNoise+1);
            for(int i=0;i<baseline.Length;i++)if(Delta(baseline[i],candidate[i])>threshold)changed++;
            int activeRenderers=0;foreach(var renderer in renderers)if(renderer!=null&&renderer.enabled&&renderer.gameObject.activeInHierarchy)activeRenderers++;
            File.WriteAllText(Path.Combine(output,name+"-comparison.json"),JsonUtility.ToJson(new Comparison{pair=name,changedPixels=changed,active=cues.Pool.Active,particles=cues.Pool.LiveParticles,controlMaxNoise=maxControlNoise,effectiveThreshold=threshold,activeRenderers=activeRenderers},true));
            CheckThat(cues.Pool.Active==0?cues.Pool.LiveParticles==0&&activeRenderers==0:changed>0,name+" rendered cue visibility agrees with pool state");
        }
        static int Delta(Color32 a,Color32 b)=>Math.Max(Math.Abs(a.r-b.r),Math.Max(Math.Abs(a.g-b.g),Math.Abs(a.b-b.b)));
        [Serializable]sealed class Comparison{public string pair;public int changedPixels,active,particles,controlMaxNoise,effectiveThreshold,activeRenderers;}
        Color32[] Capture(string name)
        {
            var camera=host.Arena.Binding.CameraRig.Output;var pixel=camera.GetComponent<IntegerPixelPresentation>();var canvases=Object.FindObjectsByType<Canvas>();
            var modes=new RenderMode[canvases.Length];var cameras=new Camera[canvases.Length];var distances=new float[canvases.Length];
            var old=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);Texture2D texture=null;
            try
            {
                for(int i=0;i<canvases.Length;i++){var c=canvases[i];modes[i]=c.renderMode;cameras[i]=c.worldCamera;distances[i]=c.planeDistance;if(c.renderMode==RenderMode.ScreenSpaceOverlay&&(pixel==null||c!=pixel.PresentationCanvas)){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=camera.nearClipPlane+1;}}
                Canvas.ForceUpdateCanvases();camera.targetTexture=target;camera.Render();RenderTexture.active=target;texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();
                File.WriteAllBytes(Path.Combine(output,name+".png"),texture.EncodeToPNG());
                File.WriteAllText(Path.Combine(output,name+".json"),JsonUtility.ToJson(new Shot{name=name,kind=cues.LastTransition.Kind.ToString(),resource=cues.LastCueId,frame=Time.frameCount,timeScale=Time.timeScale,active=cues.Pool.Active,particles=cues.Pool.LiveParticles,reserved=cues.Pool.Reserved,requested=cues.Requested,accepted=cues.Accepted,rejected=cues.Rejected,health=host.Actor.Vitals.Health.Value,accumulation=host.Actor.Session.Accumulation,sequence=cues.LastTransition.Sequence,mask=cues.LastTransition.EffectsMask,dispatchCpuMs=cues.LastDispatchCpuMilliseconds},true));
                return texture.GetPixels32();
            }
            finally
            {
                for(int i=0;i<canvases.Length;i++)if(canvases[i]!=null){canvases[i].renderMode=modes[i];canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}
                camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);if(texture!=null)Object.Destroy(texture);
            }
        }
    }
}
