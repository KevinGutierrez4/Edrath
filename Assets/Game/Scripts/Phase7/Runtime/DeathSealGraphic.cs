using UnityEngine;
using UnityEngine.UI;

namespace Edrath.Veldrath
{
    // Single untextured canvas mesh. All coordinates below are in reference pixels.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DeathSealGraphic : Image
    {
        protected override void Awake(){base.Awake();useLegacyMeshGeneration=false;}
        public override Texture mainTexture=>Texture2D.whiteTexture;
        float clock;
        Vector2 origin;
        VertexHelper mesh;
        public void At(float t){clock=t;SetVerticesDirty();}
        static float Ease(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
        void Tri(Vector2 a,Vector2 b,Vector2 c,Color p,Color q,Color r)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(origin+a,p,Vector2.zero);mesh.AddVert(origin+b,q,Vector2.zero);mesh.AddVert(origin+c,r,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);
        }
        void Cut(Vector2 a,Vector2 b,float width,Color tint,float tip=0)
        {
            var d=Vector2.Perpendicular((b-a).normalized);
            Tri(a-d*width,a+d*width,b+d*tip,tint,tint,tint);
            if(tip>0)Tri(a-d*width,b+d*tip,b-d*tip,tint,tint,tint);
        }
        void Gem(Vector2 p,float w,float h,Color tint)
        {
            var top=p+Vector2.up*h;var bottom=p-Vector2.up*h;
            Tri(top,p-Vector2.right*w,bottom,tint,tint,tint);
            Tri(top,p+Vector2.right*w,bottom,tint,tint,tint);
        }
        void Glow(Vector2 p,float w,float h,Color center,Color edge,int sides=32)
        {
            Vector2 prev=p+new Vector2(w,0);
            for(int i=1;i<=sides;i++){
                float theta=i*Mathf.PI*2/sides;
                var next=p+new Vector2(Mathf.Cos(theta)*w,Mathf.Sin(theta)*h);
                Tri(p,prev,next,center,edge,edge);prev=next;
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh=vh;vh.Clear();var r=rectTransform.rect;origin=r.center;
            float t=clock,open=Ease((t-.53f)/.93f),pulse=.5f+.5f*Mathf.Sin(t*2);
            float flash=Mathf.Exp(-Mathf.Abs(t-.82f)*5);
            Glow(Vector2.zero,r.width*.74f,r.height*.74f,new Color(.04f,.009f,.028f,.61f),new Color(.013f,.003f,.012f,1));
            Glow(new Vector2(0,84),r.width*.6f,114,new Color(.51f,.025f,.05f,.36f+flash*.5f),Color.clear);
            Glow(Vector2.zero,300,24,new Color(.91f,.11f,.08f,.22f+flash*.6f),Color.clear);
            Color blood=new Color(.72f,.13f,.14f,open),light=new Color(1,.59f,.39f,open);
            Color dark=new Color(.095f,.018f,.045f,open);
            for(int side=-1;side<=1;side+=2){
                Vector2 P(float x,float y)=>new Vector2(side*x*open,y);
                Cut(P(16,0),P(373,0),1.65f,blood);
                Cut(P(16,1),P(286,1),.68f,light);
                for(int j=0;j<3;j++){
                    float shift=j*51;
                    Vector2 old=P(17+shift,-3);
                    for(int k=1;k<=24;k++){
                        float f=k/24f;
                        var pt=P(17+shift+f*(146-j*9),-3+Mathf.Sin(f*5.3f)*(j==0?-13:8-j));
                        Cut(old,pt,1.8f*(1-f)+.25f,blood,1.8f*(1-f));old=pt;
                        if(k==5||k==14)Cut(pt,pt+P(17,k==5?-8:8),2,blood);
                    }
                }
                for(int j=0;j<3;j++){
                    var p=P(197+j*28,0);Gem(p,8-j*2,5-j,blood);Gem(p,4-j,2,light);
                }
                Cut(P(18,0),P(42,19),2.8f,blood);
                Cut(P(13,-6),P(33,-22),1.7f,blood);
                Cut(P(5,161),P(112,161),.8f,blood);
                Gem(P(33,161),5,3,light);
                for(int j=0;j<23;j++){
                    float life=Mathf.Repeat(t*(.11f+j%5*.018f)+j*.618f,1);
                    var p=new Vector2(side*(25+Mathf.Repeat(j*79,450)+9*Mathf.Sin(j+life*4)),life*240-39);
                    Gem(p,1+j%2,1.4f+j%3,new Color(1,.33f,.19f,.56f*Mathf.Sin(life*Mathf.PI)*open));
                }
            }
            Gem(new Vector2(0,161),6,9,blood);Gem(new Vector2(0,161),3,5,light);
            Gem(Vector2.zero,23*open,31*open,blood);Gem(Vector2.zero,19*open,26*open,dark);
            Gem(Vector2.zero,14*open,20*open,light);Gem(Vector2.zero,12*open,18*open,blood);
            Glow(Vector2.zero,38,42,new Color(1,.15f,.07f,open*(.45f+pulse*.25f)),Color.clear);
            Gem(Vector2.zero,4*open,14*open,dark);Gem(new Vector2(-5,7),2,4,light);
            mesh=null;
        }
    }
}
