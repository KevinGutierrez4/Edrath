using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Edrath.Veldrath
{
    // Verification-only sampler, created explicitly by the acceptance journey. No normal gameplay instance.
    [DefaultExecutionOrder(int.MaxValue)]public sealed class RegionalPerformanceProbe:MonoBehaviour
    {
        [Serializable]sealed class Window{public string instrument,device,scope;public int width,height,frames,firstFrame,lastFrame,window;public double medianMs,p95Ms,worstMs;public long drawMedian;public bool drawCounterAvailable,drawZeroAll;}
        readonly Stopwatch watch=Stopwatch.StartNew();readonly List<double> frameTimes=new List<double>();readonly List<long> draws=new List<long>();ProfilerRecorder draw;string path,scope;int warm=30,window,first;double prior;
        public bool Done{get;private set;}
        public void Begin(string folder,string label)
        {
            path=folder;scope=label;var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);var descriptions=handles.Select(ProfilerRecorderHandle.GetDescription).ToArray();File.WriteAllLines(folder+"/PerfCounters.txt",descriptions.Select(d=>d.Category.Name+"/"+d.Name));
            var available=descriptions.FirstOrDefault(d=>d.Category.Name=="Render"&&d.Name=="Draw Calls Count");if(!string.IsNullOrEmpty(available.Name))draw=ProfilerRecorder.StartNew(available.Category,available.Name,1);
            prior=watch.Elapsed.TotalMilliseconds;
        }
        void LateUpdate()
        {
            double now=watch.Elapsed.TotalMilliseconds,ms=now-prior;prior=now;if(path==null||Done)return;if(warm-->0)return;if(frameTimes.Count==0)first=Time.frameCount;
            frameTimes.Add(ms);if(draw.Valid)draws.Add(draw.LastValue);if(frameTimes.Count<90)return;
            var sorted=frameTimes.OrderBy(v=>v).ToArray();var sortedDraws=draws.OrderBy(v=>v).ToArray();var row=new Window{instrument=Application.isEditor?(Application.isBatchMode?"editor-batchmode-graphics":"editor-windowed"):(Application.isBatchMode?"player-dev-batchmode-graphics":"player-dev-windowed"),device=SystemInfo.graphicsDeviceName,width=Screen.width,height=Screen.height,scope=scope,frames=90,firstFrame=first,lastFrame=Time.frameCount,window=++window,medianMs=sorted[45],p95Ms=sorted[85],worstMs=sorted[89],drawCounterAvailable=draw.Valid,drawZeroAll=draw.Valid&&draws.All(v=>v==0),drawMedian=sortedDraws.Length>0?sortedDraws[sortedDraws.Length/2]:-1};
            File.AppendAllText(path+"/Performance.jsonl",JsonUtility.ToJson(row)+"\n");frameTimes.Clear();draws.Clear();if(window==3){Done=true;if(draw.Valid)draw.Dispose();}
        }
        void OnDestroy(){if(draw.Valid)draw.Dispose();}
    }
}
