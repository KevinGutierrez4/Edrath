using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Nivoria
{
    // Original deterministic environmental audio. Six owned voices, no global listener/mixer changes.
    public sealed class NivoriaWeather : MonoBehaviour
    {
        readonly List<AudioClip> clips=new List<AudioClip>();
        AudioSource wind,fire,ice,step;AudioClip snowStep,iceStep,creak;
        ParticleSystem snow,flames;Material particleMaterial;
        Transform follow;Vector3 previous;float walked,nextCreak;bool wasActive;
        public int ParticleBudget=>204;
        public int VoiceBudget=>4;
        public bool Running=>wasActive;
        public void Configure(Transform target,Vector3 hearth)
        {
            follow=target;previous=target.position;
            wind=Source("PolarWind",Sound("wind",8,7),true,.22f);fire=Source("ShelterFire",Sound("fire",4,31),true,.18f);
            fire.spatialBlend=1;fire.minDistance=2;fire.maxDistance=18;fire.transform.position=hearth;
            ice=Source("IceCreak",null,false,.2f);step=Source("SnowFootsteps",null,false,.24f);
            snowStep=Sound("snow",.22f,11);iceStep=Sound("stepIce",.26f,17);creak=Sound("creak",1.8f,23);
            particleMaterial=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")){name="NivoriaSnowParticles"};
            snow=Particles("WindSnow",target.position+Vector3.up*6,180,30,4,.035f,new Color(.88f,.96f,1,.65f));
            var shape=snow.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(30,7,30);
            var velocity=snow.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=-2.4f;velocity.y=-1.1f;velocity.z=.8f;
            flames=Particles("ShelterFlames",hearth+Vector3.up*.2f,24,12,.7f,.18f,new Color(1,.45f,.08f,.8f));
            var fshape=flames.shape;fshape.shapeType=ParticleSystemShapeType.Cone;fshape.radius=.25f;fshape.angle=12;
            var fmain=flames.main;fmain.startSpeed=.8f;
        }
        ParticleSystem Particles(string name,Vector3 position,int cap,float rate,float life,float size,Color color)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);go.transform.position=position;var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.maxParticles=cap;main.startLifetime=life;main.startSpeed=0;main.startSize=size;main.startColor=color;main.simulationSpace=ParticleSystemSimulationSpace.World;main.playOnAwake=false;
            var emission=ps.emission;emission.rateOverTime=rate;
            var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=particleMaterial;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            return ps;
        }
        AudioSource Source(string name,AudioClip clip,bool loop,float gain)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.clip=clip;source.loop=loop;source.volume=gain;source.priority=loop?220:180;return source;
        }
        public void Tick(bool active,bool interior,bool sheltered,float exposure)
        {
            if(follow==null)return;
            if(!active){if(wasActive){wind.Pause();fire.Pause();ice.Pause();step.Pause();snow.Pause();flames.Pause();}wasActive=false;previous=follow.position;return;}
            if(!wasActive){if(wind.time>0)wind.UnPause();else wind.Play();if(fire.time>0)fire.UnPause();else fire.Play();ice.UnPause();step.UnPause();snow.Play();flames.Play();}wasActive=true;
            wind.volume=Mathf.MoveTowards(wind.volume,interior?.055f:sheltered?.08f:.22f,Time.deltaTime*.1f);
            snow.transform.position=follow.position+Vector3.up*6;var emission=snow.emission;emission.enabled=!interior&&!sheltered;
            if(interior)snow.Clear();
            float distance=Vector3.ProjectOnPlane(follow.position-previous,Vector3.up).magnitude;previous=follow.position;
            if(distance<2){walked+=distance;if(walked>.85f){walked=0;step.pitch=.93f+.12f*Mathf.Sin(Time.time*7);step.clip=interior?iceStep:snowStep;step.Play();}}else walked=0;
            if(Time.time>nextCreak&&!sheltered){nextCreak=Time.time+12+4*Mathf.Sin(Time.time);ice.clip=creak;ice.Play();}
        }
        public static float[] Samples(string kind,int rate,float duration,int seed)
        {
            int count=Mathf.RoundToInt(rate*duration);var samples=new float[count];var rng=new System.Random(seed);float low=0,mid=0;
            for(int i=0;i<count;i++){
                float t=(float)i/rate,n=(float)(rng.NextDouble()*2-1);low+=.025f*(n-low);mid+=.36f*(n-mid);
                float envelope=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.012f)/2)*Mathf.Min(1,(duration-t)/.035f);
                float s=kind=="wind"?low*(.45f+.2f*Mathf.Sin(2*Mathf.PI*t/duration)):
                    kind=="fire"?(mid*.14f+Mathf.Pow(Mathf.Abs(n),24)*low*.8f):
                    kind=="creak"?(Mathf.Sin(t*(220+80*Mathf.Sin(t*4)))*.12f+low*.6f)*Mathf.Sin(Mathf.PI*t/duration):
                    (mid*.5f+low*.6f)*Mathf.Exp(-t*(kind=="snow"?19:13));
                samples[i]=Mathf.Clamp(s*envelope,-.7f,.7f);
            }
            // Raised-cosine ends avoid hard seams, including noise loop joins.
            if(kind=="wind"||kind=="fire")for(int i=0;i<Mathf.Min(rate/8,count/2);i++){
                float f=.5f-.5f*Mathf.Cos(Mathf.PI*i/(rate/8));samples[i]*=f;samples[count-1-i]*=f;}
            return samples;
        }
        AudioClip Sound(string kind,float seconds,int seed){const int rate=22050;var s=Samples(kind,rate,seconds,seed);var clip=AudioClip.Create("Nivoria_"+kind,s.Length,1,rate,false);clip.SetData(s,0);clips.Add(clip);return clip;}
        void OnDisable(){if(wind!=null){wind.Stop();fire.Stop();ice.Stop();step.Stop();snow.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);flames.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}wasActive=false;}
        void OnDestroy(){foreach(var clip in clips)if(clip!=null)Destroy(clip);if(particleMaterial!=null)Destroy(particleMaterial);}
    }
}
