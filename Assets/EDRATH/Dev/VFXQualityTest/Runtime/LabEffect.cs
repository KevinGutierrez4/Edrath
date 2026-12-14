using UnityEngine;
namespace Edrath.Dev.VFX
{
    public enum LabEffectKind { Projectile, Slash, Lightning, Explosion }
    public sealed class LabEffect:MonoBehaviour
    {
        public LabEffectKind Kind;
        public bool Standalone;
        public Material EnergySource,HazeSource;
        public Mesh FragmentSource;
        MaterialPropertyBlock standaloneProperties;
        LabGeometry geometry;MeshRenderer surface;ParticleSystem sparks,smoke;Light flash;
        float age,nextEmission;bool impact;uint seed;
        public bool Active{get;private set;}
        public float Age=>age;
        public float Duration=>Kind==LabEffectKind.Slash?2.9f:Kind==LabEffectKind.Explosion?4.8f:3.8f;
        public int Vertices=>geometry.VertexCount;
        public int Particles=>sparks.particleCount+smoke.particleCount;
        public int Reuses{get;private set;}
        void Start(){if(!Standalone)return;Initialize(Kind,EnergySource,HazeSource,FragmentSource);standaloneProperties=new MaterialPropertyBlock();Play(73);}
        void Update(){if(!Standalone||geometry==null)return;Tick(Time.deltaTime);standaloneProperties.SetFloat("_Clock",age);surface.SetPropertyBlock(standaloneProperties);}
        static readonly Color Teal=new Color(.12f,.8f,.66f),Gold=new Color(1.15f,.57f,.12f),Violet=new Color(.5f,.30f,1.2f),Hot=new Color(1.35f,1.1f,.65f);
        public void Initialize(LabEffectKind kind,Material energy,Material haze,Mesh shard)
        {
            Kind=kind;geometry=new LabGeometry();var g=new GameObject("Retained spatial surfaces");g.layer=30;g.transform.SetParent(transform,false);g.AddComponent<MeshFilter>().sharedMesh=geometry.Mesh;surface=g.AddComponent<MeshRenderer>();surface.sharedMaterial=energy;surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            sparks=Emitter("Sparks / mesh fragments",energy,shard,false);smoke=Emitter("Ash / dissipation",haze,shard,true);
            var light=new GameObject("Impact local light");light.layer=30;light.transform.SetParent(transform,false);flash=light.AddComponent<Light>();flash.type=LightType.Point;flash.range=6;flash.shadows=LightShadows.None;flash.cullingMask=1<<30;Clear();
        }
        ParticleSystem Emitter(string label,Material mat,Mesh shard,bool vapor)
        {
            var g=new GameObject(label);g.layer=30;g.transform.SetParent(transform,false);var ps=g.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=ps.main;m.playOnAwake=false;m.loop=false;m.duration=5;m.maxParticles=vapor?64:256;m.startLifetime=vapor?new ParticleSystem.MinMaxCurve(.8f,1.7f):new ParticleSystem.MinMaxCurve(.25f,.8f);m.startSpeed=vapor?new ParticleSystem.MinMaxCurve(.25f,.9f):new ParticleSystem.MinMaxCurve(1.2f,5.2f);m.startSize=vapor?new ParticleSystem.MinMaxCurve(.65f,1.3f):new ParticleSystem.MinMaxCurve(.20f,.42f);m.simulationSpace=ParticleSystemSimulationSpace.World;m.gravityModifier=vapor?-.08f:.6f;
            var e=ps.emission;e.enabled=false;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.18f;
            var c=ps.colorOverLifetime;c.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(vapor?new Color(.10f,.13f,.14f):Color.white,0),new GradientColorKey(vapor?new Color(.07f,.09f,.1f):new Color(.4f,.16f,.035f),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(vapor?.5f:1,.08f),new GradientAlphaKey(0,1)});c.color=gradient;
            var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,vapor?.45f:1,1,vapor?2.1f:0));
            var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=mat;r.renderMode=vapor?ParticleSystemRenderMode.Billboard:ParticleSystemRenderMode.Mesh;if(!vapor){r.mesh=shard;r.enableGPUInstancing=false;}r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.sortingOrder=vapor?0:2;return ps;
        }
        public void Play(uint newSeed)
        {
            Clear();seed=newSeed;Reuses++;Active=true;surface.enabled=true;sparks.useAutoRandomSeed=false;sparks.randomSeed=seed;smoke.useAutoRandomSeed=false;smoke.randomSeed=seed+19;
        }
        public void Clear(){Active=false;age=0;nextEmission=0;impact=false;if(geometry!=null){geometry.Clear();geometry.Apply();}if(sparks!=null)sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);if(smoke!=null)smoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);if(flash!=null)flash.enabled=false;}
        static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static Color Tint(Color c,float alpha,float strength=1){c.r*=strength;c.g*=strength;c.b*=strength;c.a=alpha;return c;}
        void Burst(Vector3 point,Color color,int count,bool vapor=false)
        {var ps=vapor?smoke:sparks;ps.transform.position=transform.TransformPoint(point);var main=ps.main;main.startColor=color;ps.Emit(count);}
        public void Tick(float dt)
        {
            if(!Active)return;age+=dt;if(age>=Duration){Clear();return;}
            geometry.Clear();flash.enabled=false;
            switch(Kind){case LabEffectKind.Projectile:Projectile();break;case LabEffectKind.Slash:Slash();break;case LabEffectKind.Lightning:Lightning();break;case LabEffectKind.Explosion:Explosion();break;}
            geometry.Apply();sparks.Simulate(dt,false,false,false);smoke.Simulate(dt,false,false,false);
        }
        void Glow(Vector3 p,Color color,float intensity){flash.enabled=intensity>.01f;flash.transform.localPosition=p;flash.color=color;flash.intensity=intensity;}
        void Projectile()
        {
            float flight=Ease(.55f,1.65f,age),fade=1-Ease(1.8f,3.3f,age);var head=new Vector3(Mathf.Lerp(-3,2.5f,flight),1.35f+Mathf.Sin(flight*Mathf.PI)*.65f,0);
            if(age<1.65f)
            {
                float charge=Ease(0,.5f,age);geometry.Halo(head,.95f*charge,Tint(Teal,.42f));geometry.Shard(head,Vector3.right,1.15f*charge,.25f*charge,Tint(Teal,1));geometry.Shard(head+Vector3.right*.12f,Vector3.right,.75f*charge,.09f*charge,Tint(Hot,1));
                for(int strand=0;strand<3;strand++){Vector3 last=default;for(int j=0;j<=32;j++){float u=j/32f;float a=u*9-age*7+strand*Mathf.PI*2/3;var p=head+new Vector3(-u*1.7f,Mathf.Cos(a)*(.07f+u*.32f)*charge,Mathf.Sin(a)*(.07f+u*.32f)*charge);if(j>0)geometry.Tube(last,p,.024f*(1-u*.7f),Tint(strand==0?Gold:Teal,(1-u)*.8f));last=p;}}
                if(age>.55f)for(int trail=0;trail<2;trail++)for(int j=1;j<=18;j++){float u=j/18f,back=Mathf.Max(0,flight-u*.30f);var a=new Vector3(Mathf.Lerp(-3,2.5f,back),1.35f+Mathf.Sin(back*Mathf.PI)*.65f,Mathf.Sin(u*8+age*4+trail*3)*.13f);var b=a+Vector3.left*.15f;geometry.Tube(a,b,.035f*(1-u),Tint(Teal,(1-u)*.7f));}
                if(age>nextEmission){nextEmission=age+.065f;Burst(head,Teal,2);}Glow(head,Teal,.8f*charge);
            }
            else
            {
                var hit=new Vector3(2.5f,1.35f,0);float q=Ease(1.65f,2.6f,age);if(!impact){impact=true;Burst(hit,Gold,58);Burst(hit,new Color(.12f,.17f,.16f),10,true);}
                var rotation=Quaternion.Euler(0,0,90);geometry.Arc(hit,.3f+q*1.7f,.12f*(1-q),age*40,310,rotation,Tint(Teal,fade));geometry.Arc(hit+Vector3.left*.05f,.2f+q*1.3f,.055f*(1-q),-age*90,290,rotation,Tint(Gold,fade));
                for(int i=0;i<9;i++){float a=i*Mathf.PI*2/9;var v=new Vector3(-.6f,Mathf.Cos(a),Mathf.Sin(a));geometry.Shard(hit+v*q, v,.7f*(1-q),.07f,Tint(Teal,fade));}Glow(hit,Teal,3*(1-q));
            }
        }
        void Slash()
        {
            var center=new Vector3(0,1.65f,0);var rotation=Quaternion.Euler(-32,0,-18);float q=Ease(.45f,.98f,age),fade=1-Ease(1,1.85f,age);float tip=-125+q*240;
            if(age<.45f){geometry.Arc(center,2.15f,.025f,-125,110,rotation,Tint(Gold,Ease(0,.4f,age)*.35f));return;}
            if(age<1.85f){geometry.Halo(center,.9f,Tint(Gold,fade*.18f));geometry.Arc(center,2.15f,.72f,tip-125,125,rotation,Tint(Gold,fade),48);geometry.Arc(center,2.18f,.06f,tip-102,102,rotation,Tint(Hot,fade),48);geometry.Arc(center,1.88f,.055f,tip-110,75,rotation,Tint(Teal,fade*.7f));var v=rotation*new Vector3(Mathf.Cos(tip*Mathf.Deg2Rad),0,Mathf.Sin(tip*Mathf.Deg2Rad));geometry.Shard(center+v*2.15f,v,.52f,.08f,Tint(Hot,fade));if(age<1&&age>nextEmission){nextEmission=age+.04f;Burst(center+v*2.15f,Gold,3);}}
            if(age>.9f){float ring=Ease(.9f,1.8f,age);geometry.Arc(new Vector3(.6f,.16f,0),.2f+ring*2.1f,.09f*(1-ring),-80,270,Quaternion.identity,Tint(Gold,(1-ring)*.65f));if(!impact){impact=true;Burst(new Vector3(1.1f,.6f,0),Gold,45);}Glow(new Vector3(1,.8f,0),Gold,(1-ring)*2);}
        }
        void Bolt(Vector3 a,Vector3 b,float strength,int salt,float width=.045f)
        {
            Vector3 last=a;for(int j=1;j<=20;j++){float u=j/20f;float clock=Mathf.Floor(age*24);float n=Mathf.Sin(j*12.31f+clock*7.13f+salt*5.7f+seed)*Mathf.Sin(u*Mathf.PI);var p=Vector3.Lerp(a,b,u)+new Vector3(0,n*.36f,Mathf.Cos(j*8.7f+clock*3.1f+salt)*Mathf.Sin(u*Mathf.PI)*.28f);geometry.Tube(last,p,width*3.3f,Tint(Violet,strength*.12f));geometry.Tube(last,p,width*1.9f,Tint(Violet,strength*.30f));geometry.Tube(last,p,width*.43f,Tint(new Color(.65f,1.15f,1.2f),strength));last=p;}
        }
        void Lightning()
        {
            var a=new Vector3(-2.4f,1.5f,0);var b=new Vector3(2.3f,1.5f,0);float charge=Ease(0,.85f,age),fade=1-Ease(1.85f,2.7f,age);
            if(age<.9f){geometry.Arc(a,.15f+charge*.65f,.035f,age*180,270,Quaternion.Euler(0,0,90),Tint(Violet,charge));for(int k=0;k<3;k++){float angle=age*2+k*2.094f;var p=a+new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle))*.8f;Bolt(p,a,charge*.35f,k,.018f);}return;}
            if(age<2.7f){geometry.Halo(a,1.05f,Tint(Violet,fade*.35f));geometry.Halo(b,.85f,Tint(Teal,fade*.4f));float pulse=.55f+.45f*Mathf.Pow(Mathf.Sin((age-.9f)*Mathf.PI*3),2);Bolt(a,b,fade*pulse,0);for(int k=0;k<5;k++){float u=.23f+k*.13f;var root=Vector3.Lerp(a,b,u);var end=root+new Vector3(.2f,Mathf.Sin(k*3.7f+1)*1.25f,Mathf.Cos(k*2.3f)*1.1f);Bolt(root,end,fade*.6f,k+3,.022f);}geometry.Arc(b,.30f+(age-.9f)*.45f,.05f,-age*90,300,Quaternion.Euler(0,0,90),Tint(Teal,fade));if(age>nextEmission){nextEmission=age+.13f;Burst(b,new Color(.3f,.7f,1.2f),7);}Glow(b,new Color(.4f,.65f,1),2*fade*pulse);}
        }
        void Explosion()
        {
            var center=new Vector3(0,.8f,0);
            if(age<.8f){float charge=Ease(0,.8f,age);for(int i=0;i<5;i++){float a=i*Mathf.PI*2/5+age*2;var p=center+new Vector3(Mathf.Cos(a),Mathf.Sin(a*2)*.35f,Mathf.Sin(a))*(1-charge*.6f);geometry.Shard(p,center-p,.45f,.09f,Tint(Gold,charge));geometry.Tube(p,center,.018f,Tint(Teal,charge*.5f));}geometry.Shard(center,Vector3.up,.8f*charge,.28f*charge,Tint(Gold,1));return;}
            float t=age-.8f,expand=Ease(0,.65f,t),fade=1-Ease(.3f,2.0f,t);
            geometry.Halo(center,1.2f+expand*.7f,Tint(Gold,fade*.4f));if(!impact){impact=true;Burst(center,Gold,120);Burst(center,new Color(.13f,.13f,.14f),30,true);}
            // Broken shell petals, not a scaled luminous sphere.
            for(int i=0;i<8;i++){float a=i*45+15;var rotation=Quaternion.Euler(i%2==0?55:100,a,20);geometry.Arc(center+Vector3.up*t*.12f,.3f+expand*2.5f,.17f*(1-expand*.65f),a,110,rotation,Tint(i%2==0?Gold:Teal,fade*.65f),22);}
            for(int ring=0;ring<3;ring++){float q=Ease(ring*.1f,.95f+ring*.2f,t);geometry.Arc(new Vector3(0,.12f+ring*.14f,0),.3f+q*(3.1f-ring*.28f),(.16f-ring*.03f)*(1-q),ring*35,340,Quaternion.identity,Tint(ring==1?Teal:Gold,(1-q)*.9f));}
            for(int i=0;i<28;i++){float a=i*2.39996f+seed;var v=new Vector3(Mathf.Cos(a),.5f+(i%5)*.20f,Mathf.Sin(a));float speed=1.2f+(i%4)*.45f;var p=center+v*t*speed-Vector3.up*t*t*1.2f;if(p.y<.1f)p.y=.1f;geometry.Shard(p,v+Vector3.up*Mathf.Sin(age*3+i),.25f+(i%3)*.11f,.07f,Tint(i%4==0?Teal:Gold,fade));}
            if(t<.35f)geometry.Shard(center,Vector3.up,1.2f*(1-t/.35f),.45f*(1-t/.35f),Tint(Hot,fade));Glow(center,Gold,5*(1-Ease(0,.9f,t)));
        }
        void OnDestroy(){geometry?.Dispose();}
    }
}
