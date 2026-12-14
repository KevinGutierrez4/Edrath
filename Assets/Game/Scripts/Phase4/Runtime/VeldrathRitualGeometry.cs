using UnityEngine;
using static UnityEngine.Mathf;

namespace Edrath.Enemies
{
    // All vertices live in the attack's existing mesh. No physics, clocks or hit lists here.
    public sealed partial class RepertoireMeshBuilder
    {
        static readonly Color[] Fire={new Color(2.7f,.65f,.08f),new Color(.25f,2.1f,.97f),new Color(1.54f,.34f,2.55f),new Color(.16f,1.48f,2.55f)};
        static readonly Color[] Shell={new Color(.29f,.103f,.045f),new Color(.048f,.26f,.18f),new Color(.19f,.065f,.31f),new Color(.085f,.36f,.4f)};
        static Vector3 Up=>Vector3.up;
        static Vector3 Ray(float a)=>new Vector3(Cos(a),0,Sin(a));
        static Vector3 Fan(float a)=>new Vector3(Cos(a),Sin(a),0);
        static Color Fade(Color c,float alpha){c.a=alpha;return c;}
        static int Family(string name)
        {
            if(name.StartsWith("new_auto_vigia_",System.StringComparison.Ordinal))return 0;
            if(name.StartsWith("new_auto_widow_",System.StringComparison.Ordinal))return 1;
            if(name.StartsWith("new_auto_grave_",System.StringComparison.Ordinal))return 2;
            if(name.StartsWith("new_auto_stag_",System.StringComparison.Ordinal))return 3;
            return -1;
        }
        void Stem(Vector3 a,Vector3 b,float r,float tip,Color c)
        {
            var d=(b-a).normalized;
            if(d.sqrMagnitude<.5f || r<.001f)return;
            var u=Vector3.Cross(d,Abs(d.y)>.9f?Vector3.right:Up).normalized;
            var v=Vector3.Cross(d,u);
            for(int i=0;i<5;i++)
            {
                float f=i*1.256637f;
                var left=Cos(f)*u+Sin(f)*v;
                var right=Cos(f+1.256637f)*u+Sin(f+1.256637f)*v;
                Tri(a+left*r,a+right*r,b+left*tip,c);
                if(tip>0)Tri(b+left*tip,a+right*r,b+right*tip,c);
            }
        }
        void Bud(Vector3 at,Vector3 axis,float r,Color c)
        {
            Stem(at,at+axis,r,0,c);
            Stem(at,at-axis*.65f,r,0,c);
        }
        void Fork(Vector3 a,Vector3 b,Vector3 outward,float r,Color baseColor,Color light)
        {
            var elbow=Vector3.Lerp(a,b,.52f)+outward*.19f;
            Stem(a,elbow,r,r*.68f,baseColor);
            Stem(elbow,b,r*.75f,0,light);
            Stem(elbow,elbow+outward*.44f+(b-elbow)*.48f,r*.5f,0,light);
        }
        // Sculpt the former box proxies in their own authored coordinate frames.
        void Relic(Matrix4x4 tr,int family,string pattern,float alpha)
        {
            var hot=Fade(Fire[family],alpha);var bark=Fade(Shell[family],alpha);
            Vector3 V(float x,float y,float z)=>tr.MultiplyPoint3x4(new Vector3(x,y,z));
            var center=V(0,0,0);
            if(family==0)
            {
                Bud(center,V(0,.5f,0)-center,.34f,bark);
                for(int i=0;i<8;i++){
                    float a=i*PI/4;
                    var limb=V(.5f*Cos(a),.16f,.5f*Sin(a));
                    var nail=V(.66f*Cos(a+.37f),.78f+.1f*Sin(7*i),.66f*Sin(a+.37f));
                    Stem(V(0,-.55f,0),limb,.09f,.115f,bark);
                    Stem(limb,nail,.112f,0,hot);
                    Stem(center,limb,.04f,.018f,hot);
                }
                return;
            }
            bool flat=pattern=="new_auto_grave_coffin"||pattern=="new_auto_grave_shovel";
            bool side=pattern=="new_auto_grave_domino";
            Vector3 P(float x,float y,float z)=>flat?V(x,z,y):side?V(z,y,x):V(x,y,z);
            for(int i=0;i<8;i++){
                Vector3 Corner(int j,float z){
                    float a=(j+.5f)*PI/4;
                    return P(Cos(a)*(.46f+.095f*Sin(a)),Sin(a)*.54f,z);
                }
                var a=Corner(i,.36f);var b=Corner(i+1,.36f);var c=Corner(i,-.36f);var d=Corner(i+1,-.36f);
                Tri(a,b,P(0,0,.55f),bark);Tri(d,c,P(0,0,-.55f),bark);
                Tri(a,c,b,bark);Tri(b,c,d,bark);
                Stem(a,b,.022f,.022f,hot);Stem(c,d,.022f,.022f,hot);
                if(i%2==0)Stem(a,c,.032f,.025f,hot);
                if(pattern=="new_auto_grave_coffin"&&i%2==0){
                    var thorn=Vector3.Lerp(a,b,.5f);
                    Fork(thorn,thorn+Up*.39f,Ray(i)*.39f,.062f,bark,hot);
                    Bud(thorn+Up*.48f,Up*.09f,.045f,hot);
                }
            }
            for(int sign=-1;sign<=1;sign+=2){
                Stem(P(0,-.35f,.55f*sign),P(0,.35f,.55f*sign),.034f,.02f,hot);
                Bud(P(0,.05f,.56f*sign),P(.22f,0,0)-center,.066f,hot);
            }
        }
        void BraidedLog(Matrix4x4 tr,float fade)
        {
            var amber=Fade(Fire[0],fade);var wood=Fade(Shell[0],fade);
            Vector3 V(float a,float h,float r)=>tr.MultiplyPoint3x4(new Vector3(Cos(a)*r,h,Sin(a)*r));
            Stem(V(0,-1,0),V(0,1,0),.31f,.27f,wood);
            for(int n=0;n<7;n++){
                float a=n*2*PI/7;
                var last=V(a,-1,.32f);
                for(int i=1;i<=7;i++){
                    float h=i/3.5f-1,angle=a+i*.18f;
                    var point=V(angle,h,.41f+.065f*Sin(i*6.8f+n));
                    Stem(last,point,.12f,.094f,wood);
                    Stem(last+Ray(angle)*.02f,V(angle,h,.58f),.041f,.025f,amber);
                    if((i+n)%3==0)Stem(point,V(angle+.15f,h+.12f,.94f),.091f,0,amber);
                    last=point;
                }
                CarveEnd(-1,a);CarveEnd(1,a);
            }
            void CarveEnd(int side,float a){
                Stem(V(a,side*.94f,.3f),V(a+.4f,side*1.16f,.46f),.094f,0,amber);
                Stem(V(a,side*.99f,0),V(a,side,.36f),.062f,.025f,amber);
            }
        }
        public void Paint(EnemyRepertoireChoreography shape,Matrix4x4 frame,string pattern,int stage,float p)
        {
            int f=Family(pattern);
            float fade=stage==2?1-Clamp01(p):1;
            for(int i=0;i<shape.ShapeCount;i++)
            {
                var part=shape.Shape(i);
                var saved=part.color;
                var pose=part.transform;
                if(pattern=="new_auto_bark_hammer"&&part.kind==PrimitiveType.Cube&&!part.shard){
                    // Replace only the visual block. The authoritative slam retains its authored footprint.
                    var trunk=frame*Matrix4x4.TRS(pose.position,Quaternion.Euler(0,0,90),new Vector3(.78f,.64f,.90f));
                    BraidedLog(trunk,fade);
                    for(int j=-1;j<=1;j+=2){
                        var tip=trunk.MultiplyPoint3x4(Up*j);
                        for(int k=0;k<7;k++){
                            float a=k*2*PI/7;
                            var finger=trunk.MultiplyVector(new Vector3(Cos(a)*.31f,j*.18f,Sin(a)*.31f));
                            Stem(tip,tip+finger,.115f,.018f,Fade(Fire[0],fade));
                        }
                    }
                    continue;
                }
                if(f>=0&&part.kind==PrimitiveType.Cylinder&&pose.localScale.x>.23f){
                    var tr=frame*Matrix4x4.TRS(pose.position,pose.rotation,pose.localScale);
                    if(f==0&&(pattern=="new_auto_vigia_log"||pattern=="new_auto_vigia_twinlogs")){
                        BraidedLog(tr,fade);continue;
                    }
                    if(f==1||f==3){
                        Vector3 end=tr.MultiplyPoint3x4(Up),root=tr.MultiplyPoint3x4(-Up);
                        var light=Fade(Fire[f],fade);
                        var middle=Vector3.Lerp(root,end,.38f)+Up*.23f;
                        Stem(root,middle,.09f,.12f,Fade(Shell[f],fade));
                        Stem(middle,end,.118f,.006f,light);
                        for(int j=1;j<=3;j++){
                            var p0=Vector3.Lerp(middle,end,j*.2f);
                            Stem(p0,p0+Up*.19f+Ray(j*2)*.14f,.054f,0,light);
                        }
                        continue;
                    }
                }
                if(f>=0&&!part.shard&&part.kind==PrimitiveType.Cube){
                    var tr=part.transform;
                    Relic(frame*Matrix4x4.TRS(tr.position,tr.rotation,tr.localScale),f,pattern,fade);
                    continue;
                }
                bool essence=f>=0&&(part.shard||part.kind==PrimitiveType.Sphere);
                part.color=Fade(essence?Color.Lerp(saved,Fire[f],.65f):saved,saved.a*fade);
                Add(part,frame);part.color=saved;
            }
            if(f<0||fade<=0)return;
            var hot=Fade(Fire[f],fade);var dark=Fade(Shell[f],fade);
            var origin=frame.MultiplyPoint3x4(shape.BodyPosition+Up*.95f);
            if(stage==0){
                for(int i=0;i<18;i++){
                    float a=i*2.4f;float k=Repeat(i*.318f+p*1.4f,1);
                    var axis=Ray(a)+Up*Sin(i*5);
                    var point=origin+axis*(1.48f-k);
                    Stem(point,point-axis*.32f,(.015f+p*.032f)*Sin(k*PI),0,hot);
                }
                return;
            }
            // Bound ornament density even on multi-contact lines and repeated pulses.
            int groups=0;Vector3 last=Vector3.positiveInfinity;
            for(int n=0;n<shape.Contacts.Count;n++){
                var volume=shape.Contacts[n];
                var at=frame.MultiplyPoint3x4(volume.point);
                if((at-last).sqrMagnitude<.43f)continue;
                if(++groups>5||Count>38000)break;
                last=at;
                float r=Min(volume.radius,1.5f);
                if(f==1){
                    Vector3 prev=origin;
                    for(int j=1;j<=10;j++){
                        float u=j*.1f;
                        var point=Vector3.Lerp(origin,at,u)+Up*Sin(u*PI)*(.33f+.2f*Cos(13*p+groups));
                        Stem(prev,point,.023f,.023f,hot);prev=point;
                    }
                }
                for(int i=0;i<10;i++){
                    float ang=i*PI*.2f;
                    float k=Repeat(p*2.1f+i*.381f,1);
                    var ray=Ray(ang);
                    var point=at+ray*r*(.23f+k*.68f);
                    if(f==0)Fork(point,point+ray*.22f+Up*r*(.46f+.52f*Sin(k*PI)),ray,.072f,dark,hot);
                    if(f==1){
                        var tip=at+ray*r*.94f;
                        Stem(at,tip,.023f,.008f,hot);
                        Stem(tip,at+Ray(ang+PI*.2f)*r*.94f,.014f,.014f,hot);
                    }
                    if(f==2){
                        var soul=point+Up*(.1f+k*1.17f);
                        Bud(soul,Up*.18f,.08f,hot);
                        Stem(soul,soul-ray*.17f-Up*.48f,.055f,0,hot);
                    }
                    if(f==3)Fork(point,point+Up*(.26f+.65f*k)+ray*.36f,ray,.05f,hot,Fade(Color.white,fade));
                    var ember=point+Up*(.13f+Sin(PI*k)*1.25f);
                    Bud(ember,ray*.094f+Up*.1f,.035f,hot);
                }
            }
        }
        // Camera-facing local frame only for the branching crown. Ground and webs have depth.
        public void Arrival(int family,float time,float fade)
        {
            Clear();
            float grow=SmoothStep(0,1,(time-.08f)/1.29f);
            float open=SmoothStep(0,1,(time-1.33f)/.64f);
            float k=grow*fade;
            if(k<.01f)return;
            var hot=Fade(Fire[family],fade);
            var dark=Fade(Shell[family],fade);
            for(int i=0;i<16;i++){
                float a=i*PI/8;
                var ray=Ray(a);
                var foot=ray*(1.05f+open*.42f)+Up*.05f;
                if(family==0){
                    var tip=foot+ray*(.7f+open*.45f)+Up*k*(1.3f+.8f*Cos(7*i));
                    Fork(foot,tip,ray,.18f*k,dark,hot);
                    var prev=foot;
                    for(int j=1;j<=6;j++){
                        float u=j/6f;
                        var next=foot+ray*(u*2.1f)+Up*(.075f+.08f*Sin(j*5+i))+Ray(a+PI/2)*Sin(j*7+i)*.17f;
                        Stem(prev,next,.082f*k*(1-u*.87f),.038f*k,hot);prev=next;
                    }
                }
                if(family==1){
                    var hub=new Vector3(0,1.75f,1);
                    Vector3 Point(float angle,float r)=>hub+Fan(angle)*r*k+Vector3.forward*(r*r*.08f);
                    Stem(Point(a,1.04f),Point(a,3.45f),.021f*k,.009f,hot);
                    for(int j=2;j<=5;j++){
                        float radius=j*.62f;
                        var mid=Point(a+PI/16,radius*.87f);
                        Stem(Point(a,radius),mid,.017f*k,.013f,hot);
                        Stem(mid,Point(a+PI/8,radius),.013f*k,.017f*k,hot);
                        if(j==4&&i%2==0)Bud(mid,Up*.135f,.058f*k,Fade(Color.white,fade));
                    }
                }
                if(family==2){
                    var cap=foot+ray*.52f+Up*k*(.85f+.44f*Sin(i*9));
                    Stem(foot,cap,.12f*k,.065f*k,dark);
                    for(int j=0;j<10;j++){
                        var top=cap+Up*.31f*k;
                        var edge=cap+Ray(j*PI*.2f)*.39f*k;
                        Tri(top,edge,cap+Ray((j+1)*PI*.2f)*.39f*k,j%2==0?dark:hot);
                        Stem(cap,edge,.028f*k,.012f,hot);
                    }
                    for(int j=0;j<4;j++){
                        float u=Repeat(time*.56f+j*.25f+i*.372f,1);
                        var mote=cap+Up*(u*2.1f)+Ray(a+u*3)*u;
                        Bud(mote,Up*.095f,.05f*k,hot);
                    }
                }
                if(family==3&&i<2){
                    float side=i==0?-1:1;
                    var joint=new Vector3(side*.36f,1.42f,-.7f);
                    for(int j=0;j<6;j++){
                        float x=(j+1)/6f;
                        var next=joint+new Vector3(side*(.53f-.26f*x),.08f+.41f*x,.06f)*k;
                        Stem(joint,next,(.17f-.11f*x)*k,(.15f-.11f*x)*k,hot);
                        var branch=new Vector3(side*(x-.64f),.85f+.42f*Cos(j*6.9f),0)*k;
                        if(j>0)Fork(next,next+branch,new Vector3(side*.54f,.31f,0)*k,.082f*k,hot,Fade(Color.white,fade));
                        joint=next;
                    }
                }
                if(family==3){
                    var prev=foot;
                    for(int j=1;j<=8;j++){
                        float u=j/8f;
                        var next=Ray(a+u*1.15f+open*.35f)*(1.4f+u*.84f)+Up*(.05f+u*u*1.58f*k);
                        Stem(prev,next,.086f*k*(1-u*.7f),.033f*k,j<5?dark:hot);
                        prev=next;
                    }
                }
            }
        }
    }
}


