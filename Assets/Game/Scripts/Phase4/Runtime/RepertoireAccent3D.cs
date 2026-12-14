using UnityEngine;
using UnityEngine.Rendering;
using Edrath.Character;
using Edrath.Weapons;
namespace Edrath.Enemies
{
    [DefaultExecutionOrder(335),DisallowMultipleComponent]
    public sealed class RepertoireAccent3D:MonoBehaviour
    {
        public const int ActiveLimit=16,BurstLimit=4;
        struct Burst{public Vector3 point;public float at;public ulong id;public bool used;}
        readonly Burst[] bursts=new Burst[BurstLimit];int cursor;static int live;
        EnemyActor actor;WeaponWorld world;Mesh mesh;Material material;MeshRenderer view;EnemyAbilityGeometry3D builder;bool leased;
        public int VertexCount=>mesh!=null?mesh.vertexCount:0;
        public bool GeometryOverflowed=>builder!=null&&builder.Overflowed;
        public bool Visible=>view!=null&&view.enabled;
        public float ShaderClock=>material!=null?material.GetFloat("_Clock"):0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetBudget()=>live=0;
        public void Configure(EnemyActor owner,WeaponWorld shared){actor=owner;world=shared;world.Offered+=Offered;owner.Vitals.Died+=Clear;}
        void Offered(IDamageReceiver receiver,DamageHit hit,bool accepted)
        {
            if(actor==null||hit.Source!=gameObject||actor.Attack.Current?.Delivery!=EnemyDelivery.Choreography||Time.timeScale<=0||!actor.Vitals.Alive)return;
            for(int i=0;i<BurstLimit;i++)if(bursts[i].used&&bursts[i].id==hit.AttackId&&Time.time-bursts[i].at<.08f)return;
            bursts[cursor]=new Burst{point=hit.Point,at=Time.time,id=hit.AttackId,used=true};cursor=(cursor+1)%BurstLimit;
        }
        void Ensure()
        {
            if(mesh!=null)return;mesh=new Mesh{name="Pooled 3D attack accents"};mesh.MarkDynamic();material=RepertoireSurface.Create(actor.Definition.Id);builder=new EnemyAbilityGeometry3D(transform);
            var go=new GameObject("Attack chips and charged motes 3D");go.layer=gameObject.layer;go.transform.SetParent(transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;view=go.AddComponent<MeshRenderer>();view.sharedMaterials=new[]{material,material};view.shadowCastingMode=ShadowCastingMode.Off;view.receiveShadows=false;view.enabled=false;
        }
        void LateUpdate()
        {
            if(Time.timeScale<=0)return;
            if(actor==null||!actor.Vitals.Alive||actor.Attack.Stage==EnemyAttackStage.Idle||actor.Attack.Current?.Delivery!=EnemyDelivery.Choreography){Clear();return;}
            if(!leased){if(live>=ActiveLimit)return;leased=true;live++;}Ensure();builder.Clear();
            int identity=System.Array.IndexOf(EnemyAbilityCatalogue.Ids,actor.Definition.Id);bool ice=identity>=10,spore=identity==2||identity==4||identity==7||identity==8;
            Color tint=ice?new Color(.58f,.88f,1):spore?new Color(.68f,.8f,.26f):identity==5?new Color(1,.66f,.19f):new Color(.69f,.58f,.32f);
            var attack=actor.Attack;float prepared=Mathf.Clamp01(attack.Elapsed/attack.Current.Windup);
            if(attack.Stage==EnemyAttackStage.Windup||attack.Stage==EnemyAttackStage.Active)
            {
                int count=Edrath.UI.EdrathUiTheme.ReducedMotion?12:42;
                for(int i=0;i<count;i++)
                {
                    float phase=Mathf.Repeat(attack.Elapsed*(spore?.48f:.8f)+i*.618034f,1);
                    float angle=i*2.399963f+attack.Elapsed*(ice?1.8f:.9f);
                    float radius=Mathf.Lerp(.8f,.18f,phase)*(.65f+prepared*.5f);
                    var offset=new Vector3(Mathf.Cos(angle)*radius,(phase-.5f)*1.1f,Mathf.Sin(angle)*radius);
                    var at=actor.Muzzle+offset;var shade=tint;shade.a=Mathf.Sin(phase*Mathf.PI);
                    float size=.045f+.045f*Mathf.Sin(phase*Mathf.PI);
                    if(i%3==0)Mote(at,size,shade,8,2);
                    else if(i%3==1)builder.Crystal(at,new Vector3(Mathf.Sin(angle),.7f,Mathf.Cos(angle)),size*2.1f,size*.4f,angle+attack.Elapsed,shade);
                    else
                    {
                        var tangent=new Vector3(-Mathf.Sin(angle),.5f,Mathf.Cos(angle))*.17f;
                        builder.Segment(at-tangent*1.8f,at-tangent,size*.08f,size*.2f,shade,4);
                        builder.Segment(at-tangent,at,size*.2f,size*.42f,shade,4);
                    }
                }
            }
            for(int n=0;n<BurstLimit;n++)if(bursts[n].used)
            {
                float age=Time.time-bursts[n].at;if(age>.95f){bursts[n].used=false;continue;}float p=age/.95f;var color=tint;color.a=1-p;
                int chips=Edrath.UI.EdrathUiTheme.ReducedMotion?8:24;
                for(int i=0;i<chips;i++)
                {
                    float a=i*2.39996f+n*.7f;var d=new Vector3(Mathf.Cos(a),.5f+(i%4)*.24f,Mathf.Sin(a)).normalized;
                    float drag=1-Mathf.Exp(-age*3);
                    var at=bursts[n].point+d*drag*(ice?1.8f:1.4f);
                    at.y+=spore?age*.75f:-age*age*2.4f;
                    float floor=actor.transform.position.y+.04f;
                    if(at.y<floor)at.y=floor+Mathf.Abs(Mathf.Sin((age-.3f)*7+i))*.1f*(1-p);
                    float radius=.045f*(.5f+Mathf.Sin(p*Mathf.PI));
                    if(spore)Mote(at,radius,.7f*color,6,1);
                    else builder.Crystal(at,Quaternion.AngleAxis(age*(80+i*11),Vector3.up)*d,Mathf.Max(.02f,(ice?.25f:.18f)*(1-p)),radius*.65f,a+age*2,color);
                }
                var core=color;core.a*=Mathf.Pow(1-p,2)*.65f;
                Mote(bursts[n].point,.06f+Mathf.Sin(p*Mathf.PI)*.3f,core,8,2);
                if(actor.Definition.Role==EnemyRole.Boss||actor.Definition.Role==EnemyRole.Armored)
                {
                    var center=bursts[n].point-Vector3.up*.5f;float r=.2f+p*1.25f;
                    for(int i=0;i<24;i++){float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;builder.Segment(center+new Vector3(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r),center+new Vector3(Mathf.Sin(b)*r,0,Mathf.Cos(b)*r),.025f*(1-p),.015f*(1-p),color,5,1);}
                }
            }
            if(attack.Stage==EnemyAttackStage.Active&&attack.Repertoire!=null)
            {
                int available=attack.Repertoire.VisualAnchorCount,count=Edrath.UI.EdrathUiTheme.ReducedMotion?6:16;
                for(int i=0;i<count&&available>0;i++)
                {
                    var at=attack.Repertoire.VisualAnchor(Mathf.Min(available-1,i*available/count));float a=i*2.39996f+Time.time*2;
                    at+=new Vector3(Mathf.Sin(a)*.13f,Mathf.Cos(a*1.7f)*.12f,Mathf.Cos(a)*.13f);if(spore)Mote(at,.05f,tint,6,1);else builder.Crystal(at,new Vector3(Mathf.Cos(a),1,Mathf.Sin(a)),.1f,.025f,a,tint);
                }
            }
            builder.Apply(mesh);material.SetFloat("_Clock",Time.time);view.enabled=builder.VertexCount>0;
        }
        void Mote(Vector3 at,float radius,Color shade,int segments,int rings)
        {builder.Dome(at,radius,radius,shade,0,segments,rings);builder.Dome(at,radius,-radius,shade,0,segments,rings);}
        public void Clear(){for(int i=0;i<BurstLimit;i++)bursts[i].used=false;if(view!=null)view.enabled=false;if(leased){leased=false;live=Mathf.Max(0,live-1);}}
        void OnDisable()=>Clear();
        void OnDestroy(){Clear();if(world!=null)world.Offered-=Offered;if(actor!=null&&actor.Vitals!=null)actor.Vitals.Died-=Clear;if(mesh!=null)Destroy(mesh);if(material!=null)Destroy(material);}
    }
}
