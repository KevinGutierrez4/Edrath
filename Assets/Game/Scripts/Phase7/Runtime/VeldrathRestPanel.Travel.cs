using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Edrath.Veldrath
{
    public sealed partial class VeldrathRestPanel
    {
        RectTransform routes;
        Button travel,back,confirm;
        Text routeInfo;
        RestPoint target;
        readonly Button[] stops=new Button[5];
        public bool Browsing=>routes!=null&&routes.gameObject.activeSelf;
        public bool Exterior=>World!=null&&World.Ready&&World.Host.IsCampaign&&World.Canonical!=null&&World.Canonical.RegionalEntrancesReady&&!World.Canonical.InSanctuary&&World.Canonical.LocalDungeonIndex<0;
        static string Key(string id)=>"waypoint."+id;
        static int Slot(string id)=>id=="veldrath-town-plaza"?0:VeldrathRegionalLocations.EntranceRestIndex(id)<0?-1:1+VeldrathRegionalLocations.EntranceRestIndex(id);
        static string NameOf(int slot)=>slot==0?"Plaza del asentamiento":VeldrathRegionalLocations.DungeonName(slot-1);
        RestPoint Stop(int slot)=>System.Array.Find(World.RestPoints,p=>p!=null&&Slot(p.Id)==slot);
        public bool MapStop(int slot,out Vector3 point,out string label)
        {
            point=default;label=null;
            if(!Discovered(slot))return false;
            point=Stop(slot).transform.position;label=NameOf(slot);return true;
        }
        public bool Discovered(int slot)=>Exterior&&slot>=0&&slot<5&&Stop(slot) is RestPoint p&&World.Host.Actor.Session.VeldrathFact(Key(p.Id));
        internal void Discover(RestPoint p)
        {
            if(Exterior&&p!=null&&Slot(p.Id)>=0&&World.Host.Actor.Session.RecordVeldrathFact(Key(p.Id)))
                World.SetNotice("Viaje rápido disponible · "+NameOf(Slot(p.Id)));
        }
        float scanAt;
        void Scan()
        {
            if(!Exterior||Time.time<scanAt||Time.timeScale<=0||World.Host.Panel.IsOpen||!World.Host.Arena.PlayerVitals.Alive)return;
            scanAt=Time.time+.35f;
            var p=World.NearestRest();
            if(p!=null)Discover(p);
            var checkpoint=World.Host.CheckpointId;
            if(!string.IsNullOrEmpty(checkpoint)&&Slot(checkpoint)>=0&&!Discovered(Slot(checkpoint)))Discover(Stop(Slot(checkpoint)));
        }
        bool Safe()
        {
            var h=World.Host;
            return Exterior&&Time.timeScale>0&&h.Arena.PlayerVitals.Alive&&h.Arena.State!=ArenaState.Fighting
                &&h.Actor.Use.Phase==InventoryUsePhase.Idle&&!h.Arena.Player.GetComponent<CharacterActions>().Busy;
        }
        void BuildRoutes()
        {
            routes=PrototypeUiFactory.Rect("Waypoints",transform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-280,-247),new Vector2(280,247));
            InkboundArt.ReadingSurface(routes);
            PrototypeUiFactory.Label(Row(routes,"Heading",432,482),"Heading","VELDRATH  ·  Viaje rápido",24).alignment=TextAnchor.MiddleCenter;
            routeInfo=PrototypeUiFactory.Label(Row(routes,"Info",369,430),"Hint","",17);routeInfo.alignment=TextAnchor.MiddleCenter;
            for(int i=0;i<5;i++){
                int k=i;stops[i]=PrototypeUiFactory.Button(Row(routes,"Stop"+i,315-51*i,361-51*i),"Destination"+i,"",()=>SelectStop(k));
            }
            confirm=PrototypeUiFactory.Button(Row(routes,"Go",61,106),"TravelConfirm","Confirmar viaje",()=>Travel());
            back=PrototypeUiFactory.Button(Row(routes,"Return",10,55),"TravelBack","Volver",()=>{
                if(Point==null){Close();return;}
                routes.gameObject.SetActive(false);panel.gameObject.SetActive(true);Focus(travel);
            });
            routes.gameObject.SetActive(false);
        }
        static void Focus(Button b){if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(b.gameObject);}
        public bool Routes()
        {
            if(!Safe()){World.SetNotice("Viaje rápido no disponible ahora.");return false;}
            if(Point==null&&!World.Host.Panel.BeginContext("Viaje rápido"))return false;
            if(routes==null)BuildRoutes();
            panel.gameObject.SetActive(false);shade.enabled=true;routes.gameObject.SetActive(true);
            target=null;confirm.interactable=false;
            routeInfo.text="Acercate a cada descanso para activarlo.\nViajar no cura ni guarda la partida.";
            Button first=null;
            for(int i=0;i<5;i++){
                var p=Stop(i);bool known=Discovered(i);
                float distance=p?Vector3.Distance(World.Host.Actor.transform.position,p.transform.position):0;
                stops[i].interactable=known&&distance>2.2f;
                stops[i].GetComponentInChildren<Text>().text=known?NameOf(i)+(distance<=2.2f?"  ·  Acá":"  ·  "+Mathf.RoundToInt(distance)+" m"):"Sin descubrir";
                if(!first&&stops[i].interactable)first=stops[i];
            }
            Focus(first?first:back);return true;
        }
        public bool SelectStop(int slot)
        {
            if(!Browsing||!Discovered(slot)||!stops[slot].interactable)return false;
            target=Stop(slot);routeInfo.text="¿Viajar a "+NameOf(slot)+"?\nSe conserva tu último guardado.";
            confirm.interactable=true;Focus(confirm);return true;
        }
        public bool Travel()
        {
            if(!Browsing||target==null||!World.Host.Panel.IsOpen||!Safe()||!Discovered(Slot(target.Id))||target!=Stop(Slot(target.Id)))return false;
            var dest=target.transform.position;
            var arena=World.Host.Arena;
            if(!NavMesh.SamplePosition(dest,out var hit,1.5f,NavMesh.AllAreas)||
                Physics.CheckCapsule(hit.position+Vector3.up*.42f,hit.position+Vector3.up*1.45f,.28f,arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore)){
                routeInfo.text="El punto de llegada está obstruido.";return false;
            }
            var name=NameOf(Slot(target.Id));
            var facing=arena.Player.transform.rotation;
            Close();
            arena.Player.Teleport(hit.position+Vector3.up*.035f,facing);
            Physics.SyncTransforms();arena.Binding.CameraRig.SnapToTarget();
            World.SetNotice(name);return true;
        }
    }
}
