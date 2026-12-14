using System;
using System.Collections.Generic;
using Edrath.Exploration;
using Edrath.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace Edrath.Atlas
{
    public sealed partial class AtlasPanel:MonoBehaviour
    {
        public AtlasWorldRig Rig{get;private set;}public bool Opened{get;private set;}public string SelectedSite{get;private set;}
        public AtlasSceneBinding Binding{get;private set;}public Canvas Canvas{get;private set;}
        public RawImage Map{get;private set;}public RectTransform Detail{get;private set;}public Text Description{get;private set;}
        public event Action Closed;AtlasCatalogue catalogue;ExplorationSession session;RectTransform mapArea,toolbar,footer,descriptionContent,descriptionViewport;ScrollRect descriptionScroll;Text heading,subheading,status;GameObject previousSelection;bool previousNavigation,closing;int layoutWidth,layoutHeight;
        readonly List<Marker> markers=new List<Marker>();readonly List<Button> links=new List<Button>();InputActionMap controls;InputAction pan,zoom,close,centre;int captureWidth,captureHeight;AtlasExplorationOverlay explorationOverlay;Text scaleReadout;Font titleFont;
        public void SetCaptureDimensions(int width,int height){captureWidth=width;captureHeight=height;Layout();}
        int DisplayWidth=>captureWidth>0?captureWidth:Screen.width;int DisplayHeight=>captureHeight>0?captureHeight:Screen.height;
        sealed class Marker{public RectTransform rect,leader;public AtlasSite site;public int region,quest=-1;public AtlasSymbol icon;public Text label;}
        int selectedQuest=-1;
        static readonly Color Gold=AtlasRelief.Hex("d8bb7d"),Paper=AtlasRelief.Hex("e6debf"),Muted=AtlasRelief.Hex("9daaa2"),Cyan=AtlasRelief.Hex("8dd7df");
        public static AtlasPanel Create(AtlasSceneBinding owner,ExplorationSession knowledge)
        {
            var canvas=PrototypeUiFactory.Overlay("WorldAtlas",190);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvas.gameObject,owner.gameObject.scene);var panel=canvas.gameObject.AddComponent<AtlasPanel>();panel.Canvas=canvas;panel.Binding=owner;panel.catalogue=AtlasCatalogue.Load();panel.session=knowledge;panel.Build();canvas.gameObject.SetActive(false);return panel;
        }
        static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 lo,Vector2 hi)=>PrototypeUiFactory.Rect(name,parent,min,max,lo,hi);
        static RectTransform Block(string name,Transform parent,Vector2 min,Vector2 max,Vector2 lo,Vector2 hi,Color color)
        {var r=Rect(name,parent,min,max,lo,hi);r.gameObject.AddComponent<Image>().color=color;return r;}
        static Text Label(Transform parent,string name,string text,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {var t=PrototypeUiFactory.Label(parent,name,text,size);t.color=color;t.alignment=align;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;}
        Button Button(Transform parent,string name,string text,UnityEngine.Events.UnityAction click)
        {var b=PrototypeUiFactory.Button(parent,name,text,click);b.GetComponent<Image>().color=AtlasRelief.Hex("273b3d");var colors=b.colors;colors.highlightedColor=new Color(1.32f,1.25f,1.13f);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(.9f,.88f,.8f);b.colors=colors;var t=b.GetComponentInChildren<Text>();t.fontSize=17;t.color=Paper;links.Add(b);return b;}
        void Build()
        {
            Canvas.GetComponent<CanvasScaler>().referenceResolution=new Vector2(1100,780);
            var background=gameObject.AddComponent<Image>();background.color=AtlasRelief.Hex("101c22");
            Block("FrameOuter",transform,Vector2.zero,Vector2.one,new Vector2(10,10),new Vector2(-10,-10),Gold).GetComponent<Image>().raycastTarget=false;
            Block("FrameInner",transform,Vector2.zero,Vector2.one,new Vector2(13,13),new Vector2(-13,-13),AtlasRelief.Hex("101c22")).GetComponent<Image>().raycastTarget=false;
            var header=Block("AtlasHeader",transform,new Vector2(0,1),Vector2.one,new Vector2(24,-91),new Vector2(-24,-24),AtlasRelief.Hex("3c3830"));
            var scroll=Rect("Parchment",header,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero).gameObject.AddComponent<AtlasParchment>();scroll.raycastTarget=false;
            heading=Label(Rect("Title",header,Vector2.zero,Vector2.one,new Vector2(22,27),new Vector2(-145,-4)),"Text","EDRATH · ATLAS DEL MUNDO",27,Paper);
            foreach(var installed in Font.GetOSInstalledFontNames())if(installed=="Georgia"){titleFont=Font.CreateDynamicFontFromOSFont(installed,27);break;}if(titleFont!=null)heading.font=titleFont;heading.color=AtlasRelief.Hex("292721");
            subheading=Label(Rect("Subtitle",header,Vector2.zero,Vector2.one,new Vector2(22,2),new Vector2(-145,-39)),"Text","Cuatro continentes · lugares y rutas",16,AtlasRelief.Hex("4b4432"));
            if(Binding.CanUseWaypoints){
                heading.rectTransform.offsetMax=new Vector2(-342,-4);subheading.rectTransform.offsetMax=new Vector2(-342,-39);
                Button(Rect("Way",header,new Vector2(1,0),Vector2.one,new Vector2(-335,10),new Vector2(-144,-10)),"TravelMap","Viajar · T / R3",()=>Binding.OpenWaypoints());
            }
            Button(Rect("Close",header,new Vector2(1,0),Vector2.one,new Vector2(-135,10),new Vector2(-10,-10)),"CloseAtlas","Cerrar · Esc",Close);
            toolbar=Rect("RegionTabs",transform,new Vector2(0,1),Vector2.one,new Vector2(24,-142),new Vector2(-24,-101));
            string[] titles={"Mundo","Veldrath","Nivoria","Xal’Kora","Ignaroth"};for(int i=0;i<5;i++){int index=i-1;Button(Rect("Tab"+i,toolbar,new Vector2(i*.2f,0),new Vector2((i+1)*.2f,1),new Vector2(2,0),new Vector2(-2,0)),"Region"+index,titles[i],()=>ShowRegion(index));}
            mapArea=Block("MapArea",transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,AtlasRelief.Hex("1d323a"));mapArea.gameObject.AddComponent<RectMask2D>();
            var image=Rect("InteractiveRelief",mapArea,Vector2.zero,Vector2.one,new Vector2(2,2),new Vector2(-2,-2));Map=image.gameObject.AddComponent<RawImage>();Map.raycastTarget=true;image.gameObject.AddComponent<AtlasViewport>().Owner=this;
            explorationOverlay=Rect("ExplorationCells",image,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero).gameObject.AddComponent<AtlasExplorationOverlay>();explorationOverlay.Owner=this;explorationOverlay.Knowledge=session;explorationOverlay.raycastTarget=false;
            var ornament=Rect("MapEngraving",mapArea,Vector2.zero,Vector2.one,new Vector2(5,5),new Vector2(-5,-5)).gameObject.AddComponent<AtlasOrnament>();ornament.raycastTarget=false;
            Label(Rect("North",mapArea,new Vector2(1,1),new Vector2(1,1),new Vector2(-64,-62),new Vector2(-12,-10)),"Compass","N\n↑",20,Gold,TextAnchor.MiddleCenter);
            scaleReadout=Label(Rect("RelativeScale",mapArea,Vector2.zero,Vector2.zero,new Vector2(14,8),new Vector2(300,33)),"Text","Escala relativa",13,Gold);
            Button(Rect("LegendEntry",mapArea,new Vector2(0,1),new Vector2(0,1),new Vector2(14,-48),new Vector2(144,-14)),"ShowLegend","Leyenda",ShowLegend);
            Detail=Block("LocationDetails",transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,AtlasRelief.Hex("1d292b"));
            descriptionViewport=Block("DescriptionViewport",Detail,new Vector2(0,.34f),Vector2.one,new Vector2(18,8),new Vector2(-18,-12),Color.clear);descriptionViewport.gameObject.AddComponent<RectMask2D>();
            descriptionContent=Rect("DescriptionContent",descriptionViewport,new Vector2(0,1),Vector2.one,new Vector2(0,-500),Vector2.zero);descriptionContent.pivot=new Vector2(.5f,1);
            Description=Label(descriptionContent,"Text","",18,Paper,TextAnchor.UpperLeft);descriptionScroll=descriptionViewport.gameObject.AddComponent<ScrollRect>();descriptionScroll.viewport=descriptionViewport;descriptionScroll.content=descriptionContent;descriptionScroll.horizontal=false;descriptionScroll.movementType=ScrollRect.MovementType.Clamped;descriptionScroll.scrollSensitivity=25;
            for(int j=0;j<4;j++){int n=j;Button(Rect("DungeonLink"+j,Detail,new Vector2(0,.25f-j*.078f),new Vector2(1,.32f-j*.078f),new Vector2(10,0),new Vector2(-10,-1)),"SelectDungeon"+j,"D"+(j+1),()=>{int i=Mathf.Max(0,Rig.RegionIndex);Select(catalogue.regions[i].sites[n].id);});}
            footer=Rect("AtlasFooter",transform,Vector2.zero,Vector2.right,new Vector2(24,22),new Vector2(-24,127));
            var buttons=Rect("MapActions",footer,new Vector2(0,.52f),Vector2.one,Vector2.zero,Vector2.zero);string[] actions={"+ Acercar","− Alejar","Restablecer","Mi ubicación"};
            for(int i=0;i<4;i++){int n=i;Button(Rect("Action"+i,buttons,new Vector2(i*.25f,0),new Vector2((i+1)*.25f,1),new Vector2(2,0),new Vector2(-2,0)),"AtlasAction"+i,actions[i],()=>{if(fieldOpen){FieldAction(n);return;}if(n==0)Rig.ZoomAt(.8f,Vector2.one*.5f);if(n==1)Rig.ZoomAt(1.25f,Vector2.one*.5f);if(n==2)ShowRegion(Rig.RegionIndex);if(n==3)CentrePlayer();});}
            status=Label(Rect("Legend",footer,Vector2.zero,new Vector2(1,.47f),Vector2.zero,Vector2.zero),"Text","",14,Muted);
            var rigObject=new GameObject("AtlasReliefRig");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(rigObject,gameObject.scene);Rig=rigObject.AddComponent<AtlasWorldRig>();Rig.Build(catalogue);Map.texture=Rig.Target;
            for(int i=0;i<4;i++){
                int ri=i;var title=Rect("RegionLabel_"+i,image,Vector2.zero,Vector2.zero,Vector2.zero,new Vector2(190,40));var tab=Button(title,"ViewRegion_"+i,catalogue.regions[i].name,()=>ShowRegion(ri));tab.GetComponent<Image>().color=AtlasRelief.Hex("baa77e");var label=tab.GetComponentInChildren<Text>();label.color=AtlasRelief.Hex("232822");label.fontSize=22;label.fontStyle=FontStyle.Bold;markers.Add(new Marker{rect=title,region=i});
                foreach(var site in catalogue.regions[i].sites){
                    float markerSize=site.kind==AtlasSiteKind.City?18:24;var rect=Rect(site.id,image,Vector2.zero,Vector2.zero,Vector2.zero,new Vector2(markerSize,markerSize));var icon=rect.gameObject.AddComponent<AtlasSymbol>();icon.Kind=site.principal?6:(int)site.kind;var b=rect.gameObject.AddComponent<Button>();b.targetGraphic=icon;string id=site.id;b.onClick.AddListener(()=>Select(id));
                    var caption=Label(Rect("Caption",rect,Vector2.zero,Vector2.right,new Vector2(-38,-24),new Vector2(38,-3)),"Text",site.kind==AtlasSiteKind.Dungeon?"D"+(Array.IndexOf(catalogue.regions[i].sites,site)+1):site.kind==AtlasSiteKind.City?site.name:"",13,Paper,TextAnchor.MiddleCenter);
                    var outline=caption.gameObject.AddComponent<Outline>();outline.effectColor=new Color(0,0,0,.9f);outline.effectDistance=new Vector2(1,1);
                    markers.Add(new Marker{rect=rect,site=site,region=i,icon=icon,label=caption});
                }
            }
            for(int q=0;q<4;q++)
            {
                int index=q;var leader=Rect("ApothecaryLeader"+q,image,Vector2.zero,Vector2.zero,Vector2.zero,new Vector2(42,1));leader.pivot=new Vector2(0,.5f);var line=leader.gameObject.AddComponent<Image>();line.color=Gold;line.raycastTarget=false;
                var rect=Rect("ApothecaryMarker"+q,image,Vector2.zero,Vector2.zero,Vector2.zero,new Vector2(26,26));var icon=rect.gameObject.AddComponent<AtlasSymbol>();icon.Kind=q==0?4:3;icon.color=Gold;
                var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=icon;button.onClick.AddListener(()=>SelectApothecary(index));
                var caption=Label(Rect("Caption",rect,Vector2.zero,Vector2.right,new Vector2(-42,-25),new Vector2(42,-3)),"Text",q==0?"Boticario":"Ingrediente D"+q,13,Paper,TextAnchor.MiddleCenter);var outline=caption.gameObject.AddComponent<Outline>();outline.effectColor=Color.black;outline.effectDistance=Vector2.one;
                markers.Add(new Marker{rect=rect,leader=leader,region=0,icon=icon,label=caption,quest=q});
            }
            var player=Rect("PhysicalPlayer",image,Vector2.zero,Vector2.zero,Vector2.zero,new Vector2(26,26));var symbol=player.gameObject.AddComponent<AtlasSymbol>();symbol.Kind=5;symbol.color=Cyan;symbol.raycastTarget=false;markers.Add(new Marker{rect=player,region=0,icon=symbol});
            controls=new InputActionMap("AtlasUI");pan=controls.AddAction("Pan",InputActionType.Value);pan.AddBinding("<Gamepad>/rightStick");pan.AddCompositeBinding("2DVector").With("Up","<Keyboard>/upArrow").With("Down","<Keyboard>/downArrow").With("Left","<Keyboard>/leftArrow").With("Right","<Keyboard>/rightArrow");
            zoom=controls.AddAction("Zoom",InputActionType.Value);zoom.AddCompositeBinding("1DAxis").With("Negative","<Keyboard>/minus").With("Positive","<Keyboard>/equals");zoom.AddCompositeBinding("1DAxis").With("Negative","<Gamepad>/leftTrigger").With("Positive","<Gamepad>/rightTrigger");
            close=controls.AddAction("Close",InputActionType.Button,"<Keyboard>/escape");close.AddBinding("<Gamepad>/buttonEast");
            centre=controls.AddAction("Centre",InputActionType.Button,"<Keyboard>/c");
            BuildPresentation();
            session.Changed+=RefreshDetails;
        }
        public void Open()
        {
            if(Opened)return;Opened=true;previousSelection=EventSystem.current?.currentSelectedGameObject;previousNavigation=EventSystem.current!=null&&EventSystem.current.sendNavigationEvents;gameObject.SetActive(true);controls.Enable();if(EventSystem.current!=null){EventSystem.current.sendNavigationEvents=Binding.FieldZone<0;EventSystem.current.SetSelectedGameObject(Binding.FieldZone<0?links[0].gameObject:null);}bool local=Binding.FieldZone>=0;toolbar.gameObject.SetActive(false);Layout();if(local)ShowField(true);else ShowRegion(Binding.PlayerRegionIndex);
        }
        public void Close()
        {
            if(!Opened||closing)return;closing=true;ShowField(false);Opened=false;controls.Disable();gameObject.SetActive(false);if(EventSystem.current!=null){EventSystem.current.sendNavigationEvents=previousNavigation;EventSystem.current.SetSelectedGameObject(previousSelection);}Closed?.Invoke();closing=false;
        }
        public void ShowRegion(int index)
        {if(fieldOpen)ShowField(false);if(index< -1||index>3)throw new ArgumentOutOfRangeException(nameof(index));Rig.Frame(index);SelectedSite=null;selectedQuest=-1;RefreshDetails();}
        public void Select(string id)
        {if(fieldOpen)ShowField(false);var site=catalogue.Site(id);if(site==null)return;int i=catalogue.Index(site.regionId);if(Rig.RegionIndex!=i)Rig.Frame(i);SelectedSite=id;selectedQuest=-1;RefreshDetails();}
        public void SelectApothecary(int index)
        {if(!Binding.ApothecaryMarker(index,out _,out _,out _))return;if(Rig.RegionIndex!=0)Rig.Frame(0);SelectedSite=null;selectedQuest=index;RefreshDetails();}
        public void ShowLegend()
        {
            Description.text="LEYENDA DEL ATLAS\n\nCastillo: mazmorra de progresión (D1–D3).\nCorona: mazmorra principal (D4); requiere las otras tres.\nCasas: ciudad o asentamiento.\nFuego: descanso.\nDiamante: recurso.\nSeñal azul: tu ubicación activa.\n\nDorado: lugar descubierto.\nGris: sin visita registrada.\nRojizo: requisito de acceso pendiente.\nCuadrícula tenue: zona todavía sin explorar.\n\nLíneas: caminos cartográficos; la zona del bosque disponible conserva sus rutas reales.\nLa escala es relativa: no se ha definido una equivalencia continental en kilómetros.";
            ReflowDescription();
        }
        void ReflowDescription(){UnityEngine.Canvas.ForceUpdateCanvases();descriptionContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Max(descriptionViewport.rect.height,EdrathPanelGlyphs.PreferredHeight(Description,descriptionViewport.rect.width)+12));descriptionScroll.verticalNormalizedPosition=1;}
        public void CentrePlayer()
        {if(!Binding.HasMapLocation)return;int region=Binding.PlayerRegionIndex;ShowRegion(region);var p=AtlasRelief.Point(catalogue.regions[region],region,Binding.PlayerUV);Rig.Pan(new Vector2(p.x,p.z)-Rig.Centre);Rig.ZoomAt(.45f,Vector2.one*.5f);}
        public void RefreshDetails()
        {
            if(fieldOpen)return;
            int index=Rig.RegionIndex;var r=index<0?null:catalogue.regions[index];heading.text=index<0?"EDRATH · ATLAS DEL MUNDO":r.name.ToUpperInvariant()+" · "+r.biome;
            subheading.text=r==null?"Cuatro continentes · lugares y rutas":$"Nivel {r.minimumLevel}–{r.maximumLevel} · {(session.Available(r.id)?"Acceso habilitado":"Acceso bloqueado")}";
            string text="MAPA GENERAL\n\nVeldrath → Nivoria → Xal’Kora → Ignaroth\n\n16 mazmorras canónicas. Cada guardián principal requiere las tres mazmorras previas de su región. El núcleo regional habilita el continente siguiente.\n\nSelecciona un continente para consultar su relieve y sus lugares.";
            if(r!=null){bool available=session.Available(r.id);text=r.name+"\n"+r.biome+$" · nivel {r.minimumLevel}–{r.maximumLevel}\n\n"+(available?"Acceso regional habilitado.":"Requiere el núcleo de la región anterior.")+"\n"+(session.Visited(r.id)?"Visitada físicamente.":"Sin visita física registrada.")+"\n\nGuardián: "+r.boss+"\n"+r.coreName+"\n\nCuatro mazmorras y dos asentamientos. Consulta los símbolos para conocer sus requisitos.";
                if(SelectedSite!=null){var site=catalogue.Site(SelectedSite);text=site.name+"\n"+(site.kind==AtlasSiteKind.Dungeon?(site.principal?"Mazmorra principal":"Mazmorra de progresión"):site.kind==AtlasSiteKind.City?"Asentamiento":"Lugar del bosque")+"\n\n"+(session.Discovered(site.id)?"Descubierto por proximidad real.":"Sin visita física registrada.")+"\n"+(available?"Región habilitada.":"Región bloqueada.")+"\n\n"+(site.kind==AtlasSiteKind.Dungeon?(session.Completed(site.id)?"Completada por progreso verificado.":(Binding.ConnectedDungeon(site.id)?"Sin completar.\nEntrada accesible al explorar esta región.":"Sin completar.\nLa ruta a este lugar todavía no está disponible.")):site.kind==AtlasSiteKind.City?"Asentamiento sin visitar. Su ubicación puede consultarse en el atlas.":"Este lugar se encuentra en la zona del bosque disponible para explorar.");}
            }
            if(r!=null&&r.id=="veldrath"&&SelectedSite==null&&Binding.ApothecaryMarker(0,out _,out _,out _))text+="\n\nEncargo del boticario: selecciona la cruz dorada. Los diamantes del encargo aparecen al aceptar y se retiran al reunir cada ingrediente.";
            if(selectedQuest>=0&&Binding.ApothecaryMarker(selectedQuest,out _,out _,out string questText))text=questText;
            if(SelectedSite!=null&&!session.SiteAvailable(SelectedSite))text+="\n\n"+(session.Available(catalogue.Site(SelectedSite).regionId)?"Acceso al lugar bloqueado: completa las tres mazmorras de progresión.":"Acceso al lugar bloqueado por el núcleo regional anterior.");Description.text=text;
            for(int i=0;i<4;i++){var b=Detail.Find("DungeonLink"+i).GetComponentInChildren<Button>(true);b.gameObject.SetActive(r!=null);if(r!=null)b.GetComponentInChildren<Text>(true).text="D"+(i+1)+" · "+(i==3?"Principal":"Progresión");}
            ReflowDescription();
            status.text=(Binding.HasMapLocation?"Ubicación: "+Binding.PlayerLocationLabel+" · ":"Sin ubicación activa · ")+session.DiscoveredCount+" lugares descubiertos\nD: mazmorra   |   Ciudad: asentamiento   |   Dorado: descubierto   |   Gris: sin visita\nArrastrar / flechas / stick der.: mover · Rueda / gatillos: zoom · C: ubicación";
            RefreshPresentation();
        }
        void Layout()
        {
            layoutWidth=DisplayWidth;layoutHeight=DisplayHeight;bool portrait=layoutHeight>layoutWidth;
            mapArea.anchorMin=portrait?new Vector2(0,.38f):Vector2.zero;mapArea.anchorMax=portrait?Vector2.one:new Vector2(.72f,1);mapArea.offsetMin=new Vector2(24,portrait?8:139);mapArea.offsetMax=new Vector2(portrait?-24:-8,-102);
            Detail.anchorMin=portrait?Vector2.zero:new Vector2(.72f,0);Detail.anchorMax=portrait?new Vector2(1,.38f):Vector2.one;Detail.offsetMin=new Vector2(portrait?24:6,139);Detail.offsetMax=new Vector2(-24,portrait?-4:-102);
            if(!fieldOpen)RefreshPresentation();
            Description.fontSize=portrait?18:17;UnityEngine.Canvas.ForceUpdateCanvases();int w=Mathf.RoundToInt(Map.rectTransform.rect.width*Canvas.scaleFactor),h=Mathf.RoundToInt(Map.rectTransform.rect.height*Canvas.scaleFactor);Rig.SetSize(w,h);Map.texture=Rig.Target;
        }
        void Update()
        {
            if(!Opened)return;if(DisplayWidth!=layoutWidth||DisplayHeight!=layoutHeight)Layout();
            if(close.WasPressedThisFrame()){Close();return;}if(FieldInput())return;if(centre.WasPressedThisFrame())CentrePlayer();
            var move=pan.ReadValue<Vector2>();if(move.sqrMagnitude>.04f)Rig.Pan(move*Rig.Zoom*Time.unscaledDeltaTime*1.25f);float z=zoom.ReadValue<float>();if(Mathf.Abs(z)>.05f)Rig.ZoomAt(Mathf.Exp(-z*Time.unscaledDeltaTime),Vector2.one*.5f);
        }
        void LateUpdate()
        {
            if(!Opened||fieldOpen)return;var size=Map.rectTransform.rect.size;
            foreach(var m in markers){Vector2 uv;bool visible;bool player=m.quest<0&&m.site==null&&m.icon!=null;
                if(m.quest>=0){visible=Binding.ApothecaryMarker(m.quest,out uv,out string caption,out _,false);visible&=Rig.RegionIndex==0;m.label.text=caption;m.icon.color=selectedQuest==m.quest?Cyan:Gold;}
                else if(player){uv=Binding.PlayerUV;visible=Binding.HasMapLocation&&(Rig.RegionIndex<0||Rig.RegionIndex==Binding.PlayerRegionIndex);}
                else if(m.site==null){uv=new Vector2(.5f,.98f);visible=Rig.RegionIndex<0;}
                else{uv=m.site.uv;visible=(Rig.RegionIndex<0?m.site.kind<=AtlasSiteKind.City:Rig.RegionIndex==m.region)&&(m.site.kind<=AtlasSiteKind.City||session.Discovered(m.site.id));m.icon.color=SelectedSite==m.site.id?Cyan:session.Discovered(m.site.id)||session.Completed(m.site.id)?Gold:!session.SiteAvailable(m.site.id)?AtlasRelief.Hex("bc9181"):Muted;}
                DressMarker(m);
                var p=Rig.Project(player?Binding.PlayerRegionIndex:m.region,uv);visible&=p.z>0&&p.x>.01f&&p.x<.99f&&p.y>.02f&&p.y<.98f;m.rect.gameObject.SetActive(visible);if(m.leader!=null)m.leader.gameObject.SetActive(visible);if(visible){m.rect.anchorMin=m.rect.anchorMax=Vector2.zero;var point=new Vector2(p.x*size.x,p.y*size.y);var offset=m.quest<0?Vector2.zero:m.quest==0?new Vector2(38,27):new Vector2(32,-31);m.rect.anchoredPosition=point+offset;if(m.leader!=null){m.leader.anchoredPosition=point;m.leader.sizeDelta=new Vector2(offset.magnitude,1);m.leader.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(offset.y,offset.x)*Mathf.Rad2Deg);}}
            }
            scaleReadout.text="Escala relativa · zoom ×"+Rig.RelativeZoom.ToString("F1");explorationOverlay.SetVerticesDirty();Rig.Draw();
        }
        void OnDestroy(){if(session!=null)session.Changed-=RefreshDetails;controls?.Dispose();if(Rig!=null)Destroy(Rig.gameObject);if(fieldTexture!=null)Destroy(fieldTexture);if(titleFont!=null)Destroy(titleFont);}
    }
}
