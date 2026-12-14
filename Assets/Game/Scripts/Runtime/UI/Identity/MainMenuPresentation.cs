using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace Edrath.UI
{
    [DefaultExecutionOrder(950),DisallowMultipleComponent]
    public sealed class MainMenuPresentation : MonoBehaviour
    {
        Canvas canvas;RectTransform composition,title,eyebrow,subtitle,menu,quote,region,footer;
        UnityEngine.UI.Text sourceStatus;TextMeshProUGUI statusText,resumeHint,continueLabel,regionText;
        Button begin,resume,exit,settings;RectTransform[] buttonRects;int width,height,captionRegion=-1;bool ready;
        EdrathOptionsView preferences;EdrathMenuArrival arrival;CanvasGroup caption;MenuHeraldryGraphic heraldry;EdrathWordmarkGraphic wordmark;TextMeshProUGUI inputHint;string lastCaption;float hintAge;
        public CinematicBackdrop Cinematic {get;private set;}
        public bool Ready=>ready;
        public RectTransform MenuRect=>menu;
        public RectTransform BackgroundRect=>Cinematic.PictureRect;
        public bool PreferencesOpen=>preferences!=null;
        // Kept only for source compatibility with older diagnostic tools. These views
        // are deliberately no longer instantiated in the public menu.
        public EdrathContinueCard ContinueCard=>null;
        public EdrathMenuDepth Depth=>null;
        public bool ArrivalComplete=>arrival!=null&&arrival.Complete;
        public void Initialize(Button start,Button continued,Button quit,UnityEngine.UI.Text status,Edrath.Persistence.SaveLoadResult saved,RectTransform legacy)
        {
            if(ready)return;canvas=GetComponent<Canvas>();begin=start;resume=continued;exit=quit;sourceStatus=status;
            foreach(string n in new[]{"Background","Accent","WorldName","GameTitle"}){var old=transform.Find(n);if(old!=null)old.gameObject.SetActive(false);}
            sourceStatus.enabled=false;
            Cinematic=EdrathAmbientStage.Create(transform).Cinematic;
            var veil=EdrathUiTheme.Fill(transform,"LegibilityVeil").gameObject.AddComponent<MenuLegibilityVeil>();veil.raycastTarget=false;
            composition=EdrathUiTheme.Fill(transform,"IdentityComposition");EdrathBotanicalOrnament.Attach(composition,true);
            eyebrow=Box("Eyebrow");var e=EdrathUiTheme.Text(eyebrow,"Pillar","L I B E R T A D   B A J O   A M E N A Z A",15,EdrathUiTheme.Muted);e.characterSpacing=1;
            title=Box("EdrathTitle");var t=EdrathUiTheme.Text(title,"Title","EDRATH",108,EdrathUiTheme.Ivory,true);t.characterSpacing=6;t.enabled=false;wordmark=EdrathUiTheme.Fill(title,"CarvedWordmark").gameObject.AddComponent<EdrathWordmarkGraphic>();wordmark.raycastTarget=false;
            subtitle=Box("LastMandate");EdrathUiTheme.Text(subtitle,"Subtitle","E L   Ú L T I M O   M A N D A T O",22,EdrathUiTheme.Brass);
            var seal=EdrathUiTheme.Rect(subtitle,"SeveredRule",Vector2.zero,new Vector2(.72f,0),new Vector2(0,-18),new Vector2(0,-17));var rule=seal.gameObject.AddComponent<Image>();rule.color=EdrathUiTheme.Hex(0xB8A071,.55f);rule.raycastTarget=false;rule.color=EdrathUiTheme.Hex(0xB8A071,.12f);
            var ornament=EdrathUiTheme.Rect(subtitle,"TitleHeraldry",Vector2.zero,new Vector2(.72f,0),new Vector2(0,-49),new Vector2(0,-10));heraldry=ornament.gameObject.AddComponent<MenuHeraldryGraphic>();heraldry.raycastTarget=false;
            menu=Box("CampaignNavigation");Configure(begin,"I","Nueva partida");Configure(resume,"II","Continuar");Configure(exit,"IV","Salir del juego");
            continueLabel=resume.transform.Find("IdentityLabel").GetComponent<TextMeshProUGUI>();
            settings=PrototypeUiFactory.Button(EdrathUiTheme.Fill(menu,"Preferences"),"OpenPresentationSettings","",OpenPreferences);Configure(settings,"III","Opciones");
            buttonRects=new[]{(RectTransform)begin.transform,(RectTransform)resume.transform,(RectTransform)settings.transform,(RectTransform)exit.transform};
            WireNavigation();
            resumeHint=EdrathUiTheme.Text(Box("ResumeAvailability"),"Hint","",16,EdrathUiTheme.Muted);
            quote=Box("ThemeQuote");var q=EdrathUiTheme.Text(quote,"Quote","«Si no puedes decidir tu destino,\n¿puedes al menos decidir qué clase de persona\nserás al llegar a él?»",20,EdrathUiTheme.Muted,true);q.fontStyle=FontStyles.Italic;
            region=Box("RegionCaption");caption=region.gameObject.AddComponent<CanvasGroup>();regionText=EdrathUiTheme.Text(region,"Region","",24,EdrathUiTheme.Ivory,true);regionText.alignment=TextAlignmentOptions.Right;
            footer=Box("Footer");var f=EdrathUiTheme.Text(footer,"InputHint","↑ ↓  ELEGIR     ·     INTRO  CONFIRMAR",15,EdrathUiTheme.Muted);f.characterSpacing=.25f;inputHint=f;
            statusText=EdrathUiTheme.Text(Box("SaveStatus"),"Status","",18,EdrathUiTheme.Brass);
            ready=true;ApplyLayout(true);arrival=gameObject.AddComponent<EdrathMenuArrival>();
            foreach(var rect in new[]{eyebrow,title,subtitle})arrival.Add(rect,0);arrival.Add(menu,.13f);arrival.Add(resumeHint.rectTransform,.20f);arrival.Add(quote,.28f);arrival.Add(footer,.28f);arrival.Step(0,EdrathUiTheme.ReducedMotion,false);
        }
        RectTransform Box(string name)=>EdrathUiTheme.Fill(composition,name);
        void WireNavigation()
        {
            var buttons=new[]{begin,resume,settings,exit};
            for(int i=0;i<buttons.Length;i++)
            {
                Button Neighbor(int step){for(int n=1;n<=buttons.Length;n++){var b=buttons[(i+step*n+buttons.Length*n)%buttons.Length];if(b.IsInteractable())return b;}return buttons[i];}
                var nav=new Navigation{mode=Navigation.Mode.Explicit,selectOnUp=Neighbor(-1),selectOnDown=Neighbor(1)};buttons[i].navigation=nav;
            }
        }
        void Configure(Button b,string index,string label)
        {
            b.transform.SetParent(menu,false);EdrathUiTheme.StyleButton(b);var face=b.GetComponentInChildren<EdrathFrame>();face.RuleOnly=true;face.OrnateNavigation=true;
            foreach(var old in b.GetComponentsInChildren<UnityEngine.UI.Text>())old.enabled=false;
            var text=EdrathUiTheme.Text(b.transform,"IdentityLabel",label,32,EdrathUiTheme.Ivory,true);text.rectTransform.offsetMin=new Vector2(58,0);text.rectTransform.offsetMax=new Vector2(-12,0);
            var number=EdrathUiTheme.Text(b.transform,"Index",index,13,EdrathUiTheme.Brass);number.rectTransform.anchorMax=new Vector2(0,1);number.rectTransform.offsetMin=new Vector2(20,0);number.rectTransform.offsetMax=new Vector2(49,0);
        }
        static void Place(RectTransform r,Vector2 anchor,Vector2 low,Vector2 high){r.anchorMin=r.anchorMax=anchor;r.offsetMin=low;r.offsetMax=high;}
        public void ApplyLayout(bool force=false)
        {
            if(!ready||(!force&&width==Screen.width&&height==Screen.height))return;width=Screen.width;height=Screen.height;bool portrait=width<height;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;scaler.referenceResolution=portrait?new Vector2(1080,1600):new Vector2(1920,1080);
            float left=portrait?78:145;var anchor=new Vector2(0,1);
            Place(eyebrow,anchor,new Vector2(left,-150),new Vector2(left+740,-120));
            Place(title,anchor,new Vector2(left-6,-294),new Vector2(left+740,-154));
            Place(subtitle,anchor,new Vector2(left+2,-334),new Vector2(left+740,-294));
            Place(menu,anchor,new Vector2(left,portrait?-822:-730),new Vector2(left+(portrait?740:570),-410));
            for(int i=0;i<buttonRects.Length;i++){var r=buttonRects[i];r.anchorMin=new Vector2(0,1-(i+1)*.25f);r.anchorMax=new Vector2(1,1-i*.25f);r.offsetMin=new Vector2(0,4);r.offsetMax=new Vector2(0,-4);}
            Place(resumeHint.rectTransform,anchor,new Vector2(left+58,portrait?-875:-775),new Vector2(left+740,portrait?-835:-735));
            Place(quote,new Vector2(0,0),new Vector2(left,120),new Vector2(left+720,220));quote.gameObject.SetActive(!portrait);
            Place(region,new Vector2(1,0),new Vector2(portrait?-850:-700,portrait?200:110),new Vector2(-90,portrait?300:210));
            Place(footer,Vector2.zero,new Vector2(left,50),new Vector2(left+740,85));
            Place(statusText.rectTransform,anchor,new Vector2(left,portrait?-1000:-855),new Vector2(left+740,portrait?-900:-785));
            Canvas.ForceUpdateCanvases();if(arrival!=null)arrival.CaptureLayout();
        }
        public void OpenPreferences(){if(preferences!=null)return;preferences=EdrathOptionsView.Open(()=>{preferences=null;if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(settings.gameObject);});}
        public void ClosePreferences(){if(preferences!=null)preferences.Close();}
        void Update()
        {
            if(!ready)return;ApplyLayout();bool skip=Keyboard.current?.anyKey.wasPressedThisFrame==true||Mouse.current?.leftButton.wasPressedThisFrame==true||Gamepad.current?.buttonSouth.wasPressedThisFrame==true;
            string hint=EdrathMenuInputHints.Current;if(inputHint.text!=hint)inputHint.text=hint;
            arrival.Step(Time.unscaledDeltaTime,EdrathUiTheme.ReducedMotion,skip);statusText.text=sourceStatus!=null?sourceStatus.text:"";
            var events=UnityEngine.EventSystems.EventSystem.current;
            var picked=events==null?null:events.currentSelectedGameObject;
            string context=picked==settings.gameObject?"Ajustá el sonido, la imagen y los controles.":picked==exit.gameObject?"Cerrar Edrath.":picked==begin.gameObject?"Elegí la dificultad y creá tu personaje.":resume.interactable?"Retomá tu viaje.":"Tu viaje comienza aquí.";
            if(context!=lastCaption){lastCaption=context;resumeHint.text=context;hintAge=0;}
            hintAge=Mathf.Min(1,hintAge+Time.unscaledDeltaTime*4);
            resumeHint.alpha=EdrathUiTheme.ReducedMotion?1:Mathf.SmoothStep(.32f,1,hintAge);
            continueLabel.color=resume.interactable?EdrathUiTheme.Ivory:EdrathUiTheme.Hex(0x858189);
            if(Cinematic.Ready)
            {
                if(captionRegion!=Cinematic.Frame.Region){captionRegion=Cinematic.Frame.Region;var entry=Cinematic.Library.Regions[captionRegion];regionText.text=entry.Title.ToUpperInvariant()+"\n<size=17><color=#B6B0A8>"+entry.Subtitle.ToUpperInvariant()+"</color></size>";}
                wordmark.SetInfluence(Cinematic.Frame.Vision);
                caption.alpha=Cinematic.Frame.Caption*(1-Cinematic.Frame.Curtain);
                heraldry.SetFrame(Cinematic.Frame.Region,Cinematic.Frame.Vision,Cinematic.Library.Regions[Cinematic.Frame.Region].Atmosphere,EdrathUiTheme.ReducedMotion,(float)Cinematic.PlaybackSeconds);
            }
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MenuLegibilityVeil : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            for(int x=0;x<24;x++){float a=x/24f,b=(x+1)/24f;var ca=new Color(.015f,.014f,.020f,Mathf.Lerp(.76f,.035f,Mathf.SmoothStep(0,1,a/.67f)));var cb=ca;cb.a=Mathf.Lerp(.76f,.035f,Mathf.SmoothStep(0,1,b/.67f));int n=vh.currentVertCount;vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,a),r.yMin),ca,Vector2.zero);vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,b),r.yMin),cb,Vector2.zero);vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,b),r.yMax),cb,Vector2.zero);vh.AddVert(new Vector2(Mathf.Lerp(r.xMin,r.xMax,a),r.yMax),ca,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
        }
    }
    // Hand-drawn line work under the title; the four inlays echo the GDD's four
    // regions, without suggesting an unlocked destination or adding narrative canon.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MenuHeraldryGraphic : UnityEngine.UI.MaskableGraphic
    {
        int region=-1,tick;float vision,clock;bool reduced;Color atmosphere;
        public void SetFrame(int index,float influence,Color tint,bool reduce,float seconds)
        {
            bool changed=region!=index||Mathf.Abs(vision-influence)>.004f||reduced!=reduce;
            region=index;vision=influence;atmosphere=tint;reduced=reduce;clock=reduce?0:seconds;
            if(changed||!reduce&&++tick%3==0)SetVerticesDirty();
        }
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear();var r=GetPixelAdjustedRect();if(r.width<80||r.height<8)return;
            float s=Mathf.Min(1,r.height/40),y=r.center.y;
            var metal=Color.Lerp(EdrathUiTheme.Brass,EdrathUiTheme.Curse,vision*.45f);metal.a=.72f;
            var faint=metal;faint.a=.25f;
            var seal=new Vector2(r.xMin+23*s,y);float radius=13*s;
            for(int i=0;i<48;i++)
            {
                if(i%16<3)continue;
                float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;
                EdrathFrame.Line(vh,seal+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,seal+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,.7f*s,metal);
            }
            EdrathFrame.Line(vh,seal+new Vector2(-6,-7)*s,seal+new Vector2(2,8)*s,s,metal);
            EdrathFrame.Line(vh,seal+new Vector2(2,8)*s,seal+new Vector2(7,-3)*s,s,metal);
            EdrathFrame.Line(vh,seal+new Vector2(-3,-1)*s,seal+new Vector2(7,-3)*s,.7f*s,metal);
            float start=r.xMin+45*s,end=r.xMax-98*s;
            EdrathFrame.Line(vh,new Vector2(start,y),new Vector2(end,y),.65f*s,faint);
            for(int side=-1;side<=1;side+=2)
            {
                Vector2 previous=new Vector2(start,y);
                for(int j=1;j<=18;j++)
                {
                    float t=j/18f,x=Mathf.Lerp(start,end,t),bend=Mathf.Sin(t*Mathf.PI)*side*9*s;
                    var p=new Vector2(x,y+bend);EdrathFrame.Line(vh,previous,p,.6f*s,faint);
                    if(j%4==0)
                    {
                        var tip=p+new Vector2(9,side*6)*s;
                        EdrathFrame.Line(vh,p,tip,.8f*s,metal);
                        EdrathFrame.Line(vh,tip,p+new Vector2(4,side*1.5f)*s,.6f*s,metal);
                    }
                    previous=p;
                }
            }
            for(int j=0;j<4;j++)
            {
                var c=new Vector2(r.xMax-(76-j*20)*s,y);float d=(j==region?3.4f:2.2f)*s;
                var ink=metal;ink.a=j==region?.95f:.25f;
                EdrathFrame.Line(vh,c+Vector2.left*d,c+Vector2.up*d,.8f*s,ink);EdrathFrame.Line(vh,c+Vector2.up*d,c+Vector2.right*d,.8f*s,ink);
                EdrathFrame.Line(vh,c+Vector2.right*d,c+Vector2.down*d,.8f*s,ink);EdrathFrame.Line(vh,c+Vector2.down*d,c+Vector2.left*d,.8f*s,ink);
            }
            if(!reduced)
            {
                float t=Mathf.Repeat(clock*.045f,1);var p=new Vector2(Mathf.Lerp(start,end,t),y);
                var light=Color.Lerp(atmosphere,EdrathUiTheme.Ivory,.75f);light.a=Mathf.Sin(t*Mathf.PI)*.38f;
                EdrathFrame.Line(vh,p-Vector2.right*5*s,p+Vector2.right*5*s,.9f*s,light);
            }
        }
    }

}
