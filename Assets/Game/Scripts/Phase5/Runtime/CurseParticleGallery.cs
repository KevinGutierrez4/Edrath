using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.InputSystem;
using Edrath.Mandate;
using UnityEngine;

namespace Edrath.Phase5
{
    // Opt-in native evidence only. Captures after the existing actor/camera/pool LateUpdates.
    [DefaultExecutionOrder(10000)]
    public sealed class CurseParticleCaptureGate:MonoBehaviour
    {
        [NonSerialized]public Action Pending;[NonSerialized]public Exception Error;
        void LateUpdate(){if(Pending==null)return;var job=Pending;Pending=null;try{job();}catch(Exception error){Error=error;}}
    }
    public static class CurseParticleGallery
    {
        [Serializable]public sealed class Frame
        {
            public string image,scenario,transition,resource;public int frame,active,particles,reserved,accepted,rejected;public float time,realtime,cueAge,scale,health,mitigation,remaining,anchorError;
            public Vector3 actor;public int stateMask,bodyOpaque,bodyRefreshes;public float bodyCoverage;public double bodyCpuMs;
        }
        [Serializable]public sealed class Sequence{public string name;public List<Frame> frames=new List<Frame>();}
        [Serializable]public sealed class Manifest{public List<Sequence> sequences=new List<Sequence>();}
        sealed class MotionInput:IGameplayInputSource
        {
            public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);
            public InputCommand ConsumePressed()=>InputCommand.None;
        }
        static IEnumerator Wait(Func<bool> ready)
        {float limit=Time.realtimeSinceStartup+15;while(!ready()){if(Time.realtimeSinceStartup>limit)throw new TimeoutException("Custom curse gallery readiness");yield return null;}}
        public static IEnumerator Run(MandateDemoHost host,MandateCueBinding cues,string output,Action reset,Func<string,Action,IEnumerator> capture,Action<bool,string> check)
        {
            var manifest=new Manifest();Directory.CreateDirectory(Path.Combine(output,"gallery"));var initial=host.Arena.Player.transform.position;var facing=host.Arena.Player.transform.rotation;
            float captureDelta=Time.captureDeltaTime;Time.captureDeltaTime=1f/60;
            try
            {
                foreach(string name in new[]{"c1-full","c2-expiry-full","c2-mitigation-full","c1-moving","c1-pause-resume","three-transitions"})
                {
                    reset();host.Arena.Player.Teleport(initial,facing);host.Arena.Player.BindInput(null,null);int accepted=cues.Accepted;var session=host.Actor.Session;
                    var sequence=new Sequence{name=name};manifest.sequences.Add(sequence);MotionInput input=null;
                    if(name=="c2-expiry-full")
                    {
                        int expiry=cues.ExpiryAccepted;host.Cause(CurseEffect.ObediencePain);yield return Wait(()=>cues.Pool.LiveParticles>0);cues.Clear();yield return Wait(()=>cues.ExpiryAccepted>expiry);
                    }
                    else if(name=="c2-mitigation-full")
                    {host.Cause(CurseEffect.NumbHands);yield return Wait(()=>cues.Pool.LiveParticles>0);cues.Clear();host.Actor.Mitigate(MandateDemoHost.EventId("gallery-mitigation"),.3f);}
                    else if(name=="three-transitions")
                    {
                        var state=session.Capture();state.effects=new[]{new CurseEffectState{Kind=CurseEffect.ObediencePain,Remaining=.02f},new CurseEffectState{Kind=CurseEffect.NumbHands,Remaining=10}};session.Restore(state);
                        host.Cause(CurseEffect.BrokenVision);host.Actor.Mitigate(MandateDemoHost.EventId("gallery-three"),.3f);
                    }
                    else host.Cause(CurseEffect.NumbHands);
                    if(name=="c1-moving"){input=new MotionInput{Move=Vector2.right*.30f};host.Arena.Player.BindInput(input,null);}
                    int shot=0;bool paused=false,resumed=false;int pauseFrames=0;float frozenClock=0;int frozenParticles=0;
                    float start=cues.Pool.SimulationClock,realStart=Time.realtimeSinceStartup;var atStart=host.Arena.Player.transform.position;
                    while(cues.Pool.SimulationClock-start<1.45f||cues.PendingCount>0||cues.Pool.Active>0)
                    {
                        if(cues.Pool.SimulationClock-start>3)throw new TimeoutException("Finite authored particle tail");
                        string image="gallery/"+name+"-"+(shot++).ToString("D3");
                        yield return capture(image,()=>
                        {
                            int mask=0;foreach(CurseEffect effect in Enum.GetValues(typeof(CurseEffect)))if(session.Has(effect))mask|=1<<(int)effect;
                            float error=0;if(name=="c1-moving")foreach(Transform child in cues.Pool.transform)if(child.gameObject.activeSelf)error=Mathf.Max(error,Vector3.Distance(child.position,host.Actor.transform.position+Vector3.up*host.Arena.Player.Settings.Height*.45f));
                            var body=cues.Pool.GetComponentInChildren<CurseBodySilhouette>();
                            sequence.frames.Add(new Frame{bodyOpaque=body!=null?body.OpaquePixels:0,bodyRefreshes=body!=null?body.MaskRefreshes:0,bodyCoverage=body!=null?body.VerticalCoverage:0,bodyCpuMs=body!=null?body.LastCpuMs:0,image=image+".png",scenario=name,transition=cues.LastTransition.Kind.ToString(),resource=cues.LastCueId,frame=Time.frameCount,time=cues.Pool.SimulationClock-start,realtime=Time.realtimeSinceStartup-realStart,cueAge=cues.Pool.SimulationClock-cues.LastAcceptedPoolClock,scale=Time.timeScale,health=host.Actor.Vitals.Health.Value,mitigation=session.Mitigation,remaining=session.Remaining(CurseEffect.NumbHands),stateMask=mask,actor=host.Actor.transform.position,active=cues.Pool.Active,particles=cues.Pool.LiveParticles,reserved=cues.Pool.Reserved,accepted=cues.Accepted,rejected=cues.Rejected,anchorError=error});
                        });
                        if(name=="c1-pause-resume")
                        {
                            if(!paused&&cues.Pool.SimulationClock-start>=.25f){paused=true;Time.timeScale=0;frozenClock=cues.Pool.SimulationClock;frozenParticles=cues.Pool.LiveParticles;}
                            else if(paused&&!resumed&&++pauseFrames>=30){check(frozenClock==cues.Pool.SimulationClock&&frozenParticles==cues.Pool.LiveParticles,"Own particles freeze during captured pause");resumed=true;Time.timeScale=1;}
                        }
                    }
                    var first=sequence.frames[0];var last=sequence.frames[sequence.frames.Count-1];bool visible=sequence.frames.Exists(f=>f.particles>0);
                    check(visible&&last.particles==0&&last.active==0,name+" has visible development and complete cleanup");
                    if(name=="c1-moving")check(Vector3.Distance(atStart,host.Actor.transform.position)>.2f&&session.Has(CurseEffect.NumbHands)&&sequence.frames.TrueForAll(f=>f.anchorError<.01f),"Own C1 captured on moving protagonist with correct spatial anchor");
                    if(name=="c2-mitigation-full")check(session.Has(CurseEffect.NumbHands)&&session.Mitigation>.0f&&host.Actor.Vitals.Health.Value==first.health,"Own mitigation leaves actual state active without healing");
                    if(name=="three-transitions")check(cues.Accepted-accepted==3&&!session.Has(CurseEffect.ObediencePain)&&session.Has(CurseEffect.BrokenVision),"Three simultaneous cues correspond to three real distinct transitions");
                    host.Arena.Player.BindInput(null,null);File.WriteAllText(Path.Combine(output,"gallery-manifest.json"),JsonUtility.ToJson(manifest,true));
                }
            }
            finally{Time.captureDeltaTime=captureDelta;Time.timeScale=1;host.Arena.Player.BindInput(null,null);reset();}
        }
    }
}
