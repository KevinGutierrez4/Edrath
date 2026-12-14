using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Edrath.Veldrath
{
    // All measurements are relative to the authored threshold. Positive Z faces the road.
    internal sealed class VeldrathPortalSkyline : MonoBehaviour
    {
        DungeonThresholdPresentation.Entrance[] entrances;
        VeldrathGround land;
        VeldrathQuestWorld story;
        int previous=-1;
        Transform district;
        float inspectAt;
        readonly bool[] cleared=new bool[4];
        void RefreshLife(){
            if(Time.unscaledTime<inspectAt)return;
            inspectAt=Time.unscaledTime+.35f;
            if(!story)story=player.GetComponent<VeldrathQuestWorld>();
            if(!story||!story.Ready)return;
            var ledger=story.Session;
            int mask=0;
            for(int i=0;i<4;i++){
                bool won=ledger.VeldrathFact("d"+i+".boss");
                if(won)mask|=1<<i;
                if(cleared[i]==won)continue;
                cleared[i]=won;
                var old=precincts[i];
                var node=new GameObject(old.name);
                node.transform.SetParent(transform,false);
                node.transform.SetPositionAndRotation(old.position,old.rotation);
                node.SetActive(old.gameObject.activeSelf);
                new Builder(i,won).Finish(node,surface,entrances[i],land);
                precincts[i]=node.transform;
                old.gameObject.SetActive(false);Destroy(old.gameObject);
            }
            for(int i=0;i<signals.Length;i++)if(ledger.VeldrathFact(signals[i]))mask|=1<<(4+i);
            if(mask==previous)return;
            previous=mask;
            if(district){district.gameObject.SetActive(false);Destroy(district.gameObject);}
            if(mask==0)return;
            var town=new GameObject("Veldrath · Memoria de la plaza");
            district=town.transform;district.SetParent(transform,false);
            district.position=land.At(new Vector2(250,32));
            new Builder(0).Town(town,surface,land,mask);
        }
        static readonly string[] signals={"teren.alive","teren.gone","elian.alive","elian.lost","patients.alive","patient.saved","patient.gone","pledge.knots","pledge.notches","pledge.beats","pledge.cloth","pledge.wick","pledge.thread","pledge.kin","pledge.keeper","patients.isolated"};

        Material surface;
        readonly List<Transform> precincts=new();
        Transform player;
        internal void Build(DungeonThresholdPresentation.Entrance[] sites,Transform actor){
            player=actor;entrances=sites;land=FindAnyObjectByType<VeldrathGround>();
            surface=new Material(Resources.Load<Shader>("ForestGates"));
            foreach(var site in sites){
                var node=new GameObject("Cuenca monumental D"+(site.Index+1));
                node.transform.SetParent(transform,false);
                node.transform.SetPositionAndRotation(site.Portal,Quaternion.LookRotation(site.Outward));
                precincts.Add(node.transform);
                new Builder(site.Index).Finish(node,surface,site,FindAnyObjectByType<VeldrathGround>());
            }
            Update();
        }
        void Update(){
            if(!player||!surface)return;
            RefreshLife();
            if(district){
                bool visible=(district.position-player.position).sqrMagnitude<16384;
                if(visible!=district.gameObject.activeSelf)district.gameObject.SetActive(visible);
            }
            surface.SetFloat("_Clock",Edrath.UI.EdrathUiTheme.ReducedMotion?0:Time.time);
            foreach(var node in precincts){
                float distance=(node.position-player.position).sqrMagnitude;
                bool visible=distance<(node.gameObject.activeSelf?32400:28900);
                if(visible!=node.gameObject.activeSelf)node.gameObject.SetActive(visible);
            }
        }
        void OnDestroy(){if(surface)Destroy(surface);}

        sealed class Builder
        {
            readonly List<Vector3> vertices=new();
            readonly List<Color> colors=new();
            readonly List<int> indices=new();
            readonly System.Random dice;
            readonly int d;
            readonly Color ember;
            static Color C(int rgb,float glow=0){
                Color c=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                c=c.linear;c.a=glow;return c;
            }
            static readonly Color stone=C(0x686652),trim=C(0x969078),shade=C(0x35362e),black=C(0x0e1616),moss=C(0x566336),bark=C(0x49392b),bronze=C(0x8f6740);
            static readonly Vector3 U=Vector3.up,X=Vector3.right,Z=Vector3.forward;
            readonly bool healed;
            public Builder(int index,bool restored=false){
                healed=restored;
                d=index;dice=new System.Random(438+index);
                ember=C(new[]{0xffac43,0xb5ed72,0xd88bff,0x55efdf}[index],2.2f);
            }
            float R(float a,float b)=>Lerp(a,b,(float)dice.NextDouble());
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 e,Color tint){
                int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(e);
                for(int j=0;j<4;j++)colors.Add(tint);
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);
                indices.Add(i);indices.Add(i+2);indices.Add(i+3);
            }
            void Box(Vector3 p,float w,float h,float depth,Color tint){
                var a=X*w*.5f;var b=Z*depth*.5f;var u=U*h;
                for(int i=0;i<4;i++){
                    Quad(p-a-b,p+a-b,p+a-b+u,p-a-b+u,tint);
                    (a,b)=(b,-a);
                }
                Quad(p-a-b+u,p+a-b+u,p+a+b+u,p-a+b+u,tint);
                Quad(p-a-b,p+a-b,p+a+b,p-a+b,tint);
            }
            void Stem(Vector3 a,Vector3 b,float r,float s,Color tint,int count=7){
                var dir=(b-a).normalized;
                var x=Vector3.Cross(dir,Abs(dir.y)>.96f?Z:U).normalized;var z=Vector3.Cross(dir,x);
                Vector3 prev=x;
                for(int i=1;i<=count;i++){
                    float f=i*2*PI/count;var n=x*Cos(f)+z*Sin(f);
                    Quad(a+prev*r,a+n*r,b+n*s,b+prev*s,tint);prev=n;
                }
            }
            void Jewel(Vector3 p,float size,Color color){
                Stem(p-U*size,p,0,size*.53f,color);
                Stem(p,p+U*size,size*.53f,0,color);
            }
            void Root(Vector3 p,Vector3 q,Vector3 end,float radius,Color col){
                var last=p;
                for(int i=1;i<=9;i++){
                    float t=i/9f;var pt=Vector3.Lerp(Vector3.Lerp(p,q,t),Vector3.Lerp(q,end,t),t);
                    if(i<9)pt+=new Vector3(R(-1,1),R(-1,1),R(-1,1))*radius*.23f;
                    float r=radius*(1.16f-t);
                    Stem(last,pt+(.04f*radius)*(pt-last).normalized,r+radius*.13f,r,col);
                    last=pt;
                }
            }
            void Ring(Vector3 p,float radius,float tube,Color col,int n=24){
                for(int i=0;i<n;i++){
                    float t=2*PI/n;
                    Vector3 Pt(float j)=>p+radius*(X*Cos(j*t)+U*Sin(j*t));
                    Stem(Pt(i),Pt(i+1),tube,tube,col,5);
                }
            }
            void Lancet(Vector3 p,float w,float h,bool lit){
                Box(p,w,h,.2f,black);
                foreach(int sign in new[]{-1,1}){
                    var off=X*sign*w*.55f;
                    Box(p+off,w*.16f,h,.36f,trim);
                    Stem(p+off+U*h,p+U*(h+w*.69f),w*.14f,w*.09f,trim);
                    if(lit)Box(p+off*.46f+U*.12f+Z*.116f,w*.21f,h-.24f,.045f,ember*.37f);
                }
                Box(p-U*.13f,w*1.5f,.17f,.49f,trim);
            }
            void Tower(Vector3 p,float width,float h,bool spire){
                var top=p+U*h;
                Box(p-U*3,width,h+3,width,stone);
                for(float y=1;y<h-.5f;y+=.8f){
                    for(int i=0;i<3;i++)
                        Box(p+X*width*(i-1)/3+U*y+Z*width*.5f,width/3-.04f,.76f,R(.04f,.23f),stone*R(.68f,1.24f));
                }
                for(int i=0;i<3;i++)
                    Box(p+U*(h-i*2.54f-.32f),width+.4f,.29f,width+.4f,trim);
                for(int i=-1;i<=1;i++){
                    var f=top+Z*(width*.5f+.17f)+X*i*width*.29f;
                    Lancet(f-U*3.99f,width*.174f,2.55f,i==0||spire);
                    if(h>10)Lancet(f-U*8.52f,width*.12f,2.26f,false);
                }
                for(int s=-1;s<=1;s+=2){
                    var corner=p+(X*s+Z)*width*.5f;
                    Box(corner-U*2,.69f,h+2.55f,.84f,shade);
                    Box(corner+U*h,.97f,.48f,1,trim);
                    if(spire)Stem(corner+U*h,corner+U*(h+3.8f),.56f,.01f,trim);
                    else Root(corner+U*.4f,corner+U*(h*.7f)+X*2*s,corner+U*(h+.9f),.7f,bark);
                }
                if(spire){
                    Stem(top,top+U*width*1.55f,width*.76f,.04f,shade,8);
                    for(int i=0;i<8;i++){
                        float t=PI*i/4;
                        Stem(top+(X*Cos(t)+Z*Sin(t))*width*.76f,top+U*width*1.55f,.115f,.045f,bronze);
                    }
                    Jewel(top+U*width*1.55f,.5f,ember);
                }else{
                    for(int i=0;i<7;i++){
                        var q=top+X*(i-3)*width/7;
                        Box(q,width/7-.035f,R(.22f,1.85f),width,stone*R(.74f,1.17f));
                        if(i%2==0)Root(q+U*.45f,q+Z*width*.65f+U*2,q+Z*width*.6f-U*R(2,5),.26f,moss);
                    }
                }
            }

            void Abbey(){
                Tower(new Vector3(-6,0,-9),5,13.2f,false);
                Tower(new Vector3(8,0,-13),4.5f,8.8f,false);
                Box(new Vector3(0,-2,-10),12,10,6,stone);
                for(int i=-3;i<=3;i++){
                    var p=new Vector3(i*1.34f,5.85f,-6.75f);
                    float rise=2.8f-.54f*Abs(i);
                    Box(p,1.34f,rise+1.12f,1,stone);
                    Lancet(p+Z*.65f,.73f,rise,i==0);
                }
                var bell=new Vector3(-6,14,-9);
                for(int s=-1;s<=1;s+=2){
                    Stem(bell+X*1.7f*s-U,bell+X*1.7f*s+U*3,.31f,.23f,bark);
                    Root(new Vector3(9*s,-1,-2),new Vector3(3*s,12,-5),bell+X*s,.38f,bark);
                }
                Stem(bell-X*2+U*3,bell+X*2+U*3,.26f,.24f,bark);
                Stem(bell+U*2.9f,bell+U*1.1f,.53f,1.15f,bronze);
                Stem(bell+U*1.19f,bell+U*.98f,1.3f,1.28f,trim);
                Jewel(bell+U*.91f,.48f,ember);
            }
            void Grove(){
                for(int i=0;i<9;i++){
                    float t=PI*i/8;var p=new Vector3(11*Cos(t),-2,-3-12*Sin(t));
                    float h=R(11,18);
                    var crown=p+U*h+X*R(-3,3);
                    for(int j=0;j<6;j++){
                        float a=j*PI/3;var v=X*Cos(a)+Z*Sin(a);
                        Root(p+v*2.1f,p+U*h*.48f+Vector3.Cross(v,U)*3,crown+v*1.32f,1.23f,j%3==0?moss:bark);
                        var tip=crown+v*R(4.5f,8)+U*R(-2,3);
                        Root(crown-U*4,crown+v*2+U*2,tip,.89f,bark);
                        for(int k=0;k<4;k++){
                            var leaf=tip+new Vector3(R(-2,2),R(-1,1),R(-2,2));
                            float rad=R(1.5f,3.3f);
                            var col=C(k%2==0?0x33462c:0x445227)*R(.62f,1.25f);
                            Stem(leaf-U*1.6f,leaf,0,rad,col);
                            Stem(leaf,leaf+U*1.37f,rad,0,col);
                        }
                    }
                }
                for(int sign=-1;sign<=1;sign+=2){
                    for(int j=0;j<12;j++){
                        var basePt=new Vector3(sign*R(8,13),-1,R(-5,1));
                        var mid=basePt-X*sign*R(0,5)+U*R(3,9);
                        Root(basePt,mid,new Vector3(sign*R(1,8),R(7,14),R(-4,0)),R(.16f,.72f),j%3==0?moss:bark);
                        var q=basePt+U*R(5,11);
                        for(int k=0;k<6;k++){
                            var a=q+Z*R(-1.4f,1.4f)+X*R(-2,2);
                            var end=a-U*R(2,6)+X*R(-.55f,.55f);
                            Stem(a+U*5,end,.055f,.014f,moss);
                            if(k==2)Jewel(end,.18f,ember*.7f);
                        }
                    }
                    if(healed)continue;
                    var knot=new Vector3(sign*6.6f,4.72f,.24f);
                    Vector3 Point(float angle,float scale)=>knot+(X*Cos(angle)*2.43f+U*Sin(angle)*2.2f)*scale;
                    for(int j=0;j<14;j++){
                        float t=2*PI/14;
                        var silk=C(0xb0b293,.14f);
                        Stem(knot,Point(j*t,1.21f),.016f,.011f,silk,4);
                        for(int k=1;k<=5;k++)Stem(Point(j*t,k*.19f),Point((j+1)*t,k*.19f),.012f,.012f,silk,4);
                    }
                }
                for(int i=0;i<14;i++){
                    float x=i-6.5f;
                    var p=new Vector3(x,12+Cos(i*.78f),-3);
                    Root(p,p+X*R(-3,3)-U*2,p-U*R(2,5),.24f,moss);
                    var tip=p-U*R(2.5f,5.2f);
                    Stem(p,tip,.036f,.019f,trim);Jewel(tip,R(.1f,.32f),ember);
                }
                for(int s=-1;s<=1;s+=2){
                    for(int i=0;i<5;i++){
                        Root(new Vector3(s*(5+i*.62f),-1,-1+i*.44f),new Vector3(6*s,13+i*.5f,-3),new Vector3(-s*4,9+i,-4),.47f,bark);
                        Root(new Vector3(9*s,7,-3),new Vector3(s*4,1,2),new Vector3(7*s,0,7),.6f,moss);
                    }
                }
            }
            void Crypt(){
                for(int i=-7;i<=7;i++){
                    var p=new Vector3(i*2.36f,-3,-10+Abs(i)*.88f);
                    float h=R(8.6f,11.5f)-Abs(i)*.49f;
                    var tip=p+U*h+X*R(-1,1);
                    Stem(p,tip,5,2.25f,shade*R(.9f,1.64f),6);
                    for(int m=0;m<4;m++){
                        var rock=p+Z*R(1,3)+X*R(-1,1);
                        var peak=rock+U*R(h*.65f,h*.95f);
                        var c=stone*R(.49f,.86f);
                        Stem(rock,peak,1.6f,1.08f,c,6);
                        Stem(peak,peak+U*1.34f,1.08f,0,c*.83f,6);
                    }
                    Stem(tip,tip+U*R(1,3),2.25f,0,moss*.6f,6);
                    for(int k=0;k<3;k++){
                        var q=tip+Z*R(.3f,2)+X*R(-1.4f,1.4f)-U*R(0,1);
                        var end=q+U*R(.6f,3.45f)+X*R(-1,1);
                        float r=R(.42f,1.24f);
                        Stem(q-U*4,end,.47f,.16f,C(0x756358));
                        Stem(end-U*.23f,end,.18f,r,ember*.34f);
                        Stem(end,end+U*r*.78f,r,.01f,C(0x774687));
                        for(int j=0;j<9;j++){
                            var off=X*R(-.78f,.78f)*r;
                            var foot=q-U*R(.44f,2)+off;
                            Jewel(foot+Z*.92f,R(.029f,.081f),ember*.68f);
                        }
                    }
                }
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<3;j++){
                        var b=new Vector3((6+2.84f*j)*s,-2,-2.6f+j*.5f);
                        Box(b,2.85f,7-j,3,shade);
                        for(int k=0;k<4-j;k++){
                            var p=b+U*(2.22f+k*1.17f)+Z*1.55f;
                            Box(p,2.52f,.91f,.3f,black);
                            Box(p-U*.18f,2.86f,.2f,.78f,stone);
                            for(int m=-1;m<=1;m++){
                                var urn=p+X*m*.72f+Z*.21f;
                                Stem(urn,urn+U*.56f,.18f,.275f,trim);
                                Stem(urn+U*.56f,urn+U*.66f,.32f,.07f,shade);
                                if(m==0)Jewel(urn+U*.41f+Z*.24f,.13f,ember);
                            }
                        }
                    }
                }
            }
            void Basilica(){
                for(int s=-1;s<=1;s+=2){
                    Tower(new Vector3(7.3f*s,0,-6),4.38f,15.54f,true);
                    Tower(new Vector3(13.4f*s,0,-11),3.64f,10.52f,true);
                    for(int i=0;i<3;i++){
                        var b=new Vector3(s*(9.3f+i*1.42f),-2,-7.5f);
                        Box(b,1.5f,11-i,5,stone);
                        Lancet(b+U*5+Z*2.6f,.86f,4-i*.7f,true);
                    }
                }
                Tower(new Vector3(0,0,-16),6,19,true);
                Box(new Vector3(0,-2,-7),11,15.4f,7,stone);
                for(int j=0;j<14;j++){
                    Box(new Vector3(0,13.4f+j*.35f,-7),11.25f-j*.77f,.4f,7.42f,stone);
                }
                var p=new Vector3(0,11.76f,-3.28f);
                Ring(p,3,.31f,trim);Ring(p,2.61f,.115f,bronze);Ring(p,.75f,.13f,ember);
                for(int i=0;i<12;i++){
                    float a=PI*i/6;
                    var n=X*Cos(a)+U*Sin(a);var side=Vector3.Cross(Z,n);
                    var peak=p+n*2.62f;
                    foreach(int sign in new[]{-1,1}){
                        var q=p+n*1.7f+side*.41f*sign;
                        Stem(p+n*.73f,q,.079f,.1f,trim);Stem(q,peak,.1f,.072f,trim);
                    }
                    Stem(p+n*1.02f,p+n*1.68f,.025f,.19f,ember);
                    Stem(p+n*1.68f,p+n*2.35f,.19f,.025f,ember);
                }
                Jewel(p,.55f,ember);
            }

            // Visual foreshadowing for GDD v3, §8.5. No additional interactables.
            void Forecourt(GameObject node,VeldrathGround terrain){
                foreach(int s in new[]{-1,1}){
                    Vector3 Foot(float x,float z){
                        var wp=node.transform.TransformPoint(new Vector3(x*s,0,z));
                        return node.transform.InverseTransformPoint(terrain.At(new Vector2(wp.x,wp.z)));
                    }
                    if(d==0){
                        var mural=Foot(6,1.9f);
                        Box(mural-U,2.2f,4.58f,1.17f,shade);
                        Box(mural+U*3.49f,2.55f,.34f,1.48f,stone);
                        var glyph=mural+U*1.55f+Z*.65f;
                        Ring(glyph,.89f,.062f,bronze);
                        Stem(glyph-U*.91f,glyph+U*.42f,.15f,.043f,trim);
                        for(int i=-1;i<=1;i++){
                            var tip=glyph+X*i*.56f+U*(.81f-Abs(i)*.28f);
                            Root(glyph-U*.38f,glyph+X*i*.2f,tip,.087f,trim);
                            Jewel(tip,.123f,ember*.62f);
                        }
                        if(!healed)Root(mural+U*3.97f,mural+U*3.4f+Z*1.32f,mural+X*s+Z*.7f,.28f,bark);
                        for(int j=0;j<5;j++){
                            var p=Foot(R(2.1f,3.9f),R(2,6));
                            for(int k=0;k<14;k++){
                                Vector3 Edge(int n){
                                    float t=n*PI/7;
                                    var q=p+X*Cos(t)*.57f+Z*Sin(t)*.84f;
                                    return Foot(q.x*s,q.z)+U*.093f;
                                }
                                var a=Edge(k);var b=Edge(k+1);
                                if(healed)continue;
                                Quad(p+U*.092f,a,b,p+U*.092f,C(0xbf6420,.61f));
                                if(k%3==0)Stem(a,b,.018f,.013f,ember);
                            }
                        }
                    }
                    if(d==1){
                        var foot=Foot(6.4f,1.37f);
                        var mask=foot+U*2.74f+Z*.75f;
                        for(int i=-5;i<=5;i++){
                            var q=foot+X*.205f*i+Z*.085f*(5-Abs(i));
                            Root(q-U*.63f,q+U*3.26f+Z*.45f,foot+U*8+X*i*.36f,.37f,i%2==0?bark:moss);
                        }
                        for(int i=-1;i<=1;i+=2){
                            var eye=mask+X*i*.38f+U*.53f;
                            Stem(eye-X*i*.17f,eye+X*i*.22f+U*.11f,.066f,.021f,ember*.75f);
                            Root(eye-X*i*.22f+U*.13f,eye+U*.35f,eye+X*i*.51f+U*.6f,.14f,trim);
                            Root(mask+X*i*.48f,mask+X*i*.57f-U*.46f,mask-U*.83f,.14f,trim);
                        }
                        Jewel(mask-U*.32f,.52f,black);
                        for(int j=0;j<4;j++){
                            float rad=.22f+j*.17f;
                            for(int k=-4;k<4;k++){
                                Vector3 P(int n)=>mask+Z*(.32f+j*.22f)-U*.26f+rad*(X*Cos(n*.24f)*s+U*Sin(n*.24f));
                                Stem(P(k),P(k+1),.017f,.012f,ember*.45f,4);
                            }
                        }
                    }
                    if(d==2){
                        var b=Foot(5.4f,2.08f);
                        Stem(b-U,b+U*2.31f,.8f,.56f,shade);
                        for(int j=0;j<4;j++){
                            var p=b+U*(1.21f+j*.38f);
                            Stem(p,p+U*.12f,.75f,.78f,bronze);
                        }
                        for(int j=0;j<(healed?5:96);j++){
                            float t=R(0,1);
                            var p=b+U*(2.36f+t*2.1f+R(-.27f,.27f))+X*s*(t*t*4.1f+R(-.32f,.32f))+Z*R(-.32f,.32f);
                            Jewel(p,R(.018f,.068f),C(j%4==0?0x9c71bd:0x201b2e,6));
                        }
                    }
                    if(d==3){
                        var basePt=Foot(8.45f,-1.22f);
                        for(int j=0;j<6;j++){
                            var stem=new Vector3(s*(7+j*.47f),R(9,14),-3.34f);
                            Root(basePt+X*s*(j-3)*.53f-U*1.1f,basePt+U*5-X*s*R(1,4),stem,.8f,bark);
                            Root(basePt+U*1.45f,basePt-X*2*s,Foot(4.1f,4+j*.63f),.48f,bark);
                        }
                        var head=new Vector3(0,8.74f,1.32f);
                        var branch=head+X*3.64f*s+U*2.37f;
                        Root(head,head+X*3.48f*s,branch,.267f,trim);
                        for(int j=0;j<4;j++){
                            var a=head+X*s*(.73f+j*.78f)+U*(j*j*.146f);
                            Root(a,a+X*s*.55f+U*.39f,a+X*s*.32f+U*(1.32f+j*.29f),.13f,trim);
                        }
                        Jewel(head,.53f,ember);
                    }
                }
                if(d!=2)return;
                // Fractured ribs of the old nursery above the burial vault.
                for(int j=0;j<4;j++){
                    Vector3 Rib(int k){
                        float t=PI*k/24;
                        return new Vector3(13*Cos(t),3.32f+10.81f*Sin(t),-3.7f-j*3.2f);
                    }
                    for(int k=0;k<24;k++){
                        var a=Rib(k);var b=Rib(k+1);
                        if(j==0&&k>13&&k<17||j==2&&k>5&&k<9)continue;
                        Stem(a,b,.16f,.16f,bronze);
                        if(k%3==0&&j<3)Stem(a,a-Z*3.2f,.105f,.105f,shade);
                        if(j<3&&R(0,1)<.34f)Quad(a,b,b-Z*R(.4f,2.8f),a-Z*R(.3f,2.7f),C(0x41615d));
                        if(k%4==0)Root(a,a+X*.6f-U*2,a-U*R(2,4.6f),.13f,moss);
                    }
                    foreach(int k in new[]{0,24})Stem(Rib(k)-U*5,Rib(k),.34f,.2f,stone);
                }
            }

            public void Finish(GameObject node,Material mat,DungeonThresholdPresentation.Entrance site,VeldrathGround terrain){
                switch(d){
                    case 0: Abbey();break;
                    case 1: Grove();break;
                    case 2: Crypt();break;
                    default: Basilica();break;
                }
                // Recessed throat, behind the actual interaction point.
                Box(new Vector3(0,-2,-3.08f),d==0?5.1f:6.4f,d==3?9:d==1?8:6.65f,.25f,black);
                for(int i=0;i<4;i++){
                    float w=3.12f-.38f*i;
                    float z=-.82f-i*.54f;
                    for(int s=-1;s<=1;s+=2){
                        var q=new Vector3(w*s,-1,z);
                        var head=q+U*(d==3?6:4.85f);
                        var c=(d==1?bark:shade)*(1-i*.19f);
                        Stem(q,head,.45f,.42f,c);
                        Root(head-U*.36f,head+U*1.47f,new Vector3(0,head.y+1.54f,z),.52f,c);
                        if(i==2)Jewel(q+U*2.6f+Z*.49f,.24f,ember);
                    }
                }
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<3;j++){
                        var p=new Vector3(s*(4.25f+.47f*j),-1,1.02f+3.37f*j);
                        float h=3.58f-j*.52f;
                        var tip=p+U*h;
                        if(d==1){
                            Root(p,p+U*h+X*s*1.25f,tip-X*s*.24f,.41f,bark);
                            Stem(tip,tip-U*.65f,.026f,.015f,trim);
                            tip-=U*.84f;
                        }else{
                            Stem(p,tip,.39f,.18f,d==3?trim:shade,6);
                            Stem(tip-U*.28f,tip,.18f,.41f,bronze);
                            for(int k=0;k<6;k++){
                                float t=k*PI/3;
                                var v=X*Cos(t)+Z*Sin(t);
                                Stem(tip+v*.39f,tip+v*.26f+U*.56f,.049f,.023f,bronze);
                            }
                        }
                        Jewel(tip+U*.27f,.35f,ember);
                        for(int k=0;k<20;k++){
                            var q=tip+U*R(.42f,2)+X*R(-.55f,.55f)+Z*R(-.55f,.55f);
                            var spark=ember;spark.a=5;Jewel(q,R(.012f,.05f),spark);
                        }
                    }
                }
                // Follow the bend of the approach instead of drawing a second road.
                if(terrain!=null){
                    Forecourt(node,terrain);
                    var last=site.Portal;
                    for(int j=site.Approach.Length-1;j>=0;j--){
                        var a=site.Approach[j];
                        var dir=Vector3.ProjectOnPlane(a-last,U);
                        float dist=dir.magnitude;
                        if(dist<.4f)continue;
                        var side=Vector3.Cross(U,dir.normalized);
                        for(float step=.6f;step<dist;step+=R(.68f,1.25f)){
                            var center=last+dir.normalized*step;
                            float range=Vector3.Distance(center,site.Portal);
                            if(range<4)continue;
                            if(range>25){
                                var inside=Vector3.Dot(site.Portal+site.Outward*range-center,side)>0?1:-1;
                                float mass=R(.1f,1)*(.5f+.5f*Sin(range*.43f+d));
                                for(int k=0;k<2;k++){
                                    float spread=(k==0?inside:-inside)*R(3.55f,5.15f);
                                    var edge=center+side*spread;
                                    var pos=node.transform.InverseTransformPoint(terrain.At(new Vector2(edge.x,edge.z)));
                                    float size=k==0?mass*1.08f:.36f*mass;
                                    var high=pos+U*size;
                                    if(size>.19f){
                                        Stem(pos-U*.56f,high,size+.35f,size*.55f,stone*.56f,6);
                                        Stem(high,high+U*.22f*size,size*.55f,0,moss*.77f,6);
                                    }
                                    for(int l=0;l<5;l++){
                                        var lean=new Vector3(R(-.57f,.57f),R(.28f,.9f),R(-.53f,.53f));
                                        var basePt=pos+new Vector3(R(-.77f,.77f),-.1f,R(-.77f,.77f));
                                        var tip=basePt+lean;
                                        Stem(basePt,tip,.065f,.004f,moss*R(.6f,1.31f),4);
                                        if(l==0&&mass>.56f)Jewel(tip,.075f,ember*.57f);
                                    }
                                }
                                continue;
                            }
                            for(int s=-1;s<=1;s+=2){
                                var point=center+side*s*R(2.68f,3.64f);
                                var q=node.transform.InverseTransformPoint(terrain.At(new Vector2(point.x,point.z)));
                                float rad=R(.26f,.61f);
                                Stem(q-U*.15f,q+U*rad*.48f,rad,rad*.75f,d==1?bark:stone*.69f);
                                Stem(q+U*rad*.48f,q+U*rad*.58f,rad*.75f,0,moss*.64f);
                                for(int blade=0;blade<7;blade++){
                                    var off=new Vector3(R(-1,1),0,R(-1,1));
                                    Stem(q+off*.23f,q+U*R(.25f,.80f)+off*.56f,.086f,0,moss*R(.6f,1.2f),4);
                                }
                            }
                        }
                        last=a;
                    }
                }
                if(healed){
                    int hue=new[]{0xe9b562,0x9cebd3,0xe6ddbb,0x62f5cc}[d];
                    for(int sign=-1;sign<=1;sign+=2){
                        for(int i=0;i<(d==3?16:7);i++){
                            var world=node.transform.TransformPoint(new Vector3(sign*R(3.4f,4.74f),0,4.4f+i*1.25f));
                            var p=node.transform.InverseTransformPoint(terrain.At(new Vector2(world.x,world.z)));
                                                        if(d==0){
                                Garden(p,15,hue,1.14f);
                                if(i==2||i==6)Lantern(p,1.55f,C(hue,2.26f));
                            }else if(d==1){
                                if(i%3==0){
                                    var top=p+U*2.78f;
                                    Stem(p-U*.34f,top,.09f,.038f,bark);
                                    Root(top-U*.6f,top+X*sign*.33f,top+X*sign*.59f,.048f,trim);
                                    for(int k=0;k<3;k++){
                                        var head=top+X*sign*.18f*k-U*.12f;
                                        Root(head,head+U*.31f+Z*.45f,head+Z*(1.1f+k*.18f)-U*(.36f+k*.22f),.058f,C(hue,.48f));
                                    }
                                }
                                for(int j=0;j<7;j++)Jewel(p+new Vector3(R(-1,1),R(.4f,2),R(-1,1)),.052f,C(hue,4.6f));
                            }else if(d==2){
                                if(i%2==0){
                                    Box(p,.87f,.36f,.65f,shade);
                                    Box(p+U*.22f,.96f,.12f,.73f,stone);
                                    for(int j=-1;j<=1;j++){
                                        var tip=p+X*j*.22f+U*(j==0?.81f:.59f);
                                        Stem(p+X*j*.22f+U*.27f,tip,.076f,.065f,trim);
                                        Jewel(tip+U*.11f,.106f,C(0xffb761,2.6f));
                                    }
                                }else Garden(p,7,hue,.6f);
                            }else{
                                Garden(p,20,hue,1.25f);
                                if(i%4==0){
                                    var crown=p+U*(3.78f+i*.09f);
                                    Root(p-U*.42f,p+X*sign*1.28f+U*2,crown,.29f,moss);
                                    for(int k=-2;k<=2;k++){
                                        var tip=crown+X*k*.61f+U*(1.94f-Abs(k)*.53f);
                                        Root(crown-U,crown+X*k*.6f,tip,.11f,trim);
                                        Jewel(tip,.17f,C(hue,1.72f));
                                    }
                                }
                            }
                        }
                    }
                }
                Publish(node,mat);
            }
            void Garden(Vector3 p,int count,int hue,float size){
                for(int j=0;j<count;j++){
                    var a=p+X*R(-.59f,.59f)*size+Z*R(-.38f,.38f)*size;
                    var end=a+new Vector3(R(-.21f,.21f),R(.26f,.68f),R(-.19f,.19f))*size;
                    Stem(a-U*.08f,end,.022f*size,.01f*size,C(0x749659),4);
                    for(int k=0;k<4;k++){
                        float r=k*1.57f+j;
                        var b=Vector3.Lerp(a,end,.18f+k*.12f);
                        var tip=b+new Vector3(Cos(r),.8f,Sin(r))*.21f*size;
                        Stem(b,tip,size*.049f,0,k%2==0?C(0x457849):C(0x82ab59),4);
                        if(j%3==0)Jewel(end+new Vector3(Cos(r),.35f,Sin(r))*.05f*size,.056f*size,C(hue,.78f));
                    }
                }
            }
            void Lantern(Vector3 p,float h,Color light){
                Stem(p-U*.28f,p+U*h,.071f,.061f,bark);
                p+=U*h;
                Box(p,.4f,.055f,.4f,bronze);
                Jewel(p+U*.21f,.23f,light);
                for(int i=0;i<4;i++){
                    Vector3 q=p+X*(i%2==0?.125f:-.125f)+Z*(i<2?.125f:-.125f);
                    Stem(q,q+U*.41f,.016f,.014f,bronze,4);
                }
                Stem(p+U*.41f,p+U*.61f,.3f,.045f,bronze,4);
            }
            public void Town(GameObject node,Material mat,VeldrathGround ground,int mask){
                bool Has(int bit)=>(mask&(1<<bit))!=0;
                Vector3 At(float x,float z)=>ground.At(new Vector2(x,z))-node.transform.position;
                var ochre=C(0xd39549);var teal=C(0x429888);var wax=C(0xffc576,2.5f);
                void Pennant(Vector3 p,Color color){
                    Stem(p-U*.3f,p+U*3.25f,.065f,.047f,bark);
                    var a=p+U*3.09f;
                    Stem(a-X*.15f,a+X*.86f,.045f,.042f,bronze);
                    Jewel(a+U*.16f,.17f,bronze);
                    for(int i=0;i<8;i++){
                        var q=a+X*(.1f+i*.085f)+Z*(Sin(i*.93f)*.047f);
                        float l=1.04f+.22f*(1-Abs(i-3.5f)/3.5f);
                        Box(q-U*l*.5f,.09f,l,.032f,i==0||i==7?trim:color);
                        Box(q-U*(.4f+.055f*Abs(3.5f-i)),.09f,.085f,.064f,ochre);
                    }
                }
                void Vigil(Vector3 p){
                    Box(p,.74f,.29f,.51f,stone);
                    for(int i=-1;i<=1;i++){
                        var q=p+X*i*.21f+U*.14f;
                        Stem(q,q+U*.23f,.057f,.057f,trim);
                        Jewel(q+U*.30f,.078f,wax);
                    }
                    Garden(p-Z*.24f,10,0xf1ebbb,.67f);
                }
                var west=At(245.45f,32.65f);var east=At(254.85f,35.45f);var clinic=At(247.24f,28.93f);
                if(Has(0)||Has(11)||Has(12)){
                    Lantern(west,1.72f,wax);
                    for(int i=0;i<3;i++){
                        var p=west+U*(.65f+.18f*i);
                        if(Has(11))Stem(p,p+U*.08f,.108f,.11f,ochre);
                        if(Has(12))Box(p,.095f,.028f,.155f,trim);
                    }
                }
                if(Has(4)){
                    Box(west+X*.48f+U*.32f,.59f,.64f,.4f,bark);
                    for(int j=0;j<3;j++)Stem(west+X*.48f+U*(.69f+j*.092f)-Z*.18f,west+X*.48f+U*(.69f+j*.092f)+Z*.18f,.067f,.067f,trim);
                }
                if(Has(5))Vigil(west+X*.5f);
                if(Has(1)||Has(6)||Has(13)||Has(14)){
                    Pennant(east,Has(14)?teal:ochre);
                    if(Has(13))for(int i=0;i<3;i++)Stem(east+U*(1+i*.22f),east+X*.34f+U*(1+i*.22f),.05f,.05f,bronze);
                }
                if(Has(6))Garden(east,18,0xedbf63,1);
                if(Has(7))Vigil(east-X*.5f);
                if(Has(2)||Has(8)||Has(9)||Has(15)||Has(16)||Has(19)){
                    Lantern(clinic,1.52f,Has(15)?wax:C(0x92e3cc,1.7f));
                    if(Has(16))for(int j=0;j<4;j++)Stem(clinic+U*1.53f+X*(.11f*j),clinic+U*R(.73f,1.12f)+X*(.11f*j),.014f,.01f,trim,4);
                    Garden(clinic,24,0xc9a0e5,1.12f);
                }
                if(Has(10))Vigil(clinic-X*.65f);
                if(Has(3)||Has(17)||Has(18)){
                    for(int s=-1;s<=1;s+=2){
                        var p=At(250+s*5.7f,30.35f);Pennant(p,Has(18)?C(0x685080):teal);
                        Garden(p,34,0xffcb62,1.4f);
                    }
                }
                Publish(node,mat);
            }


            void Publish(GameObject node,Material mat){
                var mesh=new Mesh{name=node.name};
                if(vertices.Count>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
                mesh.RecalculateBounds();
                node.AddComponent<CanonicalGeometryLifetime>().Track(mesh);
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=node.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
