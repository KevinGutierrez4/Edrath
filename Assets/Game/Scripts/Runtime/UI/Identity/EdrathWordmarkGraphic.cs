using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    // Bespoke letter outlines: no generated font or bitmap. The fractured ring is
    // a menu emblem, not a replacement for the traveller's chosen character mark.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EdrathWordmarkGraphic : UnityEngine.UI.MaskableGraphic
    {
        VertexHelper mesh;Vector2 origin;float scale;float vision;bool tendril;
        public void SetInfluence(float value){if(Mathf.Abs(vision-value)<.01f)return;vision=value;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();mesh=vh;var r=GetPixelAdjustedRect();scale=Mathf.Min(r.width/720,r.height/130);origin=new Vector2(r.xMin+4*scale,r.center.y-46*scale);
            // E: asymmetric wedge serifs, clipped upper arm and interrupted stem.
            Stem(6,0,100);Bar(5,96,65,96,9);Bar(6,51,54,51,8);Bar(5,4,69,4,9);Cut(6,72,11);
            // D: a broad shoulder with a carved lower return.
            float x=91;Stem(x+6,0,100);Curve(x+8,96,x+91,99,x+93,4,x+8,4,10);
            // R: open inner bowl and a distinctive long, slashed leg.
            x=193;Stem(x+6,0,100);Curve(x+8,96,x+88,101,x+90,48,x+10,49,10);Bar(x+38,49,x+76,-2,12);Serif(x+75,0,17);
            // A: high narrow counter, crossbar separated from the right stem.
            x=291;Bar(x+3,0,x+38,101,10);Bar(x+40,101,x+77,0,12);Bar(x+18,36,x+52,36,8);Serif(x+3,0,22);Serif(x+77,0,24);
            // T and H share the vertical rhythm but not mechanical symmetry.
            x=391;Bar(x,96,x+79,96,10);Stem(x+40,0,97);Bar(x,96,x-3,82,4);Bar(x+79,96,x+82,85,4);
            x=491;Stem(x+6,0,100);Stem(x+75,0,100);Bar(x+6,50,x+75,50,8);Cut(x+75,77,10);
            // The broken Mandato seal is recognizable even at small menu sizes.
            var center=new Vector2(650,51);for(int i=0;i<64;i++)
            {
                if(i%21<4)continue;float a=i*Mathf.PI/32,b=(i+1)*Mathf.PI/32;
                Bar(center.x+Mathf.Cos(a)*31,center.y+Mathf.Sin(a)*40,center.x+Mathf.Cos(b)*31,center.y+Mathf.Sin(b)*40,1.8f);
            }
            Bar(632,30,653,79,4);Bar(653,79,670,43,4);Bar(640,49,670,43,2.2f);
            float growth=EdrathUiTheme.ReducedMotion?.25f:Mathf.SmoothStep(.21f,1,vision);
            tendril=true;
            Root(new Vector2(634,17),-1,115,growth);
            Root(new Vector2(664,17),1,46,growth);
            Root(new Vector2(621,43),-1,61,growth*.82f);
            tendril=false;
            Bar(649,6,649,12,1);Bar(649,91,649,99,1);
        }
        void Root(Vector2 start,float sign,float length,float extent)
        {
            var previous=start;
            for(int j=1;j<=18;j++)
            {
                float t=Mathf.Min(extent,j/18f);
                var point=start+new Vector2(sign*length*t,10*Mathf.Sin(6*t)+4*Mathf.Sin(15*t)-11*t);
                Bar(previous.x,previous.y,point.x,point.y,3.6f*(1-t)+.55f);
                if(j%5==0&&t<extent)Bar(point.x,point.y,point.x+sign*8,point.y+((j%2==0)?10:-9),1.4f);
                if(t>=extent)break;
                previous=point;
            }
        }
        void Stem(float x,float bottom,float top)
        {
            Bar(x,bottom,x,top,11);Serif(x,bottom,23);Serif(x,top,22);
        }
        void Serif(float x,float y,float w)=>Polygon(new Vector2(x-w*.5f,y-2),new Vector2(x+w*.5f,y-2),new Vector2(x+w*.37f,y+2),new Vector2(x-w*.37f,y+2));
        void Cut(float x,float y,float w)
        {
            // Ink-coloured diagonal notch is intentionally local to the lettering.
            var ink=EdrathUiTheme.Ink;int n=mesh.currentVertCount;
            foreach(var p in new[]{new Vector2(x-w*.6f,y-3),new Vector2(x+w*.6f,y+1),new Vector2(x+w*.6f,y+4),new Vector2(x-w*.6f,y)})mesh.AddVert(origin+p*scale,ink,Vector2.zero);
            mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
        }
        void Curve(float ax,float ay,float bx,float by,float cx,float cy,float dx,float dy,float width)
        {
            var a=new Vector2(ax,ay);var b=new Vector2(bx,by);var c=new Vector2(cx,cy);var d=new Vector2(dx,dy);var last=a;
            for(int i=1;i<=28;i++){float t=i/28f,u=1-t;var p=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;Bar(last.x,last.y,p.x,p.y,width);last=p;}
        }
        void Bar(float ax,float ay,float bx,float by,float width)
        {
            var a=new Vector2(ax,ay);var b=new Vector2(bx,by);var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;Polygon(a-n,b-n,b+n,a+n);
        }
        void Polygon(Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            int n=mesh.currentVertCount;foreach(var p in new[]{a,b,c,d})
            {
                var metal=Color.Lerp(EdrathUiTheme.Brass,EdrathUiTheme.Ivory,Mathf.Clamp01((p.y+5)/95));metal=Color.Lerp(metal,EdrathUiTheme.Curse,tendril?.32f+.68f*vision:vision*.18f);
                mesh.AddVert(origin+p*scale,metal,Vector2.zero);
            }
            mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
        }
    }
}
