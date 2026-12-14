#if UNITY_EDITOR
using System.Collections.Generic;
using Edrath.Nivoria;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed partial class ProposedAttackVideoGallery
    {
        readonly HashSet<string> identityFeatures=new HashSet<string>();
        readonly List<SpriteRenderer> ghosts=new List<SpriteRenderer>();int ghostUsed;Mesh spikeMesh;
        void Feature(string name)=>identityFeatures.Add(name);
        void Spike(Vector3 at,Vector3 direction,float length,float width,Color color)
        {
            if(length<.015f)return;
            if(spikeMesh==null){spikeMesh=new Mesh{name="Review tapered shard"};spikeMesh.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(.5f,0,.5f),new Vector3(-.5f,0,.5f),Vector3.up};spikeMesh.triangles=new[]{0,4,1,1,4,2,2,4,3,3,4,0,0,1,2,0,2,3};spikeMesh.RecalculateNormals();}
            var part=Put(PrimitiveType.Cube,at,new Vector3(width,length,width),color,"TaperedShard");part.transform.GetComponent<MeshFilter>().sharedMesh=spikeMesh;part.transform.rotation=Quaternion.FromToRotation(Vector3.up,direction.normalized);
        }
        void Ghost(Vector3 position,float alpha)
        {
            SpriteRenderer ghost;
            if(ghostUsed==ghosts.Count){var go=new GameObject("Review silhouette echo");go.layer=31;go.transform.SetParent(root.transform,false);ghost=go.AddComponent<SpriteRenderer>();ghosts.Add(ghost);}else ghost=ghosts[ghostUsed];
            ghostUsed++;ghost.gameObject.SetActive(true);ghost.transform.SetPositionAndRotation(position,body.transform.rotation);ghost.sprite=body.sprite;ghost.sharedMaterial=body.sharedMaterial;ghost.color=new Color(.55f,.55f,.8f,alpha);NivoriaSilhouetteMask.Bind(ghost,new MaterialPropertyBlock());
        }
        void Root(Vector3 from,Vector3 to,float growth,float thickness,Color tip)
        {
            var wood=new Color(.29f,.21f,.12f);var delta=to-from;var side=Vector3.Cross(delta.normalized,Vector3.up);Vector3 last=from;
            for(int i=1;i<=9;i++){float t=i/9f;if(t>growth+.02f)break;var next=Vector3.Lerp(from,to,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*.4f+side*Mathf.Sin(t*9)*.16f;Segment(last,next,thickness*(1-t*.7f),wood);if(i%3==0)Spike(next,side*(i%2==0?1:-1)+Vector3.up,.45f,.2f,tip);last=next;}
        }
        void IceFan(Vector3 from,int count,float progress,float spread,bool release)
        {
            for(int i=0;i<count;i++){var d=Quaternion.Euler(0,(i-(count-1)*.5f)*spread,0)*Vector3.right;
                if(!release)Segment(from+Vector3.up*.04f,from+d*6+Vector3.up*.04f,.015f,new Color(.23f,.4f,.5f));
                else{var point=from+d*(.5f+progress*6)+Vector3.up*.8f;Spike(point,d,.9f,.19f,new Color(.52f,.87f,1));Segment(point-d*.45f,point-d*.85f,.035f,new Color(.25f,.55f,.8f));}}
        }
        void Cloud(Vector3 at,float radius,float age,Color color,int count=20)
        {
            for(int i=0;i<count;i++){float a=i*2.399f+age*.7f;float r=radius*Mathf.Sqrt((i+.5f)/count);var pos=at+new Vector3(Mathf.Cos(a)*r,.25f+Mathf.Repeat(i*.17f+age*.5f,1.3f),Mathf.Sin(a)*r);Put(PrimitiveType.Sphere,pos,Vector3.one*(.1f+(i%3)*.055f),Color.Lerp(color,new Color(.72f,.68f,.33f),i%4*.13f));}
        }
        void Anchor(Vector3 at,float angle)
        {
            var rotation=Quaternion.Euler(0,angle,0);var up=Vector3.up;var side=rotation*Vector3.forward;var steel=new Color(.45f,.58f,.65f);
            Segment(at,at+up*1.25f,.09f,steel);Segment(at+up*.9f-side*.3f,at+up*.9f+side*.3f,.075f,steel);
            for(int s=-1;s<=1;s+=2){Segment(at,at+side*s*.5f+up*.2f,.08f,steel);Spike(at+side*s*.5f+up*.2f,up-side*s*.5f,.45f,.18f,steel);}
            Ring(at+up*1.3f,.16f,0,steel,0);
        }
        void Chain(Vector3 a,Vector3 b){for(int i=0;i<8;i++){var at=Vector3.Lerp(a,b,i/7f);Segment(at,at+Vector3.up*.14f,.025f,new Color(.4f,.47f,.49f));Segment(at,at+(b-a).normalized*.17f,.025f,new Color(.4f,.47f,.49f));}}
        void IceWave(float progress,float z,float gap)
        {
            float x=Mathf.Lerp(-2,5,progress);
            for(int i=-4;i<=4;i++){float location=i*.7f;if(Mathf.Abs(location-gap)<.65f)continue;var at=new Vector3(x,.04f,z+location);Spike(at,new Vector3(.5f,1,0),1.1f+Mathf.Sin(i+progress*4)*.25f,.35f,new Color(.28f,.65f,.8f));}
        }
        bool DrawIdentity(Subject subject,Move move,int stage,float p,Color danger)
        {
            string id=subject.id;bool fire=stage==1;float growth=stage==0?p:stage==1?1:1-p;int index=System.Array.IndexOf(subject.actions,move);
            bool ice=id.StartsWith("nivoria:");var cold=new Color(.5f,.83f,1);var poison=new Color(.61f,.45f,.75f);var sap=new Color(.84f,.48f,.12f);
            if(id.Contains("capitan"))
            {
                if(index==0||index==3){Feature(index==0?"anchor.sweep":"anchor.drag-wave");float a=fire?Mathf.Lerp(-80,80,p):stage==0?-80:80;var at=start+Quaternion.Euler(0,a,0)*Vector3.right*2;Anchor(at,a);Chain(start+Vector3.up,at+Vector3.up);if(index==3&&fire&&p>.45f)IceWave((p-.45f)/.55f,0,1);}
                else if(index==1){Feature("anchor.throw-return");float t=fire?Mathf.Sin(p*Mathf.PI):0;var at=Vector3.Lerp(start,aim,t);Anchor(at,90);Chain(start+Vector3.up,at+Vector3.up*1.2f);}
                else{Feature(index==2?"wave.single":index==4?"waves.crossed":"waves.lanes-alternate");if(!fire){for(int lane=-2;lane<=2;lane++)Segment(new Vector3(-2,.04f,lane),new Vector3(5,.04f,lane),.025f,danger);}else if(index==2)IceWave(p,0,1.4f);else if(index==4){IceWave(p,1,-1);IceWave(1-p,-1,1);}else{int lane=(int)(p*3);IceWave(Mathf.Repeat(p*3,1),lane-1,lane==1?-1.4f:1.4f);}}
                return true;
            }
            if(id.Contains("astronoma"))
            {
                if(index==1){Feature("astral.star-fan");if(fire)for(int i=-2;i<=2;i++){var d=Quaternion.Euler(0,i*21,0)*Vector3.right;var at=start+d*(.4f+p*6)+Vector3.up;for(int ray=0;ray<4;ray++)Spike(at,Quaternion.Euler(0,ray*90,0)*Vector3.right,.32f,.1f,new Color(.85f,.72f,1));}else IceFan(start,5,p,21,false);}
                else if(index==2||index==4){Feature(index==2?"constellation.clockwise":"constellation.alternating");for(int i=0;i<5;i++){int order=index==2?i:new[]{0,3,1,4,2}[i];var at=aim+Quaternion.Euler(0,i*72,0)*Vector3.forward*2;Put(PrimitiveType.Sphere,at+Vector3.up*.12f,Vector3.one*.16f,cold);var next=aim+Quaternion.Euler(0,(i+1)*72,0)*Vector3.forward*2;Segment(at+Vector3.up*.04f,next+Vector3.up*.04f,.025f,danger);if(fire&&Mathf.Clamp((int)(p*5),0,4)==order)Spike(at,Vector3.up,2,.5f,new Color(.75f,.57f,1));}}
                else{Feature(index==0?"mirror.one-reflection":index==3?"mirror.two-reflections":"mirror.grid-sequential");var points=new[]{start+Vector3.up, new Vector3(-.8f,1,2.6f),new Vector3(3,1,-1.8f),new Vector3(4.5f,1,2.4f)};int mirrors=index==0?1:2;for(int i=1;i<=mirrors;i++){var plate=Put(PrimitiveType.Cube,points[i],new Vector3(.15f,1.8f,1),new Color(.44f,.52f,.67f));plate.transform.rotation=Quaternion.Euler(0,i==1?35:-35,0);}for(int i=0;i<=mirrors;i++){var end=i==mirrors?aim+Vector3.up:points[i+1];bool on=fire&&(index!=5||Mathf.Clamp((int)(p*3),0,2)==i);Segment(points[i],end,on?.12f:.02f,on?new Color(.92f,.75f,1):danger);}if(index==5)for(int row=-1;row<=1;row++){bool on=fire&&Mathf.Clamp((int)(p*3),0,2)==row+1;Segment(new Vector3(-1,.08f,row*2),new Vector3(5,.08f,row*2),on?.12f:.02f,on?cold:danger);}}
                return true;
            }
            if(id.Contains("reina"))
            {
                if(index==0||index==3){Feature(index==0?"sceptre.crescent":"sceptre-followed-by-spear");if(fire){float t=index==3?Mathf.Min(p*2,1):p;for(int i=0;i<10;i++){float angle=-70+t*130-i*3;var at=start+Quaternion.Euler(0,angle,0)*Vector3.right*2;Spike(at,Vector3.up,.15f+i*.025f,.15f,cold);}if(index==3&&p>.5f)IceFan(start,1,(p-.5f)*2,0,true);}else Ring(start+Vector3.up*.04f,2,p,danger,200);}
                else if(index==1){Feature("royal.three-lances");IceFan(start,3,p,24,fire);}
                else if(index==2){Feature("royal.broken-crown-ring");for(int i=0;i<14;i++){float angle=40+i*20;var at=aim+Quaternion.Euler(0,angle,0)*Vector3.forward*(fire?1+p*3:3);Spike(at,Vector3.up,fire?.7f:.12f,.22f,fire?cold:danger);}}
                else if(index==4){Feature("royal.inward-cracks");for(int side=-1;side<=1;side+=2)for(int j=0;j<7;j++){var at=new Vector3(1+j*.65f,.04f,side*(4-(fire?p:0)*2));Segment(at,at+new Vector3(.25f,0,-side*.4f),.035f,danger);if(fire&&j<=p*8)Spike(at,Vector3.up,1,.24f,cold);}}
                else{Feature("royal.ultimate-three-chapters");if(!fire){Ring(aim+Vector3.up*.03f,2.7f,p,danger,70);for(int i=0;i<4;i++)Put(PrimitiveType.Sphere,aim+Quaternion.Euler(0,i*90,0)*Vector3.forward*2,Vector3.one*.2f,cold);}else if(p<.33f)IceFan(start,3,p/.33f,24,true);else if(p<.66f){float t=(p-.33f)/.33f;for(int i=0;i<12;i++){float a=40+i*23;Spike(aim+Quaternion.Euler(0,a,0)*Vector3.forward*(1+t*2.4f),Vector3.up,.7f,.2f,cold);}}else{int selected=Mathf.Clamp((int)((p-.66f)/.34f*4),0,3);for(int i=0;i<4;i++){var at=aim+Quaternion.Euler(0,i*90,0)*Vector3.forward*2;Ring(at+Vector3.up*.03f,.7f,p,danger,0);if(i==selected)for(int j=0;j<4;j++)Spike(at+Quaternion.Euler(0,j*90,0)*Vector3.right*.4f,Vector3.up,2.2f,.4f,cold);}}}
                return true;
            }
            if(id.Contains("vigia-corteza")||id.Contains("ciervo-mil"))
            {
                bool deer=id.Contains("ciervo");
                if(move.pattern=="charge"||move.pattern=="doublecharge") {Feature(deer?"antlers.charge-changing-direction":"wood.charge");if(fire){float t=move.pattern=="doublecharge"?Mathf.Repeat(p*2,1):p;var end=move.pattern=="doublecharge"&&p>.5f?aim+Vector3.forward*2:aim;body.transform.position=Vector3.Lerp(start,end,t);for(int i=0;i<6;i++)Cloud(Vector3.Lerp(start,body.transform.position,i/6f),.2f,p,new Color(.4f,.29f,.1f),2);}else Segment(start+Vector3.up*.03f,aim+Vector3.up*.03f,.06f,danger);}
                else if(move.pattern=="wall"||move.pattern=="walls"){Feature(move.pattern=="wall"?"roots.living-gate":"roots.staggered-gates");int rows=move.pattern=="walls"?2:1;for(int row=0;row<rows;row++)for(int i=-3;i<=3;i++)if(i!=row){var at=new Vector3(row*2,0,i);Root(at,at+Vector3.up*2.4f,growth,.18f,new Color(.45f,.65f,.18f));}}
                else if(index==5){Feature(deer?"roots.mandala-sector-expansion":"roots.crown-radial-release");for(int i=0;i<11;i++){var d=Quaternion.Euler(0,35+i*28,0)*Vector3.forward;float t=fire?Mathf.Clamp01(p*1.8f-i*.06f):growth*.25f;Root(aim,aim+d*(deer?4.2f:3.2f),t,.12f,new Color(.42f,.8f,.18f));}}
                else if(move.pattern=="cleave"||move.pattern=="slam"||move.pattern=="double"){Feature(deer?"antlers.physical-sweep":"wood.maul-and-splinters");if(fire){float t=move.pattern=="double"?Mathf.Repeat(p*2,1):p;var end=start+Quaternion.Euler(0,Mathf.Lerp(-65,65,t),0)*Vector3.right*2;Segment(start+Vector3.up,end+Vector3.up*(1.8f-t*1.5f),.19f,new Color(.4f,.26f,.13f));if(move.pattern=="double"&&p>.5f)for(int i=0;i<4;i++)Root(start,aim+Vector3.forward*(i-1.5f),Mathf.Repeat(p*2,1),.1f,element);}else Ring(start+Vector3.up*.03f,2.3f,p,danger,210);}
                else{Feature(deer?"roots.bifurcating-antler-paths":"roots.travelling-line");int n=move.phase==2?4:3;for(int i=0;i<n;i++){var end=aim+Vector3.forward*(i-(n-1)*.5f)*1.3f;Root(start,end,fire?p:growth*.2f,.12f,element);}}
                return true;
            }
            if(id.Contains("viuda"))
            {
                if(move.pattern=="clone"||move.pattern=="clones"){Feature(move.pattern=="clone"?"illusion.one-body-echo":"illusion.two-echoes-one-real");Ghost(start+Vector3.forward*2,.42f);if(move.pattern=="clones")Ghost(start+Vector3.back*2,.42f);Ring(start+Vector3.up*.04f,.7f,p,new Color(.8f,.5f,.9f),0);if(fire){var d=(aim-start).normalized;for(int j=-1;j<=1;j++)Spike(start+Vector3.up+d*(.6f+p*2)+Vector3.forward*j*.25f,d,.8f,.08f,poison);}}
                else if(move.pattern=="cleave"){Feature("illusion.triple-claw");if(fire)for(int j=-1;j<=1;j++){var d=Quaternion.Euler(0,-50+p*100,0)*Vector3.right;Spike(start+d*1.1f+Vector3.up+Vector3.forward*j*.2f,d,1,.08f,poison);}else Ring(start+Vector3.up*.03f,2,p,danger,220);}
                else if(move.pattern=="cross"){Feature("illusion.diagonal-cross");for(int side=-1;side<=1;side+=2){Vector3 a=aim+new Vector3(-2,.04f,side*2),b=aim+new Vector3(2,.04f,-side*2);Segment(a,b,fire?.08f:.02f,fire?poison:danger);if(fire)Ghost(Vector3.Lerp(a,b,p),.5f);}}
                else if(move.pattern=="sequence"){Feature("illusion.blooms-between-reflections");for(int i=0;i<4;i++){var at=aim+Quaternion.Euler(0,45+i*90,0)*Vector3.forward*2;Ghost(at,.25f);Ring(at+Vector3.up*.04f,.8f,p,danger,0);if(fire&&i==Mathf.Clamp((int)(p*4),0,3))Cloud(at,1,p,poison,26);}}
                else{Feature("illusion.shredded-moss-fan");if(fire)for(int i=-2;i<=2;i++){var d=Quaternion.Euler(0,i*20,0)*Vector3.right;Spike(start+d*(.4f+p*6)+Vector3.up,d,.5f,.25f,poison);}else IceFan(start,5,p,20,false);}
                return true;
            }
            if(id.Contains("sepulturero"))
            {
                if(index==0){Feature("grave.shovel-slam");var tool=start+Vector3.right*(fire?.8f+p:1)+Vector3.up*(fire?2*(1-p):1+p);Segment(start+Vector3.up,tool,.07f,new Color(.35f,.24f,.1f));Put(PrimitiveType.Cube,tool,new Vector3(.55f,.15f,.7f),new Color(.45f,.46f,.4f));if(fire&&p>.5f)Cloud(aim,1.1f,p,poison);}
                else if(index==1){Feature("pollen.heavy-pod");var at=Vector3.Lerp(start,aim,fire?p:0)+Vector3.up*(.5f+(fire?Mathf.Sin(p*Mathf.PI)*1.3f:.8f));Put(PrimitiveType.Sphere,at,new Vector3(.6f,.45f,.6f),new Color(.34f,.22f,.35f));if(fire)Cloud(at,.4f,p,poison,10);}
                else if(index==2||index==3){Feature(index==2?"pollen.infected-sector":"pollen.alternating-sectors");int n=index==2?1:2;for(int i=0;i<n;i++){var at=aim+Vector3.forward*(i==0?1.4f:-1.4f);Ring(at+Vector3.up*.03f,1.5f,p,danger,0);if(fire&&(n==1||i==(p<.5f?0:1)))Cloud(at,1.5f,p,poison,32);}}
                else if(index==4){Feature("grave.two-tomb-emergences");for(int i=0;i<2;i++){var at=aim+Vector3.forward*(i==0?1.5f:-1.5f);var scale=fire&&i==(p<.5f?0:1)?1.5f:.15f;Put(PrimitiveType.Cube,at+Vector3.up*scale*.5f,new Vector3(.9f,scale,.6f),new Color(.26f,.3f,.27f));if(fire)Cloud(at,.65f,p,poison,8);}}
                else{Feature("pollen.requiem-moving-fronts");for(int row=0;row<3;row++){var at=new Vector3(-1+row*2,.05f,0);Segment(at+Vector3.back*3,at+Vector3.forward*3,.035f,danger);if(fire&&row==Mathf.Clamp((int)(p*3),0,2))for(int j=-3;j<=3;j++)Cloud(at+Vector3.forward*j,.4f,p,poison,6);}}
                return true;
            }
            if(id.Contains("abismo"))
            {
                if(index==1){Feature("worm.tail-crescent");if(fire){var end=start+Quaternion.Euler(0,-75+p*150,0)*Vector3.right*3;Segment(start+Vector3.up*.3f,end+Vector3.up*.3f,.22f,cold);for(int i=0;i<4;i++)Spike(Vector3.Lerp(start,end,i/4f),Vector3.up,.6f,.2f,cold);}else Ring(start+Vector3.up*.03f,3,p,danger,190);}
                else if(index==2){Feature("worm.shard-spit");IceFan(start,5,p,17,fire);}
                else if(index==4){Feature("worm.deep-fault");for(int i=0;i<9;i++){var at=Vector3.Lerp(start,aim+Vector3.right*2,i/8f);Segment(at+Vector3.back*.15f,at+Vector3.forward*.15f,.05f,danger);if(fire&&i<p*10)Spike(at,Vector3.up,1.5f,.38f,cold);}}
                else{Feature(index==0?"worm.single-breach":index==3?"worm.double-breach":"worm.ultimate-breach-chain");int n=index==0?1:index==3?2:4;int selected=fire?Mathf.Clamp((int)(p*n),0,n-1):0;for(int i=0;i<n;i++){var at=aim+Vector3.forward*(i-(n-1)*.5f)*1.7f;Ring(at+Vector3.up*.03f,1.1f,p,danger,0);if(fire&&i==selected){float local=Mathf.Repeat(p*n,1);body.transform.position=at+Vector3.up*(Mathf.Sin(local*Mathf.PI)*.8f);body.color=new Color(1,1,1,Mathf.Sin(local*Mathf.PI));for(int j=0;j<7;j++)Spike(at+Quaternion.Euler(0,j*51,0)*Vector3.right*.9f,Vector3.up,.7f,.2f,cold);}}}
                return true;
            }
            // Families: distinguish anatomy, material, travel and support, not just the hue.
            if(id.Contains("lobo"))
            {
                if(move.pattern=="heal"){Feature("wolf.howl-visible-pressure");for(int i=0;i<3;i++){float r=.4f+(fire?Mathf.Repeat(p+i*.28f,1):p*.3f)*2;Ring(start+Vector3.up*(.5f+i*.18f),r,p,danger,150);}body.transform.localRotation=Quaternion.Euler(0,0,fire?-9:0);}
                else if(move.pattern=="cone"){Feature("wolf.frost-breath-cone");if(fire)for(int i=0;i<25;i++){float t=Mathf.Repeat(i*.13f+p,1);var at=start+Vector3.right*(.5f+t*3.2f)+Vector3.forward*Mathf.Sin(i*3.1f)*t*1.4f+Vector3.up*(.4f+(i%3)*.12f);Spike(at,Vector3.right,.23f,.1f,cold);}else for(int i=-1;i<=1;i++)Segment(start+Vector3.up*.04f,start+Vector3.right*3.5f+Vector3.forward*i*1.5f,.025f,danger);}
                else if(move.pattern=="jump"){Feature(ice?"wolf.ice-pounce":"wolf.leaping-pounce");Ring(aim+Vector3.up*.04f,.8f,p,danger,0);if(fire){body.transform.position=Vector3.Lerp(start,aim,p)+Vector3.up*Mathf.Sin(p*Mathf.PI)*1.1f;if(p>.7f)Cloud(aim,.7f,p,ice?cold:sap,10);}}
                else{Feature(move.pattern=="thrust"?"wolf.jaw-snap":"wolf.paw-three-claws");if(fire){float bite=Mathf.Sin(p*Mathf.PI);body.transform.position+=Vector3.right*bite*.6f;for(int j=-1;j<=1;j++)Spike(start+Vector3.right*(.5f+bite)+Vector3.up*.65f+Vector3.forward*j*.15f,Vector3.right,.3f,.11f,ice?cold:new Color(.9f,.86f,.7f));}else Segment(start+Vector3.up*.04f,aim+Vector3.up*.04f,.025f,danger);}
                return true;
            }
            if(id.Contains("coloso")||id.Contains("bestia-savia"))
            {
                bool rock=id.Contains("coloso");var color=rock?cold:sap;
                if(move.pattern=="charge"){Feature("resin.body-charge-and-droplets");if(fire){body.transform.position=Vector3.Lerp(start,aim,p);for(int i=0;i<10;i++)Put(PrimitiveType.Sphere,Vector3.Lerp(start,body.transform.position,i/10f)+Vector3.up*.12f,Vector3.one*.2f,sap);}else Segment(start,aim,.08f,danger);}
                else if(move.pattern=="fan"){Feature("colossus.large-faceted-shards");IceFan(start,3,p,25,fire);}
                else if(move.pattern=="line"){Feature("colossus.zigzag-fissure");for(int i=0;i<10;i++){var at=Vector3.Lerp(start,aim+Vector3.right*2,i/9f)+Vector3.forward*((i%2==0?1:-1)*.25f);if(fire&&i<=p*11)Spike(at,Vector3.up,1+(i%3)*.3f,.45f,cold);else Put(PrimitiveType.Cube,at+Vector3.up*.02f,new Vector3(.4f,.03f,.3f),danger);}}
                else if(move.pattern=="ground"){Feature("resin.heavy-burst-and-splatters");Ring(aim+Vector3.up*.02f,1.7f,p,danger,0);if(fire)for(int i=0;i<16;i++){var dir=Quaternion.Euler(0,i*22.5f,0)*Vector3.right;Put(PrimitiveType.Sphere,aim+dir*p*2+Vector3.up*Mathf.Sin(p*Mathf.PI)*1.8f,new Vector3(.25f,.4f,.25f),sap);}}
                else{Feature(move.pattern=="cleave"?"colossus.arm-boulder-sweep":move.pattern=="double"?"resin.alternating-fists":"heavy.descending-fist");if(fire){float t=move.pattern=="double"?Mathf.Repeat(p*2,1):p;var at=move.pattern=="cleave"?start+Quaternion.Euler(0,-60+p*120,0)*Vector3.right*2.2f+Vector3.up:aim+Vector3.up*(.4f+2.3f*(1-t));Put(PrimitiveType.Sphere,at,new Vector3(1,1.1f,.9f),color);if(t>.6f)for(int i=0;i<6;i++)Spike(aim+Quaternion.Euler(0,i*60,0)*Vector3.forward*(t-.5f)*2,Vector3.up,.6f,.25f,color);}else Ring(aim+Vector3.up*.03f,1.3f,p,danger,0);}
                return true;
            }
            if(id.Contains("espectro"))
            {
                if(move.pattern=="sidestep"){Feature("spectre.echo-step-and-needle");float step=stage==0?p:1;body.transform.position=start+Vector3.forward*step*2;Ghost(start,.2f*(1-step));if(fire)Spike(Vector3.Lerp(body.transform.position,aim,p)+Vector3.up,Vector3.right,.8f,.15f,cold);}
                else if(move.pattern=="ring"){Feature("spectre.expanding-hollow-halo");Ring(aim+Vector3.up*(.3f+p*.5f),fire?1+p*2.5f:2.5f,p,new Color(.6f,.55f,.9f),70);}
                else if(move.pattern=="fan"){Feature("spectre.floating-needle-array");IceFan(start,5,p,15,fire);}
                else{Feature("spectre.hand-reach");if(fire)for(int i=0;i<3;i++)Spike(start+Vector3.right*(.6f+p*1.4f)+Vector3.up+Vector3.forward*(i-1)*.2f,Vector3.right,.4f,.08f,new Color(.72f,.6f,.9f));}
                return true;
            }
            if(id.Contains("caballero"))
            {
                if(move.pattern=="wave"){Feature("knight.detached-ice-crescent");if(fire)for(int i=0;i<12;i++){var at=start+Vector3.right*p*6+Quaternion.Euler(0,-65+i*12,0)*Vector3.right;Spike(at,Vector3.up,.6f,.13f,cold);}else Segment(start+Vector3.up*.03f,start+Vector3.right*6,.04f,danger);}
                else{Feature(move.pattern=="thrust"?"knight.steel-lunge":move.pattern=="slam"?"knight.guard-break-overhead":"knight.steel-sword-sweep");var hilt=start+Vector3.up;var direction=move.pattern=="cleave"?Quaternion.Euler(0,-70+(fire?p:0)*140,0)*Vector3.right:move.pattern=="slam"?new Vector3(1,fire?1-p*2:1,0).normalized:Vector3.right;Spike(hilt+direction*.3f,direction,fire?1.2f+Mathf.Sin(p*Mathf.PI)*.5f:1.2f,.2f,new Color(.8f,.85f,.89f));Segment(hilt+Vector3.forward*.2f,hilt-Vector3.forward*.2f,.04f,new Color(.5f,.4f,.2f));}
                return true;
            }
            if(id.Contains("sacerdote")||id.Contains("druida"))
            {
                bool priest=id.Contains("sacerdote");
                if(move.pattern=="heal"){Feature(priest?"priest.crystal-chalice-healing":"druid.leaf-stream-assistance");var ally=aim+Vector3.forward*1.5f;for(int i=0;i<9;i++){float t=fire?Mathf.Repeat(p+i*.11f,1):i/9f;var at=Vector3.Lerp(start,ally,t)+Vector3.up*(.4f+Mathf.Sin(t*Mathf.PI)*1.5f);if(priest)Spike(at,Vector3.up,.3f,.15f,new Color(.5f,1,.85f));else Spike(at,Vector3.right+Vector3.up,.4f,.25f,new Color(.5f,.8f,.2f));}Ring(ally+Vector3.up*.03f,.8f,p,new Color(.35f,.85f,.5f),0);}
                else if(move.pattern=="thrust"){Feature(priest?"priest.physical-staff-jab":"druid.wooden-staff-jab");var tip=start+Vector3.right*(fire?.7f+Mathf.Sin(p*Mathf.PI):.5f)+Vector3.up;Segment(start+Vector3.up*.2f,tip,.07f,new Color(.4f,.3f,.18f));if(priest)Spike(tip,Vector3.up,.25f,.18f,cold);}
                else if(move.pattern=="ground"){Feature("druid.targeted-root-cage");for(int i=0;i<7;i++){var at=aim+Quaternion.Euler(0,i*51,0)*Vector3.right;Root(at,at+Vector3.up*1.8f,fire?p:growth*.2f,.09f,new Color(.45f,.7f,.2f));}}
                else if(priest){Feature(move.pattern=="fan"?"priest.chalice-five-darts":"priest.snow-orb");if(move.pattern=="fan")IceFan(start,5,p,18,fire);else{var at=Vector3.Lerp(start,aim,fire?p:0)+Vector3.up;Put(PrimitiveType.Sphere,at,Vector3.one*.45f,new Color(.75f,.9f,1));for(int i=0;i<5;i++)Spike(at,Quaternion.Euler(0,i*72+p*120,0)*Vector3.right,.4f,.08f,cold);}}
                else{Feature("druid.arcing-seed-fan");for(int i=-2;i<=2;i++){var d=Quaternion.Euler(0,i*18,0)*Vector3.right;var at=start+d*(fire?p*6:.3f)+Vector3.up*(.6f+(fire?Mathf.Sin(p*Mathf.PI):.2f));Put(PrimitiveType.Sphere,at,new Vector3(.18f,.3f,.18f),new Color(.6f,.35f,.1f));Spike(at,Vector3.up,.25f,.15f,new Color(.45f,.75f,.15f));}}
                return true;
            }
            if(id.Contains("gusano-hielo"))
            {
                if(move.pattern=="fan"){Feature("small-worm.ice-spit");IceFan(start,1,p,0,fire);}
                else if(move.pattern=="line"){Feature("small-worm.moving-snow-ridge");for(int i=0;i<7;i++){var at=Vector3.Lerp(start,aim,i/6f);Put(PrimitiveType.Sphere,at+Vector3.up*.08f,new Vector3(.5f,fire&&Mathf.Abs(p-i/6f)<.25f?.5f:.12f,.5f),cold);}if(fire)body.transform.position=Vector3.Lerp(start,aim,p);}
                else if(move.pattern=="ground"){Feature("small-worm.vertical-breach");Ring(aim+Vector3.up*.03f,.9f,p,danger,0);if(fire){body.transform.position=aim+Vector3.up*Mathf.Sin(p*Mathf.PI)*.7f;body.color=new Color(1,1,1,Mathf.Sin(p*Mathf.PI));for(int j=0;j<7;j++)Spike(aim+Quaternion.Euler(0,j*51,0)*Vector3.right*.8f,Vector3.up,.5f,.18f,cold);}}
                else{Feature("small-worm.jaw-bite");if(fire){body.transform.position+=Vector3.right*Mathf.Sin(p*Mathf.PI)*.6f;for(int i=0;i<5;i++)Spike(start+Vector3.right*(.6f+Mathf.Sin(p*Mathf.PI)) +Vector3.up*.7f+Vector3.forward*(i-2)*.14f,Vector3.right,.25f,.08f,new Color(.88f,.93f,1));}}
                return true;
            }
            if(id.Contains("espora"))
            {
                if(move.pattern=="jump"){Feature("spore.bouncing-cap-impact");Ring(aim+Vector3.up*.03f,1,p,danger,0);if(fire){body.transform.position=Vector3.Lerp(start,aim,p)+Vector3.up*Mathf.Sin(p*Mathf.PI)*1.8f;if(p>.7f)Cloud(aim,1,p,poison);}}
                else if(move.pattern=="fan"){Feature("spore.lobbed-pod");var at=Vector3.Lerp(start,aim,fire?p:0)+Vector3.up*(.4f+(fire?Mathf.Sin(p*Mathf.PI)*2:.3f));Put(PrimitiveType.Sphere,at,new Vector3(.5f,.3f,.5f),poison);if(fire&&p>.75f)Cloud(aim,.8f,p,poison);}
                else{Feature("spore.stationary-poison-cloud");Ring(aim+Vector3.up*.03f,1.5f,p,danger,0);if(fire)Cloud(aim,1.5f,p,poison,36);}
                return true;
            }
            if(id.Contains("guardian-corteza")||id.Contains("acechador"))
            {
                if(move.pattern=="armor"){Feature("bark.closing-plates-revealed-core");for(int i=0;i<6;i++){var at=start+Quaternion.Euler(0,i*60,0)*Vector3.right*(fire?.6f+Mathf.Sin(p*Mathf.PI)*.6f:1);Put(PrimitiveType.Cube,at+Vector3.up,new Vector3(.3f,1.8f,.4f),new Color(.31f,.2f,.12f));}Put(PrimitiveType.Sphere,start+Vector3.up,Vector3.one*.45f,new Color(.7f,.9f,.2f));}
                else if(move.pattern=="line"){Feature(id.Contains("acechador")?"roots.ambush-successive-spines":"roots.guardian-branching-line");for(int i=0;i<5;i++){var at=Vector3.Lerp(start,aim,i/4f);Root(at,at+Vector3.up*1.3f,fire?Mathf.Clamp01(p*2-i*.17f):growth*.1f,.11f,new Color(.45f,.7f,.2f));}}
                else if(move.pattern=="charge"){Feature("stalker.retreat-then-lunge");if(stage==0)body.transform.position-=Vector3.right*p*.7f;else if(fire)body.transform.position=Vector3.Lerp(start-Vector3.right*.7f,aim,p);Segment(start,aim,.035f,danger);}
                else{Feature(move.pattern=="thrust"?"stalker.root-spear":move.pattern=="cleave"?"bark.heavy-arm-sweep":"bark.overhead-fist");if(fire){var at=move.pattern=="cleave"?start+Quaternion.Euler(0,-60+p*120,0)*Vector3.right*2+Vector3.up:aim+Vector3.up*(2.2f*(1-p)+.2f);if(move.pattern=="thrust")Spike(start+Vector3.up,Vector3.right,.6f+p*1.8f,.2f,new Color(.4f,.3f,.13f));else Put(PrimitiveType.Sphere,at,new Vector3(.7f,.9f,.7f),new Color(.36f,.25f,.15f));}else Ring(aim+Vector3.up*.03f,.9f,p,danger,0);}
                return true;
            }
            return false;
        }
    }
}
#endif
