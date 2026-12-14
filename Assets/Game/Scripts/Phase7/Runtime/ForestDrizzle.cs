using UnityEngine;
using Edrath.UI;

namespace Edrath.Veldrath
{
    // Single world-space stream. Restrict precipitation to open sky, never indoors.
    public sealed class ForestDrizzle:MonoBehaviour
    {
        CanonicalVeldrathDirector owner;
        ParticleSystem drops,leaves;
        readonly Collider[] nearby=new Collider[128];
        readonly System.Random breeze=new System.Random(971);
        float nextGust;
        void ShedLeaves(Vector3 pos)
        {
            if(elapsed<nextGust)return;
            nextGust=elapsed+1.4f+wet*2;
            int count=Physics.OverlapSphereNonAlloc(pos,11,nearby,~0,QueryTriggerInteraction.Ignore);
            if(count==0)return;
            int first=breeze.Next(count);
            for(int i=0;i<count;i++)
            {
                var tree=nearby[(first+i)%count];
                string id=tree.name;
                if(!id.StartsWith("Trunk_")&&!id.StartsWith("BillboardTrunk_")&&!id.StartsWith("TwistedTree")&&!id.StartsWith("WitheredTree")&&!id.StartsWith("DryTree"))continue;
                var source=tree.bounds.center;
                source.y=tree.bounds.min.y+3.6f;
                if(Mathf.Abs(source.y-pos.y-3.6f)>2)continue;
                leaves.transform.position=pos;
                float Sample()=>(float)breeze.NextDouble();
                for(int j=0;j<5;j++)
                {
                    var leaf=new ParticleSystem.EmitParams{
                        position=source+new Vector3(Sample()*3-1.5f,Sample(),Sample()*3-1.5f),
                        velocity=new Vector3(.45f+Sample()*.55f,-.7f-Sample()*.3f,Sample()*.6f-.3f),
                        startLifetime=3.5f,startSize3D=new Vector3(.06f,.13f,.05f)*(.7f+Sample()*.7f),
                        rotation=Sample()*360,angularVelocity=Sample()*160-80,
                        startColor=Color.Lerp(new Color(.47f,.57f,.18f,.82f),new Color(.91f,.55f,.15f,.78f),Sample())};
                    leaves.Emit(leaf,1);
                }
                break;
            }
        }
        float next,elapsed,wet,nextStorm=18,afterglow,rumbleAt=-1;
        AudioSource thunder;
        public int StormCount{get;private set;}
        void Storm(bool sheltered)
        {
            if(sheltered||strength<=0){afterglow=0;rumbleAt=-1;return;}
            if(wet>.62f&&elapsed>=nextStorm)
            {
                StormCount++;
                nextStorm=elapsed+41f+11f*Mathf.Sin(StormCount*3.7f);
                afterglow=1;rumbleAt=elapsed+1.25f;
            }
            cloud.intensity+=afterglow*strength*6;
            afterglow=Mathf.MoveTowards(afterglow,0,.21f);
            if(rumbleAt<0||elapsed<rumbleAt)return;
            rumbleAt=-1;
            if(thunder==null)
            {
                thunder=cloud.gameObject.AddComponent<AudioSource>();thunder.playOnAwake=false;
                thunder.clip=Resources.Load<AudioClip>("ForestVoices/Trueno");
                thunder.spatialBlend=.55f;thunder.minDistance=10;thunder.maxDistance=46;thunder.dopplerLevel=0;
                EdrathAudioChannel.Register(thunder);
            }
            EdrathAudioChannel.SetBaseVolume(thunder,.32f*strength);
            if(thunder.clip!=null)thunder.Play();
        }
        public float Intensity=>wet;
        public void Bind(CanonicalVeldrathDirector director)
        {
            owner=director;
            var go=new GameObject("Llovizna del bosque");
            go.transform.SetParent(transform,false);
            drops=go.AddComponent<ParticleSystem>();
            drops.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=drops.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startSpeed=0;main.startLifetime=.76f;main.maxParticles=700;
            main.startSize=new ParticleSystem.MinMaxCurve(.009f,.018f);
            main.startColor=new Color(.62f,.78f,.85f,.24f);
            var shape=drops.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(23,.2f,23);
            var wind=drops.velocityOverLifetime;wind.enabled=true;wind.space=ParticleSystemSimulationSpace.World;
            wind.x=1.1f;wind.y=-13;wind.z=.32f;
            var render=go.GetComponent<ParticleSystemRenderer>();
            render.sharedMaterial=owner.Host.Arena.TelegraphMaterial;
            render.renderMode=ParticleSystemRenderMode.Stretch;render.velocityScale=.016f;
            render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;render.receiveShadows=false;
            var emission=drops.emission;emission.rateOverTime=0;
            drops.Play();
            var canopy=new GameObject("Hojarasca de Veldrath");
            canopy.transform.SetParent(transform,false);
            leaves=canopy.AddComponent<ParticleSystem>();
            leaves.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=leaves.main;m.simulationSpace=ParticleSystemSimulationSpace.World;
            m.maxParticles=24;m.startSize3D=true;m.startSpeed=0;
            var spawn=leaves.emission;spawn.enabled=false;
            var area=leaves.shape;area.enabled=false;
            var noise=leaves.noise;noise.enabled=true;noise.separateAxes=true;
            noise.strengthX=.43f;noise.strengthY=.09f;noise.strengthZ=.23f;noise.scrollSpeed=.32f;
            var fade=leaves.colorOverLifetime;fade.enabled=true;
            var tint=new Gradient();
            tint.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.15f),new GradientAlphaKey(1,.72f),new GradientAlphaKey(0,1)});
            fade.color=tint;
            var leafRenderer=canopy.GetComponent<ParticleSystemRenderer>();
            leafRenderer.sharedMaterial=render.sharedMaterial;
            leafRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;leafRenderer.receiveShadows=false;
            leaves.Play();
        }
        float strength=1;
        Light cloud;
        ParticleSystem vapour;
        Material haze;
        void Weather(Vector3 pos,bool sheltered)
        {
            int mode=EdrathOptionsSettings.Choice("ForestEffects",3);
            strength=EdrathUiTheme.ReducedMotion?0:mode==0?1:mode==1?.45f:.12f;
            if(cloud==null)
            {
                var sky=new GameObject("Reflejo de tormenta");
                sky.transform.SetParent(transform,false);cloud=sky.AddComponent<Light>();
                cloud.type=LightType.Point;cloud.range=18;cloud.color=new Color(.48f,.67f,.91f);
                var go=new GameObject("Bruma de sotobosque");go.transform.SetParent(transform,false);
                vapour=go.AddComponent<ParticleSystem>();vapour.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var m=vapour.main;m.startLifetime=6;m.startSpeed=0;m.startSize3D=true;m.startSizeX=8;m.startSizeY=1.3f;m.maxParticles=18;m.simulationSpace=ParticleSystemSimulationSpace.World;
                var shape=vapour.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(18,.42f,18);
                var wind=vapour.velocityOverLifetime;wind.enabled=true;wind.space=ParticleSystemSimulationSpace.World;wind.x=.75f;wind.y=.04f;wind.z=.24f;
                var ramp=new Gradient();ramp.SetKeys(new[]{new GradientColorKey(new Color(.58f,.71f,.65f),0),new GradientColorKey(new Color(.68f,.75f,.78f),1)},
                    new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.17f,.36f),new GradientAlphaKey(0,1)});
                var life=vapour.colorOverLifetime;life.enabled=true;life.color=ramp;
                haze=new Material(Resources.Load<Shader>("VeldrathAtmosphere"));
                var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=haze;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                vapour.Play();
            }
            cloud.transform.position=pos+new Vector3(-4,7,3);
            float gust=Mathf.Pow(Mathf.Max(0,Mathf.Sin(elapsed*.75f)),12);
            cloud.intensity=sheltered?0:strength*wet*(.35f+gust*2.7f);
            var velocity=drops.velocityOverLifetime;velocity.x=1.1f+wet*(1+gust*3);
            vapour.transform.position=pos+Vector3.up*.45f;
            var rate=vapour.emission;rate.rateOverTime=sheltered?0:strength*(.95f+wet*1.5f);
            if(sheltered||strength==0)vapour.Clear();
        }
        void OnDestroy(){if(haze!=null)Destroy(haze);}
        void LateUpdate()
        {
            if(owner==null||drops==null)return;
            if(Time.timeScale<=0){if(thunder!=null&&thunder.isPlaying)thunder.Pause();return;}
            if(thunder!=null&&!thunder.isPlaying&&thunder.timeSamples>0)thunder.UnPause();
            elapsed+=Time.deltaTime;
            var pos=owner.Host.Actor.transform.position;
            drops.transform.position=pos+Vector3.up*9;
            if(elapsed<next)return;
            next=elapsed+.22f;
            bool sheltered=Physics.Raycast(pos+Vector3.up*1.9f,Vector3.up,11,owner.Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore);
            if(!sheltered&&!EdrathUiTheme.ReducedMotion)ShedLeaves(pos);else if(leaves.particleCount>0)leaves.Clear();
            float front=.65f*Mathf.Sin(elapsed*.038f)+.35f*Mathf.Sin(elapsed*.082f+pos.x*.012f);
            float target=sheltered||EdrathUiTheme.ReducedMotion?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.26f,.84f,front));
            wet=Mathf.MoveTowards(wet,target,sheltered?.5f:.052f);
            Weather(pos,sheltered);Storm(sheltered);
            var emission=drops.emission;emission.rateOverTime=760*wet*strength;
        }
    }
}
