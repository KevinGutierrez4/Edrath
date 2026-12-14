using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine.SceneManagement;
using Debug=UnityEngine.Debug;

namespace Edrath.CartoonFXGallery.Editor
{
    public static partial class CartoonFXGalleryTasks
    {
        const string TestKey="Edrath.CFX.Tests";
        static TestRunnerApi api;
        static IEnumerator job;
        static string jobRun;
        static string jobCommand;
        [Serializable] sealed class Metric
        {
            public string id,title;public int peakOriginal,peakAdapted,systems,capacity,materials;
            public float boundsOriginal,boundsAdapted,coverage,meanOverlap,maxOverlap;
        }
        [Serializable] sealed class Metrics { public string instrument="Editor offscreen URP, fixed 1/60 simulation; no window activation";public List<Metric> effects=new List<Metric>(); }
        [Serializable] sealed class PerfWindow
        {
            public string label,instrument="Editor offscreen synchronous CPU simulation + render submission (not GPU time, not gameplay FPS)";
            public int repetition,instances,frames,peakParticles;public double medianMs,p95Ms,maxMs;
        }
        [Serializable] sealed class Performance {public string unity,device,graphics;public List<PerfWindow>windows=new List<PerfWindow>();}
        static void RunTests(string runId,bool play)
        {
            if(SessionState.GetString(TestKey,"").Length>0)throw new InvalidOperationException("Gallery tests already running");
            if(api==null){api=ScriptableObject.CreateInstance<TestRunnerApi>();api.hideFlags=HideFlags.HideAndDontSave;api.RegisterCallbacks(new TestCallbacks());}
            SessionState.SetString(TestKey,runId);
            api.Execute(new ExecutionSettings(new Filter{testMode=play?TestMode.PlayMode:TestMode.EditMode,groupNames=play?new[]{"^Edrath.CartoonFXGallery.Tests."}:new[]{"^Edrath.CartoonFXGallery.Tests.","^Edrath.Enemies.Tests."}}));
        }
        static void RegisterGalleryTestCallbacks()
        {
            api=ScriptableObject.CreateInstance<TestRunnerApi>();api.hideFlags=HideFlags.HideAndDontSave;api.RegisterCallbacks(new TestCallbacks());
        }
        sealed class TestCallbacks:ICallbacks
        {
            public void RunStarted(ITestAdaptor t){}public void TestStarted(ITestAdaptor t){}public void TestFinished(ITestResultAdaptor r){}
            public void RunFinished(ITestResultAdaptor result)
            {
                string id=SessionState.GetString(TestKey,"");if(id.Length==0)return;SessionState.EraseString(TestKey);
                TestRunnerApi.SaveResultToFile(result,Path.GetFullPath(OutputFor(id)+"/"+id+".xml"));
                WriteResult(id,"tests",result.FailCount==0&&result.PassCount>0,"Passed="+result.PassCount+" failed="+result.FailCount+" skipped="+result.SkipCount);
            }
        }
        static void StartJob(string command,string runId)
        {
            if(job!=null)throw new InvalidOperationException("Gallery verification already running");
            jobRun=runId;jobCommand=command;job=command=="capture"?Capture(runId):Measure(runId);EditorApplication.update+=TickJob;
        }
        static void TickJob()
        {
            try {if(job.MoveNext())return; FinishJob(true,"Completed; see run directory.");}
            catch(Exception e){(job as IDisposable)?.Dispose();FinishJob(false,e.ToString());Debug.LogException(e);}
        }
        static void FinishJob(bool success,string message){EditorApplication.update-=TickJob;job=null;WriteResult(jobRun,jobCommand,success,message);}
        static CartoonFXGalleryController OpenGallery(out Scene scene)
        {
            scene=EditorSceneManager.OpenPreviewScene(ScenePath);
            var controller=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CartoonFXGalleryController>()).Single();
            controller.previewCamera.scene=scene;controller.adaptationCamera.scene=scene;return controller;
        }
        internal static void Render(Camera camera,RenderTexture rt)
        {
            var request=new RenderPipeline.StandardRequest{destination=rt};
            if(!RenderPipeline.SupportsRenderRequest(camera,request))throw new NotSupportedException("URP offscreen standard render request not supported");
            RenderPipeline.SubmitRenderRequest(camera,request);
        }
        static Texture2D Read(RenderTexture rt,bool floating=false)
        {
            var previous=RenderTexture.active;RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,floating?TextureFormat.RGBAFloat:TextureFormat.RGB24,false,floating);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=previous;return tex;
        }
        static void Pair(Camera left,Camera right,string path)
        {
            var rt=new RenderTexture(640,480,24);rt.Create();Texture2D l=null,r=null,pair=null;
            try
            {
                Render(left,rt);l=Read(rt);Render(right,rt);r=Read(rt);
                pair=new Texture2D(1280,480,TextureFormat.RGB24,false);pair.SetPixels(0,0,640,480,l.GetPixels());pair.SetPixels(640,0,640,480,r.GetPixels());pair.Apply();File.WriteAllBytes(path,pair.EncodeToPNG());
            }
            finally{if(l!=null)UnityEngine.Object.DestroyImmediate(l);if(r!=null)UnityEngine.Object.DestroyImmediate(r);if(pair!=null)UnityEngine.Object.DestroyImmediate(pair);rt.Release();UnityEngine.Object.DestroyImmediate(rt);}
        }
        static void Overdraw(GalleryEffectInstance fx,Camera camera,Metric metric,Scene scene)
        {
            var renderers=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).ToArray();
            var enabled=renderers.Select(r=>r.enabled).ToArray();var particles=fx.Root.GetComponentsInChildren<ParticleSystemRenderer>(true);var materials=particles.Select(p=>p.sharedMaterials).ToArray();
            var mat=new Material(Shader.Find("Hidden/Edrath/Gallery/GeometricOverdraw"));var rt=new RenderTexture(320,240,24,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);rt.Create();var background=camera.backgroundColor;Texture2D tex=null;
            try
            {
                foreach(var r in renderers)r.enabled=false;
                for(int i=0;i<particles.Length;i++){particles[i].enabled=true;particles[i].sharedMaterials=Enumerable.Repeat(mat,Mathf.Max(1,materials[i].Length)).ToArray();}
                camera.backgroundColor=Color.black;Render(camera,rt);tex=Read(rt,true);var pixels=tex.GetPixels();int covered=0;double total=0;float max=0;
                foreach(var p in pixels){if(p.r>.01f){covered++;total+=p.r;max=Mathf.Max(max,p.r);}}
                metric.coverage=(float)covered/pixels.Length;metric.meanOverlap=covered>0?(float)(total/covered):0;metric.maxOverlap=max;
            }
            finally
            {
                camera.backgroundColor=background;
                for(int i=0;i<particles.Length;i++)particles[i].sharedMaterials=materials[i];
                for(int i=0;i<renderers.Length;i++)renderers[i].enabled=enabled[i];
                if(tex!=null)UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(mat);
            }
        }
        static IEnumerator Capture(string runId)
        {
            string output=OutputFor(runId)+"/"+runId;Directory.CreateDirectory(output);var metrics=new Metrics();Scene scene=default;
            var originalScene=SceneManager.GetActiveScene();bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
            try
            {
                var c=OpenGallery(out scene);
                foreach(var e in c.catalogue.entries)
                {
                    if(runId.StartsWith("cfx-art-")&&(!e.selected||e.decision=="DESCARTAR"))continue;
                    using(var left=new GalleryEffectInstance(e.original,c.previews,new Vector3(-2.45f,e.previewHeight,0),1,29))
                    using(var right=new GalleryEffectInstance(e.adaptation!=null?e.adaptation:e.original,c.previews,new Vector3(2.45f,e.previewHeight,0),1))
                    {
                        var m=new Metric{id=e.id,title=e.title,systems=right.Systems.Length,capacity=right.Systems.Sum(p=>p.main.maxParticles),materials=right.Root.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Distinct().Count()};
                        float[] samples=e.selected?new[]{.08f,.2f,.45f,.85f,1.4f}:new[]{.2f};
                        foreach(float time in samples)
                        {
                            left.Seek(time,3);right.Seek(time,e.duration);m.peakOriginal=Mathf.Max(m.peakOriginal,left.ParticleCount);m.peakAdapted=Mathf.Max(m.peakAdapted,right.ParticleCount);
                            Pair(c.previewCamera,c.adaptationCamera,output+"/"+e.id+"-"+Mathf.RoundToInt(time*1000)+".png");yield return null;
                        }
                        left.Seek(.2f,3);right.Seek(.2f,e.duration);
                        m.boundsOriginal=Extent(left.Root);m.boundsAdapted=Extent(right.Root);
                        if(e.selected)Overdraw(right,c.adaptationCamera,m,scene);
                        metrics.effects.Add(m);
                    }
                    yield return null;
                }
                File.WriteAllText(output+"/Metrics.json",JsonUtility.ToJson(metrics,true));
            }
            finally{ShaderUtil.allowAsyncCompilation=async;if(scene.IsValid()&&scene.isLoaded)EditorSceneManager.ClosePreviewScene(scene);if(originalScene.IsValid()&&originalScene.isLoaded)SceneManager.SetActiveScene(originalScene);}
        }
        static float Extent(GameObject go){var rs=go.GetComponentsInChildren<Renderer>();if(rs.Length==0)return 0;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return Mathf.Max(b.size.x,b.size.y);}
        static IEnumerator Measure(string runId)
        {
            string output=OutputFor(runId)+"/"+runId;Directory.CreateDirectory(output);var report=new Performance{unity=Application.unityVersion,device=SystemInfo.graphicsDeviceName,graphics=SystemInfo.graphicsDeviceType.ToString()};Scene scene=default;
            var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
            File.WriteAllLines(output+"/CounterCatalogue.txt",handles.Where(h=>h.Valid).Select(h=>ProfilerRecorderHandle.GetDescription(h)).Select(d=>d.Category.Name+"/"+d.Name+" "+d.UnitType));
            bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
            var active=new List<GalleryEffectInstance>();var rt=new RenderTexture(768,512,24);rt.Create();
            try
            {
                var c=OpenGallery(out scene);var selected=c.catalogue.entries.Where(e=>e.selected).ToArray();
                foreach(int count in new[]{0,1,8,16})for(int repetition=0;repetition<3;repetition++)
                {
                    active.Clear();
                    for(int i=0;i<count;i++)active.Add(new GalleryEffectInstance(selected[i%selected.Length].adaptation,c.previews,new Vector3(2.45f+(i%4-1.5f)*.4f,selected[i%selected.Length].previewHeight,(i/4)*.25f),1));
                    var samples=new List<double>();int peak=0;
                    for(int f=0;f<120;f++)
                    {
                        var watch=Stopwatch.StartNew();
                        for(int i=0;i<active.Count;i++){var fx=active[i];float duration=selected[i%selected.Length].duration;if(fx.Time>Mathf.Min(1.5f,duration+.1f))fx.Restart();fx.Step(1f/60,duration);}
                        Render(c.adaptationCamera,rt);watch.Stop();
                        if(f>=30){samples.Add(watch.Elapsed.TotalMilliseconds);peak=Mathf.Max(peak,active.Sum(a=>a.ParticleCount));}
                        yield return null;
                    }
                    samples.Sort();report.windows.Add(new PerfWindow{label=count==0?"baseline":"adapted-"+count,instances=count,repetition=repetition,frames=samples.Count,peakParticles=peak,medianMs=samples[samples.Count/2],p95Ms=samples[(int)(samples.Count*.95)],maxMs=samples.Last()});
                    foreach(var fx in active)fx.Dispose();active.Clear();
                }
                File.WriteAllText(output+"/Performance.json",JsonUtility.ToJson(report,true));
            }
            finally{foreach(var fx in active)fx.Dispose();rt.Release();UnityEngine.Object.DestroyImmediate(rt);ShaderUtil.allowAsyncCompilation=async;if(scene.IsValid()&&scene.isLoaded)EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
