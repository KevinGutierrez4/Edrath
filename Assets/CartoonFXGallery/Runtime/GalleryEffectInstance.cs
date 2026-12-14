using System;
using UnityEngine;

namespace Edrath.CartoonFXGallery
{
    /// <summary>Owns only disposable preview instances. Never writes source assets or global VFX settings.</summary>
    public sealed class GalleryEffectInstance : IDisposable
    {
        public GameObject Root { get; private set; }
        public ParticleSystem[] Systems { get; private set; }
        public float Time { get; private set; }
        readonly bool[] emission;
        public int ParticleCount { get { int count=0; foreach(var p in Systems) if(p!=null) count+=p.particleCount; return count; } }
        public GalleryEffectInstance(GameObject prefab, Transform parent, Vector3 position, float scale,int layer=30)
        {
            if(prefab==null) throw new ArgumentNullException(nameof(prefab));
            var gate = new GameObject("Preview staging"); gate.SetActive(false); gate.transform.SetParent(parent,false);
            Root = UnityEngine.Object.Instantiate(prefab, gate.transform);
            foreach(var t in Root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=layer;
            Root.transform.localPosition = position; Root.transform.localRotation = Quaternion.identity; Root.transform.localScale *= Mathf.Clamp(scale,0.1f,3f);
            // The vendor's lifecycle includes camera shake and self-destruction. The gallery supplies its own clock/lifecycle.
            foreach(var b in Root.GetComponentsInChildren<MonoBehaviour>(true))
                if(b!=null && b.GetType().FullName=="CartoonFX.CFXR_Effect") b.enabled=false;
            foreach(var light in Root.GetComponentsInChildren<Light>(true)) light.enabled=false;
            Systems=Root.GetComponentsInChildren<ParticleSystem>(true); emission=new bool[Systems.Length];
            for(int i=0;i<Systems.Length;i++)
            {
                var main=Systems[i].main; main.playOnAwake=false; main.useUnscaledTime=false; main.stopAction=ParticleSystemStopAction.None; main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
                Systems[i].useAutoRandomSeed=false; Systems[i].randomSeed=(uint)(1729+i*73); emission[i]=Systems[i].emission.enabled;
            }
            gate.SetActive(true); Restart();
        }
        public void Restart()
        {
            Time=0;
            for(int i=0;i<Systems.Length;i++)
            {
                var e=Systems[i].emission; e.enabled=emission[i];
                Systems[i].Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                Systems[i].Simulate(0,false,true,false); Systems[i].Pause(false);
            }
        }
        public void Step(float delta, float emissionWindow)
        {
            if(delta<=0) return;
            float end=Time+delta;
            foreach(var p in Systems)
            {
                if(p==null) continue;
                if(Time>=emissionWindow) { var e=p.emission; e.enabled=false; }
                p.Simulate(delta,false,false,false); p.Pause(false);
            }
            Time=end;
        }
        public void Seek(float time, float emissionWindow)
        {
            Restart();
            for(float remaining=Mathf.Clamp(time,0,12);remaining>0;)
            {float dt=Mathf.Min(1f/60,remaining);Step(dt,emissionWindow);remaining-=dt;}
        }
        public void Dispose()
        {
            if(Root==null) return;
            var gate=Root.transform.parent.gameObject;
            if(Application.isPlaying) UnityEngine.Object.Destroy(gate); else UnityEngine.Object.DestroyImmediate(gate);
            Root=null;
        }
    }
}
