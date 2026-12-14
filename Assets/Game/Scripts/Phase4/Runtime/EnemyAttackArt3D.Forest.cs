using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Edrath.Enemies
{
    public sealed partial class EnemyAttackArt3D
    {
        // Secondary, world-space particles. No collisions, queries, hit events or Unity random state.
        enum Seed { Splinter, Leaf, Spore, Silk, Drop }
        struct Fleck {
            public Vector3 origin,velocity;
            public float birth,life,size,angle;
            public Seed shape;
            public Color pigment;
        }
        const int Capacity=128;
        Fleck[] pool;
        int head,serial;
        float nextShed;
        Seed seed;
        bool woodland;
        Color pigment,glint;
        EnemyAbilityGeometry3D canopy;
        Mesh grains;
        MeshRenderer veil;
        public int ForestParticles{get;private set;}
        public bool ForestOverflow=>canopy!=null&&canopy.Overflowed;
        public MeshRenderer ForestLayer=>veil;
        void ForestIdentity(string id)
        {
            if(!id.StartsWith("veldrath:"))return;
            woodland=true;
            // Amber sap, pale cambium and lichen share the same highlights throughout the forest.
            (seed,pigment,glint)=id switch {
                "veldrath:lobo-corrupto" => (Seed.Splinter,new Color(.65f,.34f,.16f),new Color(1.65f,1.26f,.72f)),
                "veldrath:espora-saltarina" => (Seed.Spore,new Color(.52f,.72f,.09f),new Color(1.3f,1.55f,.38f)),
                "veldrath:acechador-raices" => (Seed.Leaf,new Color(.26f,.46f,.07f),new Color(1.26f,1.48f,.35f)),
                "veldrath:guardian-corteza" => (Seed.Splinter,new Color(.46f,.21f,.06f),new Color(1.58f,1.04f,.24f)),
                "veldrath:druida-marchito" => (Seed.Silk,new Color(.22f,.58f,.34f),new Color(.67f,1.55f,1.04f)),
                "veldrath:bestia-savia" => (Seed.Drop,new Color(.89f,.29f,.035f),new Color(1.85f,.93f,.16f)),
                "veldrath:vigia-corteza" => (Seed.Splinter,new Color(.68f,.26f,.04f),new Color(1.96f,.78f,.12f)),
                "veldrath:viuda-musgosa" => (Seed.Silk,new Color(.14f,.63f,.28f),new Color(.78f,1.7f,.98f)),
                "veldrath:sepulturero-micelar" => (Seed.Spore,new Color(.56f,.17f,.85f),new Color(1.38f,.72f,1.84f)),
                "veldrath:ciervo-mil-raices" => (Seed.Leaf,new Color(.12f,.61f,.65f),new Color(.69f,1.7f,2f)),
                _ => (Seed.Leaf,new Color(.28f,.51f,.1f),new Color(1.2f,1.48f,.55f))
            };
            int sigil=HuntBestiary.Seal(id);
            if(sigil>0){
                seed=sigil switch{5=>Seed.Splinter,6=>Seed.Leaf,7=>Seed.Drop,8=>Seed.Silk,_=>Seed.Spore};
                pigment=GuardianHeraldry.Accent(sigil).linear;
                glint=Color.Lerp(pigment,Color.white,.32f)*1.55f;
            }
        }
        void InitForest()
        {
            if(pool!=null)return;
            pool=new Fleck[Capacity];
            grains=new Mesh{name="Veldrath • Savia y polen"};grains.MarkDynamic();
            canopy=new EnemyAbilityGeometry3D(transform);
            var node=new GameObject("Savia • estelas del bosque"){layer=gameObject.layer};
            node.transform.SetParent(transform,false);
            node.AddComponent<MeshFilter>().sharedMesh=grains;
            veil=node.AddComponent<MeshRenderer>();veil.enabled=false;
            veil.sharedMaterials=new[]{material,material};
            veil.shadowCastingMode=ShadowCastingMode.Off;veil.receiveShadows=false;
        }
        void ResetForest(){
            if(veil!=null)veil.enabled=false;
            if(pool!=null)System.Array.Clear(pool,0,Capacity);
            head=ForestParticles=0;nextShed=0;
        }
        void Scatter(Vector3 point,Vector3 thrust,int amount,float force,bool guarded=false)
        {
            if(!woodland||Time.timeScale<=0||!isActiveAndEnabled||!actor.Vitals.Alive)return;
            Ensure();InitForest();
            if(Reduced)amount=Min(3,amount);
            for(int j=0;j<amount;j++){
                int i=serial++ & 8191;
                float a=i*2.399963f,t=Repeat(i*.618034f,1);
                Vector3 outward=new Vector3(Cos(a),0,Sin(a));
                var shape=guarded?Seed.Splinter:i%5==0?Seed.Leaf:seed;
                var velocity=thrust*(.4f+t*.68f)+force*(outward*(.44f+t*.56f)+Vector3.up*(.32f+Repeat(i*.317f,1)));
                if(shape==Seed.Spore)velocity*=.63f;
                pool[head]=new Fleck{origin=point+outward*(.065f+.12f*t),velocity=velocity,angle=a,birth=Time.time,
                    life=(Reduced?.27f:shape==Seed.Spore?.95f:.62f)*(.75f+t*.4f),shape=shape,
                    size=(.045f+.058f*t)*(actor.Category==EnemyCategory.Boss?1.4f:1),
                    pigment=guarded?new Color(.8f,.94f,1.32f):i%3==0?glint:pigment};
                head=(head+1)%Capacity;
            }
        }
        void ReleaseForest(EnemyAttackController a)
        {
            if(!woodland||a.Current==null)return;
            bool heavy=a.Current.Ultimate||actor.Category==EnemyCategory.Boss;
            Scatter(actor.Muzzle+Forward*actor.Definition.Radius,Forward*(Physical?2.6f:1.35f),heavy?33:18,heavy?2.35f:1.5f);
        }
        void ForestCharge(float charge,bool heavy)
        {
            int strands=Reduced?1:heavy?4:2;
            float radius=Clamp(actor.Definition.Height*.36f,.4f,1.2f);
            Vector3 side=Vector3.Cross(Vector3.up,Forward);
            Vector3 focus=actor.Muzzle+Forward*actor.Definition.Radius;
            for(int k=0;k<strands;k++){
                Vector3 last=default;
                for(int i=0;i<=12;i++){
                    float t=i/12f,angle=k*2*PI/strands+(Reduced?0:Time.time*2.7f)+t*(seed==Seed.Silk?4.3f:2.7f);
                    float extent=radius*(1.2f-t*.94f)*(.62f+.38f*charge);
                    Vector3 ray=side*Cos(angle)+Vector3.up*Sin(angle);
                    Vector3 tip=focus+ray*extent+Forward*(t-.65f)*radius;
                    if(i>0){
                        float width=.004f+.015f*t*charge;
                        canopy.Segment(last,tip,width,width*.8f,Alpha(Color.Lerp(pigment,glint,t),(.12f+.52f*charge)*t),4,1);
                    }
                    if(i%3==1)canopy.Crystal(tip,-ray,.05f+.085f*charge,.028f,angle,Alpha(glint,.2f+.62f*charge));
                    last=tip;
                }
            }
        }
        void ForestFrame(EnemyAttackController attack,bool running)
        {
            if(!woodland)return;
            InitForest();canopy.Clear();ForestParticles=0;
            bool heavy=actor.Category==EnemyCategory.Boss||attack.Current?.Ultimate==true;
            if(running&&attack.Stage==EnemyAttackStage.Windup)ForestCharge(Clamp01(attack.Elapsed/attack.Current.Windup),heavy);
            if(Time.time>=nextShed){
                nextShed=Time.time+(Reduced?.14f:.045f);
                if(running&&attack.Stage==EnemyAttackStage.Active){
                    var r=attack.Repertoire;
                    if(attack.Current.Delivery==EnemyDelivery.Choreography&&r!=null){
                        if(attack.Current.RepertoireId=="new_auto_stalker_burrow"&&r.VisualHeight<-.08f)
                            Scatter(transform.position+Vector3.up*.08f,Vector3.up*.75f,4,.82f);
                        if(attack.Current.RepertoireId=="new_auto_stag_boundstorm"&&r.VisualHeight>.08f){
                            Vector3 root=transform.position+Vector3.up*(r.VisualHeight+.46f);
                            Vector3 cross=Vector3.Cross(Forward,Vector3.up)*.47f;
                            Scatter(root+cross,-Forward*1.5f,3,1.05f);
                            Scatter(root-cross,-Forward*1.5f,3,1.05f);
                        }
                        int count=r.VisualContactCount;
                        for(int i=0;i<Min(4,count);i++)Scatter(r.VisualContact(i*count/Min(4,count)),Forward*.55f,heavy?5:3,1.25f);
                    }else if(attack.Current.Delivery==EnemyDelivery.Melee){
                        Scatter(actor.Muzzle+Forward*Min(attack.Current.Range*.5f,1.2f),Forward*1.4f,5,1.2f);
                    }
                }
                foreach(var shot in shots)if(shot.view!=null&&shot.view.activeInHierarchy)
                    Scatter(shot.view.transform.position,Vector3.up*.12f,Reduced?1:2,.68f);
            }
            for(int i=0;i<Capacity;i++){
                ref var f=ref pool[i];
                float age=Time.time-f.birth;
                if(f.life<=0||age>=f.life)continue;
                ForestParticles++;
                float t=age/f.life,angle=f.angle+age*6;
                float g=f.shape==Seed.Spore?.46f:f.shape==Seed.Silk?1.35f:3.4f;
                Vector3 p=f.origin+f.velocity*age-Vector3.up*(g*age*age);
                Vector3 axis=(f.velocity-Vector3.up*(2*g*age)).normalized;
                float size=f.size*(1-t*t);
                Color c=Alpha(f.pigment,(Reduced?.30f:.77f)*(1-t*t));
                if(f.shape==Seed.Leaf){
                    var u=new Vector3(Cos(angle),Sin(angle),.45f)*size;
                    var v=Vector3.Cross(u,axis)*.72f;
                    var keel=p+axis*size*.34f;
                    canopy.Quad(p-u*1.6f,p+v,p+u*1.6f,keel,c);
                    canopy.Quad(p-u*1.6f,keel,p+u*1.6f,p-v,Alpha(c*.65f,c.a));
                }else if(f.shape==Seed.Spore){
                    p+=new Vector3(Cos(angle),0,Sin(angle))*age*.21f;
                    canopy.Crystal(p-Vector3.up*size*.68f,Vector3.up,size*1.35f,size*.72f,angle,c);
                }else if(f.shape==Seed.Silk){
                    var bend=new Vector3(Cos(angle),0,Sin(angle))*size;
                    canopy.Segment(p,p-axis*size*2+bend,size*.29f,size*.16f,c,4,1);
                    canopy.Segment(p-axis*size*2+bend,p-axis*size*5,size*.16f,.001f,Alpha(c,c.a*.38f),4,1);
                }else{
                    canopy.Crystal(p-axis*size*2,axis,size*(f.shape==Seed.Drop?2.4f:3.8f),size*(f.shape==Seed.Drop?.76f:.36f),angle,c);
                }
            }
            veil.enabled=canopy.VertexCount>0;
            if(veil.enabled){canopy.Apply(grains);veil.SetPropertyBlock(properties);}
        }
    }
}
