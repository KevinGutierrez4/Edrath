using System;
using System.Collections;
using System.Collections.Generic;
using Edrath.InputSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Edrath.UI
{
    // Code-built uGUI, sharing the existing EventSystem and campaign input reader.
    public sealed class ImpactPulse
    {
        Gamepad motor;float until;
        public void Stop(){if(motor!=null&&motor.added)motor.SetMotorSpeeds(0,0);motor=null;}
        public void Tick(bool hit)
        {
            var pad=Gamepad.current;
            if(motor!=null&&(Time.unscaledTime>=until||pad!=motor))Stop();
            if(!hit||pad==null||!Application.isFocused||!EdrathMenuInputHints.UsesGamepad)return;
            int level=EdrathOptionsSettings.Choice("ImpactRumble",3);
            if(level==0)return;
            Stop();motor=pad;motor.SetMotorSpeeds(.19f*level,.25f*level);until=Time.unscaledTime+.105f;
        }
    }
    public sealed class EdrathOptionsView : MonoBehaviour
    {
        struct BindingRow { public InputAction Action;public int Index;public string Label; }
        readonly List<BindingRow> bindings=new List<BindingRow>();
        readonly Dictionary<GameplayInputReader,bool> readers=new Dictionary<GameplayInputReader,bool>();
        InputActionAsset preview;InputActionRebindingExtensions.RebindingOperation operation;
        RectTransform panel,tabs,body;TextMeshProUGUI description,status,inputGuide;Action onClose;
        public EdrathAmbientStage Ambient {get;private set;}
        int section,page,width,height,suppressCloseFrame;bool waiting,closing;Button first;
        public bool IsRebinding=>waiting||operation!=null;
        public int Section=>section;
        public InputActionAsset Controls=>preview;
        public static EdrathOptionsView Open(Action closed=null)
        {
            var existing=FindAnyObjectByType<EdrathOptionsView>();if(existing!=null)return existing;
            var canvas=PrototypeUiFactory.Overlay("EdrathOptions",180);
            var view=canvas.gameObject.AddComponent<EdrathOptionsView>();view.onClose=closed;view.Build();return view;
        }
        void Build()
        {
            foreach(var reader in FindObjectsByType<GameplayInputReader>()){readers[reader]=reader.GameplayBlocked;reader.SetGameplayBlocked(true);reader.SetOptionsInputBlocked(true);}
            gameObject.AddComponent<Image>().color=EdrathUiTheme.Hex(0x0C0D10,.985f);
            Ambient=EdrathAmbientStage.Create(transform);
            panel=EdrathUiTheme.Rect(transform,"OptionsPanel",Vector2.zero,Vector2.one,new Vector2(32,32),new Vector2(-32,-32));
            EdrathUiTheme.Frame(panel,Color.clear,EdrathUiTheme.Hex(0xB69B63,.25f));EdrathBotanicalOrnament.Attach(panel);
            var reading=Area(panel,"OptionsReadingField",.18f,.195f,.64f,.635f);EdrathUiTheme.Frame(reading,EdrathUiTheme.Hex(0x101014,.83f),EdrathUiTheme.Hex(0xB69B63,.18f));
            var mantle=Area(panel,"Mantle",.005f,.295f,.17f,.44f);
            InkboundArt.Wash(mantle,"Wash",EdrathUiTheme.Hex(0x08161B,.80f)).raycastTarget=false;
            crest=Area(mantle,"DeviceSeal",.05f,.12f,.90f,.76f).gameObject.AddComponent<EdrathEngraving>();
            crest.raycastTarget=false;
            var heading=Area(panel,"Heading",.18f,.865f,.64f,.075f);var title=EdrathUiTheme.Text(heading,"Title","OPCIONES",42,EdrathUiTheme.Ivory,true);title.characterSpacing=3;title.alignment=TextAlignmentOptions.Center;
            var rule=Area(panel,"HeadingRule",.38f,.85f,.24f,.001f);rule.gameObject.AddComponent<Image>().color=EdrathUiTheme.Brass;
            EdrathUiTheme.Text(Area(panel,"Eyebrow",.18f,.94f,.64f,.035f),"Text","E D R A T H  ·  E L  Ú L T I M O  M A N D A T O",13,EdrathUiTheme.Sap).alignment=TextAlignmentOptions.Center;
            tabs=Area(panel,"Sections",.04f,.22f,.20f,.56f);
            foreach(var name in new[]{"Juego","Sonido","Teclado","Mando","Accesibilidad"}){int i=tabs.childCount;var row=Area(tabs,name,0,1-(i+1)*.22f,1,.18f);var button=MakeButton(row,"Tab"+i,name,()=>SelectSection(i));button.GetComponentInChildren<EdrathFrame>().RuleOnly=true;if(name=="Accesibilidad")button.GetComponentInChildren<TextMeshProUGUI>().fontSize=18;}
            body=Area(panel,"Settings",.29f,.22f,.66f,.49f);
            description=EdrathUiTheme.Text(Area(panel,"Description",.29f,.72f,.66f,.075f),"Text","",18,EdrathUiTheme.Sap);
            status=EdrathUiTheme.Text(Area(panel,"Status",.04f,.115f,.91f,.075f),"Text","Los cambios se guardan automáticamente.",18,EdrathUiTheme.Muted);
            MakeButton(Area(panel,"Back",.73f,.035f,.22f,.065f),"ClosePreferences","Volver",Close);
            MakeButton(Area(panel,"CancelBinding",.04f,.035f,.40f,.065f),"CancelRebind","Cancelar asignación",CancelBinding).gameObject.SetActive(false);
            inputGuide=EdrathUiTheme.Text(Area(panel,"DeviceGuide",.04f,.04f,.65f,.045f),"Hint",EdrathMenuInputHints.Current,15,EdrathUiTheme.Muted);
            preview=EdrathControlPreferences.CreatePreview();SelectSection(0);Layout();panel.gameObject.AddComponent<MenuScreenReveal>();
        }
        static RectTransform Area(Transform p,string name,float x,float y,float w,float h)=>EdrathUiTheme.Rect(p,name,new Vector2(x,y),new Vector2(x+w,y+h),Vector2.zero,Vector2.zero);
        static Button MakeButton(Transform p,string name,string label,UnityEngine.Events.UnityAction action)
        {
            var b=PrototypeUiFactory.Button(p,name,"",action);b.GetComponentInChildren<UnityEngine.UI.Text>().enabled=false;
            var text=EdrathUiTheme.Text(b.transform,"LabelTMP",label,22,EdrathUiTheme.Ivory);text.alignment=TextAlignmentOptions.Center;text.rectTransform.offsetMin=new Vector2(8,0);text.rectTransform.offsetMax=new Vector2(-8,0);return b;
        }
        public void SelectSection(int value)
        {
            CancelBinding();section=Mathf.Clamp(value,0,4);page=0;crest.Kind=new[]{5,14,15,16,17}[section];crest.SetVerticesDirty();RenderSection();
            for(int i=0;i<tabs.childCount;i++){var frame=tabs.GetChild(i).GetComponentInChildren<EdrathFrame>();frame.Fill=i==section?EdrathUiTheme.Hex(0x64606D,.32f):Color.clear;frame.Edge=i==section?EdrathUiTheme.Brass:EdrathUiTheme.Hex(0xB69B63,.25f);frame.SetVerticesDirty();}
        }
        void ClearBody(){foreach(Transform child in body){child.gameObject.SetActive(false);Destroy(child.gameObject);}first=null;}
        void Choice(int row,string key,string name,int initial,params string[] labels)
        {
            Setting(row,key,name,()=>labels[EdrathOptionsSettings.Choice(key,labels.Length,initial)],()=>EdrathOptionsSettings.Cycle(key,labels.Length,initial));
        }
        void RenderSection()
        {
            ClearBody();
            if(section==0)
            {
                description.text="Tu experiencia de juego. La cámara conserva sus ajustes en el menú de pausa.";
                Choice(4,"Guidance","Orientación",1,"Inmersiva","Equilibrada","Asistida");
                Choice(5,"QuietHUD","HUD",0,"Dinámico","Siempre visible");
                first=Setting(0,"ReducedMotion","Movimiento reducido",()=>EdrathUiTheme.ReducedMotion?"Activado":"Desactivado",()=>EdrathUiTheme.ReducedMotion=!EdrathUiTheme.ReducedMotion);
                Setting(1,"FrameRate","Límite de fotogramas",()=>FrameLabel(),()=>{int v=Application.targetFrameRate;v=v==30?60:v==60?120:v==120?-1:30;PlayerPrefs.SetInt(EdrathOptionsSettings.KeyPrefix+"FrameRate",v);PlayerPrefs.Save();Application.targetFrameRate=v;});
                Setting(2,"VSync","Sincronización vertical",()=>QualitySettings.vSyncCount>0?"Activada":"Desactivada",()=>{int v=QualitySettings.vSyncCount>0?0:1;PlayerPrefs.SetInt(EdrathOptionsSettings.KeyPrefix+"VSync",v);PlayerPrefs.Save();QualitySettings.vSyncCount=v;});
                Setting(3,"MandateVisions","Visiones del Mandato",()=>CinematicPreferences.VisionMode==0?"Desactivadas":CinematicPreferences.VisionMode==1?"Suaves":"Completas",()=>CinematicPreferences.VisionMode=(CinematicPreferences.VisionMode+1)%3);
                EdrathUiTheme.Text(Area(body,"PerformanceNote",0,.005f,1,.10f),"Text","Fijar objetivo · R3 / clic central. Cambiar · stick derecho / rueda.",18,EdrathUiTheme.Muted);
            }
            else if(section==4)
            {
                description.text="Aprendizaje y lectura · preferencias guardadas para tus próximas sesiones.";
                Choice(4,"ExtraZone","Zona muerta extra",0,"0 %","5 %","10 %","15 %","20 %");
                Choice(5,"LookX","Mando · horizontal",2,"50 %","75 %","100 %","125 %","150 %");
                Choice(6,"LookY","Mando · vertical",2,"50 %","75 %","100 %","125 %","150 %");
                first=Setting(0,"ReadingSize","Tamaño de lectura",()=>Mathf.RoundToInt(Edrath.Learning.LearningPreferences.TextScale*100)+" %",()=>{float v=Edrath.Learning.LearningPreferences.TextScale;Edrath.Learning.LearningPreferences.SetTextScale(v<1.09f?1.15f:v<1.24f?1.3f:1);});
                Setting(1,"SkipLearning","Avisos de aprendizaje",()=>Edrath.Learning.LearningPreferences.SkipTutorials?"Omitidos":"Activados",()=>Edrath.Learning.LearningPreferences.SkipTutorials=!Edrath.Learning.LearningPreferences.SkipTutorials);
                Setting(2,"LearningGuide","Consultar instrucciones",()=>"Abrir guía",()=>Edrath.Learning.PlayerGuideView.Open().SelectSection(1));
                Choice(7,"ForestEffects","Efectos ambientales",0,"Completos","Suaves","Mínimos");
                Choice(8,"ImpactRumble","Vibración de impacto",0,"Desactivada","Leve","Intensa");
                Setting(3,"MotionAccessibility","Movimiento reducido",()=>EdrathUiTheme.ReducedMotion?"Activado":"Desactivado",()=>EdrathUiTheme.ReducedMotion=!EdrathUiTheme.ReducedMotion);
            }
            else if(section==1)
            {
                description.text="Mezcla del juego · música del menú, efectos, ambiente y voces.";
                Volume(0,"Master","General");Volume(1,"Music","Música");Volume(2,"Effects","Efectos y ambiente");Volume(3,"Voices","Voces");
                MakeButton(Area(body,"VoicePreview",0,.02f,.65f,.12f),"PreviewVoice","Escuchar voz de prueba",()=>Character.CharacterVoice.Preview(0));
            }
            else
            {
                bool pad=section==3;description.text=pad?"Asigná los botones del mando. Stick izquierdo: moverse · derecho: mirar/apuntar.":"Elegí una acción y pulsá una tecla o botón del ratón. Esc cancela la asignación.";
                bindings.Clear();var map=preview.FindActionMap(GameplayInputReader.MapName);
                foreach(var action in map)
                {
                    if(action.name=="AimPointer"||action.name=="AimStick"||action.name=="Pause"||action.name.StartsWith("CameraLook"))continue;
                    if(pad&&action.name=="Move")continue;
                    for(int i=0;i<action.bindings.Count;i++)if(EdrathControlPreferences.IsDevice(action.bindings[i],pad))bindings.Add(new BindingRow{Action=action,Index=i,Label=ActionLabel(action.name)+(action.bindings[i].isPartOfComposite?" · "+PartLabel(action.bindings[i].name):"")});
                }
                int pages=Mathf.Max(1,(bindings.Count+5)/6);page=Mathf.Clamp(page,0,pages-1);
                for(int n=page*6;n<Mathf.Min(bindings.Count,(page+1)*6);n++)
                {
                    var row=bindings[n];var rect=Area(body,"Binding"+n,0,1-(n%6+1)*.14f,1,.12f);
                    EdrathUiTheme.Text(Area(rect,"Caption",0,0,.52f,1),"Text",row.Label,21,EdrathUiTheme.Ivory);
                    RowRule(rect);var b=MakeButton(Area(rect,"Keycap",.59f,.08f,.41f,.84f),"Rebind",BindingLabel(row.Action.GetBindingDisplayString(row.Index)),()=>BeginBinding(row));var face=b.GetComponentInChildren<EdrathFrame>();face.Fill=EdrathUiTheme.Hex(0x1B1B22,.40f);face.Edge=EdrathUiTheme.Hex(0xB69B63,.35f);if(first==null)first=b;
                }
                MakeButton(Area(body,"PreviousPage",0,-.05f,.16f,.10f),"PreviousBindings","‹",()=>{page=(page+pages-1)%pages;RenderSection();});
                EdrathUiTheme.Text(Area(body,"Page",.18f,-.05f,.18f,.10f),"Text",(page+1)+" / "+pages,19,EdrathUiTheme.Muted).alignment=TextAlignmentOptions.Center;
                MakeButton(Area(body,"NextPage",.38f,-.05f,.16f,.10f),"NextBindings","›",()=>{page=(page+1)%pages;RenderSection();});
                MakeButton(Area(body,"Defaults",.57f,-.05f,.43f,.10f),"ResetDevice","Restablecer",()=>{EdrathControlPreferences.ResetDevice(preview,pad);status.text="Controles predeterminados restaurados.";RenderSection();});
                status.text="Esc / B: volver · Start: pausa. Menús: flechas / cruceta y confirmar.";
            }
            if(first!=null&&EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
        string FrameLabel()=>Application.targetFrameRate>0?Application.targetFrameRate+" FPS":"Sin límite";
        Button Setting(int row,string name,string caption,Func<string> value,Action change)
        {
            var rect=Area(body,name,0,1-(row+1)*(section==4?.11f:.14f),1,section==4?.105f:.129f);RowRule(rect);EdrathUiTheme.Text(Area(rect,"Caption",0,0,.52f,1),"Text",caption,21,EdrathUiTheme.Ivory);
            TextMeshProUGUI label=null;var b=MakeButton(Area(rect,"Control",.56f,.12f,.44f,.76f),name,value(),()=>{change();label.text=value();});label=b.GetComponentInChildren<TextMeshProUGUI>();b.GetComponentInChildren<EdrathFrame>().RuleOnly=true;return b;
        }
        static void RowRule(RectTransform row){var rule=Area(row,"WornRule",0,0,1,.008f).gameObject.AddComponent<Image>();rule.color=EdrathUiTheme.Hex(0xB69B63,.20f);rule.raycastTarget=false;}
        void Volume(int row,string channel,string caption)
        {
            float Value()=>channel=="Master"?EdrathOptionsSettings.Master:channel=="Effects"?EdrathOptionsSettings.Effects:channel=="Music"?EdrathOptionsSettings.Music:EdrathOptionsSettings.Voices;
            var rect=Area(body,channel,0,1-(row+1)*.205f,1,.17f);RowRule(rect);EdrathUiTheme.Text(Area(rect,"Caption",0,0,.34f,1),"Text",caption,21,EdrathUiTheme.Ivory);
            var value=EdrathUiTheme.Text(Area(rect,"Percent",.90f,0,.10f,1),"Text",Mathf.RoundToInt(Value()*100)+" %",18,EdrathUiTheme.Ivory);value.alignment=TextAlignmentOptions.Right;
            var sliderRect=Area(rect,"VolumeSlider",.44f,.12f,.36f,.76f);sliderRect.gameObject.AddComponent<Image>().color=Color.clear;var slider=sliderRect.gameObject.AddComponent<Slider>();slider.minValue=0;slider.maxValue=20;slider.wholeNumbers=true;
            var track=Area(sliderRect,"Track",0,.46f,1,.08f).gameObject.AddComponent<Image>();track.color=EdrathUiTheme.Hex(0xA49B7A,.25f);
            var fill=EdrathUiTheme.Fill(track.transform,"SapFill").gameObject.AddComponent<Image>();fill.color=EdrathUiTheme.Brass;fill.raycastTarget=false;slider.fillRect=fill.rectTransform;
            var handlePath=Area(sliderRect,"ThumbPath",0,.5f,1,0);
            var handle=EdrathUiTheme.Rect(handlePath,"RootDiamond",new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(-7,-13),new Vector2(7,13));var knob=handle.gameObject.AddComponent<EdrathSliderKnob>();knob.color=EdrathUiTheme.Brass;slider.handleRect=handle;slider.targetGraphic=knob;
            slider.SetValueWithoutNotify(Value()*20);slider.onValueChanged.AddListener(v=>{EdrathOptionsSettings.SetVolume(channel,v/20);value.text=Mathf.RoundToInt(Value()*100)+" %";});
            void Change(float delta){slider.value=Mathf.Round((Value()+delta)*20);}
            var b=MakeButton(Area(rect,"Down",.36f,.12f,.065f,.76f),channel+"Down","−",()=>Change(-.1f));b.GetComponentInChildren<EdrathFrame>().RuleOnly=true;if(first==null)first=b;
            MakeButton(Area(rect,"Up",.82f,.12f,.065f,.76f),channel+"Up","+",()=>Change(.1f)).GetComponentInChildren<EdrathFrame>().RuleOnly=true;
        }
        void BeginBinding(BindingRow row){if(IsRebinding)return;waiting=true;StartCoroutine(CaptureBinding(row));}
        IEnumerator CaptureBinding(BindingRow row)
        {
            status.text="Soltá el botón. Luego elegí una nueva asignación. Esc cancela.";
            panel.Find("CancelBinding").gameObject.SetActive(true);
            // Do not capture the UI submit/click that opened this operation.
            yield return null;
            while(waiting&&(Mouse.current?.leftButton.isPressed==true||Gamepad.current?.buttonSouth.isPressed==true||Keyboard.current?.enterKey.isPressed==true))yield return null;
            if(!waiting)yield break;
            string prior=row.Action.bindings[row.Index].overridePath;bool pad=section==3;
            operation=row.Action.PerformInteractiveRebinding(row.Index).WithExpectedControlType("Button").WithControlsHavingToMatchPath(pad?"<Gamepad>":"<Keyboard>")
                .WithCancelingThrough("<Keyboard>/escape").OnMatchWaitForAnother(.12f);
            if(!pad)operation.WithControlsHavingToMatchPath("<Mouse>");
            operation.OnCancel(_=>FinishBinding("Asignación cancelada."));
            operation.OnComplete(_=>{
                var path=row.Action.bindings[row.Index].effectivePath;
                if(EdrathControlPreferences.HasConflict(preview,row.Action,row.Index,path))
                {if(prior==null)row.Action.RemoveBindingOverride(row.Index);else row.Action.ApplyBindingOverride(row.Index,prior);FinishBinding("Ese botón ya está asignado. Elegí otro.");}
                else{EdrathControlPreferences.Save(preview);FinishBinding("Asignación guardada.");}
            });operation.Start();
        }
        void FinishBinding(string message)
        {
            var old=operation;operation=null;waiting=false;suppressCloseFrame=Time.frameCount+1;old?.Dispose();if(closing||panel==null)return;panel.Find("CancelBinding").gameObject.SetActive(false);RenderSection();status.text=message;
        }
        public void CancelBinding(){waiting=false;if(operation!=null)operation.Cancel();if(panel!=null&&panel.Find("CancelBinding")!=null)panel.Find("CancelBinding").gameObject.SetActive(false);}
        public void Close()
        {
            if(closing)return;closing=true;CancelBinding();foreach(var pair in readers)if(pair.Key!=null){pair.Key.SetOptionsInputBlocked(false);pair.Key.SetGameplayBlocked(pair.Value);pair.Key.DiscardPendingGameplay();}
            onClose?.Invoke();gameObject.SetActive(false);Destroy(gameObject);
        }
        void OnDestroy(){CancelBinding();if(preview!=null)Destroy(preview);if(!closing)foreach(var pair in readers)if(pair.Key!=null){pair.Key.SetOptionsInputBlocked(false);pair.Key.SetGameplayBlocked(pair.Value);pair.Key.DiscardPendingGameplay();}}
        void Update()
        {
            Layout();inputGuide.transform.parent.gameObject.SetActive(!IsRebinding);inputGuide.text=EdrathMenuInputHints.Current;if(Time.frameCount>suppressCloseFrame&&!IsRebinding&&(Keyboard.current?.escapeKey.wasPressedThisFrame==true||Gamepad.current?.startButton.wasPressedThisFrame==true||Gamepad.current?.buttonEast.wasPressedThisFrame==true))Close();
        }
        EdrathEngraving crest;
        void Layout()
        {
            if(width==Screen.width&&height==Screen.height)return;width=Screen.width;height=Screen.height;bool tall=width<height;crest.transform.parent.gameObject.SetActive(!tall);
            GetComponent<CanvasScaler>().referenceResolution=tall?new Vector2(1000,1740):new Vector2(1600,1000);
            var reading=(RectTransform)panel.Find("OptionsReadingField");reading.anchorMin=tall?new Vector2(.025f,.195f):new Vector2(.18f,.195f);reading.anchorMax=tall?new Vector2(.975f,.835f):new Vector2(.82f,.83f);
            tabs.anchorMin=tall?new Vector2(.04f,.77f):new Vector2(.20f,.76f);tabs.anchorMax=tall?new Vector2(.96f,.82f):new Vector2(.80f,.825f);
            for(int i=0;i<tabs.childCount;i++){var r=(RectTransform)tabs.GetChild(i);r.anchorMin=new Vector2((float)i/tabs.childCount,0);r.anchorMax=new Vector2((float)(i+1)/tabs.childCount,1);r.offsetMin=new Vector2(4,0);r.offsetMax=new Vector2(-4,0);}
            body.anchorMin=tall?new Vector2(.06f,.24f):new Vector2(.20f,.25f);body.anchorMax=tall?new Vector2(.94f,.67f):new Vector2(.80f,.65f);
            var descriptionArea=(RectTransform)description.transform.parent;
            descriptionArea.anchorMin=tall?new Vector2(.06f,.68f):new Vector2(.20f,.665f);descriptionArea.anchorMax=tall?new Vector2(.94f,.75f):new Vector2(.80f,.735f);
        }
        static string PartLabel(string n)
        {
            switch(n?.ToLowerInvariant()){case "up":return "arriba";case "down":return "abajo";case "left":return "izquierda";case "right":return "derecha";default:return n;}
        }
        static string BindingLabel(string value)=>value.Replace("Up Arrow","↑").Replace("Down Arrow","↓").Replace("Left Arrow","←").Replace("Right Arrow","→").Replace("Left Shift","Mayús izq.").Replace("Right Shift","Mayús der.").Replace("Space","Espacio").Replace("Enter","Intro").Replace("LMB","Ratón izq.").Replace("RMB","Ratón der.").Replace("MMB","Ratón central");
        static string ActionLabel(string n)=>n=="BeltNext"?"Objeto siguiente":n=="BeltPrevious"?"Objeto anterior":n=="BeltUse"?"Usar objeto":n=="Move"?"Mover":n=="AttackBasic"?"Ataque":n=="AttackStrong"?"Ataque cargado":n=="Dodge"?"Esquivar":n=="Block"?"Defender":n=="Special"?"Especial":n=="UseItem"?"Trampa del arco":n=="Interact"?"Interactuar":n=="Inventory"?"Inventario":n=="Atlas"?"Mapa":n=="QuestJournal"?"Diario de misiones":n;
    }
}
