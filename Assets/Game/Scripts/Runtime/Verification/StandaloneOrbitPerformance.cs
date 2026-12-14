using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Edrath.CameraSystem;
using Edrath.Player;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace Edrath.Verification
{
    public sealed partial class StandaloneVerificationRunner
    {
        [Serializable]private sealed class CounterDescription{public string category,name,unit;}
        [Serializable]private sealed class CounterValues{public string name,unit;public bool missing,zeroAll,hasFrameSum;public long median,p95,maximum,frameSum;public long[] samples;}
        [Serializable]private sealed class PerformanceWindow{
            public string utc,mode,instrument="player-release",graphics,sampling="Stopwatch intervals at end of frame; no captures during the sample window";
            public int round,warmup=30,count=90,firstFrame,lastFrame,width,height,vsync,targetFrameRate;
            public double medianMs,p95Ms,maximumMs;public double[] frameMilliseconds;public CounterValues[] counters;
        }
        private IEnumerator OrbitPerformanceWindows(ThirdPersonOrbitControl control,ProtagonistController actor,ThirdPersonCameraRig rig)
        {
            var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
            var descriptions=handles.Where(h=>h.Valid).Select(ProfilerRecorderHandle.GetDescription).ToArray();
            File.WriteAllLines(Path.Combine(directory,"performance-counter-catalog.jsonl"),descriptions.Select(d=>JsonUtility.ToJson(new CounterDescription{category=d.Category.Name,name=d.Name,unit=d.UnitType.ToString()})));
            string[] wanted={"Draw Calls Count","SetPass Calls Count","GC Allocated In Frame","Total Used Memory","GC Used Memory"};var recorders=new Dictionary<string,ProfilerRecorder>();
            foreach(string name in wanted){var matches=descriptions.Where(d=>d.Name==name).ToArray();if(matches.Length==1){var r=ProfilerRecorder.StartNew(matches[0].Category,name,1);if(r.Valid)recorders.Add(name,r);else r.Dispose();}}
            var windows=new List<PerformanceWindow>();
            try{
                foreach(bool free in new[]{false,true})for(int round=0;round<3;round++){
                    OrbitNeutral();actor.Teleport(new Vector3(300,0,300),Quaternion.identity);
                    if(free){control.UseFreeMode(true);yield return OrbitReady(control);}else control.UsePreviousMode();
                    rig.SnapToTarget();for(int i=0;i<30;i++)yield return new WaitForEndOfFrame();
                    var durations=new double[90];var values=wanted.ToDictionary(n=>n,n=>new long[90]);var clock=Stopwatch.StartNew();double previous=clock.Elapsed.TotalMilliseconds;
                    var row=new PerformanceWindow{utc=DateTime.UtcNow.ToString("O"),mode=free?"free-orbit":"previous-follow",round=round,graphics=SystemInfo.graphicsDeviceName,firstFrame=Time.frameCount,width=Screen.width,height=Screen.height,vsync=QualitySettings.vSyncCount,targetFrameRate=Application.targetFrameRate};
                    for(int i=0;i<90;i++){yield return new WaitForEndOfFrame();double now=clock.Elapsed.TotalMilliseconds;durations[i]=now-previous;previous=now;foreach(var pair in recorders)values[pair.Key][i]=pair.Value.LastValue;}
                    row.lastFrame=Time.frameCount;row.frameMilliseconds=(double[])durations.Clone();Array.Sort(durations);row.medianMs=durations[45];row.p95Ms=durations[85];row.maximumMs=durations[89];
                    row.counters=wanted.Select(n=>{var raw=values[n];var v=(long[])raw.Clone();Array.Sort(v);bool perFrame=!n.Contains("Used Memory")&&recorders.ContainsKey(n);return new CounterValues{name=n,unit=descriptions.FirstOrDefault(d=>d.Name==n).UnitType.ToString(),missing=!recorders.ContainsKey(n),zeroAll=recorders.ContainsKey(n)&&v.All(x=>x==0),median=v[45],p95=v[85],maximum=v[89],hasFrameSum=perFrame,frameSum=perFrame?raw.Sum():0,samples=raw};}).ToArray();windows.Add(row);
                }
            }finally{foreach(var pair in recorders)pair.Value.Dispose();File.WriteAllLines(Path.Combine(directory,"orbit-performance.jsonl"),windows.Select(JsonUtility.ToJson));}
            Add("Native performance windows actually sampled",windows.Count==6&&windows.All(w=>w.lastFrame-w.firstFrame>=90&&w.medianMs>0),"Three previous and three free camera windows, 30 warmup+90 samples each, same actor/screen/renderer. Missing or all-zero release counters are explicit; no hardware benchmark or FPS improvement claimed.");
        }
    }
}
