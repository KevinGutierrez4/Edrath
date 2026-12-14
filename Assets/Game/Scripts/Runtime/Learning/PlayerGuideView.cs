using System;
using System.Collections.Generic;
using Edrath.CameraSystem;
using Edrath.InputSystem;
using Edrath.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Edrath.Learning
{
    public sealed class PlayerGuideView:MonoBehaviour
    {
        public static event Func<string,Sprite> ResolvePortrait;
        RectTransform plate;
        UnityEngine.UI.Image specimen;
        UnityEngine.UI.Text caption,folio;
        EdrathEngraving mark;
        static Font face;
        readonly List<string> ids=new List<string>();
        sealed class Entry{public string title,text,key;public Entry(string t,string b,string k=null){title=t;text=b;key=k;}}
        static readonly string[] Sections={"Controles","Aprendizaje","Misiones","Exploración","Personajes","Bestiario","Objetos","Glosario","Mandato y sellos","Accesibilidad"};
        readonly List<Entry> entries=new List<Entry>();readonly List<UnityEngine.UI.Button> rows=new List<UnityEngine.UI.Button>();
        readonly Dictionary<GameplayInputReader,bool> blocked=new Dictionary<GameplayInputReader,bool>();
        PlayerLearningDirector director;GameplayInputReader reader;ThirdPersonOrbitControl orbit;
        RectTransform panel;UnityEngine.UI.Text body,title,pageText,deviceText;UnityEngine.UI.ScrollRect scroll;UnityEngine.UI.LayoutElement bodyHeight;
        UnityEngine.UI.Button prior,next,back,missions,rebind;InputActionAsset preview;
        string inputLayout;GuideDeviceGlyph glyph;int section,page,detail=-1;bool pad,closing,wasPaused,ownsPause,priorSuspended,priorCursor,optionsWereOpen;CursorLockMode priorLock;float priorTime;
        public string DisplayedText=>body!=null?body.text:"";
        public bool UsingGamepad=>pad;
        public int Section=>section;
        public static PlayerGuideView FindOpen()=>FindAnyObjectByType<PlayerGuideView>();
        public static PlayerGuideView Open()
        {
            var existing=FindOpen();if(existing!=null)return existing;
            var canvas=PrototypeUiFactory.Overlay("PlayerGuide",178);var view=canvas.gameObject.AddComponent<PlayerGuideView>();view.Build();return view;
        }
        static RectTransform R(Transform parent,string name,float x,float y,float w,float h)=>PrototypeUiFactory.Rect(name,parent,new Vector2(x,y),new Vector2(x+w,y+h),Vector2.zero,Vector2.zero);
        UnityEngine.UI.Button B(Transform parent,string name,string text,float x,float y,float w,float h,UnityEngine.Events.UnityAction action)
        {
            var button=PrototypeUiFactory.Button(R(parent,name,x,y,w,h),name,text,action);button.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=16;button.gameObject.AddComponent<GuideCancelRelay>().Owner=this;return button;
        }
        void Build()
        {
            director=PlayerLearningDirector.Current;reader=director?.Binding?.Reader;orbit=director?.Binding?.Orbit;
            wasPaused=orbit!=null&&orbit.IsPaused;
            if(orbit!=null)orbit.PauseWorld();else if(director?.Binding!=null){ownsPause=true;priorTime=Time.timeScale;priorSuspended=director.Binding.Player.InputSuspended;director.Binding.Player.InputSuspended=true;Time.timeScale=0;}
            foreach(var input in FindObjectsByType<GameplayInputReader>()){blocked[input]=input.GameplayBlocked;input.SetGameplayBlocked(true);}
            priorLock=Cursor.lockState;priorCursor=Cursor.visible;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color32(8,12,15,250);
            TravelCanvas.Mount(transform,"Dungeons/WhisperGrove");
            panel=R(transform,"GuideReadingPanel",.045f,.055f,.91f,.89f);
            InkboundArt.Wash(panel,"Vesper",new Color(1,1,1,.87f));
            if(!face)face=Font.CreateDynamicFontFromOSFont("Georgia",26);
            plate=R(panel,"FieldPlate",.737f,.215f,.237f,.60f);
            InkboundArt.Wash(plate,"Hide",EdrathUiTheme.Hex(0x101D21,.92f)).raycastTarget=false;
            mark=R(plate,"Insignia",.06f,.23f,.88f,.61f).gameObject.AddComponent<EdrathEngraving>();
            mark.Kind=4;mark.raycastTarget=false;
            specimen=R(plate,"Creature",.09f,.26f,.82f,.55f).gameObject.AddComponent<UnityEngine.UI.Image>();
            specimen.preserveAspect=true;specimen.raycastTarget=false;
            caption=PrototypeUiFactory.Label(R(plate,"Species",.04f,.025f,.92f,.18f),"Text","",18);caption.font=face;caption.alignment=TextAnchor.MiddleCenter;
            folio=PrototypeUiFactory.Label(R(plate,"Records",.02f,.86f,.96f,.11f),"Text","",14);folio.alignment=TextAnchor.MiddleCenter;folio.color=EdrathUiTheme.Brass;
            title=PrototypeUiFactory.Label(R(panel,"GuideTitle",.025f,.915f,.95f,.065f),"Text","GUÍA DEL VIAJERO",25);
            title.font=face;title.alignment=TextAnchor.MiddleCenter;title.color=EdrathUiTheme.Brass;
            deviceText=PrototypeUiFactory.Label(R(panel,"GuideDevice",.28f,.845f,.68f,.05f),"Text","",15);
            glyph=R(panel,"ActiveDeviceIcon",.93f,.86f,.035f,.035f).gameObject.AddComponent<GuideDeviceGlyph>();glyph.raycastTarget=false;
            for(int i=0;i<Sections.Length;i++){int index=i;B(panel,"GuideSection"+i,Sections[i],.025f,.83f-i*.071f,.23f,.058f,()=>SelectSection(index));}
            for(int i=0;i<6;i++){int index=i;rows.Add(B(panel,"GuideRow"+i,"",.28f,.745f-i*.09f,.68f,.075f,()=>ShowDetail(index)));rows[i].gameObject.AddComponent<EdrathFocusPreview>().Preview=()=>{if(section==5&&detail<0)Preview(page*6+index);};}
            var root=R(panel,"GuideScroll",.28f,.225f,.68f,.60f);scroll=root.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();scroll.horizontal=false;scroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
            var viewport=R(root,"Viewport",0,0,1,1);viewport.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color(0,0,0,.03f);viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic=false;
            var content=PrototypeUiFactory.Rect("Content",viewport,new Vector2(0,1),Vector2.one,Vector2.zero,Vector2.zero);content.pivot=new Vector2(.5f,1);
            var layout=content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();layout.childControlWidth=layout.childControlHeight=true;layout.childForceExpandHeight=false;
            content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit=UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            body=PrototypeUiFactory.Label(content,"GuideNarrative","",18);body.supportRichText=false;body.alignment=TextAnchor.UpperLeft;body.verticalOverflow=VerticalWrapMode.Overflow;bodyHeight=body.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();bodyHeight.minHeight=150;scroll.content=content;scroll.viewport=viewport;
            prior=B(panel,"PreviousGuidePage","←",.28f,.16f,.08f,.045f,()=>{page=Mathf.Max(0,page-1);Render();});next=B(panel,"NextGuidePage","→",.5f,.16f,.08f,.045f,()=>{page++;Render();});pageText=PrototypeUiFactory.Label(R(panel,"GuidePage",.38f,.16f,.10f,.045f),"Text","",16);
            back=B(panel,"GuideIndex","Volver al índice",.28f,.16f,.35f,.045f,()=>{detail=-1;Render();});
            missions=B(panel,"OpenCampaignMissions","Abrir diario de misiones",.28f,.095f,.68f,.047f,()=>director?.ReviewMissions());
            rebind=B(panel,"GuideRebind","Reasignar controles",.28f,.095f,.68f,.047f,()=>{var options=EdrathOptionsView.Open();options.SelectSection(pad?3:2);});
            B(panel,"GuidePreferences","Opciones",.28f,.025f,.20f,.05f,()=>EdrathOptionsView.Open().SelectSection(4));
            B(panel,"GuideClose","Volver",.72f,.025f,.24f,.05f,Close);
            preview=EdrathControlPreferences.CreatePreview();pad=EdrathMenuInputHints.UsesGamepad;SelectSection(0);
        }
        public void SelectSection(int value){section=Mathf.Clamp(value,0,Sections.Length-1);page=0;detail=-1;Render();}
        public void ShowDetail(int row){int index=page*6+row;if(index>=entries.Count)return;detail=index;Render();}
        void FillEntries()
        {
            entries.Clear();ids.Clear();var progress=director?.Progress;
            if(section==0)
            {
                var map=reader?.RuntimeActions?.FindActionMap(GameplayInputReader.MapName)??preview.FindActionMap(GameplayInputReader.MapName);
                foreach(string actionName in GuideControls.Actions)
                {
                    var action=map.FindAction(actionName);if(actionName=="CameraLookDelta"&&pad||actionName=="CameraLookStick"&&!pad||actionName=="AimPointer"&&pad||actionName=="AimStick"&&!pad)continue;
                    var value=action!=null?GuideControls.Display(action,pad):GuideControls.Display(reader,actionName,pad);
                    entries.Add(new Entry(GuideControls.Label(actionName),GuideControls.Label(actionName)+"\n\n"+value+"\n\n"+(actionName=="UseItem"?"Este acceso coloca la trampa si llevas arco. Los consumibles se usan desde Inventario → seleccionar → Usar.":actionName.StartsWith("CameraLook")?"La cámara libre usa este eje. Las otras vistas conservan encuadre automático.":actionName=="QuestJournal"&&pad?"Usa la asignación indicada para abrir el diario. También está disponible en esta guía, en Misiones, y puedes reasignarla en Opciones.":"La indicación se lee de las asignaciones activas del Input System."),value));
                }
                entries.Add(new Entry("Menús y equipo","Cruceta / flechas para navegar; confirmar con el botón inferior / Intro o clic. Volver con B/círculo o Esc.\n\nCambia entre armas conocidas desde Pausa → Equipamiento. Cinturón de consumibles: Z / X para elegir, C para usar. En mando, izquierda / derecha y abajo en la cruceta. Puedes reasignarlos en Opciones."));
            }
            else if(section==1)
            {foreach(var l in LearningCatalogue.Lessons)if(!l.Contextual||progress?.Shown(l.Id)==true||progress?.Learned(l.Id)==true)entries.Add(new Entry((progress?.Learned(l.Id)==true?"✓ ":"")+l.Title,l.Text+(l.Action!=null?"\n\n"+GuideControls.Display(reader,l.Action,pad):"")));}
            else if(section==2)entries.Add(new Entry("Tu diario de campaña",director?.MissionSummary?.Invoke()??"El diario de misiones se habilita al llegar a Veldrath después de la introducción. Aquí aparecerán sus objetivos y testimonios descubiertos."));
            else if(section==9)
            {
                entries.Add(new Entry("Tamaño de texto y controles","Opciones → Accesibilidad permite cambiar el tamaño de lectura. Los paneles conservan su estructura y se ajustan al espacio disponible."));
                entries.Add(new Entry("Sensibilidad de cámara","Pausa → Cámara ofrece sensibilidad X/Y y velocidad del stick. Se guardan entre sesiones, sin cambiar la cámara de las cinemáticas."));
                entries.Add(new Entry("Música, efectos y voces","Opciones → Sonido permite ajustar cada canal por separado. No es necesario silenciar todo el sistema."));
                entries.Add(new Entry("Omitir o consultar tutoriales","Opciones → Accesibilidad permite omitir los avisos automáticos. Aprendizaje conserva los controles básicos y los temas contextuales descubiertos para consultar cuando quieras."));
            }
            else if(progress!=null)foreach(var d in progress.Discoveries)if(d.category==Sections[section]){ids.Add(d.id);entries.Add(new Entry(d.title,d.text));}
        }
        int displayed=-2;
        void Preview(int n){
            if(displayed==n)return;
            displayed=n;
            bool found=n>=0 && n<ids.Count;
            string[] parts=found?ids[n].Split(':'):Array.Empty<string>();
            specimen.sprite=parts.Length>1?ResolvePortrait?.Invoke(ids[n]):null;
            specimen.enabled=specimen.sprite!=null;
            mark.color=new Color(1,1,1,specimen.enabled?.24f:1f);
            caption.text=found?entries[n].title.Split('·')[0].Trim():"Sin avistamientos";
            folio.text=found?(parts[0]=="attack"?"ATAQUE":"CRIATURA")+"   /   "+(n+1).ToString("00"):"BESTIARIO";
        }
        void Render()
        {
            FillEntries();
            bool beasts=section==5;plate.gameObject.SetActive(beasts);
            foreach(var row in rows){var r=(RectTransform)row.transform.parent;r.anchorMax=new Vector2(beasts?.716f:.96f,r.anchorMax.y);}
            var pane=(RectTransform)scroll.transform;pane.anchorMax=new Vector2(beasts?.716f:.96f,pane.anchorMax.y);
            title.text="GUÍA · "+Sections[section].ToUpperInvariant();page=Mathf.Clamp(page,0,Mathf.Max(0,(entries.Count-1)/6));
            if(detail>=entries.Count)detail=-1;
            if(beasts){displayed=-2;Preview(detail>=0?detail:page*6);title.text="BESTIARIO   /   "+entries.Count+" registros";}bool reading=detail>=0||entries.Count==0||section==2;
            foreach(var row in rows)row.gameObject.SetActive(false);scroll.gameObject.SetActive(reading);
            if(reading)
            {body.text=beasts&&entries.Count==0?"Aún no has avistado criaturas.\n\nAcercate a una criatura y mantenela a la vista. Cuando presencies un ataque, también quedará registrado aquí.":entries.Count==0?"Todavía no has registrado descubrimientos en esta categoría. Explora y examina el mundo para ampliar la guía.":entries[detail>=0?detail:0].text;Canvas.ForceUpdateCanvases();bodyHeight.preferredHeight=body.preferredHeight+30;UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);scroll.verticalNormalizedPosition=1;}
            else for(int i=0;i<6;i++){int index=page*6+i;rows[i].gameObject.SetActive(index<entries.Count);if(index<entries.Count)rows[i].GetComponentInChildren<UnityEngine.UI.Text>().text=entries[index].title+(entries[index].key!=null?"\n[ "+entries[index].key+" ]":"");}
            back.gameObject.SetActive(detail>=0);prior.gameObject.SetActive(!reading);next.gameObject.SetActive(!reading);pageText.gameObject.SetActive(!reading);prior.interactable=page>0;next.interactable=(page+1)*6<entries.Count;pageText.text=(page+1)+" / "+Mathf.Max(1,(entries.Count+5)/6);
            missions.gameObject.SetActive(section==2&&director?.OpenMissions!=null);rebind.gameObject.SetActive(section==0);
            var focus=detail>=0?back:section==2&&missions.gameObject.activeSelf?missions:rows.Count>0&&rows[0].gameObject.activeSelf?rows[0]:GetComponentsInChildren<UnityEngine.UI.Button>()[0];
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(focus.gameObject);
        }
        public void Close()
        {
            if(closing)return;closing=true;
            foreach(var pair in blocked)if(pair.Key!=null){pair.Key.SetGameplayBlocked(pair.Value);pair.Key.DiscardPendingGameplay();pair.Key.ConsumeCameraMenuPressed();}
            if(ownsPause){Time.timeScale=priorTime;if(director?.Binding!=null)director.Binding.Player.InputSuspended=priorSuspended;}
            if(orbit!=null&&!wasPaused)orbit.ResumeWorld();Cursor.lockState=priorLock;Cursor.visible=priorCursor;gameObject.SetActive(false);Destroy(gameObject);
        }
        void Update()
        {
            bool activePad=EdrathMenuInputHints.UsesGamepad;if(pad!=activePad||inputLayout!=EdrathDeviceUsage.Layout){pad=activePad;inputLayout=EdrathDeviceUsage.Layout;Render();}
            glyph.Gamepad=pad;
            deviceText.text=(pad?"MANDO":"TECLADO Y RATÓN")+" · "+EdrathMenuInputHints.Current+(director?.LastPersistenceError!=null?"\n"+director.LastPersistenceError:"");
            bool optionsOpen=FindAnyObjectByType<EdrathOptionsView>()!=null;if(optionsWereOpen&&!optionsOpen)Render();optionsWereOpen=optionsOpen;
            if(!optionsOpen&&reader!=null&&reader.ConsumeCameraMenuPressed())Close();
        }
        void OnDestroy(){if(!closing)Close();if(preview!=null)Destroy(preview);}
    }
    public sealed class GuideCancelRelay:MonoBehaviour,ICancelHandler
    {public PlayerGuideView Owner;public void OnCancel(BaseEventData data){if(Owner!=null)Owner.Close();}}
}
