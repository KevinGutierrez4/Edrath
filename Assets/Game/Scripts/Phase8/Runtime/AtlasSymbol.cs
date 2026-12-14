using UnityEngine;
using UnityEngine.UI;
namespace Edrath.Atlas
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AtlasSymbol:Graphic
    {
        public int Kind;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=GetPixelAdjustedRect();float s=Mathf.Min(r.width,r.height);Vector2 p=r.center;
            void Quad(float x,float y,float w,float h,Color c){int n=vh.currentVertCount;vh.AddVert(p+new Vector2(x,y)*s,c,Vector2.zero);vh.AddVert(p+new Vector2(x,y+h)*s,c,Vector2.zero);vh.AddVert(p+new Vector2(x+w,y+h)*s,c,Vector2.zero);vh.AddVert(p+new Vector2(x+w,y)*s,c,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
            void Tri(Vector2 a,Vector2 b,Vector2 c,Color tint){int n=vh.currentVertCount;vh.AddVert(p+a*s,tint,Vector2.zero);vh.AddVert(p+b*s,tint,Vector2.zero);vh.AddVert(p+c*s,tint,Vector2.zero);vh.AddTriangle(n,n+1,n+2);}
            var dark=new Color32(10,18,22,255);
            void Disc(float radius,Color tint){for(int i=0;i<32;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;Tri(Vector2.zero,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,tint);}}
            if(Kind!=5){Disc(.50f,new Color(0,0,0,.65f));Disc(.47f,Color.Lerp(dark,color,.55f));Disc(.415f,dark);for(int i=0;i<4;i++){float a=i*Mathf.PI/2;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));Tri(d*.46f,d*.37f+new Vector2(-d.y,d.x)*.035f,d*.37f-new Vector2(-d.y,d.x)*.035f,color);}s*=.75f;}
            if(Kind==0||Kind==6){Quad(-.34f,-.32f,.68f,.54f,color);Quad(-.4f,.18f,.18f,.22f,color);Quad(-.09f,.18f,.18f,.22f,color);Quad(.22f,.18f,.18f,.22f,color);Quad(-.09f,-.32f,.18f,.31f,dark);if(Kind==6){Tri(new Vector2(-.38f,.16f),new Vector2(0,.48f),new Vector2(.38f,.16f),color);Quad(-.07f,-.05f,.14f,.12f,dark);}}
            else if(Kind==1){for(int j=0;j<2;j++){float x=j==0?-.4f:.04f;Quad(x,-.32f,.36f,.35f,color);Tri(new Vector2(x-.05f,.02f),new Vector2(x+.18f,.36f),new Vector2(x+.41f,.02f),color);Quad(x+.13f,-.32f,.1f,.20f,dark);}}
            else if(Kind==2){Quad(-.35f,-.35f,.7f,.12f,color);Tri(new Vector2(-.25f,-.18f),new Vector2(-.02f,.4f),new Vector2(.27f,-.18f),color);}
            else if(Kind==3){Tri(new Vector2(-.35f,0),new Vector2(0,.42f),new Vector2(.35f,0),color);Tri(new Vector2(-.35f,0),new Vector2(.35f,0),new Vector2(0,-.42f),color);}
            else if(Kind==5){Tri(new Vector2(-.32f,.12f),new Vector2(.32f,.12f),new Vector2(0,-.46f),color);for(int i=0;i<16;i++){float a=i*Mathf.PI*2/16,b=(i+1)*Mathf.PI*2/16;Tri(new Vector2(0,.15f),new Vector2(Mathf.Cos(a)*.32f,.15f+Mathf.Sin(a)*.32f),new Vector2(Mathf.Cos(b)*.32f,.15f+Mathf.Sin(b)*.32f),color);}Quad(-.07f,.08f,.14f,.14f,dark);}
            else{Quad(-.25f,-.25f,.5f,.5f,color);Quad(-.12f,-.4f,.24f,.8f,color);Quad(-.4f,-.12f,.8f,.24f,color);}
        }
    }
}
