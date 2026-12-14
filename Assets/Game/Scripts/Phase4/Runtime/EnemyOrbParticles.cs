using System.Collections.Generic;
using Edrath.UI;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Enemies
{
    // Shared presentation budget for charging and travelling enemy orbs, separate from impact debris.
    public sealed class EnemyOrbParticles:MonoBehaviour
    {
        public const int GlobalLimit=128,LocalLimit=32;
        static readonly List<EnemyOrbParticles> sources=new List<EnemyOrbParticles>();
        ParticleSystem particles;float debt;int sequence;
        public int Live=>particles!=null?particles.particleCount:0;
        public static int TotalLive{get{int sum=0;for(int i=sources.Count-1;i>=0;i--)if(sources[i]==null)sources.RemoveAt(i);else sum+=sources[i].Live;return sum;}}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetSources()=>sources.Clear();
        public void Configure(Material material)
        {
            if(particles==null)
            {
                particles=gameObject.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=particles.main;main.loop=false;main.playOnAwake=false;main.duration=1;main.maxParticles=LocalLimit;main.startLifetime=new ParticleSystem.MinMaxCurve(.4f,.7f);main.startSpeed=0;main.simulationSpace=ParticleSystemSimulationSpace.World;main.scalingMode=ParticleSystemScalingMode.Shape;
                var emission=particles.emission;emission.enabled=false;var shape=particles.shape;shape.enabled=false;
                var size=particles.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
                var color=particles.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.8f,0),new GradientAlphaKey(1,.15f),new GradientAlphaKey(0,1)});color.color=gradient;
                var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=Resources.Load<Mesh>("EnemyAbilities/Debris3D");renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                particles.useAutoRandomSeed=false;particles.randomSeed=1739;sources.Add(this);
            }
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;Clear();
        }
        public void Step(Vector3 at,Vector3 velocity,float radius,bool charging)
        {
            if(particles==null||Time.timeScale<=0)return;
            bool reduced=EdrathUiTheme.ReducedMotion;debt=Mathf.Min(4,debt+Time.deltaTime*(reduced?10:charging?38:60));
            int count=Mathf.Min((int)debt,Mathf.Min(GlobalLimit-TotalLive,LocalLimit-Live));debt-=Mathf.Floor(debt);if(count<=0)return;
            if(!particles.isPlaying)particles.Play(false);
            for(int i=0;i<count;i++)
            {
                float angle=sequence++*2.399963f+Time.time*2;var radial=new Vector3(Mathf.Sin(angle),Mathf.Sin(angle*1.7f)*.6f,Mathf.Cos(angle)).normalized;var tangent=Vector3.Cross(radial,Vector3.up);
                particles.Emit(new ParticleSystem.EmitParams{position=at+radial*radius*(charging?1.15f:.8f),velocity=tangent*(reduced?.16f:.65f)+Vector3.up*.13f-velocity*.08f,startSize=1.35f*Mathf.Clamp(radius*.24f,.035f,.095f)*(1+i%2*.3f),startColor=Color.white,applyShapeToPosition=false},1);
            }
        }
        public void Clear(){debt=0;sequence=0;if(particles!=null)particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
        void OnDisable()=>Clear();void OnDestroy()=>sources.Remove(this);
    }
}
