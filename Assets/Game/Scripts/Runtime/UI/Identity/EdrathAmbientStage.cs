using UnityEngine;
using UnityEngine.UI;
namespace Edrath.UI
{
    public sealed class EdrathAmbientStage : MonoBehaviour
    {
        public CinematicBackdrop Cinematic {get;private set;}
        public EdrathMenuDepth Depth=>null;
        public static EdrathAmbientStage Create(Transform parent)
        {
            var old=parent.Find("VeldrathAmbientStage");if(old!=null)return old.GetComponent<EdrathAmbientStage>();
            var rect=EdrathUiTheme.Fill(parent,"VeldrathAmbientStage");rect.SetAsFirstSibling();
            var stage=rect.gameObject.AddComponent<EdrathAmbientStage>();stage.Cinematic=rect.gameObject.AddComponent<CinematicBackdrop>();stage.Cinematic.Initialize();return stage;
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EdrathAmbientOrnament : MaskableGraphic
    {
        Vector2 pointer,origin;float ripple;int tick;
        public void Step(Vector2 target,float delta,bool reduced,bool click)
        {
            if(reduced){bool redraw=pointer!=Vector2.zero||ripple!=0;pointer=Vector2.zero;ripple=0;if(redraw)SetVerticesDirty();return;}
            pointer=Vector2.Lerp(pointer,target,1-Mathf.Exp(-4*delta));
            if(click){origin=pointer;ripple=1;}ripple=Mathf.Max(0,ripple-delta*1.2f);if(++tick%2==0)SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float scale=Mathf.Min(r.width/1600,r.height/1000);
            // Hand-authored root paths climb the margins, leaving the reading area clear.
            foreach(float side in new[]{-1f,1f})
            {
                Vector2 prev=r.center+new Vector2(side*r.width*.485f,-r.height*.46f);
                for(int i=1;i<=15;i++)
                {
                    var p=r.center+new Vector2(side*(r.width*.485f-Mathf.Sin(i*.44f)*18*scale),-r.height*.46f+i*r.height*.059f);
                    var c=EdrathUiTheme.Brass;c.a=.22f;EdrathFrame.Line(vh,prev,p,1.1f*scale,c);
                    if(i%3==0){var b=p+new Vector2(-side*(25+i)*scale,20*scale);EdrathFrame.Line(vh,p,b,scale,c);EdrathFrame.Line(vh,b,b+new Vector2(-side*13,18)*scale,.8f*scale,c);}prev=p;
                }
            }
            // Lantern light follows the pointer beneath all controls. Clicking releases
            // one fading seed-ring, replacing it rather than allocating particle objects.
            var center=r.center+new Vector2(pointer.x*r.width,pointer.y*r.height);float radius=140*scale;
            int start=vh.currentVertCount;var glow=EdrathUiTheme.Sap;glow.a=.075f;vh.AddVert(center,glow,Vector2.zero);
            for(int i=0;i<=32;i++){float angle=i*Mathf.PI/16;vh.AddVert(center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,new Color(glow.r,glow.g,glow.b,0),Vector2.zero);if(i>0)vh.AddTriangle(start,start+i,start+i+1);}
            if(ripple>0)
            {
                var o=r.center+new Vector2(origin.x*r.width,origin.y*r.height);var color=EdrathUiTheme.Brass;color.a=ripple*.18f;float reach=(1-ripple)*90*scale;
                for(int i=0;i<12;i++){float a=i*Mathf.PI/6;var p=o+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*reach;EdrathFrame.Line(vh,p,p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*4*scale,1.5f*scale,color);}
            }
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EdrathSliderKnob : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;var c=r.center;float x=r.width*.5f,y=r.height*.5f;
            vh.AddVert(c+new Vector2(-x,0),color,Vector2.zero);vh.AddVert(c+new Vector2(0,y),color,Vector2.zero);vh.AddVert(c+new Vector2(x,0),color,Vector2.zero);vh.AddVert(c+new Vector2(0,-y),color,Vector2.zero);vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
            EdrathFrame.Line(vh,c+Vector2.down*y*.48f,c+Vector2.up*y*.48f,1,EdrathUiTheme.Ink);
        }
    }
}
