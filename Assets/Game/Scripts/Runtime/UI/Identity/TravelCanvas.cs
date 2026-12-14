using UnityEngine;
using UnityEngine.UI;
using static Edrath.UI.EdrathUiTheme;

namespace Edrath.UI
{
    // Backgrounds stay behind the original controls and never intercept input.
    public sealed class TravelCanvas : MonoBehaviour
    {
        RawImage art;
        TravelOrnament accents;
        Transform owner;
        string scene;
        float age;
        bool visible,reduced;
        public static TravelCanvas Mount(Transform root,string scene,Transform owner=null){
            var r=Fill(root,"Travel_"+scene);
            r.SetAsFirstSibling();
            var view=r.gameObject.AddComponent<TravelCanvas>();
            view.owner=owner;view.scene=scene;
            view.art=r.gameObject.AddComponent<RawImage>();
            view.art.raycastTarget=false;
            view.accents=TravelOrnament.Add(r,scene);
            view.Tick();return view;
        }
        void OnDisable(){visible=false;}
        void LateUpdate()=>Tick();
        void Tick(){
            bool show=!owner||owner.gameObject.activeInHierarchy;
            if(!show){
                if(visible||art.enabled){art.enabled=accents.enabled=false;visible=false;}
                return;
            }
            if(!visible){
                if(!art.texture)art.texture=Resources.Load<Texture2D>("UICinematic/"+(scene.StartsWith("Dungeons/")?scene:"Travel/"+scene));
                visible=true;age=0;reduced=ReducedMotion;
                art.enabled=art.texture!=null;accents.enabled=true;
            }
            if(!art.texture)return;
            if(!reduced)age+=Time.unscaledDeltaTime;
            Rect box=art.rectTransform.rect;
            float ratio=box.width/Mathf.Max(1,box.height)*art.texture.height/art.texture.width;
            float zoom=scene=="Desk"?1:1+.018f*(1-Mathf.Exp(-age*.5f));
            float w=Mathf.Min(1,ratio)/zoom,h=Mathf.Min(1,1/ratio)/zoom;
            art.uvRect=new Rect((1-w)*(scene=="Eclipse"?.88f:.5f),(1-h)*(scene=="Eclipse"?.93f:.48f),w,h);
            if(scene!="Desk"&&!reduced){accents.age=age;accents.SetVerticesDirty();}
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TravelOrnament : MaskableGraphic
    {
        string mode;
        public float age;
        public static TravelOrnament Add(Transform parent,string mode){
            var g=EdrathUiTheme.Fill(parent,"Etching_"+mode).gameObject.AddComponent<TravelOrnament>();
            g.mode=mode;g.raycastTarget=false;return g;
        }
        public TravelOrnament(){useLegacyMeshGeneration=false;}
        public override Texture mainTexture=>Texture2D.whiteTexture;
        protected override void OnPopulateMesh(VertexHelper v){
            v.Clear();var r=rectTransform.rect;
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color l,Color h){
                int n=v.currentVertCount;
                v.AddVert(a,l,Vector2.zero);v.AddVert(b,l,Vector2.zero);
                v.AddVert(c,h,Vector2.zero);v.AddVert(d,h,Vector2.zero);
                v.AddTriangle(n,n+2,n+1);v.AddTriangle(n,n+3,n+2);
            }
            void Line(Vector2 a,Vector2 b,float w,Color tint){
                var s=Vector2.Perpendicular(b-a).normalized*w*.5f;
                Quad(a-s,b-s,b+s,a+s,tint,tint);
            }
            void Gem(Vector2 p,float x,float y,Color tint){
                var a=Vector2.right*x;var b=Vector2.up*y;Quad(p-a,p-b,p+a,p+b,tint,tint);
            }
            var brass=Hex(0xD0AE73);var shade=Hex(0x09141A);
            if(mode=="Vitals"){
                for(int j=0;j<3;j++){
                    var gem=Hex(j==0?0xF95166u:j==1?0x77EAB0u:0x6ABFFFu);
                    Vector2 p=r.min+new Vector2(11,95-40*j);
                    Gem(p,11,15,shade);Gem(p,9,12,brass);Gem(p,8,10,shade);
                    for(int side=-1;side<=1;side+=2){
                        Vector2 tip=p+new Vector2(side*10,4);
                        Line(p+Vector2.down*6,tip,1.4f,brass);
                        Line(tip,tip+new Vector2(-side*2,4),1,brass);
                    }
                    Gem(p,5,7,gem);Gem(p+Vector2.up*2,2,3,Ivory);
                }
                return;
            }
            if(mode=="Relic"){
                Vector2 o=r.center;
                for(int i=0;i<48;i++){
                    float t=i*Mathf.PI/24;
                    Vector2 arm=new Vector2(Mathf.Cos(t),Mathf.Sin(t));
                    Vector2 p=o+arm*46;
                    if(i%12==0){Gem(p,5,6,shade);Gem(p,3,4,brass);}
                    else Line(o+arm*45,o+arm*(i%3==0?49:47),1,Hex(0xEABF78,.82f));
                }
                return;
            }
            if(mode=="Desk"){
                Quad(r.min,new(r.xMax,r.yMin),r.max,new(r.xMin,r.yMax),Hex(0x040C10,.44f),Hex(0x040C10,.2f));
                return;
            }
            bool eclipse=mode=="Eclipse";
            Color dark=Hex(0x080810,.97f),clear=Hex(0x080810,0);
            if(eclipse){
                float x=r.xMin+Mathf.Max(495,r.width*.43f);
                Quad(r.min,new(r.xMin,r.yMax),new(x,r.yMax),new(x,r.yMin),dark,Hex(0x0B0913,.86f));
                Quad(new(x,r.yMin),new(x,r.yMax),r.max,new(r.xMax,r.yMin),Hex(0x0B0913,.86f),clear);
            }
            for(int i=0;i<35;i++){
                float t=Mathf.Repeat(i*.618f+age*(.055f+.012f*(i%4)),1);
                float x=eclipse?.74f+.21f*Mathf.Sin(i*7.1f):.865f+.055f*Mathf.Sin(i*3.4f);
                Vector2 p=r.min+new Vector2(x*r.width+13*Mathf.Sin(5*t+i),r.height*((eclipse?.12f:.18f)+t*(eclipse?.68f:.45f)));
                Color glow=Hex(eclipse?0xE9ACFFu:0xFF9C41u,.88f*Mathf.Sin(t*Mathf.PI));
                Gem(p,.8f,1.8f,glow);glow.a*=.16f;Gem(p,3,4,glow);
            }
        }
    }
}
