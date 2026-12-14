using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    // Hand-composed botanical relief: bark ribbons, curling roots, lanceolate leaves
    // and a carved seed medallion. Pure presentation; no input or campaign ownership.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EdrathBotanicalOrnament : MaskableGraphic
    {
        public bool OpenFrame;
        static readonly Color Bark=new Color32(63,53,40,255),Brass=new Color32(147,122,77,255),Light=new Color32(194,171,111,255),Leaf=new Color32(79,96,72,255);
        public static EdrathBotanicalOrnament Attach(Transform parent,bool open=false)
        {
            var existing=parent.Find("BotanicalRelief");if(existing!=null)return existing.GetComponent<EdrathBotanicalOrnament>();
            var r=EdrathUiTheme.Fill(parent,"BotanicalRelief");r.SetAsFirstSibling();
            var plate=parent.Find("InventoryCarvedBorder");if(plate!=null)r.SetSiblingIndex(plate.GetSiblingIndex()+1);
            var art=r.gameObject.AddComponent<EdrathBotanicalOrnament>();art.OpenFrame=open;art.raycastTarget=false;return art;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=GetPixelAdjustedRect();float w=r.width,h=r.height;if(w<100||h<100)return;
            float s=Mathf.Min(1,Mathf.Min(w/650,h/450));
            // Four individually mirrored corner carvings keep the content area clear.
            for(int corner=0;corner<4;corner++)
            {
                Vector2 origin=new Vector2(corner%2==0?r.xMin:r.xMax,corner<2?r.yMax:r.yMin);
                Vector2 Local(Vector2 p)=>origin+new Vector2(p.x*(corner%2==0?1:-1),p.y*(corner<2?-1:1))*s;
                for(int branch=0;branch<3;branch++)
                {
                    Vector2 a=new Vector2(4+branch*3,114-branch*25),b=new Vector2(11+branch*6,7),c=new Vector2(30,12+branch*8),d=new Vector2(160-branch*34,5+branch*4);
                    Vector2 last=Local(a);
                    for(int i=1;i<=30;i++)
                    {
                        float t=i/30f,u=1-t;var p=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;Vector2 next=Local(p);float thick=(3.6f-branch*.6f)*(1-t*.7f)*s;
                        Ribbon(vh,last+new Vector2(1,-2)*s,next+new Vector2(1,-2)*s,thick+2*s,new Color(0,0,0,.65f));
                        Ribbon(vh,last,next,thick*1.65f,Bark);Ribbon(vh,last+Vector2.one*s*.6f,next+Vector2.one*s*.6f,Mathf.Max(.8f,thick*.45f),Brass);
                        if(i%6==0&&branch<2)
                        {
                            var axis=(next-last).normalized;var normal=new Vector2(-axis.y,axis.x)*(i%12==0?1:-1);
                            Blade(vh,next,next+normal*18*s+axis*12*s,6*s,Leaf);
                            Ribbon(vh,next,next+normal*18*s+axis*12*s,.6f*s,Brass);
                        }
                        last=next;
                    }
                }
                // Layered brass seed rivet, with a dark inset and recessed vein.
                Vector2 seed=Local(new Vector2(15,15));Disc(vh,seed,10*s,new Color(0,0,0,.8f),18);Disc(vh,seed+new Vector2(0,1)*s,8*s,Brass,18);Disc(vh,seed,6*s,Bark,18);
                Blade(vh,seed+Vector2.down*4*s,seed+Vector2.up*5*s,3*s,Light);
            }
            if(!OpenFrame)
            {
                // A faint pressed herbarium impression, behind the outer margins only.
                for(int side=0;side<2;side++)for(int i=0;i<7;i++)
                {
                    float y=r.yMin+42+i*(h-84)/6;Vector2 a=new Vector2(side==0?r.xMin+7:r.xMax-7,y);
                    Vector2 b=a+new Vector2(side==0?12:-12,19)*s;
                    Blade(vh,a,b,4*s,new Color(.29f,.34f,.25f,.55f));
                }
            }
        }
        static void Ribbon(VertexHelper v,Vector2 a,Vector2 b,float width,Color c)
        {
            if((b-a).sqrMagnitude<.0001f)return;var delta=(b-a).normalized;var n=new Vector2(-delta.y,delta.x)*width*.5f;int i=v.currentVertCount;
            v.AddVert(a-n,c,Vector2.zero);v.AddVert(a+n,c,Vector2.zero);v.AddVert(b+n,c,Vector2.zero);v.AddVert(b-n,c,Vector2.zero);v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);
        }
        static void Blade(VertexHelper v,Vector2 a,Vector2 tip,float width,Color c)
        {
            var axis=tip-a;var n=new Vector2(-axis.y,axis.x).normalized*width;var mid=a+axis*.56f;int k=v.currentVertCount;
            v.AddVert(a,c,Vector2.zero);v.AddVert(mid+n,c,Vector2.zero);v.AddVert(tip,Color.Lerp(c,Light,.12f),Vector2.zero);v.AddVert(mid-n,Color.Lerp(c,Color.black,.3f),Vector2.zero);v.AddTriangle(k,k+1,k+2);v.AddTriangle(k,k+2,k+3);
        }
        static void Disc(VertexHelper v,Vector2 p,float radius,Color c,int sides)
        {int start=v.currentVertCount;v.AddVert(p,c,Vector2.zero);for(int i=0;i<=sides;i++){float a=i*Mathf.PI*2/sides;v.AddVert(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,c,Vector2.zero);if(i>0)v.AddTriangle(start,start+i,start+i+1);}}
    }
}
