using Edrath.Persistence;
using Edrath.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
namespace Edrath.Veldrath
{
    // InventoryPanel retains the sole modal lease for pointer and gameplay input.
    public sealed partial class VeldrathRestPanel:MonoBehaviour
    {
        public VeldrathWorldDirector World{get;private set;}
        public RestPoint Point{get;private set;}
        public bool Opened=>Point!=null||Browsing;
        RectTransform panel;UnityEngine.UI.Image shade;UnityEngine.UI.Text feedback,title;UnityEngine.UI.Button save,close;
        public static VeldrathRestPanel Create(VeldrathWorldDirector world)
        {
            var canvas=PrototypeUiFactory.Overlay("VeldrathRestPanel",151);SceneManager.MoveGameObjectToScene(canvas.gameObject,world.gameObject.scene);var view=canvas.gameObject.AddComponent<VeldrathRestPanel>();view.World=world;view.shade=canvas.gameObject.AddComponent<UnityEngine.UI.Image>();view.shade.color=new Color32(5,9,12,210);view.shade.enabled=false;
            view.panel=PrototypeUiFactory.Rect("RestPanel",canvas.transform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-280,-170),new Vector2(280,170));Edrath.UI.InkboundArt.ReadingSurface(view.panel);
            view.title=PrototypeUiFactory.Label(Row(view.panel,"Title",260,320),"Text","Descanso",25);view.title.alignment=TextAnchor.MiddleCenter;
            var desc=PrototypeUiFactory.Label(Row(view.panel,"Description",200,258),"Text","Recupera hasta un 25 % cada 120 s.\nGuarda el progreso de esta zona.",18);desc.alignment=TextAnchor.MiddleCenter;
            view.save=PrototypeUiFactory.Button(Row(view.panel,"Save",144,190),"WorldRestSave","Descansar y guardar",()=>{if(Time.unscaledTime<view.nextPress)return;view.nextPress=Time.unscaledTime+1.5f;bool ok=world.TryRest(view.Point,out var error);view.feedback.text=ok?world.Notice:error??"No se pudo guardar.";});
            PrototypeUiFactory.Button(Row(view.panel,"Load",90,136),"WorldRestLoad","Cargar último descanso",()=>{view.Close();world.LoadSaved();});
            view.close=PrototypeUiFactory.Button(Row(view.panel,"Close",36,82),"WorldRestClose",world.Canonical!=null&&world.Canonical.LocalDungeonIndex>=0?"Volver a la mazmorra":world.Canonical!=null&&world.Canonical.InSanctuary?"Volver al Santuario":"Volver al bosque",view.Close);
            view.travel=PrototypeUiFactory.Button(Row(view.panel,"Way",198,242),"Waypoints","Viaje rápido",()=>view.Routes());view.travel.transform.parent.gameObject.SetActive(false);view.description=desc;view.feedback=PrototypeUiFactory.Label(Row(view.panel,"Result",4,34),"Text","",14);view.feedback.alignment=TextAnchor.MiddleCenter;view.panel.gameObject.SetActive(false);world.Host.Panel.ContextClosed+=view.Closed;return view;
        }
        static RectTransform Row(Transform p,string name,float bottom,float top)=>PrototypeUiFactory.Rect(name,p,Vector2.zero,Vector2.zero,new Vector2(22,bottom),new Vector2(538,top));
        public bool Open(RestPoint point)
        {
            if(point==null||point!=World.NearestRest()||World.Host.Arena.State==Edrath.Enemies.ArenaState.Fighting||!World.Host.Panel.BeginContext("Descanso"))return false;
            Discover(point);travel.transform.parent.gameObject.SetActive(Exterior);description.gameObject.SetActive(!Exterior);Point=point;title.text=point.Id=="veldrath-town-plaza"?"Plaza del asentamiento":World.Canonical!=null&&World.Canonical.LocalDungeonIndex>=0?World.Canonical.PlaceName:World.Canonical!=null&&World.Canonical.InSanctuary?(point.Id=="sanctuary-entry"?"Entrada del Santuario":"Umbral del Ciervo"):point.Id=="reference-entry"?"Entrada del bosque":"Claro del bosque";if(Exterior&&Slot(point.Id)>=0)title.text=NameOf(Slot(point.Id));close.GetComponentInChildren<UnityEngine.UI.Text>().text=point.Id=="veldrath-town-plaza"?"Volver a la plaza":World.Canonical!=null&&World.Canonical.LocalDungeonIndex>=0?"Volver a la mazmorra":World.Canonical!=null&&World.Canonical.InSanctuary?"Volver al Santuario":"Volver al bosque";feedback.text="";shade.enabled=true;panel.gameObject.SetActive(true);if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(save.gameObject);return true;
        }
        UnityEngine.UI.Text description;public void Close()=>World.Host.Panel.Close();
        void Closed(){Point=null;target=null;if(routes)routes.gameObject.SetActive(false);if(shade!=null)shade.enabled=false;if(panel!=null)panel.gameObject.SetActive(false);}
        float nextPress;
        int shownTime=-1;
        void Update()
        {
            if(panel!=null){var size=((RectTransform)transform).rect.size;panel.localScale=Vector3.one*Mathf.Max(.1f,Mathf.Min(1,(size.x-24)/560,(size.y-24)/340));}
            if(Opened&&World.Host.Arena.PlayerVitals!=null){
                int seconds=World.Host.Arena.PlayerVitals.RestRemaining;
                if(seconds!=shownTime){
                    shownTime=seconds;
                    save.GetComponentInChildren<UnityEngine.UI.Text>().text=seconds>0?"Solo guardar · descanso en "+seconds+" s":"Descansar (+25 %) y guardar";
                }
            }
            Scan();if(Browsing){var s=((RectTransform)transform).rect.size;routes.localScale=Vector3.one*Mathf.Clamp(Mathf.Min((s.x-24)/560,(s.y-24)/494),.1f,1);if(!Safe())Close();}else if(Opened&&(World.NearestRest()!=Point||!World.Host.Arena.PlayerVitals.Alive))Close();
        }
        void OnDestroy(){if(World!=null&&World.Host!=null&&World.Host.Panel!=null)World.Host.Panel.ContextClosed-=Closed;}
    }
}
