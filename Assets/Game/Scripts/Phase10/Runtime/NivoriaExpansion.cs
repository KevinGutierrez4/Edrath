using System;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Exploration;
using Edrath.Inventory;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Nivoria
{
    public sealed partial class NivoriaFrontier
    {
        public static Vector3 GalleryOrigin=>Origin+Vector3.right*250;
        public static Vector3 GalleryBossPoint=>GalleryOrigin+NivoriaSpatialPlans.Boss(0);
        public static Vector3 GalleryRewardPoint=>GalleryOrigin+NivoriaSpatialPlans.Reward(0);
        public static Vector3 GalleryEntry=>GalleryOrigin+NivoriaSpatialPlans.Entry(0);
        public static Vector3 GalleryHearth=>GalleryOrigin+NivoriaSpatialPlans.Hearth(0);
        public static Vector3 WolfDen=>Origin+NivoriaAtlasLayout.FromUV(new Vector2(.5f,.245f),.05f);
        public static Vector3 IceSeal(int i)=>GalleryOrigin+NivoriaSpatialPlans.Mechanism(0,i);
        public static Vector3 DrainValve(int i)=>GalleryOrigin+NivoriaSpatialPlans.Drain(i);
        public bool InGallery=>state.galleryInside;
        void RecordDefeatLevel(int slot,EnemyActor actor)
        {
            int delta=actor.Level-EnemyProgression.ReferenceLevel(actor.Definition.Id);
            state.RecordRewardOffset(slot,Mathf.Clamp(delta,-9,9));
        }
        public EnemyActor Wolf=>wolf;
        public EnemyActor Captain=>captain;
        public int MeltingIndex=>melting;
        NivoriaSettlement settlement;NivoriaLandscape landscape;NivoriaWeather weather;GameObject gallery;
        readonly GameObject[] seals=new GameObject[3];GameObject flood;
        NivoriaGalleryPresentation galleryPresentation;
        EnemyActor wolf,captain;EnemyDefinition wolfProfile,captainProfile;
        int melting=-1,lastWarning=-1;float meltSeconds,hazardClock;int damageAtMelt;
        public float ExposureRate=>NivoriaCold.ProtectedRate(ColdPerSecond*(state.dungeon>0?.65f:state.galleryInside?.45f:NivoriaAtlasLayout.ToUV(transform.position-Origin).y>.55f?1.6f:1),World?.Host?.Actor?.Session?.EquippedArmor=="armor.nivoria"?.45f:World?.Host?.Actor?.Session?.EquippedArmor=="armor.travel"?.12f:0,World?.Host?.Actor?.Session?.Thermal??false);
        string ExpansionHeading {
            get {
                if(!Inside)return null;
                if(state.dungeon>0)return RegionalHeading;
                if(!vitals.Alive)return "NIVORIA · Has caído · carga el último descanso";
                string place=InGallery?"GALERÍA DE LOS NÁUFRAGOS":AtShelter?"REFUGIO DEL PASO":NivoriaAtlasLayout.Zone(transform.position-Origin);
                string cold=AtShelter||RoadWarmth?"Recuperando calor":NivoriaCold.Warning(Exposure)==3?"Congelación: busca calor":NivoriaCold.Warning(Exposure)==2?"Busca abrigo":NivoriaCold.Warning(Exposure)==1?"El frío aumenta":"Exposición estable";
                string objective=InGallery?(melting>=0?"Deshielo: "+Mathf.CeilToInt((1-meltSeconds/3)*100)+"%":state.meltedMask!=7?"Abre drenajes y funde hielo":!state.captainDefeated?"Derrota al Capitán Escarchado":"Recoge el botín junto al timón")+" · Agua "+Mathf.RoundToInt(state.water*100)+"%":"Rutas del atlas · refugios y braseros señalados";
                var enemy=NearestRegionalThreat(InGallery?captain:wolf);string threat=enemy!=null&&enemy.Vitals.Alive&&Vector3.Distance(enemy.transform.position,transform.position)<16?enemy.Definition.DisplayName+" · "+enemy.Vitals.Health.Value.ToString("0")+" PV · Fase "+enemy.Brain.Phase:null;
                return place+"\nFrío "+Exposure.ToString("0")+"/100 · "+cold+"\n"+(threat??objective);
            }
        }
        void BuildExpansion()
        {
            // Stable campaign root identity is also used by existing native geometry diagnostics.
            sector=new GameObject("Nivoria_ConnectedLandscape_v002");SceneManager.MoveGameObjectToScene(sector,gameObject.scene);sector.transform.position=Origin;
            landscape=sector.AddComponent<NivoriaLandscape>();landscape.Initialise();if(IncludeZone(-1)){landscape.Terrain();
            landscape.PlaceAtlasAssembly("NivoriaMainTown",NivoriaAtlasLayout.LegacyTown,NivoriaAtlasLayout.Town,()=>{
                landscape.Shelter(NivoriaAtlasLayout.LegacyTown);landscape.Settlement();
                Sign("REFUGIO · E para guardar",new Vector3(0,2.7f,32));
                landscape.Box("ShelterSupplies",new Vector3(-3,.5f,32),new Vector3(1.4f,1,1),landscape.Wood);
            });
            landscape.Landmarks();Sign("VELDRATH · E para volver",NivoriaAtlasLayout.Arrival+Vector3.up*2.4f);
            var sites=DungeonSites();for(int i=0;i<4;i++){var p=RouteMarker(i)-Origin;landscape.Signpost(p+Vector3.right*3+Vector3.back*3);Sign(sites[i].name,p+Vector3.up*3);}
            Sign("Huellas en la nieve · deja espacio para esquivar",WolfDen-Origin+Vector3.up*2.4f);
            }
            if(IncludeZone(0))BuildGallery();BuildRegionalContent();if(IncludeZone(2))BuildPermafrostAscent();BuildFinishContent();BuildDungeonExpeditions();foreach(var label in landscape.JunctionLabels){SetupLabel(label);labels.Add(label);}if(IncludeZone(-1))landscape.RefugeDressing();landscape.Bake();landscape.Consolidate();
            if(IncludeZone(-1)){settlement=sector.AddComponent<NivoriaSettlement>();settlement.Configure(this,World);}if(gallery!=null)gallery.SetActive(false);
            weather=sector.AddComponent<NivoriaWeather>();weather.Configure(transform,Shelter+new Vector3(3,.7f,0));SynchronizeExpansion();
        }
        void BuildGallery()=>BuildSpatialGallery();
        void ClaimSupplies()
        {
            var bag=World.Host.Actor.Session;
            bool granted=bag.Claim("campaign:f10:shelter:supplies",0,new[]{new ItemStack("armor.nivoria",1),new ItemStack("potion.thermal",3)});
            World.SetNotice(granted?"Abrigo y tres tónicos recogidos. Equipa el abrigo desde I; no cambia tu ropa visual.":bag.HasClaimed("campaign:f10:shelter:supplies")?"Provisiones ya recogidas. I para equipar abrigo o usar un tónico.":"Necesitas espacio en el inventario para las provisiones.");
        }
        void ClaimWolfLoot()
        {
            bool ok=World.Host.Actor.Session.Claim("campaign:f10:wolf",NivoriaFinishRules.EarnedExperience(state,5),new[]{new ItemStack("material.region.2",1),new ItemStack("material.coins",8)});
            World.SetNotice(ok?"Lobo de Escarcha · experiencia y materiales recogidos.":"Botín ya recogido o inventario lleno.");
        }
        string GalleryPrompt {
            get {
                if(Near(GalleryEntry))return "Volver a la costa";
                if(AtShelter)return "Descansar y guardar junto al brasero";
                if(melting>=0)return "Fundiendo · permanece junto al brasero";
                for(int i=0;i<3;i++){
                    if(Near(DrainValve(i)))return (state.drainMask&(1<<i))==0?"Abrir drenaje antes de fundir":"Vaciar agua por el drenaje";
                    if(Near(IceSeal(i)))return (state.meltedMask&(1<<i))!=0?"Paso descongelado":NivoriaGalleryRules.CanMelt(state.meltedMask,i)?"Activar brasero · deshielo 3 s":"Abre primero los pasos anteriores";}
                if(state.captainDefeated&&Near(GalleryRewardPoint))return "Recoger botín del Capitán";
                return null;
            }
        }
        bool InteractGallery()
        {
            if(Near(GalleryEntry)){Travel(s=>s.galleryInside=false,RouteMarker(0)+Vector3.forward*3);return true;}
            if(AtShelter){SaveShelter();return true;}
            for(int i=0;i<3;i++){
                if(Near(DrainValve(i))){NivoriaGalleryRules.Drain(state,i);World.SetNotice("Drenaje abierto · el agua retrocede.");return true;}
                if(Near(IceSeal(i))){if(melting<0&&NivoriaGalleryRules.CanMelt(state.meltedMask,i)){melting=i;meltSeconds=3;damageAtMelt=vitals.DamageEvents;World.SetNotice("Brasero activado. Mantente cerca durante el deshielo.");}return true;}}
            if(state.captainDefeated&&Near(GalleryRewardPoint)){
                bool ok=World.Host.Actor.Session.Claim("campaign:f10:gallery:captain",NivoriaFinishRules.EarnedExperience(state,6),new[]{new ItemStack("material.region.2",4),new ItemStack("material.coins",60),new ItemStack("potion.thermal",2)});
                World.SetNotice(ok?"Galería liberada · materiales de Nivoria y botín recuperados.":"Botín ya recogido o inventario lleno.");return true;}
            return false;
        }
        void EnterGallery()=>Travel(s=>{s.galleryInside=true;s.dungeon=0;});
        void ClearRegionalTransients(){World.Host.Arena.PlayerCombat.World.ClearTransients();World.Host.Arena.HostileWorld.ClearTransients();World.Host.Arena.Binding.CameraRig.SnapToTarget();}
        void CancelMelt(){melting=-1;meltSeconds=0;}
        void SynchronizeExpansion()
        {
            if(landscape==null)return;
            SynchronizeRegionalContent();SynchronizeFinish();
            if(gallery!=null)gallery.SetActive(state.galleryInside);for(int i=0;i<3;i++)if(seals[i]!=null)seals[i].SetActive((state.meltedMask&(1<<i))==0);
            if(IncludeZone(-1)&&!state.wolfDefeated&&wolf==null){if(wolfProfile==null)wolfProfile=NivoriaRegionalActors.Profile(false);wolf=NivoriaRegionalActors.Spawn(wolfProfile,sector.transform,WolfDen,World.Host.Arena,100001);}
            if(state.galleryInside&&state.meltedMask==7&&!state.captainDefeated&&captain==null){if(captainProfile==null)captainProfile=NivoriaRegionalActors.Profile(true);captain=NivoriaRegionalActors.Spawn(captainProfile,gallery.transform,GalleryBossPoint,World.Host.Arena,100002);}
            if(wolf!=null)wolf.gameObject.SetActive(!state.galleryInside&&state.dungeon==0&&!state.wolfDefeated);
            if(captain!=null)captain.gameObject.SetActive(state.galleryInside&&!state.captainDefeated);
        }
        void TickExpansion(bool active)
        {
            if(landscape==null)return;
            // The existing regional climate owner also selects its interior fog; no URP asset changes.
            bool interior=InGallery||state.dungeon>0&&!InPermafrostAscent;
            RenderSettings.fogDensity=interior?.004f:.009f;
            RenderSettings.fogColor=interior?(state.dungeon==3?new Color(.12f,.14f,.22f):state.dungeon==2?new Color(.16f,.28f,.34f):new Color(.16f,.22f,.27f)):new Color(.53f,.66f,.75f);
            if(galleryPresentation!=null)galleryPresentation.Tick(active&&Inside&&InGallery,state.water,state.meltedMask,state.drainMask,melting,state.captainDefeated,Time.deltaTime);
            TickRegionalContent(active);TickFinish(active);
            TickDungeonExpeditions(active);
            weather.Tick(active,InGallery||state.dungeon>0,AtShelter||RoadWarmth,Exposure);
            if(wolf!=null&&!wolf.Vitals.Alive&&!state.wolfDefeated){RecordDefeatLevel(5,wolf);state.wolfDefeated=true;World.SetNotice("Lobo de Escarcha abatido. El sendero queda libre.");}
            if(captain!=null&&!captain.Vitals.Alive&&!state.captainDefeated){RecordDefeatLevel(6,captain);state.captainDefeated=true;World.SetNotice("Capitán Escarchado derrotado · recoge el botín junto al timón.");}
            foreach(var enemy in new[]{wolf,captain})if(enemy!=null){enemy.Brain.enabled=active||(Time.timeScale<=0&&vitals.Alive);if(!active){enemy.Mover.Suspend(true);if(!vitals.Alive||Time.timeScale>0)enemy.Attack.Cancel();}}
            if(!active){if(!vitals.Alive)CancelMelt();return;}
            int warning=NivoriaCold.Warning(Exposure);if(warning>lastWarning&&warning>=1)World.SetNotice(warning==1?"El frío cala. Equipa abrigo o usa un tónico.":warning==2?"Frío peligroso. Busca el fuego del refugio.":"Congelación: recibes daño hasta recuperar calor.");lastWarning=warning;
            if(melting>=0){if(!Near(IceSeal(melting),3.5f)||vitals.DamageEvents!=damageAtMelt||actions.Busy){CancelMelt();World.SetNotice("Deshielo interrumpido; el brasero puede reactivarse.");}else {meltSeconds-=Time.deltaTime;if(meltSeconds<=0){NivoriaGalleryRules.Melt(state,melting);CancelMelt();SynchronizeExpansion();World.SetNotice(state.water>.7f?"¡El agua sube! Abre los drenajes.":"Paso descongelado.");}}}
            if(InGallery){flood.transform.position=GalleryOrigin+new Vector3(0,-.12f+state.water*.55f,0);flood.SetActive(state.water>.01f);
                // Raised dry decks provide a real respite; damage belongs to the water below the feet.
                var feet=transform.position-GalleryOrigin;bool wet=NivoriaSpatialPlans.WetFootprint(feet)&&feet.y<=-.12f+state.water*.55f+.12f;
                if(state.water>.7f&&wet){hazardClock+=Time.deltaTime;if(hazardClock>=1){hazardClock-=1;vitals.ApplyInternalDamage(3,Time.time);}}else hazardClock=0;}
        }
        void ResetRegionalActors(){ResetDungeonExpeditions();ResetFinishActors();ResetAdditionalActors();ReleaseAdditionalProfiles();CancelMelt();foreach(var e in new[]{wolf,captain})if(e!=null){e.gameObject.SetActive(false);Destroy(e.gameObject);}wolf=captain=null;hazardClock=0;lastWarning=-1;}
        // Profile wrappers are owned here. Their sprites are shared by NivoriaSpriteSlices,
        // including later campaigns and the silhouette gallery; do not destroy cached frames.
        void DisposeExpansion(){ResetRegionalActors();DisposeRegionalContent();if(wolfProfile!=null&&wolfProfile.DirectionalArt!=null)Destroy(wolfProfile.DirectionalArt);if(captainProfile!=null&&captainProfile.DirectionalArt!=null)Destroy(captainProfile.DirectionalArt);foreach(var p in new[]{wolfProfile,captainProfile})if(p!=null){if(p.Vitals!=null)Destroy(p.Vitals);Destroy(p);}}
    }
}
