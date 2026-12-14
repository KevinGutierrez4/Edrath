#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Edrath.Dev.VFX.Tests
{
    public sealed class LabQualityJourney
    {
        [Serializable]public sealed class EffectProof{public string effect;public int frames,peakParticles,peakVertices;public bool stopped,pooled,pauseStable;}
        [Serializable]public sealed class Metric{public string label,unit;public long median,p95,max;public int samples;}
        [Serializable]public sealed class Proof{public bool success;public string unity,device,api,scope;public int shaderErrors,poolMisses;public List<EffectProof> effects=new List<EffectProof>();public List<Metric> metrics=new List<Metric>();}
        readonly Proof proof=new Proof();string folder;
        void Capture(Camera camera,string path,int width=1280,int height=720)
        {
            Assert.False(File.Exists(path));var previous=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);Texture2D tex=null;
            try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());}
            finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);if(tex!=null)UnityEngine.Object.Destroy(tex);}
        }
        Metric Summarize(string name,string unit,List<long> values)
        {values.Sort();return new Metric{label=name,unit=unit,median=values[values.Count/2],p95=values[Mathf.Min(values.Count-1,Mathf.CeilToInt(values.Count*.95f)-1)],max=values[values.Count-1],samples=values.Count};}
        IEnumerator Measure(VFXLaboratory lab,bool active)
        {
            lab.Clear();lab.ManualSimulation=false;lab.AutoRepeat=false;if(active)for(int k=0;k<4;k++)lab.Trigger(k);
            using(var main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1))
            using(var draw=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count",1))
            using(var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1))
            {
                var times=new List<long>(1000);var draws=new List<long>(1000);var allocs=new List<long>(1000);float start=Time.realtimeSinceStartup;
                while(Time.realtimeSinceStartup-start<4){yield return null;if(main.Valid)times.Add(main.LastValue);if(draw.Valid)draws.Add(draw.LastValue);if(gc.Valid)allocs.Add(gc.LastValue);}
                string label=active?"Editor four effects":"Editor baseline";if(times.Count>0)proof.metrics.Add(Summarize(label+" Main Thread","ns",times));if(draws.Count>0)proof.metrics.Add(Summarize(label+" draw calls","count",draws));if(allocs.Count>0)proof.metrics.Add(Summarize(label+" total frame GC (Editor+harness included)","bytes",allocs));
            }
            lab.ManualSimulation=true;lab.Clear();
        }
        [UnityTest]public IEnumerator KeyboardControlsFocusReplayPauseAndOverview()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/EDRATH/Dev/VFXQualityTest/VFXQualityTest.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            var lab=UnityEngine.Object.FindAnyObjectByType<VFXLaboratory>();Assert.NotNull(lab);lab.AutoRepeat=false;var originalSettings=InputSystem.settings;var isolatedSettings=UnityEngine.Object.Instantiate(originalSettings);isolatedSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;isolatedSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;isolatedSettings.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;InputSystem.settings=isolatedSettings;var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
            try
            {
                for(int i=0;i<4;i++){InputSystem.QueueStateEvent(keyboard,new KeyboardState((Key)((int)Key.Digit1+i)));yield return null;yield return null;Assert.AreEqual(i,lab.Selected);Assert.Greater(lab.ActiveCount,0);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;}
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.P));yield return null;yield return null;Assert.True(lab.Paused);float clock=lab.Clock;yield return null;Assert.AreEqual(clock,lab.Clock);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.P));yield return null;yield return null;Assert.False(lab.Paused);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
                int requests=lab.SpawnRequests;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));yield return null;yield return null;Assert.Greater(lab.SpawnRequests,requests);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Digit0));yield return null;yield return null;Assert.AreEqual(-1,lab.Selected);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.X));yield return null;yield return null;Assert.Zero(lab.ActiveCount);LogAssert.NoUnexpectedReceived();
            }
            finally{InputSystem.RemoveDevice(keyboard);InputSystem.settings=originalSettings;UnityEngine.Object.Destroy(isolatedSettings);}
        }
        [UnityTest]public IEnumerator FourSpatialEffectsExecuteRenderResetAndReuse()
        {
            folder=Environment.GetEnvironmentVariable("EDRATH_VFX_RUN");Assert.IsNotEmpty(folder,"Fresh evidence folder required");Assert.False(Directory.Exists(folder));Directory.CreateDirectory(folder);
            EditorSceneManager.LoadSceneInPlayMode("Assets/EDRATH/Dev/VFXQualityTest/VFXQualityTest.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var lab=UnityEngine.Object.FindAnyObjectByType<VFXLaboratory>();Assert.NotNull(lab);yield return null;Assert.True(lab.Initialized);lab.AutoRepeat=false;lab.ManualSimulation=true;lab.Clear();
            foreach(string name in new[]{"ArcaneFilament","AshenVeil"}){var shader=UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/EDRATH/Dev/VFXQualityTest/Shaders/"+name+".shader");Assert.NotNull(shader);proof.shaderErrors+=UnityEditor.ShaderUtil.GetShaderMessages(shader).Count(m=>m.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error);}Assert.Zero(proof.shaderErrors);
            var volume=UnityEngine.Object.FindAnyObjectByType<UnityEngine.Rendering.Volume>();Assert.NotNull(volume.sharedProfile);Assert.True(volume.sharedProfile.components.All(c=>c!=null));Assert.AreEqual(2,volume.sharedProfile.components.Count);
            proof.unity=Application.unityVersion;proof.device=SystemInfo.graphicsDeviceName;proof.api=SystemInfo.graphicsDeviceType.ToString();proof.scope="Unity Editor PlayMode; deterministic geometry/particle capture at 30Hz. Separate realtime Editor benchmark with no capture; not a player/GPU certification. No production scene or gameplay integration.";
            for(int kind=0;kind<4;kind++)
            {
                lab.Clear();lab.Focus(kind);string name=((LabEffectKind)kind).ToString();string dir=folder+"/"+name;Directory.CreateDirectory(dir);var row=new EffectProof{effect=name};int objects=lab.GetComponentsInChildren<Transform>(true).Length;var sprites=lab.ReferenceSprites.Select(s=>s.sprite).ToArray();Assert.True(lab.Trigger(kind));
                for(int frame=0;frame<150;frame++)
                {
                    lab.Tick(1f/30);yield return null;row.peakParticles=Math.Max(row.peakParticles,lab.ParticleCount);row.peakVertices=Math.Max(row.peakVertices,lab.VertexCount);
                    Capture(lab.DemonstrationCamera,dir+"/"+frame.ToString("D4")+".png");row.frames++;
                    for(int i=0;i<sprites.Length;i++)Assert.AreSame(sprites[i],lab.ReferenceSprites[i].sprite,"VFX changed original sprite");
                }
                row.stopped=lab.ActiveCount==0&&lab.ParticleCount==0;Assert.True(row.stopped,name+" does not stop");Assert.Greater(row.peakVertices,100);Assert.Greater(row.peakParticles,10);Assert.AreEqual(objects,lab.GetComponentsInChildren<Transform>(true).Length,"Spawn allocated new scene objects");
                Assert.True(lab.Trigger(kind));lab.Tick(.2f);float clock=lab.Clock;lab.TogglePause();lab.Tick(.5f);row.pauseStable=lab.Clock==clock;Assert.True(row.pauseStable);lab.TogglePause();lab.Clear();Assert.Zero(lab.ActiveCount);Assert.Zero(lab.ParticleCount);
                for(int i=0;i<4;i++)Assert.True(lab.Trigger(kind));Assert.False(lab.Trigger(kind),"Bounded pool must reject overflow");lab.Clear();Assert.True(lab.Trigger(kind));row.pooled=true;lab.Tick(.6f);lab.Clear();proof.effects.Add(row);File.WriteAllText(folder+"/Partial.json",JsonUtility.ToJson(proof,true));
            }
            lab.Overview();lab.Clear();Capture(lab.DemonstrationCamera,folder+"/Overview.png",1440,900);
            // Warm all actual buffers before the capture-free realtime A/B window.
            for(int k=0;k<4;k++)lab.Trigger(k);for(int i=0;i<90;i++){lab.Tick(1f/30);yield return null;}lab.Clear();
            yield return Measure(lab,false);yield return Measure(lab,true);
            proof.poolMisses=lab.PoolMisses;proof.success=true;File.WriteAllText(folder+"/Result.json",JsonUtility.ToJson(proof,true));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
#endif
