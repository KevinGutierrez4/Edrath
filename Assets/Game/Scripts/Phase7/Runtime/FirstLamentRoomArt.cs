using System.Collections;
using System.Linq;
using Edrath.UI;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Presentation only. Collision, navigation, actions and campaign state remain with their existing owners.
    public sealed class FirstLamentRoomArt:MonoBehaviour
    {
        public GameObject VisualRoot;
        public Renderer[] LegacyRenderers;
        public bool[] LegacyEnabled;
        public int AuthoredTriangles,ReusedTriangles,FloorCells,WallSections;
        public bool Polished=true;
        public bool Ready{get;private set;}
        UnityEngine.UI.Text journal;
        TextMesh portal,mural;
        string portalText;
        string muralText;
        float portalSize;
        float muralSize;
        Vector3 portalPosition;
        Vector3 muralPosition;
        GameObject controls,help;
        RectTransform controlsRect;
        UnityEngine.UI.Text controlsText;
        int controlsFont;
        Vector2 controlsMin,controlsMax;
        bool controlsActive,journalEnabled,muralEnabled,showHelp;
        VeldrathWorldDirector owner;
        UnityEngine.UI.Text progress;
        int displayedProgress=-1;

        void Awake(){SetPolished(Polished);}
        void OnEnable(){SetPolished(Polished);}
        IEnumerator Start()
        {
            VeldrathWorldDirector world=null;
            while(world==null||!world.Ready||world.Canonical==null){world=FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene==gameObject.scene);yield return null;}
            foreach(var root in gameObject.scene.GetRootGameObjects())
            {
                if(root.name=="RegionalDungeonJournal")journal=root.GetComponentsInChildren<UnityEngine.UI.Text>(true).FirstOrDefault(t=>t.name=="Objective");
                if(root.name=="ReturnToVeldrath")portal=root.GetComponentInChildren<TextMesh>();
                if(root.name=="FirstLamentMural")mural=root.GetComponentInChildren<TextMesh>();
                if(root.name=="Phase4CombatHud")controls=root.transform.Find("Controls")?.gameObject;
            }
            owner=world;
            if(journal!=null)
            {
                journalEnabled=journal.enabled;
                progress=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("DungeonProgressSummary",journal.canvas.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(16,-174),new Vector2(238,-150)),"Progress","",13);
            }
            if(mural!=null){muralEnabled=mural.GetComponent<Renderer>().enabled;muralText=mural.text;muralSize=mural.characterSize;muralPosition=mural.transform.localPosition;}
            if(portal!=null){portalText=portal.text;portalSize=portal.characterSize;portalPosition=portal.transform.localPosition;}
            if(controls!=null)
            {
                controlsActive=controls.activeSelf;controlsRect=controls.GetComponent<RectTransform>();controlsMin=controlsRect.offsetMin;controlsMax=controlsRect.offsetMax;controlsText=controls.GetComponentInChildren<UnityEngine.UI.Text>(true);controlsFont=controlsText.fontSize;
                var rect=PrototypeUiFactory.Rect("DungeonHelpToggle",controls.transform.parent,Vector2.one,Vector2.one,new Vector2(-182,-44),new Vector2(-16,-16));help=rect.gameObject;
                PrototypeUiFactory.Button(rect,"ToggleHelp","Controles",()=>{showHelp=!showHelp;ApplyUi();});
            }
            Ready=true;ApplyUi();
        }
        void LateUpdate(){UpdateProgress();if(Ready&&Polished&&showHelp)FitControlsLayout();}
        void FitControlsLayout()
        {
            if(controlsRect==null||controlsText==null)return;
            // Prefer readable width before adding lines, and preserve the bottom edge
            // above the existing inventory launcher. No font shrinking or input changes.
            float horizontalPadding=controlsText.rectTransform.offsetMin.x-controlsText.rectTransform.offsetMax.x;
            var parent=controlsRect.parent as RectTransform;
            float available=parent!=null?Mathf.Max(166,parent.rect.width-32):1280;
            float width=Mathf.Min(available,Mathf.Max(320,Mathf.Ceil(controlsText.preferredWidth)+horizontalPadding));
            controlsRect.offsetMin=new Vector2(controlsMax.x-width,controlsRect.offsetMin.y);
            float padding=controlsText.rectTransform.offsetMin.y-controlsText.rectTransform.offsetMax.y;
            float height=Mathf.Max(182,Mathf.Ceil(controlsText.preferredHeight)+padding);
            controlsRect.offsetMin=new Vector2(controlsMax.x-width,-232);
            controlsRect.offsetMax=new Vector2(controlsMax.x,-232+height);
        }
        void UpdateProgress(){if(progress!=null&&owner!=null&&owner.Canonical!=null){int count=owner.Canonical.Facts.PreviousDungeonsCompleted;if(count!=displayedProgress){displayedProgress=count;progress.text="Mazmorras previas: "+count+"/3";}}}
        public void SetPolished(bool visible)
        {
            Polished=visible;if(VisualRoot!=null)VisualRoot.SetActive(visible);
            if(LegacyRenderers!=null)for(int i=0;i<LegacyRenderers.Length;i++)if(LegacyRenderers[i]!=null)LegacyRenderers[i].enabled=!visible&&LegacyEnabled[i];
            if(Ready)ApplyUi();
        }
        void ApplyUi()
        {
            if(journal!=null)journal.enabled=!Polished&&journalEnabled;
            if(progress!=null)progress.enabled=Polished;UpdateProgress();
            if(mural!=null){mural.GetComponent<Renderer>().enabled=muralEnabled;mural.text=Polished?"Lectura del mural":muralText;mural.characterSize=Polished?.035f:muralSize;mural.transform.localPosition=Polished?new Vector3(0,.25f,0):muralPosition;}
            if(portal!=null){portal.text=Polished?"Salida a Veldrath":portalText;portal.characterSize=Polished?.035f:portalSize;portal.transform.localPosition=Polished?new Vector3(0,2.45f,0):portalPosition;}
            if(help!=null)help.SetActive(Polished);
            if(controls!=null){controls.SetActive(Polished?showHelp:controlsActive);controlsRect.offsetMin=Polished?new Vector2(controlsMin.x,-232):controlsMin;controlsRect.offsetMax=Polished?new Vector2(controlsMax.x,-50):controlsMax;controlsText.fontSize=Polished?13:controlsFont;}
            if(Polished&&showHelp)FitControlsLayout();
        }
        void OnDisable()
        {
            if(!Ready)return;bool preference=Polished;Polished=false;ApplyUi();Polished=preference;
            if(LegacyRenderers!=null)for(int i=0;i<LegacyRenderers.Length;i++)if(LegacyRenderers[i]!=null)LegacyRenderers[i].enabled=LegacyEnabled[i];
        }
    }
}
