using System;
using Edrath.Enemies;
using Edrath.Inventory;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaFrontier
    {
        readonly EnemyActor[] expeditionEnemies=new EnemyActor[8];
        readonly NivoriaDungeonPresentation[] expeditionViews=new NivoriaDungeonPresentation[4];
        public static Vector3 DungeonInteriorOrigin(int id)=>id==0?GalleryOrigin:RegionalOrigin(id);
        public static Vector3 ExpeditionStation(int id,int step)=>DungeonInteriorOrigin(id)+NivoriaDungeonLayouts.WingRoom(id,step)+Vector3.up*.05f;
        public static Vector3 ExpeditionReward(int id)=>DungeonInteriorOrigin(id)+NivoriaDungeonLayouts.WingRoom(id,2)+new Vector3(0,.05f,8);
        public static Vector3 ExpeditionHearth(int id)=>DungeonInteriorOrigin(id)+NivoriaDungeonLayouts.WingRoom(id,1)+new Vector3(-8,.05f,-4);
        bool ExpeditionWarmth=>ActiveExpedition>=0&&Near(ExpeditionHearth(ActiveExpedition),4);
        public static bool DungeonExpeditionContains(Vector3 p)=>p.y>=-3&&p.y<=18&&p.x>=-175&&p.x<=-40&&p.z>=-40&&p.z<=105;
        int ActiveExpedition=>!Inside||InPermafrostAscent?-1:InGallery?0:state.dungeon>0?state.dungeon:-1;
        int ExpeditionSteps(int id)=>(state.dungeonWingMask>>(id*3))&7;
        static readonly string[,] StationNames={
            {"Liberar el cabrestante de carga","Bombear la sentina","Recuperar el registro del capitán"},
            {"Ajustar el planetario","Calibrar la lente glacial","Reconstruir la carta del cielo quieto"},
            {"Fijar la cadena de descenso","Estabilizar el santuario de las corrientes","Asegurar el anclaje del abismo"},
            {"Recordar al primer portador","Restituir el nombre borrado","Encender la memoria del sepulcro"}};
        string DungeonExpeditionPrompt {
            get {int id=ActiveExpedition;if(id<0)return null;
                for(int s=0;s<3;s++)if(Near(ExpeditionStation(id,s),2.8f))return (ExpeditionSteps(id)&(1<<s))!=0?"Expedición · mecanismo restaurado":StationNames[id,s];
                if(Near(ExpeditionReward(id),2.8f))return (state.dungeonWingRewardMask&(1<<id))!=0?"Archivo recuperado":"Abrir el depósito de la expedición";
                return null;}
        }
        bool InteractDungeonExpedition()
        {
            int id=ActiveExpedition;if(id<0)return false;
            for(int s=0;s<3;s++)if(Near(ExpeditionStation(id,s),2.8f)){
                int old=ExpeditionSteps(id);if((old&(1<<s))!=0){World.SetNotice("El mecanismo ya permanece restaurado.");return true;}
                if(old!=((1<<s)-1)){World.SetNotice("Sigue las señales de la expedición y restaura primero la sala anterior.");return true;}
                foreach(var enemy in expeditionEnemies)if(enemy!=null&&enemy.isActiveAndEnabled&&enemy.Vitals.Alive&&Vector3.Distance(enemy.transform.position,transform.position)<10){World.SetNotice("Despeja la sala antes de utilizar el mecanismo.");return true;}
                if(id==2&&state.freezeRemaining<=0&&s>0){state.freezeRemaining=20;World.SetNotice("La corriente congela el anclaje durante 20 s. Vuelve a fijarlo antes del deshielo.");return true;}
                state.dungeonWingMask|=1<<(id*3+s);
                if(id==0&&s==1)state.water=Mathf.Max(0,state.water-.5f);
                if(id==2)state.freezeRemaining=Mathf.Min(40,state.freezeRemaining+20);
                World.SetNotice(StationNames[id,s]+" · completado. "+(s==2?"El depósito de la expedición está disponible.":"Continúa hacia la siguiente cámara."));return true;
            }
            if(!Near(ExpeditionReward(id),2.8f))return false;
            if(ExpeditionSteps(id)!=7){World.SetNotice("Restaura las tres salas para recuperar el depósito.");return true;}
            string key="campaign:f10:expedition:"+id;var bag=World.Host.Actor.Session;
            if(bag.HasClaimed(key)||bag.Claim(key,500,new[]{new ItemStack("material.region.2",3),new ItemStack("material.coins",50),new ItemStack("potion.thermal",1)})){state.dungeonWingRewardMask|=1<<id;World.SetNotice("Depósito recuperado · materiales, monedas y tónico térmico. El progreso se conserva al descansar.");}else World.SetNotice("Libera espacio en el inventario; el depósito permanece disponible.");return true;
        }
        void BuildDungeonExpeditions()
        {
            for(int id=0;id<4;id++){
                if(!IncludeZone(id))continue;var parent=id==0?gallery.transform:regionalRooms[id-1].transform;
                expeditionViews[id]=landscape.SpatialWing(DungeonInteriorOrigin(id)-Origin,id,parent);
                for(int s=0;s<3;s++)Sign(StationNames[id,s],ExpeditionStation(id,s)-Origin+Vector3.up*3);
                Sign("Depósito de la expedición",ExpeditionReward(id)-Origin+Vector3.up*2.3f);
            }
        }
        void TickDungeonExpeditions(bool active)
        {
            int id=ActiveExpedition;
            for(int d=0;d<4;d++)if(expeditionViews[d]!=null)expeditionViews[d].Tick(active&&id==d,ExpeditionSteps(d),(state.dungeonWingRewardMask&(1<<d))!=0,Time.deltaTime);
            if(id>=0)for(int i=0;i<2;i++){
                int n=id*2+i;if((state.dungeonWingDefeatedMask&(1<<n))==0&&expeditionEnemies[n]==null){
                    int family=id==0?1:id==1?4:id==2?2:0;var profile=NivoriaFamilies.Profile(family);profile.PatrolOffsets=Array.Empty<Vector3>();profile.PatrolWaits=Array.Empty<float>();profile.SightRange=8;profile.KeepSightRange=11;profile.LeashRadius=10;profile.Validate();additionalProfiles.Add(profile);
                    var parent=id==0?gallery.transform:regionalRooms[id-1].transform;
                    expeditionEnemies[n]=NivoriaRegionalActors.Spawn(profile,parent,ExpeditionStation(id,i)+new Vector3(5,0,4),World.Host.Arena,(ulong)(130000+n));
                }
            }
            for(int n=0;n<8;n++){
                var e=expeditionEnemies[n];if(e==null)continue;bool here=id==n/2;
                if(!e.Vitals.Alive)state.dungeonWingDefeatedMask|=1<<n;
                bool visible=here&&((state.dungeonWingDefeatedMask&(1<<n))==0||Time.time-e.DeathAt<.85f);if(e.gameObject.activeSelf!=visible)e.gameObject.SetActive(visible);
                e.Brain.enabled=active&&here||(Time.timeScale<=0&&vitals.Alive&&here);if(!active||!here){e.Mover.Suspend(true);if(!vitals.Alive||Time.timeScale>0)e.Attack.Cancel();}
            }
        }
        void ResetDungeonExpeditions(){for(int i=0;i<8;i++){if(expeditionEnemies[i]!=null){expeditionEnemies[i].gameObject.SetActive(false);Destroy(expeditionEnemies[i].gameObject);}expeditionEnemies[i]=null;}}
    }
}
