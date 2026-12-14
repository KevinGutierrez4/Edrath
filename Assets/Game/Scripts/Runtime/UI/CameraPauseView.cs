using Edrath.CameraSystem;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Edrath.UI
{
    public interface ICampaignPage
    {
        string PageTitle { get; }
        int PageSlot { get; }
        bool OpenPage();
    }

    public sealed class CameraPauseView : MonoBehaviour
    {
        private ThirdPersonOrbitControl control;

        private UnityEngine.UI.Button menu;
        public static CameraPauseView Open(ThirdPersonOrbitControl owner)
        {
            // A cold prologue checkpoint may precede the first interaction prompt,
            // which otherwise creates its UI event system. Pause must be usable now.
            if(EventSystem.current==null){var events=new GameObject("PauseInputEvents",typeof(EventSystem),typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));SceneManager.MoveGameObjectToScene(events,owner.gameObject.scene);events.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();}
            var canvas=PrototypeUiFactory.Overlay("PauseAndCamera",160);SceneManager.MoveGameObjectToScene(canvas.gameObject,owner.gameObject.scene);
            var view=canvas.gameObject.AddComponent<CameraPauseView>();view.control=owner;view.Build();return view;
        }
        private RectTransform Row(Transform parent,int i)=>PrototypeUiFactory.Rect("Row"+i,parent,new Vector2(0,1),Vector2.one,new Vector2(4,-i*48-42),new Vector2(-4,-i*48));
        private void Build()
        {
            gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color32(17,21,29,255);
            var panel=PrototypeUiFactory.Rect("PausePanel",transform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-410,-310),new Vector2(410,310));
            PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Title",panel,new Vector2(.09f,.88f),Vector2.one,Vector2.zero,new Vector2(0,-16)),"Text","EDRATH   /   PAUSA",27);

            var left=PrototypeUiFactory.Rect("Actions",panel,new Vector2(.026f,.04f),new Vector2(.46f,.87f),Vector2.zero,Vector2.zero);
            var right=PrototypeUiFactory.Rect("Settings",panel,new Vector2(.50f,.04f),new Vector2(.974f,.87f),Vector2.zero,Vector2.zero);
            var resume=PrototypeUiFactory.Button(Row(left,0),"ResumeWorld","Continuar",control.ResumeWorld);
            var customize=PrototypeUiFactory.Button(Row(left,1),"CustomizeCharacter","Personalizar",control.OpenAppearance);customize.interactable=control.CanOpenCharacterMenus;
            bool campaign=Bootstrap.Instance!=null&&Bootstrap.Instance.IsWorldCampaign;
            if(!campaign){var arsenal=PrototypeUiFactory.Button(Row(left,2),"OpenArsenal","Equipamiento",control.OpenArsenal);arsenal.interactable=control.CanOpenCharacterMenus;}
            int offset=campaign?3:2;
            menu=PrototypeUiFactory.Button(Row(left,8-offset),"MainMenu","Salir al menú principal",ConfirmExit);menu.interactable=Bootstrap.Instance!=null;
            PrototypeUiFactory.Button(Row(left,5-offset),"GameOptions","Opciones",()=>EdrathOptionsView.Open());
            PrototypeUiFactory.Button(Row(left,6-offset),"PlayerGuide","Guía · controles y aprendizaje",()=>Edrath.Learning.PlayerGuideView.Open());

            PrototypeUiFactory.Button(Row(left,7-offset),"OpenBestiary","Bestiario",()=>Edrath.Learning.PlayerGuideView.Open().SelectSection(5));
            if(campaign){
                var slots=new bool[3];
                foreach(var root in gameObject.scene.GetRootGameObjects())
                foreach(var page in root.GetComponentsInChildren<ICampaignPage>()){
                    int i=page.PageSlot;
                    if(slots[i]||page is not MonoBehaviour owner||!owner.isActiveAndEnabled)continue;
                    slots[i]=true;
                    var pos=PrototypeUiFactory.Rect("Page"+i,panel,Vector2.zero,Vector2.zero,
                        new Vector2(26+i*257,40),new Vector2(280+i*257,88));
                    var button=PrototypeUiFactory.Button(pos,"CampaignPage"+i,page.PageTitle,()=>{
                        if(owner!=null&&owner.isActiveAndEnabled)control.OpenCampaignPage(page);
                    });
                    button.interactable=control.CanOpenCharacterMenus;
                }
            }
            var p=control.Settings;
            Adjust(Row(right,0),"SensitivityX",()=>"Sensibilidad X "+p.MouseSensitivity.x.ToString("0.00"),d=>p.MouseSensitivity.x=Mathf.Clamp(p.MouseSensitivity.x+d*.02f,.01f,2));
            Adjust(Row(right,1),"SensitivityY",()=>"Sensibilidad Y "+p.MouseSensitivity.y.ToString("0.00"),d=>p.MouseSensitivity.y=Mathf.Clamp(p.MouseSensitivity.y+d*.02f,.01f,2));
            Adjust(Row(right,2),"StickSpeed",()=>"Velocidad de stick "+p.StickSpeed.x.ToString("0"),d=>p.StickSpeed=new Vector2(Mathf.Clamp(p.StickSpeed.x+d*10,10,720),Mathf.Clamp(p.StickSpeed.y+d*10,10,720)));
            Adjust(Row(right,3),"Distance",()=>"Distancia "+p.Distance.ToString("0.0"),d=>p.Distance=Mathf.Clamp(p.Distance+d*.5f,2,12));
            Adjust(Row(right,4),"Height",()=>"Altura "+p.Height.ToString("0.00"),d=>p.Height=Mathf.Clamp(p.Height+d*.25f,.5f,5));
            Toggle(Row(right,5),"InvertY",()=>"Invertir vertical: "+(p.InvertY?"sí":"no"),()=>p.InvertY=!p.InvertY);
            Toggle(Row(right,6),"Recenter",()=>"Recentrado: "+(p.Recenter?"sí":"no"),()=>p.Recenter=!p.Recenter);
            PrototypeUiFactory.Label(Row(right,8),"Help","Ratón / stick derecho: mirar\nEsc / Start: pausa",17);
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(resume.gameObject);
        }
        void ConfirmExit()
        {
            var panel=transform.Find("PausePanel");
            panel.gameObject.SetActive(false);
            var sheet=PrototypeUiFactory.Rect("ConfirmExit",transform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-258,-98),new Vector2(258,98));
            EdrathUiTheme.Frame(sheet,EdrathUiTheme.Ink,EdrathUiTheme.Brass);
            InkboundArt.Style(GetComponent<Canvas>());
            var prompt=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Question",sheet,new Vector2(.05f,.55f),new Vector2(.95f,.95f),Vector2.zero,Vector2.zero),"Message","¿Salir al menú principal?\nPerderás el progreso sin guardar.",19);
            prompt.alignment=TextAnchor.MiddleCenter;
            var back=PrototypeUiFactory.Button(PrototypeUiFactory.Rect("Back",sheet,new Vector2(.08f,.15f),new Vector2(.48f,.42f),Vector2.zero,Vector2.zero),"Stay","Cancelar",()=>{
                sheet.gameObject.SetActive(false);Destroy(sheet.gameObject);panel.gameObject.SetActive(true);
                EventSystem.current.SetSelectedGameObject(menu.gameObject);
            });
            PrototypeUiFactory.Button(PrototypeUiFactory.Rect("Leave",sheet,new Vector2(.52f,.15f),new Vector2(.92f,.42f),Vector2.zero,Vector2.zero),"ConfirmLeave","Salir",control.ReturnToMenu);
            InkboundArt.Style(GetComponent<Canvas>());
            EventSystem.current.SetSelectedGameObject(back.gameObject);
        }
        private void Adjust(RectTransform row,string name,System.Func<string> text,System.Action<float> change)
        {
            var label=PrototypeUiFactory.Label(row,"Value",text(),17);label.rectTransform.anchorMax=new Vector2(.72f,1);
            var minus=PrototypeUiFactory.Rect("Minus",row,new Vector2(.73f,0),new Vector2(.85f,1),Vector2.zero,Vector2.zero);
            var plus=PrototypeUiFactory.Rect("Plus",row,new Vector2(.87f,0),Vector2.one,Vector2.zero,Vector2.zero);
            void Set(float d){change(d);control.Settings.Validate();Edrath.Learning.LearningPreferences.SaveCamera(control.Settings);label.text=text();}
            PrototypeUiFactory.Button(minus,name+"Minus","−",()=>Set(-1));PrototypeUiFactory.Button(plus,name+"Plus","+",()=>Set(1));
        }
        private void Toggle(RectTransform row,string name,System.Func<string> text,System.Action change)
        {
            UnityEngine.UI.Text label=null;var button=PrototypeUiFactory.Button(row,name,text(),()=>{change();control.Settings.Validate();Edrath.Learning.LearningPreferences.SaveCamera(control.Settings);label.text=text();});label=button.GetComponentInChildren<UnityEngine.UI.Text>();label.fontSize=17;
        }

    }
}
