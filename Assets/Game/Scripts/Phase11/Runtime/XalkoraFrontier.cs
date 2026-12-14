using System;
using System.Collections;
using Edrath.Character;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.Persistence;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Edrath.Xalkora
{
    [DefaultExecutionOrder(875)]public sealed partial class XalkoraFrontier:MonoBehaviour,ICampaignInteraction,ISaveSnapshotContributor
    {
        public bool Ready{get;private set;}public bool Inside=>state.inside;public XalkoraState CaptureState()=>state.Copy();
        internal XalkoraState LiveState=>state;
        public XalkoraDungeonDirector Content{get;private set;}
        public bool CombatActive=>Ready&&Inside&&Time.timeScale>0&&vitals.Alive&&!player.InputSuspended&&!World.Host.Panel.IsOpen;
        public VeldrathWorldDirector World{get;private set;}public static Vector3 Gate=>NivoriaFrontier.Origin+new Vector3(8,.06f,248);
        XalkoraState state=new XalkoraState();NivoriaFrontier north;ProtagonistController player;CharacterVitals vitals;GameObject region,sign;bool pending;XalkoraBoat boat;int selectedDestination=1;bool selectionArmed=true;
        public XalkoraBoat Boat=>boat;public int SelectedDestination=>selectedDestination;
        static string DockName(int id)=>id==0?"Poblado portuario":XalkoraRules.Dungeons[id-1];
        bool CanAct=>Ready&&Time.timeScale>0&&vitals.Alive&&!player.InputSuspended&&!World.Host.Panel.IsOpen&&!GetComponent<CharacterActions>().Busy;
        bool Near(Vector3 at)=>Vector3.ProjectOnPlane(transform.position-at,Vector3.up).sqrMagnitude<7&&Mathf.Abs(transform.position.y-at.y)<3;
        bool Earned=>north!=null&&north.CaptureState().frostCoreClaimed&&World.Host.Actor.Session.HasClaimed("campaign:f10:frost-core");
        public string RegionHeading=>Inside?(state.dungeon<0?"XAL’KORA · JUNGLA DEVORADORA":XalkoraRules.Dungeons[state.dungeon])+"\n"+(Content?.Objective??"Nivel recomendado 21–30"):null;
        public string Prompt
        {
            get
            {
                if(!Ready)return null;if(Inside&&boat!=null&&boat.Sailing)return "Navegando hacia "+DockName(boat.Destination);if(Inside&&Content!=null&&Content.Prompt!=null)return Content.Prompt;if(Inside&&XalkoraArchipelagoLayout.Enabled&&state.dungeon<0){if(Near(XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Dock(state.dock)))return "Bote: "+DockName(selectedDestination)+" · izquierda/derecha: destino";if(Near(XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Landing(state.dock)))return "Descansar y guardar";}if(!Inside)return north!=null&&north.Inside&&Near(Gate)?(Earned?"Viajar a Xal’Kora":"Xal’Kora: requiere el Núcleo de Escarcha"):null;
                if(state.dungeon<0){if(Near(XalkoraRoutes.ExteriorEntry))return "Regresar a Nivoria";if(Near(XalkoraRoutes.Refuge))return "Descansar y guardar";for(int i=0;i<4;i++)if(Near(XalkoraRoutes.Entrance(i)))return XalkoraRules.CanEnter(state,i)?"Entrar: "+XalkoraRules.Dungeons[i]:"Templo: requiere los tres guardianes locales";}
                else if(Near(XalkoraRoutes.RoomEntry(state.dungeon)))return "Salir al exterior de Xal’Kora";
                return null;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install(){SceneManager.sceneLoaded-=Loaded;if(Environment.GetEnvironmentVariable("EDRATH_F11_DISABLED")!="1")SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(Bootstrap.Instance?.IsWorldCampaign!=true||!PhaseSevenScenes.IsCampaignPath(scene.path))return;
            foreach(var root in scene.GetRootGameObjects())foreach(var actor in root.GetComponentsInChildren<ProtagonistController>(true))if(actor.GetComponent<XalkoraFrontier>()==null)actor.gameObject.AddComponent<XalkoraFrontier>();
        }
        void Awake(){player=GetComponent<ProtagonistController>();vitals=GetComponent<CharacterVitals>();foreach(var root in gameObject.scene.GetRootGameObjects()){World=root.GetComponentInChildren<VeldrathWorldDirector>(true);if(World!=null)break;}}
        IEnumerator Start()
        {
            float until=Time.realtimeSinceStartup+120;while(World==null||!World.Ready||GetComponent<NivoriaFrontier>()?.Ready!=true){if(Time.realtimeSinceStartup>until)throw new TimeoutException("Xal'Kora campaign readiness");yield return null;}north=GetComponent<NivoriaFrontier>();Ready=true;
            sign=new GameObject("F11_ContinentalConnection_AcceptanceMarker");SceneManager.MoveGameObjectToScene(sign,gameObject.scene);sign.transform.position=Gate+Vector3.up*1.8f;var label=sign.AddComponent<TextMesh>();label.text="XAL’KORA";label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;label.fontSize=40;label.characterSize=.07f;label.anchor=TextAnchor.MiddleCenter;label.color=new Color(.63f,.85f,.39f);
        }
        public bool TryInteract()
        {
            if(boat!=null&&boat.Sailing)return false;if(!CanAct)return false;
            if(Inside&&Content!=null&&Content.TryInteract())return true;
            if(Inside&&XalkoraArchipelagoLayout.Enabled&&state.dungeon<0){if(Near(XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Dock(state.dock)))return boat.TravelTo(selectedDestination);if(Near(XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Landing(state.dock)))return SaveRefuge();}
            if(!Inside){if(north==null||!north.Inside||!Near(Gate))return false;if(!Earned){World.SetNotice("Recupera legítimamente el Núcleo de Escarcha para viajar a Xal’Kora.");return true;}StartCoroutine(EnterFromNorth());return true;}
            if(state.dungeon>=0){if(!Near(XalkoraRoutes.RoomEntry(state.dungeon)))return false;CampaignZoneTravel.Go(World,s=>s.inventory.xalkora.dungeon=-1,XalkoraRoutes.Entrance(state.dungeon));return true;}
            if(Near(XalkoraRoutes.ExteriorEntry)){ReturnNorth();return true;}if(Near(XalkoraRoutes.Refuge))return SaveRefuge();
            for(int i=0;i<4;i++)if(Near(XalkoraRoutes.Entrance(i))){if(!XalkoraRules.CanEnter(state,i)){World.SetNotice("Derrota a Devorarramas, la Matriarca Prismática y el Oráculo Esporal.");return true;}int id=i;CampaignZoneTravel.Go(World,s=>{s.inventory.xalkora.dungeon=id;s.inventory.xalkora.checkpoint=id+1;});return true;}return false;
        }
        IEnumerator EnterFromNorth()
        {
            CampaignZoneTravel.Go(World,s=>{s.nivoria.inside=false;s.nivoria.galleryInside=false;s.nivoria.dungeon=0;s.nivoria.cold=0;var next=s.inventory.xalkora??new XalkoraState();s.inventory.xalkora=next;next.visited=next.inside=true;next.dock=0;next.dungeon=-1;next.checkpoint=0;},XalkoraRoutes.ExteriorEntry);
            yield break;
        }
        void EnsureRegion(){if(region!=null){region.SetActive(true);return;}region=new GameObject("F11_XalkoraCandidateMap");SceneManager.MoveGameObjectToScene(region,gameObject.scene);region.transform.position=XalkoraRoutes.Origin;region.AddComponent<XalkoraRoutes>().Build(player.transform,Environment.GetEnvironmentVariable("EDRATH_F11_ART")=="1");if(XalkoraArchipelagoLayout.Enabled&&CampaignRegions.Includes(gameObject.scene.path,3,-1)){var vessel=new GameObject("XalkoraCampaignBoat");vessel.transform.SetParent(region.transform,false);boat=vessel.AddComponent<XalkoraBoat>();boat.Initialize(this,state.dock);region.AddComponent<XalkoraSettlements>().Initialize(this);region.AddComponent<XalkoraExplorationResources>().Initialize(this);selectedDestination=(state.dock+1)%5;}Content=region.AddComponent<XalkoraDungeonDirector>();Content.Initialize(this);}
        void Warp(Vector3 at){Physics.SyncTransforms();World.Host.Arena.PlayerCombat.World.ClearTransients();World.Host.Arena.HostileWorld.ClearTransients();player.Teleport(Bootstrap.Instance.ArrivalPosition(at),Quaternion.identity);World.Host.Arena.Binding.CameraRig.SnapToTarget();}
        void ReturnNorth()=>CampaignZoneTravel.Go(World,s=>{s.inventory.xalkora.inside=false;s.inventory.xalkora.dungeon=-1;s.inventory.xalkora.spores=0;s.nivoria.inside=true;s.nivoria.galleryInside=false;s.nivoria.dungeon=0;},Gate+Vector3.back*3);
        public bool SaveRefuge()
        {
            if(!CanAct||!Inside||state.dungeon>=0||!(Near(XalkoraRoutes.Refuge)||XalkoraArchipelagoLayout.Enabled&&Near(XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Landing(state.dock))))return false;var old=state.Copy();state.checkpoint=0;state.spores=0;try{var saved=World.Host.CaptureSnapshot();saved.restPointId="reference-entry";bool recover=vitals.PrepareRest(saved.mandateResources);World.Host.Saves.Save(saved);if(recover)vitals.RestoreResources(saved.mandateResources,Time.time);World.SetNotice("Xal’Kora: descanso guardado.");return true;}catch(Exception error)when(error is System.IO.IOException||error is ArgumentException||error is UnauthorizedAccessException){state=old;World.SetNotice("No se pudo guardar: "+error.Message);return false;}
        }
        void Update()
        {
            if(!Ready)return;if(pending&&Inside){EnsureRegion();World.Host.Actor.Session.SetContinent(3);if(boat!=null)boat.PlaceAtDock(state.dock);Warp(state.dungeon>=0?XalkoraRoutes.RoomEntry(state.dungeon):XalkoraArchipelagoLayout.Enabled?XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Landing(state.dock)+Vector3.up*.06f:XalkoraRoutes.Refuge);pending=false;}
            if(!Inside)return;if(boat!=null&&!boat.Sailing&&state.dungeon<0&&Near(XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Dock(state.dock))){float move=player.InputSource?.Frame.Move.x??0;if(Mathf.Abs(move)<.3f)selectionArmed=true;else if(selectionArmed){selectedDestination=(selectedDestination+(move>0?1:4))%5;if(selectedDestination==state.dock)selectedDestination=(selectedDestination+(move>0?1:4))%5;selectionArmed=false;}}if(boat!=null&&boat.Sailing)return;if(vitals.Alive&&Time.timeScale>0&&transform.position.y< (XalkoraArchipelagoLayout.Enabled?-1:-8))Warp(state.dungeon>=0?XalkoraRoutes.RoomEntry(state.dungeon):XalkoraArchipelagoLayout.Enabled?XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Landing(state.dock)+Vector3.up*.06f:XalkoraRoutes.Refuge);
            // Exposure is wired only after authored spore volumes exist; no invisible regional blanket hazard.
        }
        void LateUpdate(){if(sign!=null&&Camera.main!=null){sign.transform.rotation=Camera.main.transform.rotation;sign.GetComponent<Renderer>().enabled=north!=null&&north.Inside&&Vector3.Distance(transform.position,Gate)<25;}}
        public void CaptureInto(SaveData data){if(data.inventory==null)throw new InvalidOperationException("Jungle uses the existing campaign inventory snapshot");data.inventory.xalkora=state.Copy();if(Inside)data.restPointId="reference-entry";}
        public void ValidateRestore(SaveData data){var values=data.inventory?.xalkoraStates;if(values!=null&&(values.Length>1||values.Length==1&&values[0]==null))throw new System.IO.InvalidDataException("Invalid Xal'Kora state envelope");data.inventory?.xalkora?.Validate(data.nivoria?.frostCoreClaimed==true&&Array.IndexOf(data.inventory.claimedRewards??Array.Empty<string>(),"campaign:f10:frost-core")>=0);if(data.inventory?.xalkora?.inside==true&&data.nivoria?.inside==true)throw new System.IO.InvalidDataException("Two regions cannot own player location");}
        public void RestoreFrom(SaveData data){state=data.inventory?.xalkora?.Copy()??new XalkoraState();pending=state.inside;if(!state.inside&&region!=null)region.SetActive(false);}
        public void BoatArrived(int dock){state.dock=dock;selectedDestination=(dock+1)%5;Warp(XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Dock(dock)+Vector3.up*.06f);World.SetNotice(DockName(dock)+" · desembarcaste. El bote permanece en el muelle.");}
        void OnDestroy(){if(region!=null)Destroy(region);if(sign!=null)Destroy(sign);}
    }
}

