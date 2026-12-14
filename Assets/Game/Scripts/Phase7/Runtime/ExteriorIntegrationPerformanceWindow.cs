using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
namespace Edrath.Veldrath
{
    // Diagnostic only, explicitly driven. No windows or profiler connections are opened.
    [DefaultExecutionOrder(int.MaxValue)]public sealed class ExteriorIntegrationPerformanceWindow:MonoBehaviour
    {
        [Serializable]public sealed class Metric{public string name,unit;public double median,p95,max,mean;}
        [Serializable]public sealed class Window{public string label,mode,device,unity,screen;public int frames=90,warmup=30,seed=10010;public Metric frameMs;public List<Metric> counters=new List<Metric>();public List<string> missing=new List<string>(),zeroAll=new List<string>();}
        [Serializable]sealed class Catalogue{public List<string> available=new List<string>();}
        readonly List<ProfilerRecorder> recorders=new List<ProfilerRecorder>();readonly List<string> names=new List<string>(),units=new List<string>();readonly List<List<double>> values=new List<List<double>>();readonly List<double> times=new List<double>();readonly List<string> missing=new List<string>();
        readonly Stopwatch timer=new Stopwatch();Camera camera;RenderTexture texture,previous;string output,label;int warm=30,window;bool done;
        public static IEnumerator Sample(Camera camera,string folder,string label)
        {
            if(!Application.isEditor&&Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-exterior-integration-check")<0)yield break;
            var go=new GameObject("ExteriorIntegrationDiagnosticProfiler");var sampler=go.AddComponent<ExteriorIntegrationPerformanceWindow>();
            try{sampler.Begin(camera,folder,label);while(!sampler.done)yield return null;}finally{sampler.Dispose();Destroy(go);}
        }
        void Begin(Camera view,string folder,string situation)
        {
            camera=view;output=folder;label=situation;Directory.CreateDirectory(output);var catalogue=new Catalogue();var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
            var wanted=new HashSet<string>{"Draw Calls Count","Batches Count","SetPass Calls Count","Triangles Count","GC Allocated In Frame","Main Thread","Render Thread","WaitForTargetFPS","BehaviourUpdate","LateBehaviourUpdate","PlayerLoop","GC.Collect","Total Used Memory","Mesh Memory","Texture Memory"};
            foreach(var handle in handles){if(!handle.Valid)continue;var d=ProfilerRecorderHandle.GetDescription(handle);string key=d.Category.Name+"/"+d.Name;catalogue.available.Add(key+" | "+d.UnitType);if(!wanted.Contains(d.Name)&&!(d.Category.Name=="Render"&&(d.Name.Contains("Draw Calls Count")||d.Name.Contains("Batches Count"))))continue;var recorder=ProfilerRecorder.StartNew(d.Category,d.Name,1);if(!recorder.Valid){missing.Add(key);recorder.Dispose();continue;}recorders.Add(recorder);names.Add(key);units.Add(d.UnitType.ToString());values.Add(new List<double>(90));wanted.Remove(d.Name);}
            foreach(var absent in wanted)missing.Add(absent);string file=Path.Combine(output,label+"-catalogue.json");if(File.Exists(file))throw new IOException("Preserve profiling evidence");File.WriteAllText(file,JsonUtility.ToJson(catalogue,true));
            texture=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);timer.Start();
        }
        void LateUpdate()
        {
            if(done||camera==null)return;double elapsed=timer.Elapsed.TotalMilliseconds;timer.Restart();if(texture!=null){previous=camera.targetTexture;try{camera.targetTexture=texture;camera.Render();}finally{camera.targetTexture=previous;}}
            if(warm-->0)return;times.Add(elapsed);for(int i=0;i<recorders.Count;i++)values[i].Add(recorders[i].LastValueAsDouble);if(times.Count<90)return;
            var row=new Window{label=label+"-"+window,mode=Application.isEditor?"editor-batch-offscreen-d3d11":texture!=null?"player-release-batch-offscreen-d3d11":"player-release-batch-camera-d3d11",device=SystemInfo.graphicsDeviceName+"/"+SystemInfo.graphicsDeviceType,unity=Application.unityVersion,screen=texture!=null?"1280x720":Screen.width+"x"+Screen.height,frameMs=Stats("Frame interval","ms",times),missing=new List<string>(missing)};
            for(int i=0;i<recorders.Count;i++){var metric=Stats(names[i],units[i],values[i]);if(metric.max==0)row.zeroAll.Add(names[i]);row.counters.Add(metric);values[i].Clear();}
            string path=Path.Combine(output,row.label+".json");if(File.Exists(path))throw new IOException("Fresh profiling window required");File.WriteAllText(path,JsonUtility.ToJson(row,true));UnityEngine.Debug.Log("[EXTERIOR_PERF] "+row.label+" median="+row.frameMs.median.ToString("F2")+" p95="+row.frameMs.p95.ToString("F2"));times.Clear();if(++window==3){done=true;return;}warm=30;
        }
        static Metric Stats(string name,string unit,List<double> source){var a=source.ToArray();Array.Sort(a);double sum=0;foreach(var v in a)sum+=v;return new Metric{name=name,unit=unit,median=(a[44]+a[45])*.5,p95=a[85],max=a[89],mean=sum/a.Length};}
        void Dispose(){foreach(var recorder in recorders)recorder.Dispose();recorders.Clear();if(texture!=null){RenderTexture.ReleaseTemporary(texture);texture=null;}}
        void OnDestroy(){Dispose();}
    }
}
