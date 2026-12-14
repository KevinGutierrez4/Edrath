using Edrath.Exploration;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Ignaroth
{
    public sealed partial class IgnarothFrontier
    {
        readonly IgnarothLandscape[] dungeonViews=new IgnarothLandscape[4];
        public int ActiveDungeon=>Inside?state.Dungeon:-1;
        public int DungeonMechanisms(int id)=>state.MechanismMask(id);
        public IgnarothLandscape DungeonView(int id)=>dungeonViews[id];
        public bool CarryingForgeEnergy=>state.carryingEnergy;
        static readonly string[,] ControlNames={
            {"Abrir ventilacion occidental","Abrir ventilacion oriental","Detonar el frente despejado"},
            {"Activar baluarte occidental","Activar baluarte oriental","Romper el escudo del paso superior"},
            {"Cargar yunque de hornos","Cargar yunque oriental","Cargar yunque del cruce"},
            {"Desactivar conducto occidental","Desactivar conducto oriental","Desactivar conducto superior"}
        };
        Vector3 RestPoint(int id)=>IgnarothDungeonLayout.Origin(id)
            +IgnarothDungeonLayout.Ground(id,new Vector3(-5,0,3));
        string DungeonHeading
        {
            get
            {
                int id=state.Dungeon,mask=state.MechanismMask(id);
                int count=(mask&1)+((mask>>1)&1)+((mask>>2)&1);
                return AtlasCatalogue.Load().Region("ignaroth").sites[id].name+"\n"
                    +(mask==7?"Mecanismos estabilizados · explora la camara final":
                    "Mecanismos "+count+" / 3 · calor "+state.heat.ToString("0")+" / 100")
                    +(state.carryingEnergy?"\nEnergia de la forja transportada":"");
            }
        }
        string DungeonPrompt
        {
            get
            {
                int id=state.Dungeon;
                if(Near(RestPoint(id),2.6f))return "Descansar y guardar · refugio de la mazmorra";
                if(Near(IgnarothDungeonLayout.Entry(id)))return "Salir a Ignaroth";
                if(id==2&&Near(IgnarothDungeonLayout.Origin(id)+IgnarothDungeonLayout.Source(id)))
                    return state.carryingEnergy?"Energia cargada · busca un yunque":"Recoger energia del horno";
                for(int station=0;station<3;station++)
                    if(Near(IgnarothDungeonLayout.Origin(id)+IgnarothDungeonLayout.Station(id,station)))
                        return (state.MechanismMask(id)&(1<<station))!=0?"Mecanismo estabilizado":ControlNames[id,station];
                return null;
            }
        }
        void EnterDungeon(int id)
        {
            if(Edrath.Core.CampaignRegions.Path(4,id)!=gameObject.scene.path){Edrath.Veldrath.CampaignZoneTravel.Go(World,s=>{s.ignaroth.version=2;s.ignaroth.interior=id+1;s.ignaroth.carryingEnergy=false;s.ignaroth.heat=0;});return;}
            bool restoring=state.Dungeon==id;
            state.version=2;state.interior=id+1;
            if(!restoring)state.carryingEnergy=false;
            state.heat=0;damageClock=0;
            if(region!=null)region.SetActive(false);
            foreach(var view in dungeonViews)if(view!=null)view.gameObject.SetActive(false);
            if(dungeonViews[id]==null)
            {
                var root=new GameObject("Ignaroth_Dungeon_"+id);
                SceneManager.MoveGameObjectToScene(root,gameObject.scene);
                root.transform.position=IgnarothDungeonLayout.Origin(id);
                var view=root.AddComponent<IgnarothLandscape>();
                view.BuildDungeon(id);
                dungeonViews[id]=view;
            }
            dungeonViews[id].gameObject.SetActive(true);
            dungeonViews[id].RefreshDungeon(state.MechanismMask(id));
            Warp(IgnarothDungeonLayout.Entry(id)+Vector3.forward*2);
            World.SetNotice(AtlasCatalogue.Load().Region("ignaroth").sites[id].name);
        }
        bool InteractDungeon()
        {
            int id=state.Dungeon;
            if(Near(RestPoint(id),2.6f))return SaveRefuge();
            if(Near(IgnarothDungeonLayout.Entry(id)))
            {
                Edrath.Veldrath.CampaignZoneTravel.Go(World,s=>{s.ignaroth.interior=0;s.ignaroth.carryingEnergy=false;s.ignaroth.heat=0;},IgnarothLayout.Origin+IgnarothLayout.Mouth(id)-Vector3.forward*2);
                return true;
            }
            if(id==2&&Near(IgnarothDungeonLayout.Origin(id)+IgnarothDungeonLayout.Source(id)))
            {state.carryingEnergy=true;World.SetNotice("Energia cargada. Transportala a un yunque sin estabilizar.");return true;}
            for(int station=0;station<3;station++)
            {
                if(!Near(IgnarothDungeonLayout.Origin(id)+IgnarothDungeonLayout.Station(id,station)))continue;
                int mask=state.MechanismMask(id);
                if((mask&(1<<station))!=0){World.SetNotice("Este mecanismo ya esta estabilizado.");return true;}
                if((id==0||id==1)&&station==2&&(mask&3)!=3)
                {World.SetNotice(id==0?"Ventila las dos bolsas de gas antes de detonar.":"Activa ambos baluartes antes de romper el escudo.");return true;}
                if(id==2&&!state.carryingEnergy){World.SetNotice("Recoge energia del horno de entrada.");return true;}
                if(id==2){if(DungeonExposure()>0){World.SetNotice("Espera la fase de enfriamiento del horno.");return true;}state.carryingEnergy=false;}
                state.mechanisms|=1<<(id*3+station);state.heat=Mathf.Max(0,state.heat-30);
                dungeonViews[id].RefreshDungeon(state.MechanismMask(id));
                World.SetNotice(state.MechanismMask(id)==7?"Paso a la camara final liberado.":ControlNames[id,station]+" · completado");
                return true;
            }
            return false;
        }
        float DungeonExposure()
        {
            int id=state.Dungeon;
            var local=transform.position-IgnarothDungeonLayout.Origin(id);
            for(int station=0;station<3;station++)
            {
                if(Vector3.ProjectOnPlane(local-IgnarothDungeonLayout.Station(id,station),Vector3.up).sqrMagnitude>100)continue;
                if(id==0&&station<2&&(state.MechanismMask(id)&(1<<station))==0)return 7;
                if(id==2&&dungeonViews[id].Clock%10<3)return 8;
                if(id==3&&(state.MechanismMask(id)&(1<<station))==0)return 5;
            }
            return 0;
        }
        void TickDungeon()
        {
            var view=dungeonViews[state.Dungeon];
            if(view==null)return;
            view.Tick(Camera.main,transform,Active,Time.deltaTime);
            view.RefreshDungeon(state.MechanismMask(state.Dungeon));
        }
    }
}
