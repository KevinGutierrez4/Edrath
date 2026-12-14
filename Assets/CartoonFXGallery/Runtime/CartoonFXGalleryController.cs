using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Edrath.CartoonFXGallery
{
    public sealed class CartoonFXGalleryController : MonoBehaviour
    {
        public CartoonFXCatalogue catalogue;
        public Transform previews;
        public Camera previewCamera;
        public Camera adaptationCamera;
        public bool Paused { get; private set; }
        public GalleryEffectInstance Original { get; private set; }
        public GalleryEffectInstance Adapted { get; private set; }
        public int SelectedIndex { get; private set; }
        public bool Loop=true;
        public float Speed=1;
        public float Scale=1;
        public float Duration=1;
        public Color Tint=Color.white;
        public CartoonFXCatalogue.Entry Current => catalogue.entries[SelectedIndex];
        readonly List<int> visible=new List<int>();
        bool all, changing;
        string category="Todas";
        string weaponFilter="Todas",decisionFilter="Todas";
        bool hasSelection=true;
        public int VisibleCount=>visible.Count;
        Font font;
        RectTransform content;
        UnityEngine.UI.Text title, description, stats, rightLabel,decisionLabel;
        UnityEngine.UI.Button pauseButton;
        UnityEngine.UI.Slider scaleSlider,durationSlider,red,green,blue;
        RenderTexture previewTexture,adaptationTexture;
        static readonly Color Ink=new Color32(233,229,218,255),Muted=new Color32(168,181,184,255),Panel=new Color32(24,33,40,255),Gold=new Color32(207,174,111,255);
        void Start()
        {
            if(catalogue==null||catalogue.entries.Length==0){enabled=false;return;}
            BuildUI(); RebuildList();
        }
        public void Select(int index)
        {
            if(catalogue==null||index<0||index>=catalogue.entries.Length)return;
            SelectedIndex=index;Scale=1;Duration=Current.duration;Tint=Current.tint;
            hasSelection=true;
            Restart();
            if(title==null)return;
            changing=true;scaleSlider.value=Scale;durationSlider.value=Duration;red.value=Tint.r;green.value=Tint.g;blue.value=Tint.b;changing=false;
            title.text=Current.title;
            description.text=Current.sourcePath+"\n"+(Current.selected?Current.artisticReason+"\n"+Current.changes:Current.reason);
            decisionLabel.text=(Current.selected?Current.decision:"REFERENCIA")+(Current.adjustmentApplied?" · AJUSTE REALIZADO":"")+"  /  "+Current.weapon+"  /  PENDIENTE DE APROBACIÓN HUMANA";
            rightLabel.text=Current.decision=="DESCARTAR"?"DESCARTADO / REFERENCIA":Current.selected?"EDRATH / "+Current.decision:"ORIGINAL DE REFERENCIA";
        }
        public void Restart()
        {
            if(!hasSelection)return;
            Original?.Dispose();Adapted?.Dispose();
            Original=new GalleryEffectInstance(Current.original,previews,new Vector3(-2.45f,Current.previewHeight,0),1,29);
            Adapted=new GalleryEffectInstance(Current.adaptation!=null?Current.adaptation:Current.original,previews,new Vector3(2.45f,Current.previewHeight,0),Scale);
            if(Current.adaptation!=null&&Tint!=Current.tint) GalleryVisualAdaptation.Tint(Adapted.Root,Tint,1);
            UpdateStats();
        }
        public void SetPaused(bool value)
        {
            Paused=value;
            if(pauseButton!=null)pauseButton.GetComponentInChildren<UnityEngine.UI.Text>().text=value?"Reanudar":"Pausar";
        }
        public void Advance(float dt)
        {
            if(!hasSelection||Paused||dt<=0||Original==null)return;
            Original.Step(dt*Speed,3); Adapted.Step(dt*Speed,Duration);
            if(Loop&&Original.Time>Mathf.Max(3.5f,Duration+1.5f))Restart();
        }
        public void Seek(float time)
        {
            if(!hasSelection||Original==null)return;SetPaused(true);Original.Seek(time,3);Adapted.Seek(time,Duration);UpdateStats();
        }
        public void SetFilters(string weapon,string cat,string decision)
        {
            weaponFilter=string.IsNullOrEmpty(weapon)?"Todas":weapon;category=string.IsNullOrEmpty(cat)?"Todas":cat;decisionFilter=string.IsNullOrEmpty(decision)?"Todas":decision;RebuildList();
        }
        void UpdateStats()
        {
            if(stats!=null&&Original!=null)stats.text=$"{Original.Time:0.00} s   ·   PARTÍCULAS {Original.ParticleCount} / {Adapted.ParticleCount}   ·   ESCALA ×{Scale*Current.scale:0.00}   ·   EMISIÓN {Duration:0.00} s";
        }
        void Update()
        {
            Advance(Time.deltaTime);
            if(Time.frameCount%12==0&&hasSelection)UpdateStats();
        }
        void OnDestroy(){Original?.Dispose();Adapted?.Dispose();Release(previewCamera,previewTexture);Release(adaptationCamera,adaptationTexture);}
        void Release(Camera camera,RenderTexture rt){if(rt==null)return;if(camera!=null)camera.targetTexture=null;rt.Release();Destroy(rt);}
        static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=offsetMin;r.offsetMax=offsetMax;return r;
        }
        RectTransform Box(string name,Transform parent,float x,float y,float w,float h,Color color)
        {
            var r=Place(name,parent,x,y,w,h);
            var image=r.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=color;return r;
        }
        RectTransform Place(string name,Transform parent,float x,float y,float w,float h)
        {
            var r=Rect(name,parent,new Vector2(0,1),new Vector2(0,1),Vector2.zero,Vector2.zero);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        UnityEngine.UI.Text Text(string value,Transform parent,float x,float y,float w,float h,int size,Color color)
        {
            var r=Place("Label",parent,x,y,w,h);
            var t=r.gameObject.AddComponent<UnityEngine.UI.Text>();t.font=font;t.text=value;t.fontSize=size;t.color=color;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
        }
        UnityEngine.UI.Button Button(string label,Transform parent,float x,float y,float w,float h,Action click)
        {
            var r=Box(label,parent,x,y,w,h,new Color32(42,56,64,255));var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=r.GetComponent<UnityEngine.UI.Image>();b.onClick.AddListener(()=>click());
            var t=Text(label,r,12,7,w-24,h-10,20,Ink);t.alignment=TextAnchor.MiddleLeft;return b;
        }
        UnityEngine.UI.Slider Slider(string name,Transform parent,float x,float y,float width,float low,float high,float value,Action<float> action)
        {
            Text(name,parent,x,y,width,27,18,Muted);
            var r=Box(name,parent,x,y+32,width,18,new Color32(44,59,65,255));var s=r.gameObject.AddComponent<UnityEngine.UI.Slider>();s.minValue=low;s.maxValue=high;
            var fill=Rect("Fill",r,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);fill.gameObject.AddComponent<UnityEngine.UI.Image>().color=Gold;s.fillRect=fill;
            var handle=Box("Handle",r,0,0,16,24,Ink);s.handleRect=handle;s.targetGraphic=handle.GetComponent<UnityEngine.UI.Image>();s.value=value;s.onValueChanged.AddListener(v=>{if(!changing)action(v);});return s;
        }
        void BuildUI()
        {
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(EventSystem.current==null)
            {
                var input=new GameObject("Gallery input",typeof(EventSystem),typeof(InputSystemUIInputModule));input.transform.SetParent(transform,false);
            }
            var canvas=new GameObject("Gallery interface",typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
            canvas.transform.SetParent(transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            var frame=Rect("Design frame",canvas.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-960,-540),new Vector2(960,540));
            Box("Backdrop",frame,0,0,1920,1080,new Color32(14,20,26,255));
            Box("Header",frame,0,0,1920,120,Panel);Text("EDRATH",frame,32,17,290,44,34,Gold);Text("ARCHIVO DE EFECTOS  /  REVISIÓN ARTÍSTICA",frame,370,18,1400,43,30,Ink);
            Text("FASE 4 · SELECCIÓN VISUAL",frame,33,68,320,34,18,Muted);Text("CARTOON FX REMASTER FREE R 1.5.1   ·   CANDIDATOS SIN APROBACIÓN ARTÍSTICA",frame,372,69,1500,33,18,Muted);
            Box("Library",frame,0,120,350,960,Panel);
            Button("Selección / catálogo completo",frame,18,135,314,44,()=>{all=!all;RebuildList();});
            var cats=new List<string>{"Todas"};foreach(var e in catalogue.entries)if(!cats.Contains(e.category))cats.Add(e.category);
            // Category buttons cycle without a popup covering either preview.
            var categoryButton=Button("Categoría: Todas",frame,18,190,314,44,()=>{});
            int ci=0;categoryButton.onClick.AddListener(()=>{ci=(ci+1)%cats.Count;category=cats[ci];categoryButton.GetComponentInChildren<UnityEngine.UI.Text>().text="Categoría: "+category;RebuildList();});
            string[] weapons={"Todas","Hacha","Estoque","Bastón","Arco","Defensa","Estados","Enemigos","Custodio","Compartido","Referencia"};int wi=0;
            var weaponButton=Button("Arma / uso: Todas",frame,18,245,314,44,()=>{});weaponButton.onClick.AddListener(()=>{wi=(wi+1)%weapons.Length;weaponFilter=weapons[wi];weaponButton.GetComponentInChildren<UnityEngine.UI.Text>().text="Arma / uso: "+weaponFilter;RebuildList();});
            string[] decisions={"Todas","CONSERVAR","AJUSTAR","DESCARTAR","REFERENCIA"};int di=0;
            var decisionButton=Button("Decisión: Todas",frame,18,300,314,44,()=>{});decisionButton.onClick.AddListener(()=>{di=(di+1)%decisions.Length;decisionFilter=decisions[di];decisionButton.GetComponentInChildren<UnityEngine.UI.Text>().text="Decisión: "+decisionFilter;RebuildList();});
            var viewport=Box("Viewport",frame,18,355,314,700,Color.clear);viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var scroll=viewport.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();scroll.horizontal=false;scroll.viewport=viewport;scroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;
            content=Rect("Entries",viewport,Vector2.up,Vector2.one,Vector2.zero,Vector2.zero);content.pivot=new Vector2(.5f,1);scroll.content=content;
            title=Text("",frame,386,135,1480,46,32,Ink);decisionLabel=Text("",frame,388,189,1470,28,20,Gold);description=Text("",frame,388,222,1470,89,18,Muted);
            var preview=Place("Original view",frame,370,357,752,425).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            previewTexture=new RenderTexture(768,512,24){name="Gallery original target"};previewTexture.Create();preview.texture=previewTexture;preview.raycastTarget=false;
            previewCamera.rect=new Rect(0,0,1,1);previewCamera.targetTexture=previewTexture;
            var adaptedView=Place("Adapted view",frame,1144,357,752,425).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            adaptationTexture=new RenderTexture(768,512,24){name="Gallery adapted target"};adaptationTexture.Create();adaptedView.texture=adaptationTexture;adaptedView.raycastTarget=false;adaptationCamera.targetTexture=adaptationTexture;
            Text("ORIGINAL / BANCO NEUTRO",frame,480,317,560,35,23,Muted);rightLabel=Text("EDRATH / CANDIDATO",frame,1240,317,590,35,23,Gold);
            Box("Controls",frame,350,840,1570,240,Panel);
            pauseButton=Button("Pausar",frame,384,861,160,43,()=>SetPaused(!Paused));Button("Reiniciar",frame,554,861,160,43,Restart);
            var loop=Button("Bucle: sí",frame,724,861,170,43,()=>{});loop.onClick.AddListener(()=>{Loop=!Loop;loop.GetComponentInChildren<UnityEngine.UI.Text>().text="Bucle: "+(Loop?"sí":"no");});
            Button("Anterior",frame,904,861,155,43,()=>MoveSelection(-1));Button("Siguiente",frame,1069,861,155,43,()=>MoveSelection(1));
            foreach(float t in new[]{.08f,.2f,.45f,.85f,1.4f}){float time=t;int at=Array.IndexOf(new[]{.08f,.2f,.45f,.85f,1.4f},t);Button(t.ToString("0.00")+" s",frame,1240+at*125,861,116,43,()=>Seek(time));}
            stats=Text("",frame,386,794,1460,30,18,Muted);
            scaleSlider=Slider("Escala de adaptación",frame,388,928,240,.1f,2,1,v=>{Scale=v;Restart();});
            durationSlider=Slider("Ventana de emisión (s)",frame,674,928,240,.15f,3,1,v=>{Duration=v;Restart();});
            red=Slider("Rojo",frame,960,928,230,0,1,1,v=>{Tint.r=v;Restart();});green=Slider("Verde",frame,1230,928,230,0,1,1,v=>{Tint.g=v;Restart();});blue=Slider("Azul",frame,1500,928,230,0,1,1,v=>{Tint.b=v;Restart();});
            Text("Solo vista previa. Sin daño, encuentros, sacudidas de cámara ni luces animadas. Cambios temporales; no alteran los prefabs.",frame,389,1027,1490,32,18,Muted);
            foreach(var t in canvas.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
        }
        void RebuildList()
        {
            foreach(Transform c in content)Destroy(c.gameObject);visible.Clear();
            for(int i=0;i<catalogue.entries.Length;i++)
            {
                var e=catalogue.entries[i];if((!all&&!e.selected)||(category!="Todas"&&e.category!=category)||(weaponFilter!="Todas"&&e.weapon!=weaponFilter)||(decisionFilter!="Todas"&&e.decision!=decisionFilter))continue;
                int index=i;int row=visible.Count;visible.Add(i);var button=Button(e.title+"\n"+(e.selected?e.decision:"REFERENCIA"),content,0,row*69,304,62,()=>Select(index));
                button.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=17;
            }
            content.sizeDelta=new Vector2(0,visible.Count*69);content.anchoredPosition=Vector2.zero;
            if(visible.Count==0)
            {
                hasSelection=false;if(Original!=null)Original.Root.SetActive(false);if(Adapted!=null)Adapted.Root.SetActive(false);
                if(title!=null){title.text="Sin coincidencias";description.text="Cambia los filtros para elegir un efecto.";decisionLabel.text="";}return;
            }
            if(!hasSelection||Original==null||!visible.Contains(SelectedIndex))Select(visible[0]);
        }
        void MoveSelection(int delta)
        {
            if(visible.Count==0)return;int at=visible.IndexOf(SelectedIndex);Select(visible[(at+delta+visible.Count)%visible.Count]);
        }
    }
}
