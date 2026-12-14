using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace Edrath.Phase5
{
    // Opt-in verification instrumentation, never started by normal gameplay.
    public static class MandateCuePerformance
    {
        [Serializable]public sealed class Window
        {
            public string instrument,graphics,scope;
            public int requestedPerBurst,repetition,frames,warmupFrames=30,workCounterFrames=120,accepted,rejected,peakSlots,peakParticles,peakReserved,cachedSlots;
            public double simulationMedianMs,simulationP95Ms,simulationMaxMs,dispatchMedianMs,dispatchP95Ms,dispatchMaxMs;
            public List<CounterSample> counters=new List<CounterSample>();
            public int gpuTimingSamples;public double gpuMedianMs;
        }
        [Serializable]public sealed class CounterSample{public string name,unit,state;public double median,p95,maximum;}
        [Serializable]sealed class Counter{public string name,category,unit;}
        [Serializable]sealed class Report{public List<Window> windows=new List<Window>();}
        sealed class Reader:IDisposable
        {
            public string Name,Unit;public ProfilerRecorder Recorder;public List<double> Values=new List<double>();
            public void Dispose()=>Recorder.Dispose();
        }
        static double Median(List<double> values)=>values.Count==0?0:values[values.Count/2];
        static double P95(List<double> values)=>values.Count==0?0:values[Math.Min(values.Count-1,(int)Math.Ceiling(values.Count*.95)-1)];
        public static IEnumerator Run(MandateCueBinding cues,string output,Action<bool,string> check)
        {
            var pool=cues.Pool;var report=new Report();var catalogue=new List<Counter>();var readers=new List<Reader>();
            var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
            foreach(var handle in handles)
            {
                var d=ProfilerRecorderHandle.GetDescription(handle);catalogue.Add(new Counter{name=d.Name,category=d.Category.ToString(),unit=d.UnitType.ToString()});
                if(d.Name=="Draw Calls Count"||d.Name=="SetPass Calls Count"||d.Name=="Batches Count"||d.Name=="Triangles Count"||d.Name=="Main Thread"||d.Name=="Render Thread")
                {
                    var recorder=ProfilerRecorder.StartNew(d.Category,d.Name,1);
                    readers.Add(new Reader{Name=d.Name,Unit=d.UnitType.ToString(),Recorder=recorder});
                }
            }
            File.WriteAllText(Path.Combine(output,"counter-catalogue.json"),JsonUtility.ToJson(new Catalogue{entries=catalogue},true));
            cues.enabled=false;pool.enabled=false;
            try
            {
                foreach(int requested in new[]{0,1,4,8})for(int repetition=0;repetition<3;repetition++)
                {
                    pool.Clear();int accepted=pool.Played,rejected=pool.Dropped;var simulation=new List<double>();var dispatch=new List<double>();var gpu=new List<double>();var timings=new FrameTiming[1];
                    foreach(var reader in readers)reader.Values.Clear();
                    var window=new Window{instrument="development player batchmode, real graphics, shared desktop",graphics=SystemInfo.graphicsDeviceType.ToString(),scope="Pool dispatch + manual scaled simulation only; render counters are scene-wide, not isolated GPU cost",requestedPerBurst=requested,repetition=repetition,frames=90};
                    for(int frame=0;frame<120;frame++)
                    {
                        var timer=System.Diagnostics.Stopwatch.StartNew();
                        if(frame%20==0)for(int i=0;i<requested;i++)pool.PlayFollowing(MandateCueBinding.EffectId((Edrath.Mandate.CurseTransitionKind)(i%3)),cues.transform.position+Vector3.right*(i%4)*.2f,cues.gameObject,1);
                        timer.Stop();if(frame>=30)dispatch.Add(timer.Elapsed.TotalMilliseconds);
                        timer.Restart();pool.Tick(1f/60);timer.Stop();if(frame>=30)simulation.Add(timer.Elapsed.TotalMilliseconds);
                        window.peakSlots=Mathf.Max(window.peakSlots,pool.Active);window.peakParticles=Mathf.Max(window.peakParticles,pool.LiveParticles);window.peakReserved=Mathf.Max(window.peakReserved,pool.Reserved);
                        FrameTimingManager.CaptureFrameTimings();
                        if(frame>=30)
                        {
                            foreach(var reader in readers)if(reader.Recorder.Valid)reader.Values.Add(reader.Recorder.LastValueAsDouble);
                            if(FrameTimingManager.GetLatestTimings(1,timings)>0&&timings[0].gpuFrameTime>0)gpu.Add(timings[0].gpuFrameTime);
                        }
                        yield return null;
                    }
                    simulation.Sort();dispatch.Sort();gpu.Sort();window.simulationMedianMs=Median(simulation);window.simulationP95Ms=P95(simulation);window.simulationMaxMs=simulation[simulation.Count-1];
                    window.dispatchMedianMs=Median(dispatch);window.dispatchP95Ms=P95(dispatch);window.dispatchMaxMs=dispatch[dispatch.Count-1];window.accepted=pool.Played-accepted;window.rejected=pool.Dropped-rejected;window.cachedSlots=pool.Created;window.gpuTimingSamples=gpu.Count;window.gpuMedianMs=Median(gpu);
                    foreach(var reader in readers)
                    {
                        reader.Values.Sort();double max=reader.Values.Count==0?0:reader.Values[reader.Values.Count-1];
                        window.counters.Add(new CounterSample{name=reader.Name,unit=reader.Unit,state=!reader.Recorder.Valid?"unavailable":max==0?"exposed but all zero; unavailable measurement":"observed scene-wide",median=Median(reader.Values),p95=P95(reader.Values),maximum=max});
                    }
                    report.windows.Add(window);File.WriteAllText(Path.Combine(output,"performance.json"),JsonUtility.ToJson(report,true));
                    check(window.peakSlots<=12&&window.peakReserved<=256&&window.peakParticles<=256&&window.cachedSlots<=40,"Bounded pool stress "+requested+" / "+repetition);
                }
            }
            finally{pool.Clear();pool.enabled=true;cues.enabled=true;foreach(var reader in readers)reader.Dispose();}
        }
        [Serializable]sealed class Catalogue{public List<Counter> entries;}
    }
}
