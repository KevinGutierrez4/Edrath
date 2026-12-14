using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.SceneFlow;
using NUnit.Framework;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    // Test-only sampler. Stopwatch boundaries are after production LateUpdates.
    [DefaultExecutionOrder(10000)]public sealed class RegionalForestFrameWindow:MonoBehaviour
    {
        public bool Sampling;public int Remaining;public readonly List<double> Milliseconds=new List<double>();
        readonly Stopwatch clock=Stopwatch.StartNew();double previous;
        public Action RecordCounters;
        public void Begin(int frames){Milliseconds.Clear();Remaining=frames;previous=clock.Elapsed.TotalMilliseconds;Sampling=true;}
        void LateUpdate(){if(!Sampling)return;double now=clock.Elapsed.TotalMilliseconds;Milliseconds.Add(now-previous);previous=now;RecordCounters?.Invoke();if(--Remaining==0)Sampling=false;}
    }
    public sealed class RegionalForestCostJourney
    {
        [Serializable]sealed class Counter{public string name,unit;public double median,p95;}
        [Serializable]sealed class Window{public string instrument="editor-windowed",mode;public int repeat,frames,submittedInstances,submittedBatches,firstFrame,lastFrame;public double medianMs,p95Ms,worstMs;public List<Counter> counters=new List<Counter>();}
        [Serializable]sealed class Report{public string scope="Same fixed game-camera view; regional foliage ON/OFF only, colliders and original F7 retained.30warm+90sample frames, three pairs, uncapped Stopwatch at LateUpdate. Editor includes Editor overhead; not GPU/native benchmark, memory saving or full regional performance approval.",unity,device;public bool instancing;public int screenWidth,screenHeight;public Vector3 camera;public List<string> available=new List<string>();public List<Window> windows=new List<Window>();}
        string root,priorRoot,priorAppearance;VeldrathWorldDirector world;
        IEnumerator Wait(Func<bool> ready,string label){float until=Time.realtimeSinceStartup+55;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            root=Path.GetFullPath("Docs/Phase9/Evidence/RegionalForestCost/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True);
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Campaign");world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
        }
        [UnityTest]public IEnumerator ThreePairedWindowsMeasureRegionalFoliageRenderingCostOnly()
        {
            var forest=Object.FindObjectsByType<Transform>().Single(t=>t.name=="VeldrathRegionalForest");var batches=forest.GetComponentsInChildren<VeldrathGrassBatch>();var route=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads").Routes[2];world.Host.Arena.Player.Teleport(route.Points[route.Points.Length/2]+Vector3.up*.04f,Quaternion.identity);world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;
            int oldVsync=QualitySettings.vSyncCount,oldTarget=Application.targetFrameRate;var sampler=new GameObject("ForestFrameWindowTestOnly").AddComponent<RegionalForestFrameWindow>();var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);var report=new Report{unity=Application.unityVersion,device=SystemInfo.graphicsDeviceName,instancing=SystemInfo.supportsInstancing,screenWidth=Screen.width,screenHeight=Screen.height,camera=world.Host.Arena.Binding.CameraRig.Output.transform.position};
            var recorders=new List<(ProfilerRecorder recorder,string name,string unit,List<double> values)>();
            foreach(var h in handles){var d=ProfilerRecorderHandle.GetDescription(h);report.available.Add(d.Category.Name+"/"+d.Name+"/"+d.UnitType);if(new[]{"Draw Calls Count","Batches Count","Triangles Count","Main Thread","Render Thread","GC Allocated In Frame","Total Used Memory"}.Contains(d.Name)){var recorder=ProfilerRecorder.StartNew(d.Category,d.Name,1);if(recorder.Valid)recorders.Add((recorder,d.Name,d.UnitType.ToString(),new List<double>()));else recorder.Dispose();}}
            sampler.RecordCounters=()=>{foreach(var r in recorders)r.values.Add(r.recorder.LastValueAsDouble);};
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            try
            {
                for(int repeat=0;repeat<3;repeat++)for(int mode=0;mode<2;mode++)
                {
                    foreach(var b in batches)b.enabled=mode==1;for(int warm=0;warm<30;warm++)yield return null;foreach(var r in recorders)r.values.Clear();int first=Time.frameCount;sampler.Begin(90);yield return Wait(()=>!sampler.Sampling,"Complete90-frame window");
                    var times=sampler.Milliseconds.OrderBy(v=>v).ToArray();Assert.That(times.Length,Is.EqualTo(90));var w=new Window{mode=mode==1?"forest-on":"forest-off",repeat=repeat,frames=90,firstFrame=first,lastFrame=Time.frameCount,medianMs=times[45],p95Ms=times[85],worstMs=times[89],submittedInstances=mode==1?batches.Sum(b=>b.SubmittedInstances):0,submittedBatches=mode==1?batches.Sum(b=>b.SubmittedBatches):0};
                    foreach(var r in recorders){var values=r.values.OrderBy(v=>v).ToArray();Assert.That(values.Length,Is.EqualTo(90));w.counters.Add(new Counter{name=r.name,unit=r.unit,median=values[45],p95=values[85]});}if(mode==1)Assert.That(w.submittedInstances,Is.GreaterThan(0));report.windows.Add(w);
                }
                Assert.That(report.windows.Count,Is.EqualTo(6));File.WriteAllText(root+"/windows.json",JsonUtility.ToJson(report,true));
                // Captures happen outside the timing windows and retain the same camera.
                foreach(bool enabled in new[]{false,true}){foreach(var b in batches)b.enabled=enabled;yield return null;yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(root+"/"+(enabled?"forest-on":"forest-off")+"-window.png",image.EncodeToPNG());Object.Destroy(image);}
                File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Six honest Editor cost windows, no threshold/native/GPU/final performance approval\"}");
            }
            finally{sampler.Sampling=false;foreach(var r in recorders)r.recorder.Dispose();foreach(var b in batches)b.enabled=true;QualitySettings.vSyncCount=oldVsync;Application.targetFrameRate=oldTarget;Object.Destroy(sampler.gameObject);}
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;}
    }
}
