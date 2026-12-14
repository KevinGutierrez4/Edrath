using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EdrathFrame : MaskableGraphic
    {
        public Color Fill = new Color(.06f,.06f,.08f,.94f), Edge = new Color(.64f,.53f,.32f,.7f);
        public bool RuleOnly;
        // Opt-in: inventory, settings and campaign panels retain their existing faces.
        public bool OrnateNavigation;
        float emphasis;
        public float Emphasis { get => emphasis; set { value = Mathf.Clamp01(value); if (Mathf.Abs(value - emphasis) < .002f) return; emphasis = value; SetVerticesDirty(); } }
        Texture sheet;
        public override Texture mainTexture=>sheet!=null?sheet:base.mainTexture;
        public void Paper(string key)
        {
            var art=Resources.Load<Sprite>("Inkbound/"+key);
            sheet=art!=null?art.texture:null;
            SetAllDirty();
        }

        void Brush(VertexHelper mesh,Rect r)
        {
            Color wash=Fill;
            if(name=="CarvedButtonFace"){
                bool chosen=Fill==EdrathUiTheme.Hex(0x3B3528);
                wash=Color.Lerp(chosen?EdrathUiTheme.Hex(0x36605F):EdrathUiTheme.Hex(0x34454B,RuleOnly?.12f:.46f),
                    EdrathUiTheme.Hex(0x537471),emphasis);
            }
            wash*=color;
            mesh.AddVert(new Vector2(r.xMin,r.yMin),wash,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin,r.yMax),wash,Vector2.up);
            mesh.AddVert(new Vector2(r.xMax,r.yMax),wash,Vector2.one);
            mesh.AddVert(new Vector2(r.xMax,r.yMin),wash,Vector2.right);
            mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);
            if(name!="CarvedButtonFace"||emphasis<.85f)return;
            // Use the opaque centre of the brush for the ivory focus leaf.
            float x=r.xMin+3,y=r.center.y;
            Color mark=new Color(.86f,1,.94f,emphasis);
            mesh.AddVert(new Vector2(x,y-6),mark,Vector2.one*.5f);
            mesh.AddVert(new Vector2(x+6,y),mark,Vector2.one*.5f);
            mesh.AddVert(new Vector2(x,y+6),mark,Vector2.one*.5f);
            mesh.AddTriangle(4,5,6);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r = GetPixelAdjustedRect(); if (r.width < .5f || r.height < .5f) return;
            if(sheet!=null){Brush(vh,r);return;}
            if (OrnateNavigation) { DrawNavigation(vh, r); return; }
            float c = Mathf.Min(8, r.height * .15f);
            Vector2[] points = { new Vector2(r.xMin+c,r.yMin),new Vector2(r.xMax-c,r.yMin),new Vector2(r.xMax,r.yMin+c),new Vector2(r.xMax,r.yMax-c),new Vector2(r.xMax-c,r.yMax),new Vector2(r.xMin+c,r.yMax),new Vector2(r.xMin,r.yMax-c),new Vector2(r.xMin,r.yMin+c) };
            var fill = Color.Lerp(Fill, EdrathUiTheme.Hex(0x414049, .95f), emphasis * .50f) * color;
            if (RuleOnly) fill.a *= emphasis;
            int center = vh.currentVertCount; vh.AddVert(r.center, fill, Vector2.zero);
            foreach (var p in points) vh.AddVert(p, fill, Vector2.zero);
            for (int i=0;i<8;i++) vh.AddTriangle(center,center+i+1,center+(i+1)%8+1);
            var edge = Color.Lerp(Edge,EdrathUiTheme.Ivory,emphasis*.40f)*color;
            if (!RuleOnly) for(int i=0;i<8;i++) Line(vh,points[i],points[(i+1)%8],.8f,edge);
            else { Line(vh,new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.yMin),.7f,new Color(edge.r,edge.g,edge.b,.18f)); }
            if(RuleOnly){float y=r.center.y,x=r.xMin+5,a=3+emphasis*2;Line(vh,new Vector2(x-a,y),new Vector2(x,y+a),1,edge);Line(vh,new Vector2(x,y+a),new Vector2(x+a,y),1,edge);Line(vh,new Vector2(x+a,y),new Vector2(x,y-a),1,edge);Line(vh,new Vector2(x,y-a),new Vector2(x-a,y),1,edge);Line(vh,new Vector2(r.xMin,r.yMin),new Vector2(Mathf.Lerp(r.xMin,r.xMax,emphasis),r.yMin),1.2f,edge);}
        }
        void DrawNavigation(VertexHelper vh, Rect r)
        {
            float h=Mathf.Min(1,r.height/72), y=r.center.y, inset=8*h;
            var metal=Color.Lerp(Edge,EdrathUiTheme.Ivory,emphasis*.35f)*color;
            metal.a*=Mathf.Lerp(.28f,1,emphasis);
            // A tapering pool of light, not an opaque rectangular menu card.
            var wash=Color.Lerp(EdrathUiTheme.Brass,EdrathUiTheme.Ivory,.14f)*color;
            wash.a=.17f*emphasis*color.a;var clear=wash;clear.a=0;
            int n=vh.currentVertCount;
            vh.AddVert(new Vector2(r.xMin+20*h,r.yMin+inset),wash,Vector2.zero);
            vh.AddVert(new Vector2(r.xMin+20*h,r.yMax-inset),wash,Vector2.zero);
            vh.AddVert(new Vector2(r.xMax-12*h,r.yMax-14*h),clear,Vector2.zero);
            vh.AddVert(new Vector2(r.xMax-12*h,r.yMin+14*h),clear,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            var center=new Vector2(r.xMin+7*h,y);float radius=(4+emphasis*3)*h;
            for(int k=0;k<4;k++)
            {
                float a=k*Mathf.PI*.5f,b=a+Mathf.PI*.5f;
                Line(vh,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,.85f*h,metal);
            }
            var subdued=metal;subdued.a*=.35f;
            Line(vh,new Vector2(r.xMin+42*h,r.yMin+2*h),new Vector2(r.xMax-15*h,r.yMin+2*h),.6f*h,subdued);
            if(emphasis<.003f)return;
            if(emphasis>.5f)
            {
                int arrow=vh.currentVertCount;
                vh.AddVert(center+new Vector2(-4,5)*h,metal,Vector2.zero);
                vh.AddVert(center+new Vector2(4,0)*h,metal,Vector2.zero);
                vh.AddVert(center+new Vector2(-4,-5)*h,metal,Vector2.zero);
                vh.AddTriangle(arrow,arrow+1,arrow+2);
            }
            for(int k=0;k<32*emphasis;k++)
            {
                if(k%11<3)continue;float a=k*Mathf.PI/16,b=(k+1)*Mathf.PI/16;
                Line(vh,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*12*h,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*12*h,.7f*h,metal);
            }
            float reach=Mathf.Lerp(65*h,r.width-35*h,emphasis),low=r.yMin+2*h;
            var tip=new Vector2(r.xMin+reach,low);
            Line(vh,new Vector2(r.xMin+42*h,low),tip,.9f*h,metal);
            Line(vh,tip,tip+new Vector2(10,3)*h,.7f*h,metal);
            Line(vh,new Vector2(r.xMin+7*h,y-13*h),new Vector2(r.xMin+7*h,y+13*h),.7f*h,metal);
            for(int side=-1;side<=1;side+=2)
            {
                var p=new Vector2(r.xMin+7*h,y+side*9*h);
                Line(vh,p,p+new Vector2(-6,side*6)*h,.7f*h,metal);
                Line(vh,p+new Vector2(-6,side*6)*h,p+new Vector2(-9,side*4)*h,.6f*h,metal);
            }
        }
        public static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color col)
        {
            var delta = b-a; if(delta.sqrMagnitude<.001f)return; var n=new Vector2(-delta.y,delta.x).normalized*width*.5f;int i=vh.currentVertCount;
            vh.AddVert(a-n,col,Vector2.zero);vh.AddVert(a+n,col,Vector2.zero);vh.AddVert(b+n,col,Vector2.zero);vh.AddVert(b-n,col,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
        }
    }
}
