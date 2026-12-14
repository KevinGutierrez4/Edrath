using UnityEngine;
using UnityEngine.UI;
namespace Edrath.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CinematicAtmosphereGraphic : MaskableGraphic
    {
        CinematicFrame frame;CinematicRegion region;float clock;bool reduced;Vector2 pointer;int tick;
        public void SetFrame(CinematicFrame value,CinematicRegion entry,bool reduce,float seconds,Vector2 p)
        {
            bool changed=frame.Region!=value.Region||Mathf.Abs(frame.Vision-value.Vision)>.002f||Mathf.Abs(frame.Curtain-value.Curtain)>.002f||reduced!=reduce;
            frame=value;region=entry;reduced=reduce;pointer=reduce?Vector2.zero:p;clock=reduce?0:seconds;
            if(changed||!reduce&&++tick%2==0)SetVerticesDirty();
        }
        void DrawScenicLayers(VertexHelper vh,Rect r,float scale)
        {
            float visible=1-frame.Curtain;var air=Color.Lerp(region.Atmosphere,EdrathUiTheme.Curse,frame.Vision*.65f);
            // Separate transparent fog ribbons, with independently drifting crests.
            for(int layer=0;layer<3;layer++)
            {
                float baseY=r.yMin+r.height*(.06f+layer*.065f),height=r.height*(.08f+layer*.018f);
                for(int j=0;j<32;j++)
                {
                    float a=j/32f,b=(j+1)/32f;
                    float ya=baseY+Mathf.Sin(a*9+clock*(.07f+layer*.03f)+layer)*height*.25f;
                    float yb=baseY+Mathf.Sin(b*9+clock*(.07f+layer*.03f)+layer)*height*.25f;
                    var c=air;c.a=(.025f-layer*.004f)*visible;var clear=c;clear.a=0;int n=vh.currentVertCount;
                    vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,a),ya-height),clear,Vector2.zero);vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,b),yb-height),clear,Vector2.zero);
                    vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,b),yb),c,Vector2.zero);vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,a),ya),c,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
                    n=vh.currentVertCount;vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,a),ya),c,Vector2.zero);vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,b),yb),c,Vector2.zero);
                    vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,b),yb+height),clear,Vector2.zero);vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,a),ya+height),clear,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
                }
            }
            // Near silhouettes stay at the edges, preserving all reading and focus areas.
            var shift=new Vector2(pointer.x*24,pointer.y*15)*scale;
            var bark=Color.Lerp(EdrathUiTheme.Hex(0x080E10,.87f),EdrathUiTheme.Hex(0x1D1328,.85f),frame.Vision);bark.a*=visible;
            var rim=Color.Lerp(EdrathUiTheme.Brass,air,.7f);rim.a=.18f*visible;
            for(int side=-1;side<=1;side+=2)
            {
                Vector2 At(float x,float y)=>new Vector2(side<0?r.xMin+x*scale:r.xMax-x*scale,r.yMax-y*scale)+shift*side;
                if(frame.Region==0||frame.Region==2)
                {
                    var a=At(-22,-20);var b=At(100,40);var c=At(24,130);var d=At(130,190);
                    Branch(vh,a,b,c,d,18*scale,bark);Branch(vh,a+Vector2.up*3*scale,b,c,d,1.1f*scale,rim);
                    for(int j=0;j<6;j++)
                    {
                        float y=28+j*27;var stem=At(29+j*11,y);var tip=At(70+j*12,y+35+Mathf.Sin(clock*.22f+j)*4);
                        EdrathFrame.Line(vh,stem,tip,2*scale,bark);Leaf(vh,tip,new Vector2(-side*22,-12)*scale,bark);
                    }
                    Branch(vh,At(-20,300),At(35,200),At(-5,120),At(52,34),9*scale,bark);
                }
                else
                {
                    for(int j=0;j<5;j++)
                    {
                        var top=At(j*22-14,-15);var bottom=At(j*19+6,60+(j%3)*38);var tint=frame.Region==1?EdrathUiTheme.Hex(0x8DAAB9,.13f*visible):bark;
                        Leaf(vh,top,bottom-top,tint);EdrathFrame.Line(vh,top,bottom,.8f*scale,rim);
                    }
                }
            }
        }
        static void Branch(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,float width,Color tint)
        {
            var last=a;for(int j=1;j<=24;j++){float t=j/24f,u=1-t;var p=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;EdrathFrame.Line(vh,last,p,Mathf.Lerp(width,width*.12f,t),tint);last=p;}
        }
        static void Leaf(VertexHelper vh,Vector2 p,Vector2 axis,Color tint)
        {
            var across=new Vector2(-axis.y,axis.x)*.27f;int n=vh.currentVertCount;vh.AddVert(p,tint,Vector2.zero);vh.AddVert(p+axis*.48f+across,tint,Vector2.zero);vh.AddVert(p+axis,tint,Vector2.zero);vh.AddVert(p+axis*.48f-across,tint,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(region==null)return;var r=GetPixelAdjustedRect();float scale=Mathf.Min(r.width/1920,r.height/1080);
            DrawScenicLayers(vh,r,scale);
            // Regional leaves, snow, spores or ash. One mesh, bounded particle count,
            // deterministic paths; no ParticleSystem hierarchy or per-frame allocation.
            for(int i=0;i<40;i++)
            {
                float phase=i*2.39996f,speed=frame.Region==1?.020f:frame.Region==3?.009f:.005f;
                float x=Mathf.Repeat(i*.618034f+clock*.0012f+Mathf.Sin(phase+clock*.13f)*.015f,1);
                float y=Mathf.Repeat(i*.381966f+(frame.Region==3?1:-1)*clock*(speed+(i%3)*.002f),1);
                var p=r.min+new Vector2(x*r.width,y*r.height);float distance=Vector2.Distance(p,r.center+new Vector2(pointer.x*r.width,pointer.y*r.height));float response=reduced?0:Mathf.Clamp01(1-distance/(180*scale));p+=new Vector2(Mathf.Sin(phase),Mathf.Cos(phase))*response*18*scale;float size=(i%3+1.4f+response)*scale;
                var tint=Color.Lerp(region.Atmosphere,EdrathUiTheme.Curse,frame.Vision*.7f);tint.a=(.12f+i%4*.04f+response*.22f)*(1-frame.Curtain);
                float a=phase+clock*(frame.Region==0?.25f:.04f);var right=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*size;var up=new Vector2(-right.y,right.x)*(frame.Region==0?2.2f:.8f);
                int n=vh.currentVertCount;vh.AddVert(p-right,tint,Vector2.zero);vh.AddVert(p+up,tint,Vector2.zero);vh.AddVert(p+right,tint,Vector2.zero);vh.AddVert(p-up,tint,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
            var gold=EdrathUiTheme.Brass;gold.a=.16f;
            // A broken seal frames the world rather than putting a solid panel over it.
            for(int sideIndex=0;sideIndex<2;sideIndex++)
            {
                float side=sideIndex==0?-1:1;
                float x=r.center.x+side*r.width*.482f;
                EdrathFrame.Line(vh,new Vector2(x,r.yMin+28*scale),new Vector2(x,r.yMax-28*scale),.65f*scale,gold);
                for(int j=0;j<3;j++)
                {
                    var p=new Vector2(x,r.yMin+r.height*(.16f+j*.29f));EdrathFrame.Line(vh,p,p+new Vector2(-side*20,24)*scale,.7f*scale,gold);
                    EdrathFrame.Line(vh,p+new Vector2(-side*20,24)*scale,p+new Vector2(-side*28,46)*scale,.6f*scale,gold);
                }
            }
            if(frame.Vision>0&&!reduced)
            {
                var c=EdrathUiTheme.Curse;c.a=frame.Vision*.10f;var center=r.center+new Vector2(r.width*.22f,r.height*.03f);float radius=115*scale;
                for(int i=0;i<36;i++){if(i%9<2)continue;float a=(i*10+clock*1.2f)*Mathf.Deg2Rad,b=a+.09f;EdrathFrame.Line(vh,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,.8f*scale,c);}
            }
            // Gentle cursor light on the scenery, never an interactive raycast target.
            if(!reduced){var center=r.center+new Vector2(pointer.x*r.width,pointer.y*r.height);var c=EdrathUiTheme.Brass;c.a=.035f;int n=vh.currentVertCount;vh.AddVert(center,c,Vector2.zero);for(int i=0;i<=24;i++){float a=i*Mathf.PI/12;vh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*150*scale,new Color(c.r,c.g,c.b,0),Vector2.zero);if(i>0)vh.AddTriangle(n,n+i,n+i+1);}}
        }
    }
}
