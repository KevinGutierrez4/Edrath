using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Edrath.Veldrath.Tests
{
    [DefaultExecutionOrder(int.MaxValue)]public sealed class VeldrathQuestFrameSampler:MonoBehaviour
    {
        [Serializable]public sealed class Window
        {public string name,instrument,device;public int samples,firstFrame,lastFrame;public double medianMs,p95Ms,worstMs;public long gcBytes;public string[] counters;public long[] lastCounters;}
        public bool Done{get;private set;}public Window Result;
        readonly List<double> frames=new List<double>();readonly List<ProfilerRecorder> recorders=new List<ProfilerRecorder>();readonly List<string> names=new List<string>();
        Stopwatch clock;double last;int warmed;
        public void Begin(string label,string cataloguePath)
        {
            frames.Clear();names.Clear();recorders.Clear();warmed=0;Done=false;Result=new Window{name=label,instrument="editor-batchmode-d3d11",device=SystemInfo.graphicsDeviceName};
            var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);var rows=new List<string>();
            foreach(var handle in handles){var d=ProfilerRecorderHandle.GetDescription(handle);rows.Add(d.Category+"/"+d.Name+" "+d.UnitType);if(d.Name=="GC Allocated In Frame"||d.Name=="Draw Calls Count"){var recorder=ProfilerRecorder.StartNew(d.Category,d.Name,1);if(recorder.Valid){recorders.Add(recorder);names.Add(d.Name);}else recorder.Dispose();}}
            if(!File.Exists(cataloguePath))File.WriteAllLines(cataloguePath,rows);clock=Stopwatch.StartNew();last=0;enabled=true;
        }
        void LateUpdate()
        {
            if(clock==null||Done)return;double now=clock.Elapsed.TotalMilliseconds,delta=now-last;last=now;
            if(warmed++<30)return;if(frames.Count==0)Result.firstFrame=Time.frameCount;frames.Add(delta);
            for(int i=0;i<recorders.Count;i++)if(names[i]=="GC Allocated In Frame")Result.gcBytes+=recorders[i].LastValue;
            if(frames.Count<90)return;frames.Sort();Result.samples=90;Result.lastFrame=Time.frameCount;Result.medianMs=frames[45];Result.p95Ms=frames[85];Result.worstMs=frames[89];Result.counters=names.ToArray();Result.lastCounters=recorders.Select(r=>r.LastValue).ToArray();
            foreach(var recorder in recorders)recorder.Dispose();recorders.Clear();Done=true;enabled=false;
        }
        void OnDestroy(){foreach(var r in recorders)r.Dispose();}
    }
}
