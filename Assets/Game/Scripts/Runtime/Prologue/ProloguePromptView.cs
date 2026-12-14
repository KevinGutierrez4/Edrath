using Edrath.UI;
using Edrath.InputSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Edrath.Prologue
{
    public sealed class ProloguePromptView:MonoBehaviour
    {
        [SerializeField] PrologueInteractionDirector director;
        Canvas canvas;CanvasGroup prompt,observation;TextMeshProUGUI actionText,noticeText;
        UnityEngine.UI.Button button;string lastLabel,lastNotice;
        WorldMarkerView interactionMarker,objectiveMarker;PrologueContactDirector contact;
        public WorldMarkerView InteractionMarker=>interactionMarker;
        public WorldMarkerView ObjectiveMarker=>objectiveMarker;
        public Canvas Canvas=>canvas;
        public string PromptText=>actionText!=null?actionText.text:"";
        public string ObservationText=>noticeText!=null?noticeText.text:"";
        public void Configure(PrologueInteractionDirector owner)=>director=owner;
        void Start()
        {
            canvas=PrototypeUiFactory.Overlay("Exploración del prólogo",65);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvas.gameObject,gameObject.scene);
            var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;
            if(EventSystem.current==null){var system=new GameObject("Eventos de exploración",typeof(EventSystem),typeof(InputSystemUIInputModule));system.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
            var r=EdrathUiTheme.Rect(canvas.transform,"Acción contextual",new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-330,82),new Vector2(330,150));
            prompt=r.gameObject.AddComponent<CanvasGroup>();prompt.alpha=0;prompt.blocksRaycasts=false;
            var frame=EdrathUiTheme.Frame(r,EdrathUiTheme.Hex(0x101713,.86f),EdrathUiTheme.Hex(0xB8A071,.75f));frame.raycastTarget=true;
            button=r.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=frame;var navigation=button.navigation;navigation.mode=UnityEngine.UI.Navigation.Mode.None;button.navigation=navigation;button.onClick.AddListener(()=>director.QueueInteraction());
            actionText=EdrathUiTheme.Text(r,"Verbo", "",30,EdrathUiTheme.Ivory,true);actionText.alignment=TextAlignmentOptions.Center;
            var nr=EdrathUiTheme.Rect(canvas.transform,"Observación",new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-450,174),new Vector2(450,264));
            observation=nr.gameObject.AddComponent<CanvasGroup>();observation.alpha=0;observation.blocksRaycasts=false;
            EdrathUiTheme.Frame(nr,EdrathUiTheme.Hex(0x101713,.86f),EdrathUiTheme.Hex(0xB8A071,.35f),true);
            noticeText=EdrathUiTheme.Text(nr,"Lectura", "",28,EdrathUiTheme.Ivory);noticeText.alignment=TextAlignmentOptions.Center;noticeText.margin=new Vector4(24,8,24,8);
            interactionMarker=WorldMarkerView.Create(canvas,"Objeto interactuable",false);interactionMarker.BindInteraction(()=>director.QueueInteraction());
            objectiveMarker=WorldMarkerView.Create(canvas,"Destino del prólogo",true);
            foreach(var candidate in FindObjectsByType<PrologueContactDirector>())if(candidate.gameObject.scene==director.gameObject.scene){contact=candidate;break;}
        }
        void LateUpdate()
        {
            if(canvas==null||director==null)return;
            bool available=director.CanControl&&director.Selected!=null;
            string key=EdrathControlPreferences.InteractionHint;
            if(key=="Equis")key="X";
            string label=available?"[ "+key+" ]   "+(director.Selected.Kind==PrologueInteractionKind.Mechanism?"Interactuar · Accionar mecanismo":director.Selected.Prompt):"";
            if(label!=lastLabel){actionText.text=label;lastLabel=label;}
            prompt.alpha=0;prompt.blocksRaycasts=false;button.interactable=false;
            var binding=director.Binding;
            interactionMarker.Present(binding.View,available?PrologueInteractionDirector.FocusPoint(director.Selected)+Vector3.up*.55f:Vector3.zero,binding.Player.transform,available?director.Selected.Prompt:null,key,available);
            var goal=director.MechanismActivated?contact!=null?contact.Approach:null:null;
            if(!director.MechanismActivated)foreach(var node in director.Targets)if(node.Kind==PrologueInteractionKind.Mechanism){goal=node.Approach;break;}
            objectiveMarker.Present(binding.View,goal!=null?goal.position+Vector3.up*1.5f:Vector3.zero,binding.Player.transform,director.MechanismActivated?"Explora la cámara interior":"Encuentra el mecanismo","",director.CanControl&&(!available||director.MechanismActivated)&&goal!=null);
            if(lastNotice!=director.LastObservation){lastNotice=director.LastObservation;noticeText.text=lastNotice;}
            bool show=director.CanControl&&!string.IsNullOrEmpty(lastNotice)&&Time.time-director.ObservationTime<5.5f;
            observation.alpha=Mathf.MoveTowards(observation.alpha,show?1:0,Time.unscaledDeltaTime*4);
        }
        void OnDestroy(){if(canvas!=null)Destroy(canvas.gameObject);}
    }
}
