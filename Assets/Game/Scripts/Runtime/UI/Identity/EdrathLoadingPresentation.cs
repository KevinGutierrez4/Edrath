using Edrath.SceneFlow;
using Edrath.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Edrath.UI.EdrathUiTheme;

namespace Edrath.UI
{
    public sealed class EdrathLoadingPresentation : MonoBehaviour
    {
        RawImage landscape;
        JourneyInk ink;
        TextMeshProUGUI chapter, title, tip, state;
        string destination;
        float elapsed, progress;
        int lastPercent;
        bool active, reduced;
        RectTransform root;

        void Awake()
        {
            var original=transform.Find("LoadingLabel");
            if(original) original.gameObject.SetActive(false);
            var background=transform.Find("LoadingBackground")?.GetComponent<Image>();
            if(background){background.color=Ink;background.raycastTarget=true;}
            GetComponent<Canvas>().sortingOrder=32000;
            root=Fill(transform,"LoadingIdentity");
            landscape=Fill(root,"Paisaje").gameObject.AddComponent<RawImage>();
            landscape.raycastTarget=false;
            ink=Fill(root,"Sello del viajero").gameObject.AddComponent<JourneyInk>();
            ink.raycastTarget=false;
            chapter=Label("Capítulo",311,358,24,Hex(0xE5C382));
            chapter.characterSpacing=5;
            title=Label("Destino",192,310,84,Hex(0xFFF3D7),true);
            title.enableAutoSizing=true;title.fontSizeMin=44;title.fontSizeMax=84;
            tip=Label("Consejo",122,191,30,Hex(0xE5E3D9));
            state=Label("LoadingState",119,191,26,Hex(0xF2D699));
            state.alignment=TextAlignmentOptions.Right;
            state.rectTransform.parent.GetComponent<RectTransform>().anchorMin=new Vector2(.72f,0);
            tip.rectTransform.parent.GetComponent<RectTransform>().anchorMax=new Vector2(.71f,0);
            root.gameObject.SetActive(false);
        }

        TextMeshProUGUI Label(string id,float bottom,float top,int size,Color color,bool serif=false)
        {
            var box=Rect(root,id,new Vector2(.065f,0),new Vector2(.935f,0),new Vector2(0,bottom),new Vector2(0,top));
            var text=EdrathUiTheme.Text(box,"Text","",size,color,serif);
            text.alignment=TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode=TextWrappingModes.NoWrap;
            return text;
        }

        void Begin(string path)
        {
            active=true;destination=path;elapsed=progress=0;lastPercent=-1;
            reduced=ReducedMotion;
            root.gameObject.SetActive(true);
            var page=Page(path);
            chapter.text=page.place;title.text=page.name;tip.text=page.note;
            var fallback=page.dark?"UICinematic/VeldrathRuin_v001":"UIIdentity/VeldrathGate";
            var (key,hue)=path switch {
                PhaseSevenScenes.FirstLament => ("UICinematic/Dungeons/FirstLament",0xFFC572u),
                PhaseSevenScenes.WhisperGrove => ("UICinematic/Dungeons/WhisperGrove",0x87EBCFu),
                PhaseSevenScenes.BlackPollen => ("UICinematic/Dungeons/BlackPollen",0xDD98FFu),
                PhaseSevenScenes.Sanctuary => ("UICinematic/Dungeons/Sanctuary",0xFFECACu),
                _ => (fallback,page.dark?0xCE9FFFu:0xF8D385u)
            };
            ink.moteColor=Hex(hue);
            landscape.texture=Resources.Load<Texture2D>(key);
            if(!landscape.texture && key!=fallback)landscape.texture=Resources.Load<Texture2D>(fallback);
            landscape.enabled=landscape.texture!=null;
        }

        static (string place,string name,string note,bool dark) Page(string path)
        {
            switch(path){
                case PhaseOneScenes.MainMenu: return ("EDRATH","El Último Mandato","Toda promesa deja una marca.",false);
                case Edrath.Prologue.PrologueScenes.Village: return ("PRÓLOGO   /   I","La aldea","Antes del silencio, hubo un hogar.",false);
                case Edrath.Prologue.PrologueScenes.Ruins: return ("PRÓLOGO   /   II","Ruinas prohibidas","Hay cosas que esperan siglos a que alguien las toque.",true);
                case PhaseSevenScenes.Reference: return ("VELDRATH","Bosque Marchito","Los tótems que descubrís sirven como puntos de viaje rápido.",false);
                case PhaseSevenScenes.FirstLament: return ("VELDRATH   /   I","Raíces del Primer Lamento","Guardá en el tótem antes de adentrarte en las ruinas.",true);
                case PhaseSevenScenes.WhisperGrove: return ("VELDRATH   /   II","Arboleda de los Susurros","Dejá espacio para esquivar entre las raíces.",false);
                case PhaseSevenScenes.BlackPollen: return ("VELDRATH   /   III","Catacumbas del Polen Negro","Vigilá la duración del veneno y reservá una poción.",true);
                case PhaseSevenScenes.Sanctuary: return ("VELDRATH   /   IV","Santuario de las Raíces","Dejá que se recupere tu resistencia entre ataques.",true);
                default: return ("EDRATH","El Último Mandato","Preparando el viaje…",false);
            }
        }

        void LateUpdate()
        {
            var loader=Bootstrap.Instance?.Scenes;
            if(!loader||!loader.IsLoading){
                if(active){active=false;root.gameObject.SetActive(false);landscape.texture=null;}
                return;
            }
            if(!active||destination!=loader.Destination)Begin(loader.Destination);
            elapsed+=Time.unscaledDeltaTime;
            Present(loader.Progress);
        }

