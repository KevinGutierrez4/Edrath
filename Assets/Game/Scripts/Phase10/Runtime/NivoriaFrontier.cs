using System;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Exploration;
using Edrath.Persistence;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Edrath.Nivoria
{
    // First connected exterior sector. Same actor/services/save contributors; no training entry.
    [DefaultExecutionOrder(850)]
    public sealed partial class NivoriaFrontier:MonoBehaviour,ISaveSnapshotContributor,ICampaignInteraction
    {
        public float ColdPerSecond=2,RecoveryPerSecond=10,MaximumColdDamagePerSecond=2;
        public static readonly Vector3 Origin=new Vector3(1500,0,0);
        public Vector3 Shelter=>Origin+NivoriaAtlasLayout.Town+Vector3.up*.05f;
        public Vector3 Arrival=>Origin+NivoriaAtlasLayout.Arrival;
        public Vector3 GatePosition {get;private set;}
        public bool Ready {get;private set;}
        public bool Inside=>state.inside;
        public float Exposure=>state.cold;
        public NivoriaState CaptureState()=>state.Copy();
        public VeldrathWorldDirector World {get;private set;}
        NivoriaState state=new NivoriaState();ProtagonistController actor;CharacterVitals vitals;CharacterActions actions;
        GameObject sector,gateSign;float damageClock;bool pendingWarp,hadFog;Color fogColor;float fogDensity;FogMode fogMode;
        UnityEngine.UI.Text journal;bool journalEnabled;
        readonly List<TextMesh> labels=new List<TextMesh>();
        public string RegionHeading=>ExpansionHeading;
        bool AtShelter=>ExpeditionWarmth||(InPermafrostAscent?Near(AscentRest,2):state.dungeon>0?Near(RegionalHearth(state.dungeon)):state.galleryInside?Near(GalleryHearth):Mathf.Abs(transform.position.x-Shelter.x)<6&&Mathf.Abs(transform.position.z-Shelter.z)<6||SecondaryWarmth||NivoriaSettlement.Warm(transform.position-Origin));
        bool CanAct=>Ready&&Time.timeScale>0&&vitals.Alive&&!actor.InputSuspended&&!World.Host.Panel.IsOpen&&!actions.Busy&&World.Host.Actor.Use.Phase==InventoryUsePhase.Idle&&World.Host.Arena.State!=ArenaState.Fighting;
        bool Near(Vector3 p,float radius=3)=>Vector3.ProjectOnPlane(transform.position-p,Vector3.up).sqrMagnitude<=radius*radius&&Mathf.Abs(transform.position.y-p.y)<3;
        public string Prompt {
            get{
                if(!Ready||World.gameObject.scene.path!=PhaseSevenScenes.Reference&&!Inside)return null;
                if(!Inside)return Near(GatePosition)?(World.Canonical?.Facts.NivoriaUnlocked==true?"Viajar a Nivoria":"Nivoria sellada · completa Veldrath y recoge su Núcleo"):null;
                var expedition=DungeonExpeditionPrompt;if(expedition!=null)return expedition;
                var finish=FinishPrompt;if(finish!=null)return finish;
                if(state.dungeon>0)return RegionalPrompt;
                if(state.galleryInside)return GalleryPrompt;
                if(settlement?.Prompt!=null)return settlement.Prompt;
                var regional=ExteriorActivityPrompt;if(regional!=null)return regional;
                if(Near(Arrival))return "Volver a Veldrath";
                if(state.wolfDefeated&&Near(WolfDen))return "Recoger botín del Lobo de Escarcha";
                if(Near(Shelter+Vector3.left*3,1.8f))return "Recoger provisiones de abrigo";
                if(AtShelter)return "Descansar y guardar en el refugio";
                for(int i=0;i<4;i++)if(NearRegionalGate(i))return "Entrar: "+DungeonSites()[i].name;
                return null;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(Bootstrap.Instance?.IsWorldCampaign!=true||!PhaseSevenScenes.IsCampaignPath(scene.path))return;
            foreach(var root in scene.GetRootGameObjects())foreach(var player in root.GetComponentsInChildren<ProtagonistController>(true))if(player.GetComponent<NivoriaFrontier>()==null)player.gameObject.AddComponent<NivoriaFrontier>();
        }
        void Awake(){actor=GetComponent<ProtagonistController>();vitals=GetComponent<CharacterVitals>();actions=GetComponent<CharacterActions>();foreach(var root in gameObject.scene.GetRootGameObjects()){World=root.GetComponentInChildren<VeldrathWorldDirector>(true);if(World!=null)break;}}
        IEnumerator Start()
        {
            float end=Time.realtimeSinceStartup+120;
            while(World==null||!World.Ready){if(Time.realtimeSinceStartup>end)throw new TimeoutException("Nivoria campaign services not ready");yield return null;}
            if(gameObject.scene.path==PhaseSevenScenes.Reference){var marker=GameObject.Find("FutureContinentalTransitionReserved_NoInteraction");if(marker==null)throw new InvalidOperationException("Existing continental frontier marker missing");GatePosition=marker.transform.position;gateSign=new GameObject("F10_NivoriaTravelSign");SceneManager.MoveGameObjectToScene(gateSign,gameObject.scene);gateSign.transform.position=GatePosition+Vector3.up*2.4f;var text=gateSign.AddComponent<TextMesh>();text.text="NIVORIA";SetupLabel(text);labels.Add(text);}
            Ready=true;
        }
        public bool TryInteract()
        {
            if(!CanAct||gameObject.scene.path!=PhaseSevenScenes.Reference&&!Inside)return false;
            if(!Inside&&Near(GatePosition)){
                if(World.Canonical?.Facts.NivoriaUnlocked!=true){World.SetNotice("Nivoria exige las tres mazmorras previas, el Ciervo y el Núcleo de Savia.");return true;}
                Travel(s=>{s.visited=s.inside=true;s.galleryInside=false;s.dungeon=0;s.checkpoint=0;s.cold=0;});return true;
            }
            if(!Inside)return false;
            if(InteractDungeonExpedition())return true;
            if(InteractFinish())return true;
            if(state.dungeon>0)return InteractRegional();
            if(state.galleryInside)return InteractGallery();
            if(settlement!=null&&settlement.TryInteract())return true;
            if(InteractExteriorActivity())return true;
            if(Near(Arrival)){Travel(s=>{s.inside=false;s.cold=0;},Resources.Load<CampaignRegionSettings>("CampaignRegionSettings").VeldrathFrontier+Vector3.back*4);return true;}
            if(state.wolfDefeated&&Near(WolfDen)){ClaimWolfLoot();return true;}
            if(Near(Shelter+Vector3.left*3,1.8f)){ClaimSupplies();return true;}
            if(AtShelter){SaveShelter();return true;}
            for(int i=0;i<4;i++)if(NearRegionalGate(i)){if(i==0)EnterGallery();else EnterRegional(i);return true;}
            return false;
        }
        public bool SaveShelter()
        {
            if(!CanAct||!Inside||!AtShelter)return false;
            var old=state.Copy();state.checkpoint=state.dungeon==0&&!state.galleryInside&&Near(SecondaryHearth(2),5)?2:state.dungeon==0&&!state.galleryInside&&Near(SecondaryHearth(3),5)?3:1;state.cold=0;
            try{
                var saved=World.Host.CaptureSnapshot();saved.restPointId="reference-entry";
                bool recover=vitals.PrepareRest(saved.mandateResources);
                World.Host.Saves.Save(saved);World.Host.CheckpointId=saved.restPointId;if(recover)vitals.RestoreResources(saved.mandateResources,Time.time);World.SetNotice("Refugio de Nivoria guardado. Frío disipado.");return true;
            }catch(Exception error)when(error is System.IO.IOException||error is ArgumentException||error is UnauthorizedAccessException){state=old;World.SetNotice("No se pudo guardar: "+error.Message);return false;}
        }
        void Warp()
        {
            World.Host.Actor.Session.SetContinent(Inside?2:1);World.Host.SetWorldMessage(Inside?"Nivoria":World.Canonical.PlaceName);
            if(Inside){ApplyBalanceRevision();if(sector==null)BuildSector();sector.SetActive(true);Physics.SyncTransforms();CaptureClimate();actor.Teleport(Bootstrap.Instance.ArrivalPosition(InPermafrostAscent?AscentRest:state.dungeon>0?RegionalEntry(state.dungeon):state.galleryInside?GalleryEntry:RestoredExterior),Quaternion.identity);SynchronizeExpansion();}
            else{if(sector!=null)sector.SetActive(false);RestoreClimate();actor.Teleport(GatePosition+Vector3.back*4+Vector3.up*.05f,Quaternion.identity);}
            Physics.SyncTransforms();World.Host.Arena.PlayerCombat.World.ClearTransients();World.Host.Arena.HostileWorld.ClearTransients();World.Host.Arena.Binding.CameraRig.SnapToTarget();pendingWarp=false;
            CancelMelt();
        }
        void Update()
        {
            if(!Ready)return;
            if(pendingWarp&&(gameObject.scene.path==PhaseSevenScenes.Reference||CampaignRegions.Region(gameObject.scene.path)==2)){if(Inside)Warp();else{if(sector!=null)sector.SetActive(false);RestoreClimate();pendingWarp=false;}}
            if(!Inside)return;
            bool active=Time.timeScale>0&&vitals.Alive&&!actor.InputSuspended&&!World.Host.Panel.IsOpen;
            TickExpansion(active);
            state.cold=NivoriaCold.Step(state.cold,Time.deltaTime,!(AtShelter||RoadWarmth),active,ExposureRate,RecoveryPerSecond);
            if(active&&state.cold>=100){damageClock+=Time.deltaTime;if(damageClock>=1){float ticks=Mathf.Floor(damageClock);damageClock-=ticks;vitals.ApplyInternalDamage(MaximumColdDamagePerSecond*ticks,Time.time);}}else if(active)damageClock=0;
            // Recover a physically escaped/broken approach without trapping the player.
            if(vitals.Alive&&Time.timeScale>0&&(transform.position.y<(state.dungeon>0&&!InPermafrostAscent?Origin.y+NivoriaSpatialPlans.Get(state.dungeon).MinimumY-8:-8)||(!state.galleryInside&&state.dungeon==0&&(Mathf.Abs(transform.position.x-Origin.x)>NivoriaFinishRules.HalfWidth||transform.position.z<NivoriaFinishRules.MinZ||transform.position.z>NivoriaFinishRules.MaxZ))))actor.Teleport(InPermafrostAscent?AscentRest:state.dungeon>0?RegionalEntry(state.dungeon):state.galleryInside?GalleryEntry:RestoredExterior,Quaternion.identity);
        }
        void LateUpdate(){
            var camera=Camera.main;if(camera==null)return;
            bool active=Time.timeScale>0&&vitals!=null&&vitals.Alive&&actor!=null&&!actor.InputSuspended;
            for(int i=labels.Count-1;i>=0;i--){var label=labels[i];if(label==null){labels.RemoveAt(i);continue;}label.GetComponent<NivoriaRouteLabel>()?.Tick(camera,transform,active);}
        }

        public void CaptureInto(SaveData data){data.nivoria=state.Copy();if(Inside)data.restPointId="reference-entry";}
        public void ValidateRestore(SaveData data){data.nivoria?.Validate(data.canonicalVeldrath);}
        public void RestoreFrom(SaveData data){bool previous=state.inside;state=data.nivoria?.Copy()??new NivoriaState();damageClock=0;ResetRegionalActors();pendingWarp=(previous||state.inside)&&(gameObject.scene.path==PhaseSevenScenes.Reference||CampaignRegions.Region(gameObject.scene.path)==2);}
        void CaptureClimate()
        {
            if(climateCaptured)return;climateCaptured=true;hadFog=RenderSettings.fog;fogColor=RenderSettings.fogColor;fogDensity=RenderSettings.fogDensity;fogMode=RenderSettings.fogMode;
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.53f,.66f,.75f);RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.009f;
            var canvas=GameObject.Find("CanonicalVeldrathJournal");if(canvas!=null){var child=canvas.transform.Find("Quest/Objective");if(child!=null){journal=child.GetComponent<UnityEngine.UI.Text>();journalEnabled=journal.enabled;journal.enabled=false;}}
        }
        bool climateCaptured;
        void RestoreClimate(){if(!climateCaptured)return;climateCaptured=false;RenderSettings.fog=hadFog;RenderSettings.fogColor=fogColor;RenderSettings.fogDensity=fogDensity;RenderSettings.fogMode=fogMode;if(journal!=null)journal.enabled=journalEnabled;}
        public static AtlasSite[] DungeonSites()=>AtlasCatalogue.Load().Region("nivoria").sites.Where(s=>s.kind==AtlasSiteKind.Dungeon).ToArray();
        public static Vector3 RouteMarker(int i)=>Origin+NivoriaAtlasLayout.Dungeon(i);
        void Sign(string text,Vector3 local){var go=new GameObject("RouteLabel");go.transform.SetParent(sector.transform,false);go.transform.position=Origin+local;var label=go.AddComponent<TextMesh>();label.text=text;SetupLabel(label);label.fontSize=40;label.characterSize=.06f;label.anchor=TextAnchor.MiddleCenter;label.color=new Color(.9f,.94f,1);labels.Add(label);}
        void SetupLabel(TextMesh label){label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;label.fontSize=40;label.characterSize=.06f;label.anchor=TextAnchor.MiddleCenter;label.color=new Color(.93f,.94f,.86f);if(label.GetComponent<NivoriaRouteLabel>()==null)label.gameObject.AddComponent<NivoriaRouteLabel>();}
        void Travel(Action<NivoriaState> change,Vector3? arrival=null)=>CampaignZoneTravel.Go(World,saved=>{saved.nivoria=saved.nivoria??new NivoriaState();change(saved.nivoria);},arrival);
        bool IncludeZone(int dungeon)=>CampaignRegions.Includes(gameObject.scene.path,2,dungeon);
        void BuildSector()=>BuildExpansion();
        void OnDestroy(){DisposeExpansion();if(SceneManager.GetActiveScene()==gameObject.scene)RestoreClimate();if(sector!=null)Destroy(sector);if(gateSign!=null)Destroy(gateSign);}
    }
}
