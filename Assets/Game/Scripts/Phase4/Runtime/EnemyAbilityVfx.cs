using System.Collections.Generic;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Enemies
{
    // Reads committed simulation geometry. All principal forms and particles are real meshes; no billboard spell image.
    [DefaultExecutionOrder(325),DisallowMultipleComponent]
    public sealed class EnemyAbilityVfx:MonoBehaviour
    {
        static readonly List<ParticleSystem> particleSources=new List<ParticleSystem>();
        EnemyActor actor;WeaponWorld world;Mesh signalMesh,volumeMesh;MeshRenderer signalRenderer,volumeRenderer;
        EnemyAbilityGeometry3D body;Material energy;MaterialPropertyBlock properties;ParticleSystem debris;EnemyOrbParticles chargeParticles;
        readonly List<Vector3> vertices=new List<Vector3>(2048);readonly List<Vector2> uv=new List<Vector2>(2048);
        readonly List<Color> colors=new List<Color>(2048);readonly List<int> triangles=new List<int>(4096);
        readonly Vector3[] centers=new Vector3[3],surfaces=new Vector3[4];
        readonly float[,,] groundY=new float[4,3,16];readonly float[] surfaceRadius=new float[4];readonly RaycastHit[] groundHits=new RaycastHit[16];
        AttackVfxGesture gesture;
        int surface,style;ulong prepared;Vector3 origin;float clock,phaseAt=float.NegativeInfinity;
        public bool Ready=>signalRenderer!=null&&volumeRenderer!=null&&ProjectileMaterial!=null&&energy!=null&&debris!=null;
        Material huntSolid,huntEnergy;
        public Material ProjectileMaterial{get;private set;}
        public int VertexCount=>vertices.Count+(body?.VertexCount??0);
        public Bounds SpatialBounds=>volumeMesh!=null?volumeMesh.bounds:default;
        public Mesh SpatialMesh=>volumeMesh;
        public bool GeometryOverflowed=>body!=null&&body.Overflowed;
        public int LiveMeshParticles=>debris!=null?debris.particleCount:0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetSources()=>particleSources.Clear();
        MeshRenderer Renderer(string label,Mesh mesh,params Material[] materials)
        {
            var root=new GameObject(label);root.transform.SetParent(transform,false);root.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=root.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.enabled=false;return renderer;
        }
        public void Configure(EnemyActor owner,WeaponWorld shared)
        {
            actor=owner;world=shared;style=EnemyAbilityCatalogue.Style(owner.Definition.Id);
            ProjectileMaterial=Resources.Load<Material>("EnemyAbilities/Solid"+style);energy=Resources.Load<Material>("EnemyAbilities/Volume"+style);
            var signal=Resources.Load<Material>("EnemyAbilities/Element"+style);var fragment=Resources.Load<Mesh>("EnemyAbilities/Debris3D");
            if(ProjectileMaterial==null||energy==null||signal==null||fragment==null){Debug.LogError("Missing shipped 3D enemy ability resources "+style,this);return;}
            int hunt=HuntBestiary.Seal(owner.Definition.Id);
            if(hunt>0){
                Color tone=GuardianHeraldry.Accent(hunt);
                huntSolid=new Material(ProjectileMaterial);
                huntSolid.SetColor("_BaseColor",Color.Lerp(new Color(.025f,.013f,.04f),tone,.46f));
                huntSolid.SetColor("_GlowColor",tone);
                huntEnergy=new Material(energy);
                huntEnergy.SetColor("_GlowColor",tone);
                ProjectileMaterial=huntSolid;energy=huntEnergy;
            }
            properties=new MaterialPropertyBlock();signalMesh=new Mesh{name="EnemyAbilityGroundMarks"};signalMesh.MarkDynamic();volumeMesh=new Mesh{name="EnemyAbilitySpatialVolumes"};volumeMesh.MarkDynamic();body=new EnemyAbilityGeometry3D(transform);
            signalRenderer=Renderer("AbilityGroundMarks",signalMesh,signal);volumeRenderer=Renderer("AbilityReal3DVolumes",volumeMesh,ProjectileMaterial,energy);
            var particles=new GameObject("AbilityMeshFragments");particles.transform.SetParent(transform,false);debris=particles.AddComponent<ParticleSystem>();debris.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=debris.main;main.playOnAwake=false;main.loop=false;main.duration=.1f;main.maxParticles=24;main.startLifetime=new ParticleSystem.MinMaxCurve(.28f,.55f);main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.06f,.16f);main.simulationSpace=ParticleSystemSimulationSpace.World;main.useUnscaledTime=false;main.gravityModifier=.8f;
            var emission=debris.emission;emission.enabled=false;var shape=debris.shape;shape.enabled=false;
            var rotation=debris.rotationOverLifetime;rotation.enabled=true;rotation.separateAxes=true;rotation.x=new ParticleSystem.MinMaxCurve(-4,4);rotation.y=new ParticleSystem.MinMaxCurve(-4,4);rotation.z=new ParticleSystem.MinMaxCurve(-4,4);
            var color=debris.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});color.color=gradient;
            var particleRenderer=debris.GetComponent<ParticleSystemRenderer>();particleRenderer.renderMode=ParticleSystemRenderMode.Mesh;particleRenderer.mesh=fragment;particleRenderer.sharedMaterial=ProjectileMaterial;particleRenderer.shadowCastingMode=ShadowCastingMode.Off;particleRenderer.receiveShadows=false;
            int seal=HuntBestiary.Seal(owner.Definition.Id);
            if(seal>0){
                properties.SetColor("_GlowColor",GuardianHeraldry.Accent(seal));
                properties.SetColor("_Tint",GuardianHeraldry.Accent(seal));
                particleRenderer.SetPropertyBlock(properties);
            }
            debris.useAutoRandomSeed=false;debris.randomSeed=(uint)(1729+owner.SpawnId%10000);particleSources.Add(debris);
            world.ProjectileVisualChanged+=ProjectileVisual;actor.Attack.Executed+=Impact;
        }
        public bool PresentContact(Vector3 point,Vector3 direction)=>Fragments(point,3,direction)>0;
        public void PresentPhaseTransition(){phaseAt=Time.time;}
        int Fragments(Vector3 at,int requested,Vector3 direction)
        {
            if(debris==null||Time.timeScale<=0)return 0;int live=0;for(int i=particleSources.Count-1;i>=0;i--){if(particleSources[i]==null)particleSources.RemoveAt(i);else live+=particleSources[i].particleCount;}
            int count=Mathf.Min(requested,Mathf.Min(128-live,24-debris.particleCount));if(count<=0)return 0;
            if(!debris.isPlaying)debris.Play(false);
            for(int i=0;i<count;i++)
            {
                float angle=i*2.399963f+(actor.SpawnId%17)*.17f;var radial=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                var p=new ParticleSystem.EmitParams{position=at+radial*.12f+Vector3.up*.16f,velocity=radial*(1.1f+i%3*.3f)+Vector3.up*(1.5f+i%2*.55f)+direction*.35f,startColor=Color.white,applyShapeToPosition=false};debris.Emit(p,1);
            }
            return count;
        }
        void HuntBurst(EnemyAttackController attack,int seal)
        {
            var a=attack.Current;
            bool ground=a.Delivery==EnemyDelivery.GroundBurst;
            int zones=ground?a.GroundZones:1;
            var dir=attack.LockedDirection;
            var tone=GuardianHeraldry.Accent(seal);
            int live=0;
            foreach(var ps in particleSources)if(ps!=null)live+=ps.particleCount;
            int count=Mathf.Min(128-live,24-debris.particleCount,
                Edrath.UI.EdrathUiTheme.ReducedMotion?6:24)/zones;
            if(count<1||!actor.Vitals.Alive)return;
            if(!debris.isPlaying)debris.Play(false);
            for(int j=0;j<zones;j++){
                if(ground&&(attack.GroundZoneMask&(1<<j))==0)continue;
                var origin=ground?EnemyAbilityGeometry.Center(a,attack.LockedPoint,dir,j)+Vector3.up*.09f:actor.Muzzle;
                for(int i=0;i<count;i++){
                    float t=(i+.5f)/count;
                    var ray=Quaternion.AngleAxis(t*360,Vector3.up)*dir;
                    var up=Vector3.up;
                    var start=origin;
                    Vector3 speed;
                    switch(seal){
                        case 5: speed=Quaternion.AngleAxis((t-.5f)*50,up)*dir*(2+i%4)+up*(i%5*.52f);break;
                        case 6: start+=ray*(ground?a.BurstRadius*.58f:.34f);speed=up*(3+i%4)-ray*.76f;break;
                        case 7: speed=ray*(3+i%3)+up*(i%2*2.5f);break;
                        case 8: start+=ray*.4f;speed=Vector3.Cross(up,ray)*1.65f+up*(2+i%3);break;
                        default: speed=ray*(i%2==0?2:5)+up*(1+i%2);break;
                    }
                    debris.Emit(new ParticleSystem.EmitParams{position=start,velocity=speed,startColor=i%4==0?Color.white:tone,
                        startLifetime=.42f+i%3*.09f,startSize=.085f+.035f*(i%4),applyShapeToPosition=false},1);
                }
            }
        }
        void Impact(EnemyAttackController attack)
        {
            if(attack.Current.Delivery==EnemyDelivery.StatusPulse||attack.Current.Delivery==EnemyDelivery.Choreography)return;
            int seal=HuntBestiary.Seal(actor.Definition.Id);
            if(seal>0){
                HuntBurst(attack,seal);
                return;
            }
            var a=attack.Current;if(a.Delivery==EnemyDelivery.GroundBurst){for(int i=0;i<a.GroundZones;i++)if((attack.GroundZoneMask&(1<<i))!=0)Fragments(EnemyAbilityGeometry.Center(a,attack.LockedPoint,attack.LockedDirection,i),a.Ultimate?8:6,Vector3.zero);}
            else if(a.Delivery!=EnemyDelivery.Melee)Fragments(actor.Muzzle,4,attack.LockedDirection);
        }
        void ProjectileVisual(GameObject visual,Edrath.Character.DamageHit hit,WeaponKind kind,bool active)
        {
            if(hit.Source!=gameObject||visual==null)return;var trail=visual.GetComponent<EnemyProjectileVolumeTrail>();
            if(!active){if(trail!=null)trail.Clear();return;}if(trail==null)trail=visual.AddComponent<EnemyProjectileVolumeTrail>();trail.Configure(energy,EdrathUiTheme.ReducedMotion?.025f:.075f);
        }
        void Hide(){if(signalRenderer!=null)signalRenderer.enabled=false;if(volumeRenderer!=null)volumeRenderer.enabled=false;if(chargeParticles!=null)chargeParticles.Clear();}
        void OnDisable(){Hide();prepared=0;if(debris!=null)debris.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
        void OnDestroy(){if(huntSolid!=null)Destroy(huntSolid);if(huntEnergy!=null)Destroy(huntEnergy);if(actor!=null&&actor.Attack!=null)actor.Attack.Executed-=Impact;if(world!=null)world.ProjectileVisualChanged-=ProjectileVisual;if(debris!=null)particleSources.Remove(debris);if(signalMesh!=null)Destroy(signalMesh);if(volumeMesh!=null)Destroy(volumeMesh);}
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float opacity,float u0=0,float u1=1)
        {
            int n=vertices.Count;if(n+4>2048)return;vertices.Add(transform.InverseTransformPoint(a));vertices.Add(transform.InverseTransformPoint(b));vertices.Add(transform.InverseTransformPoint(c));vertices.Add(transform.InverseTransformPoint(d));uv.Add(new Vector2(u0,0));uv.Add(new Vector2(u0,1));uv.Add(new Vector2(u1,1));uv.Add(new Vector2(u1,0));
            for(int i=0;i<4;i++)colors.Add(new Color(1,1,1,opacity));triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);triangles.Add(n);triangles.Add(n+2);triangles.Add(n+3);
        }
        float Floor(Vector3 point)
        {
            int n=Physics.RaycastNonAlloc(point+Vector3.up*3,Vector3.down,groundHits,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);float nearest=float.PositiveInfinity,y=point.y;
            for(int i=0;i<n;i++)if(groundHits[i].normal.y>.55f&&WeaponCollisionQueries.Receiver(groundHits[i].collider)==null&&groundHits[i].distance<nearest){nearest=groundHits[i].distance;y=groundHits[i].point.y;}return y;
        }
        void PrepareSurface(int index,Vector3 center,float radius)
        {
            center.y=Floor(center);surfaces[index]=center;surfaceRadius[index]=Mathf.Max(.1f,radius);
            for(int ring=0;ring<3;ring++)for(int a=0;a<16;a++)groundY[index,ring,a]=ring==0?center.y:Floor(center+new Vector3(Mathf.Sin(a*Mathf.PI/8),0,Mathf.Cos(a*Mathf.PI/8))*radius*ring*.5f);
        }
        Vector3 Grounded(Vector3 point)
        {
            var delta=point-surfaces[surface];float angle=Mathf.Repeat(Mathf.Atan2(delta.x,delta.z)/(Mathf.PI*2),1)*16;int a=(int)angle%16,b=(a+1)%16;float blend=angle-Mathf.Floor(angle),ring=Mathf.Clamp(Vector3.ProjectOnPlane(delta,Vector3.up).magnitude/surfaceRadius[surface]*2,0,2);int r=Mathf.Min(1,(int)ring);
            point.y=Mathf.Lerp(Mathf.Lerp(groundY[surface,r,a],groundY[surface,r,b],blend),Mathf.Lerp(groundY[surface,r+1,a],groundY[surface,r+1,b],blend),ring-r);return point;
        }
        void Ring(Vector3 at,Vector3 forward,float radius,float arc,float width,float alpha)
        {
            if(radius<.01f)return;for(int i=0;i<48;i++){var a=Quaternion.AngleAxis(-arc*.5f+arc*i/48,Vector3.up)*forward;var b=Quaternion.AngleAxis(-arc*.5f+arc*(i+1)/48,Vector3.up)*forward;var up=Vector3.up*.055f;Quad(Grounded(at+a*Mathf.Max(0,radius-width))+up,Grounded(at+a*radius)+up,Grounded(at+b*radius)+up,Grounded(at+b*Mathf.Max(0,radius-width))+up,alpha,i/48f,(i+1)/48f);}
        }
        void Root(Vector3 at,Vector3 radial,float height,float age,int seed,bool thorn=false)
        {
            var side=Vector3.Cross(Vector3.up,radial);var foot=Grounded(at);var previous=foot;float growth=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.2f));
            for(int j=1;j<=6;j++)
            {
                float t=j/6f;var next=foot+Vector3.up*height*Mathf.Sin(t*1.7f)*growth-radial*t*t*.6f+side*Mathf.Sin(t*4+seed)*t*.22f;
                body.Segment(previous,next,((1-t)*.14f+.018f)*growth,((1-t)*.11f+.012f)*growth,Color.white,5);
                if(j==3||j==4)body.Segment(next,next+side*(j==3?1:-1)*height*.25f+Vector3.up*height*.16f,.065f*growth,.004f,Color.white,5);
                if(thorn&&j==4)body.Crystal(next,side+Vector3.up*.4f,.25f*growth,.06f,seed,Color.white);
                previous=next;
            }
        }
        // The perimeter still comes from the simulation. Only decorate the interior during charge.
        void RitualCharge(Vector3 center,float radius,float charge)
        {
            string id=actor.Definition.Id;
            int family=id=="veldrath:vigia-corteza"?0:id=="veldrath:viuda-musgosa"?1:
                id=="veldrath:sepulturero-micelar"?2:id=="veldrath:ciervo-mil-raices"?3:-1;
            if(family<0||EdrathUiTheme.ReducedMotion)return;
            var light=family==0?new Color(2,1,.46f):family==1?new Color(.54f,2,1):
                family==2?new Color(1.6f,.7f,2):new Color(.53f,1.8f,2);
            Vector3 Point(float angle,float fraction,float h)=>Grounded(center+
                new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*radius*fraction)+Vector3.up*h;
            for(int j=0;j<10;j++){
                float angle=j*Mathf.PI/5;
                float offset=angle+charge*(family==1?.25f:1.25f);
                float wave=.65f+.35f*Mathf.Cos(j*3+charge*9);
                var basePoint=Point(offset,.76f,.09f);
                var tip=Point(offset+.28f,.58f,.14f+charge*wave);
                if(family==1){
                    var knot=Point(offset+.157f,.47f,.18f+.35f*charge);
                    body.Segment(basePoint,knot,.02f,.013f,light,4,1);
                    body.Segment(knot,Point(offset+Mathf.PI/5,.76f,.09f),.013f,.02f,light,4,1);
                    body.Segment(knot,Point(offset,0,.13f),.015f,.006f,light,4,1);
                }else if(family==2){
                    var top=basePoint+Vector3.up*(.15f+.9f*Mathf.Repeat(charge*1.5f+j*.387f,1));
                    body.Segment(basePoint,top,.008f,.029f,light,4,1);
                    body.Crystal(top,Vector3.up,.14f,.065f,offset,light);
                }else{
                    var bend=Point(offset+.11f,.81f,.11f+.3f*charge);
                    body.Segment(basePoint,bend,.055f,.038f,light,4,1);
                    body.Segment(bend,tip,.041f,.001f,light,4,1);
                    if(family==3)body.Segment(bend,Point(offset-.15f,.78f,.2f+charge*.65f),.03f,.001f,light,4,1);
                }
            }
        }
        void SpatialBurst(Vector3 at,float radius,float age,float alpha,bool ultimate)
        {
            bool reduced=EdrathUiTheme.ReducedMotion;int count=reduced?3:style==2?(ultimate?5:4):ultimate?7:5;float growth=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.22f));float height=(ultimate?1.75f:1.15f)*growth;var white=Color.white;var energyColor=new Color(1,1,1,reduced?.32f:.55f);
            for(int i=0;i<count;i++)
            {
                float angle=i*Mathf.PI*2/count+(i%2)*.14f;var radial=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));var foot=Grounded(at+radial*radius*(.45f+(i%3)*.12f));
                if(style==0)Root(foot,radial,height*(.75f+i%3*.15f),age,i);
                else if(style==3)body.Crystal(foot,(Vector3.up+radial*(i%2==0?.2f:-.22f)).normalized,height*(.7f+i%3*.17f),(.16f+i%2*.06f)*growth,angle,white);
                else if(style==2)Root(foot,radial,height*.75f,age,i,true);
                else
                {
                    var center=foot+Vector3.up*(.18f+growth*.25f);body.Dome(center,.16f*growth,.3f*growth,white,0,8,4);
                    var up=foot+Vector3.up*(height*.6f);body.Crystal(up,Vector3.up,.12f*growth,.06f,angle,white);
                }
            }
            if(style==2)for(int i=0;i<5;i++)
            {
                float angle=i*Mathf.PI*2/5;var radial=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));Vector3 last=Grounded(at+radial*radius*.8f);
                for(int j=1;j<=8;j++){float t=j/8f;var next=Grounded(at+radial*radius*(.8f-1.6f*t))+Vector3.up*Mathf.Sin(t*Mathf.PI)*height*.8f;body.Segment(last,next,.018f,.015f,energyColor,4,1);last=next;}
            }
            var centerGround=Grounded(at)+Vector3.up*.035f;
            body.Dome(centerGround,radius*(.35f+Mathf.Min(age,.5f)),height*.45f,energyColor,1,20,5);
            if(ultimate)body.Column(centerGround,radius*.22f,height*1.65f,energyColor,16);
            ImpactCrown(at,radius,age,height,ultimate,reduced);
        }
        // Presentation only: the expanding wave stays inside the committed damage boundary.
        void ImpactCrown(Vector3 at,float radius,float age,float height,bool ultimate,bool reduced)
        {
            float pulse=Mathf.Sin(Mathf.Clamp01(age/.65f)*Mathf.PI);if(pulse<=0)return;
            int segments=reduced?12:20;float reach=radius*Mathf.Lerp(.12f,.96f,Mathf.Clamp01(age/.48f));
            var glow=new Color(1,1,1,(reduced?.3f:.85f)*pulse);
            for(int i=0;i<segments;i++)
            {
                float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;
                var from=Grounded(at+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*reach)+Vector3.up*.13f;
                var to=Grounded(at+new Vector3(Mathf.Sin(b),0,Mathf.Cos(b))*reach)+Vector3.up*.13f;
                body.Segment(from,to,(ultimate?.065f:.04f)*pulse,.035f*pulse,glow,4,1);
            }
            if(reduced)return;
            if(ultimate)
            {
                Vector3 last=Grounded(at)+Vector3.right*radius*.24f;
                for(int i=1;i<=8;i++)
                {
                    float t=i/8f,angle=t*Mathf.PI*3+age*5;var next=Grounded(at)+new Vector3(Mathf.Cos(angle)*radius*.24f,height*t*1.65f,Mathf.Sin(angle)*radius*.24f);
                    body.Segment(last,next,.045f*pulse,.025f*pulse,glow,4,1);last=next;
                }
            }
            else for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3+age;var dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));var foot=Grounded(at+dir*reach*.65f)+Vector3.up*(.14f+age*.7f);
                body.Segment(foot,foot+dir*.12f+Vector3.up*.18f,.028f*pulse,.004f,glow,4,1);
            }
        }
        void LateUpdate()
        {
            if(!Ready||actor==null)return;if(!actor.Vitals.Alive){Hide();return;}if(Time.timeScale>0)clock+=Time.deltaTime;
            var control=actor.Attack;var a=control.Current;bool phase=Time.time-phaseAt<.8f;
            if(a!=null&&a.Delivery==EnemyDelivery.Choreography&&control.Stage!=EnemyAttackStage.Idle){Hide();return;}
            if(a!=null&&a.Delivery==EnemyDelivery.StatusPulse&&control.Stage!=EnemyAttackStage.Idle)
            {
                float progress=control.Stage==EnemyAttackStage.Windup?Mathf.Clamp01(control.Elapsed/a.Windup)*.18f:.72f+Mathf.Clamp01((control.Elapsed-a.Windup)/(a.ActiveSeconds+a.Recovery))*.28f;
                var tone=AttackStatusIdentityVfx.ColorFor(0);EnemyStatusGeometry3D.Build(body,0,progress,tone,Matrix4x4.TRS(transform.position,Quaternion.LookRotation(control.LockedDirection),Vector3.one));
                for(int edge=0;edge<24;edge++){float x=edge*Mathf.PI*2/24,y=(edge+1)*Mathf.PI*2/24;body.Segment(transform.position+new Vector3(Mathf.Sin(x)*a.BurstRadius,.04f,Mathf.Cos(x)*a.BurstRadius),transform.position+new Vector3(Mathf.Sin(y)*a.BurstRadius,.04f,Mathf.Cos(y)*a.BurstRadius),.025f,.025f,tone,5);}
                body.Apply(volumeMesh);volumeRenderer.enabled=true;signalRenderer.enabled=false;return;
            }
            if(chargeParticles!=null&&(a==null||control.Stage!=EnemyAttackStage.Windup||(a.Delivery!=EnemyDelivery.Projectile&&a.Delivery!=EnemyDelivery.Radial)))chargeParticles.Clear();
            if((a==null||control.Stage==EnemyAttackStage.Idle)&&!phase){Hide();return;}
            body.Clear();vertices.Clear();uv.Clear();colors.Clear();triangles.Clear();float alpha=1;
            if(phase)
            {
                float elapsed=Time.time-phaseAt;alpha=1-elapsed/.8f;
                int motif=GuardianHeraldry.Motif(actor.Definition.Id);
                Color tone=motif==0?Color.white:GuardianHeraldry.Accent(motif);
                tone.a=.32f*alpha;
                body.Dome(transform.position+Vector3.up*.04f,actor.Definition.Radius*(1+elapsed*2),actor.Definition.Height*.7f,tone);
                if(motif!=0&&!Edrath.UI.EdrathUiTheme.ReducedMotion)
                {
                    float t=elapsed/.8f,arch=Mathf.Sin(Mathf.PI*t);
                    tone.a=arch*.86f;
                    for(int i=0;i<12;i++)
                    {
                        var outwards=Quaternion.Euler(0,i*30f+t*(motif==2?55:8),0)*Vector3.forward;
                        var side=Vector3.Cross(Vector3.up,outwards);
                        var root=transform.position+outwards*actor.Definition.Radius*(1.2f+t)+Vector3.up*.06f;
                        var tip=root+Vector3.up*arch*actor.Definition.Height*(.34f+.11f*(i%3))+outwards*.23f;
                        if(motif==3){body.Dome(tip,.14f*arch,.18f*arch,tone,1,8,4);continue;}
                        var joint=Vector3.Lerp(root,tip,.55f)+side*(i%2==0?.14f:-.14f);
                        body.Segment(root,joint,.043f,.027f,tone,5);
                        body.Segment(joint,tip,.027f,.004f,tone,5);
                        if(motif==2)body.Segment(tip,transform.position+Vector3.up*arch*.58f,.011f,.004f,tone,4);
                        if(motif==4)body.Segment(joint,tip-side*.32f,.022f,.004f,tone,4);
                    }
                }
            }
            else
            {
                if(prepared!=control.AttackId){prepared=control.AttackId;gesture=EnemyAttackVfxProfile.For(actor.Definition.Id,a).gesture;origin=transform.position-Vector3.up*actor.Definition.HoverHeight;for(int i=0;i<a.GroundZones;i++){centers[i]=EnemyAbilityGeometry.Center(a,control.LockedPoint,control.LockedDirection,i);if(a.Delivery==EnemyDelivery.GroundBurst&&(control.GroundZoneMask&(1<<i))!=0)PrepareSurface(i,centers[i],a.BurstRadius*1.08f);}if(a.Delivery!=EnemyDelivery.GroundBurst)PrepareSurface(3,origin,a.Range);}
                bool windup=control.Stage==EnemyAttackStage.Windup;float charge=Mathf.Clamp01(control.Elapsed/a.Windup),age=control.Elapsed-a.Windup;alpha=windup?.65f+.3f*charge:Mathf.Clamp01(1-age/.95f);var forward=control.LockedDirection;
                if(alpha<=.01f){Hide();return;}
                if(a.Delivery==EnemyDelivery.GroundBurst)
                {
                    for(int i=0;i<a.GroundZones;i++)if((control.GroundZoneMask&(1<<i))!=0){surface=i;var point=centers[i];Ring(point,forward,a.BurstRadius,360,.09f,windup?alpha:alpha*.4f);Ring(point,forward,a.BurstRadius*(windup?charge:1),360,.035f,alpha*.4f);if(windup&&a.Ultimate)RitualCharge(point,a.BurstRadius,charge);if(windup)body.Column(Grounded(point),a.BurstRadius*.27f,.14f+charge*.28f,new Color(1,1,1,.2f));else SpatialBurst(point,a.BurstRadius,age,alpha,a.Ultimate);}
                }
                else if(a.Delivery==EnemyDelivery.Melee||a.Delivery==EnemyDelivery.HealAllies)
                {
                    surface=3;float arc=a.Delivery==EnemyDelivery.Melee?a.ArcDegrees:360;Ring(origin,forward,a.Range,arc,.09f,alpha);Ring(origin,forward,a.Range*(windup?charge:1),arc,windup?.035f:.24f,alpha*.6f);
                    if(!windup&&a.Delivery==EnemyDelivery.Melee&&gesture==AttackVfxGesture.Sweep){float end=-arc*.5f+arc*Mathf.Clamp01(age/a.ActiveSeconds);for(int i=0;i<12;i++){float angle=Mathf.Max(-arc*.5f,end-35+i*35f/12),next=Mathf.Min(arc*.5f,angle+35f/12);var p=Grounded(origin+Quaternion.AngleAxis(angle,Vector3.up)*forward*a.Range)+Vector3.up*.6f;var q=Grounded(origin+Quaternion.AngleAxis(next,Vector3.up)*forward*a.Range)+Vector3.up*.6f;body.Segment(p,q,.055f,.035f,new Color(1,1,1,(i+1)/12f),5,1);}}
                }
                else
                {
                    surface=3;bool relay=a.Delivery==EnemyDelivery.Projectile&&a.ProjectileRelayHomeOffset.sqrMagnitude>.001f;var start=relay?actor.Home+a.ProjectileRelayHomeOffset:origin+Vector3.up*.06f;
                    for(int i=0;i<a.ProjectileCount;i++){var dir=a.Delivery==EnemyDelivery.Radial?Quaternion.AngleAxis(i*360f/a.ProjectileCount,Vector3.up)*forward:Quaternion.AngleAxis((i-(a.ProjectileCount-1)*.5f)*9,Vector3.up)*(control.LockedPoint+Vector3.up-(relay?start:actor.Muzzle)).normalized;var end=start+dir*a.ProjectileRange;var side=Vector3.Cross(Vector3.up,dir).normalized*.025f;Quad(start-side,start+side,end+side,end-side,alpha*.5f);}
                    Ring(origin,forward,actor.Definition.Radius*1.4f,360,.06f,alpha);body.Dome(actor.Muzzle,.18f+charge*.12f,.3f,new Color(1,1,1,.4f),1,16,5);
                    if(windup){if(chargeParticles==null){var root=new GameObject("OrbChargeMeshParticles");root.transform.SetParent(transform,false);chargeParticles=root.AddComponent<EnemyOrbParticles>();chargeParticles.Configure(energy);}chargeParticles.Step(actor.Muzzle,Vector3.zero,.2f+charge*.12f,true);}else if(chargeParticles!=null)chargeParticles.Clear();
                }
            }
            signalMesh.Clear();signalMesh.SetVertices(vertices);signalMesh.SetUVs(0,uv);signalMesh.SetColors(colors);signalMesh.SetTriangles(triangles,0);signalMesh.RecalculateBounds();body.Apply(volumeMesh);
            properties.SetFloat("_Clock",clock);properties.SetFloat("_Fade",alpha);signalRenderer.SetPropertyBlock(properties);volumeRenderer.SetPropertyBlock(properties);signalRenderer.enabled=vertices.Count>0;volumeRenderer.enabled=body.VertexCount>0;
        }
    }
    // The projectile tail is a six-sided tube in world space, rather than a view-aligned ribbon.
    [DefaultExecutionOrder(330)]public sealed class EnemyProjectileVolumeTrail:MonoBehaviour
    {
        readonly Vector3[] points=new Vector3[7];int count;float width,orbRadius,clock;bool active;Mesh mesh;MeshRenderer renderer;EnemyAbilityGeometry3D geometry;MaterialPropertyBlock properties;EnemyOrbParticles particles;
        public void Configure(Material material,float radius)
        {
            if(mesh==null){mesh=new Mesh{name="EnemyProjectileSpatialTail"};mesh.MarkDynamic();var root=new GameObject("Real3DProjectileTail");root.transform.SetParent(transform,false);root.AddComponent<MeshFilter>().sharedMesh=mesh;renderer=root.AddComponent<MeshRenderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;geometry=new EnemyAbilityGeometry3D(transform);properties=new MaterialPropertyBlock();}
            renderer.sharedMaterials=new[]{material,material};width=radius;orbRadius=Mathf.Clamp(transform.localScale.x*.5f,.08f,.4f);clock=0;count=1;points[0]=transform.position;active=true;renderer.enabled=true;
            if(particles==null){var root=new GameObject("OrbWakeMeshParticles");root.transform.SetParent(transform,false);particles=root.AddComponent<EnemyOrbParticles>();}particles.Configure(material);
        }
        public void Clear(){active=false;count=0;if(mesh!=null)mesh.Clear();if(renderer!=null)renderer.enabled=false;if(particles!=null)particles.Clear();}
        void LateUpdate()
        {
            if(!active||Time.timeScale<=0)return;var p=transform.position;if(count==0||Vector3.Distance(p,points[0])>.12f){for(int i=Mathf.Min(6,count);i>0;i--)points[i]=points[i-1];points[0]=p;count=Mathf.Min(7,count+1);}
            clock+=Time.deltaTime;var velocity=count>1?(points[0]-points[1])/Mathf.Max(.001f,Time.deltaTime):Vector3.zero;particles.Step(p,Vector3.ClampMagnitude(velocity,20),orbRadius,false);
            geometry.Clear();for(int i=1;i<count;i++)geometry.Segment(points[i-1],points[i],width*(1-(i-1)/7f),width*(1-i/7f),new Color(1,1,1,1-i/8f),6,1);
            int rings=EdrathUiTheme.ReducedMotion?1:3;
            for(int ring=0;ring<rings;ring++)for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6+clock*(1.5f+ring*.4f),b=(i+1)*Mathf.PI/6+clock*(1.5f+ring*.4f);var spin=Quaternion.Euler(ring*60,clock*35,ring*47);float r=orbRadius*(1.28f+ring*.16f);
                geometry.Segment(p+spin*new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,0),p+spin*new Vector3(Mathf.Cos(b)*r,Mathf.Sin(b)*r,0),.018f,.012f,new Color(1,1,1,.75f),4,1);
            }
            geometry.Apply(mesh);properties.SetFloat("_Clock",Time.time);renderer.SetPropertyBlock(properties);
        }
        void OnDisable()=>Clear();void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
}