        void Present(float actual)
        {
            progress=reduced?actual:Mathf.MoveTowards(progress,actual,Time.unscaledDeltaTime*2.1f);
            int percent=Mathf.FloorToInt(progress*100);
            if(percent!=lastPercent){
                lastPercent=percent;
                state.text=(progress>=.94f?"Finalizando":progress>=.85f?"Preparando":"Cargando")+"   "+percent+" %";
            }
            if(landscape.texture){
                float ratio=root.rect.width/Mathf.Max(1,root.rect.height)*landscape.texture.height/landscape.texture.width;
                float zoom=reduced?1:1+.035f*(1-Mathf.Exp(-elapsed*.19f));
                float w=Mathf.Min(1,ratio)/zoom,h=Mathf.Min(1,1/ratio)/zoom;
                landscape.uvRect=new Rect((1-w)*.6f,(1-h)*.5f,w,h);
            }
            ink.Draw(progress,reduced?0:elapsed);
        }
#if UNITY_EDITOR
        public void InspectPage(string path,float fraction){
            Begin(path);elapsed=3;progress=fraction;Present(fraction);
        }
#endif
    }

    // Draw in canvas units, without allocating particle objects or materials.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class JourneyInk : MaskableGraphic
    {
        public JourneyInk(){useLegacyMeshGeneration=false;}
        public override Texture mainTexture=>Texture2D.whiteTexture;
        public Color moteColor;
        float phase,travel;
        public void Draw(float progress,float time){
            travel=progress;phase=time;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            Color gold=Hex(0xEAC788),light=Hex(0xFFF4CF),mist=moteColor;
            Color shade=Hex(0x050A0D);
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color lo,Color hi){
                int n=vh.currentVertCount;
                vh.AddVert(a,lo,Vector2.zero);vh.AddVert(b,lo,Vector2.zero);
                vh.AddVert(c,hi,Vector2.zero);vh.AddVert(d,hi,Vector2.zero);
                vh.AddTriangle(n,n+2,n+1);vh.AddTriangle(n,n+3,n+2);
            }
            void Veil(float a,float b,float opacity,float end){
                var lo=shade;lo.a=opacity;var hi=shade;hi.a=end;
                Quad(new(r.xMin,a),new(r.xMax,a),new(r.xMax,b),new(r.xMin,b),lo,hi);
            }
            Veil(r.yMin,r.yMin+310,1,.83f);Veil(r.yMin+310,r.yMin+760,.83f,0);
            Veil(r.yMax-230,r.yMax,0,.45f);
            void Line(Vector2 a,Vector2 b,float width,Color color){
                var p=Vector2.Perpendicular(b-a).normalized*width*.5f;
                Quad(a-p,b-p,b+p,a+p,color,color);
            }
            void Jewel(Vector2 p,float size,Color color){
                Vector2 h=Vector2.right*size,v=Vector2.up*size*1.45f;
                Quad(p-h,p-v,p+h,p+v,color,color);
            }
            for(int j=0;j<52;j++){
                float t=Mathf.Repeat(j*.618f+phase*(.022f+j%5*.003f),1);
                var pos=new Vector2(r.xMin+r.width*Mathf.Repeat(j*.371f+.022f*Mathf.Sin(j+phase*.29f),1),r.yMin+345+t*(r.height-345));
                var spark=mist;spark.a=.8f*Mathf.Sin(t*Mathf.PI)*(.72f+.28f*Mathf.Sin(phase*1.6f+j));
                Jewel(pos,1+j%3,spark);spark.a*=.15f;Jewel(pos,4+j%6,spark);
            }
            Vector2 start=new(r.xMin+.065f*r.width,r.yMin+91),end=new(r.xMax-.065f*r.width,r.yMin+91);
            var head=Vector2.Lerp(start,end,travel);
            Line(start,end,2,Hex(0xA58F67,.5f));Line(start,head,3,gold);
            for(int j=0;j<=4;j++){
                var p=Vector2.Lerp(start,end,j*.25f);
                Jewel(p,6,shade);Jewel(p,4,j*.25f<=travel?light:Hex(0x967C59));
            }
            var halo=gold;halo.a=.18f;
            Jewel(head,14+2*Mathf.Sin(phase*3),halo);Jewel(head,8,gold);Jewel(head,4,light);
            // Broken seal and roots, above the progress readout.
            Vector2 center=end+new Vector2(-62,170);
            for(int sign=-1;sign<=1;sign+=2){
                Vector2 P(float x,float y)=>center+new Vector2(sign*x,y);
                for(int arc=0;arc<2;arc++){
                    float radius=arc==0?46:53;
                    Vector2 last=default;
                    for(int j=0;j<=36;j++){
                        float a=.22f+j*.075f+(arc==0?0:.08f*Mathf.Sin(phase));
                        Vector2 p=P(Mathf.Sin(a)*radius,Mathf.Cos(a)*radius);
                        if(j>0&&j!=18)Line(last,p,arc==0?2.4f:1.25f,gold);last=p;
                    }
                }
                Line(P(0,52),P(20,6),2,gold);Line(P(20,6),P(0,-31),2,gold);
                Line(P(0,-51),P(28,-9),2,gold);Line(P(28,-9),P(34,9),2,gold);
                Line(P(12,-32),P(28,-25),2,gold);Line(P(28,-25),P(42,-30),1,gold);
                Jewel(P(51,0),4,gold);
            }
            Jewel(center,9,mist);Jewel(center,4,light);
        }
    }
}
