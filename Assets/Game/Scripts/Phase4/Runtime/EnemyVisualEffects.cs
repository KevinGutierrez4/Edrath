using UnityEngine;

namespace Edrath.Enemies
{
    // One bounded, world-space emitter for the encounter. Never schedules damage or changes timeScale.
    public sealed class EnemyVisualEffects:MonoBehaviour
    {
        private ParticleSystem particles;
        private int limit=96, perFrame=16, frame=-1, emittedThisFrame, serial;
        public int Emitted{get;private set;}
        public int Dropped{get;private set;}
        public int Peak{get;private set;}
        public int Live=>particles!=null?particles.particleCount:0;
        public int Limit=>limit;
        public static EnemyVisualEffects Get(EnemyActor actor,Material material,EnemyVisualLibrary library)
        {
            var root=actor.Arena!=null?actor.Arena.gameObject:actor.gameObject;
            var fx=root.GetComponent<EnemyVisualEffects>();
            if(fx!=null)return fx;
            fx=root.AddComponent<EnemyVisualEffects>();fx.Configure(material,library);return fx;
        }
        private void Configure(Material material,EnemyVisualLibrary library)
        {
            if(library!=null){limit=library.ParticleLimit;perFrame=library.BurstLimit;}
            var root=new GameObject("EnemyFeedbackPool");root.transform.SetParent(transform,false);
            particles=root.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=particles.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.useUnscaledTime=false;main.maxParticles=limit;main.startLifetime=.35f;main.startSize=.045f;main.startSpeed=0;
            var emission=particles.emission;emission.enabled=false;var shape=particles.shape;shape.enabled=false;
            var color=particles.colorOverLifetime;color.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.9f,0),new GradientAlphaKey(0,1)});color.color=gradient;
            var size=particles.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,.1f));
            var renderer=root.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;
            renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;particles.useAutoRandomSeed=false;particles.randomSeed=9173;particles.Play();
        }
        public void Burst(Vector3 at,Color color,int count,float size=.045f,float lift=.5f)
        {
            if(particles==null||Time.timeScale<=0)return;
            if(frame!=Time.frameCount){frame=Time.frameCount;emittedThisFrame=0;}
            int allowed=Mathf.Max(0,Mathf.Min(count,Mathf.Min(perFrame-emittedThisFrame,limit-particles.particleCount)));Dropped+=count-allowed;
            for(int i=0;i<allowed;i++)
            {
                float angle=(++serial*137.508f)*Mathf.Deg2Rad;
                var item=new ParticleSystem.EmitParams{position=at,velocity=new Vector3(Mathf.Cos(angle)*.35f,lift+(.15f*(serial%3)),Mathf.Sin(angle)*.35f),startColor=color,startSize=size*(.8f+.15f*(serial%3)),startLifetime=.23f+.045f*(serial%4)};
                particles.Emit(item,1);
            }
            emittedThisFrame+=allowed;Emitted+=allowed;Peak=Mathf.Max(Peak,particles.particleCount);
        }
        private void OnDisable(){if(particles!=null)particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
    }
}
