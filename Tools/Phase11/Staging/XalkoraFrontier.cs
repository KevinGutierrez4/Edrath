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
    [DefaultExecutionOrder(875)]public sealed class XalkoraFrontier:MonoBehaviour,ICampaignInteraction,ISaveSnapshotContributor
    {
        public bool Ready{get;private set;}public bool Inside=>state.inside;public XalkoraState CaptureState()=>state.Copy();
        public VeldrathWorldDirector World{get;private set;}public static Vector3 Gate=>NivoriaFrontier.Origin+new Vector3(10,.06f,34);
        XalkoraState state=new XalkoraState();NivoriaFrontier north;ProtagonistController player;CharacterVitals vitals;GameObject region,sign;bool pending;float poisonClock;
        bool CanAct=>Ready&&Time.timeScale>0&&vitals.Alive&&!player.InputSuspended&&!World.Host.Panel.IsOpen&&!GetComponent<CharacterActions>().Busy;
        bool Near(Vector3 at)=>Vector3.ProjectOnPlane(transform.position-at,Vector3.up).sqrMagnitude<7&&Mathf.Abs(transform.position.y-at.y)<3;
        bool Earned=>north!=null&&north.CaptureState().frostCoreClaimed&&World.Host.Actor.Session.HasClaimed("campaign:f10:frost-core");
        public string RegionHeading=>Inside?"XAL’KORA · JUNGLA DEVORADORA\n"+(state.dungeon<0?"Nivel recomendado 21–30":XalkoraRules.Dungeons[state.dungeon]):null;
        public string Prompt
        {
            get
            {
                if(!Ready)return null;if(!Inside)return north!=null&&north.Inside&&Near(Gate)?(Earned?"Viajar a Xal’Kora":"Xal’Kora: requiere el Núcleo de Escarcha"):null;
                if(state.dungeon<0){if(Near(XalkoraRoutes.ExteriorEntry))return "Regresar a Nivoria";if(Near(XalkoraRoutes.Refuge))return "Descansar y guardar";for(int i=0;i<4;i++)if(Near(XalkoraRoutes.Entrance(i)))return XalkoraRules.CanEnter(state,i)?"Entrar: "+XalkoraRules.Dungeons[i]:"Templo: requiere los tres guardianes locales";}
                else if(Near(XalkoraRoutes.RoomEntry(state.dungeon)))return "Salir al exterior de Xal’Kora";
                return null;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(Bootstrap.Instance?.IsWorldCampaign!=true||scene.path!=PhaseSevenScenes.Reference)return;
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
            if(!CanAct)return false;
            if(!Inside){if(north==null||!north.Inside||!Near(Gate))return false;if(!Earned){World.SetNotice("Recupera legítimamente el Núcleo de Escarcha para viajar a Xal’Kora.");return true;}StartCoroutine(EnterFromNorth());return true;}
            if(state.dungeon>=0){if(!Near(XalkoraRoutes.RoomEntry(state.dungeon)))return false;state.dungeon=-1;Warp(XalkoraRoutes.Entrance(state.checkpoint-1));return true;}
            if(Near(XalkoraRoutes.ExteriorEntry)){ReturnNorth();return true;}if(Near(XalkoraRoutes.Refuge))return SaveRefuge();
            for(int i=0;i<4;i++)if(Near(XalkoraRoutes.Entrance(i))){if(!XalkoraRules.CanEnter(state,i)){World.SetNotice("Derrota a Devorarramas, la Matriarca Prismática y el Oráculo Esporal.");return true;}state.dungeon=i;state.checkpoint=i+1;Warp(XalkoraRoutes.RoomEntry(i));return true;}return false;
        }
        IEnumerator EnterFromNorth()
        {
            if(pending)yield break;pending=true;var snapshot=World.Host.CaptureSnapshot();snapshot.nivoria.inside=false;snapshot.nivoria.galleryInside=false;snapshot.nivoria.dungeon=0;snapshot.nivoria.cold=0;north.RestoreFrom(snapshot);yield return null;
            state.visited=state.inside=true;state.dungeon=-1;state.checkpoint=0;EnsureRegion();World.Host.Actor.Session.SetContinent(3);Warp(XalkoraRoutes.ExteriorEntry);pending=false;
        }
        void EnsureRegion(){if(region!=null){region.SetActive(true);return;}region=new GameObject("F11_XalkoraAcceptanceRoutes");SceneManager.MoveGameObjectToScene(region,gameObject.scene);region.transform.position=XalkoraRoutes.Origin;region.AddComponent<XalkoraRoutes>().Build();}
        void Warp(Vector3 at){Physics.SyncTransforms();World.Host.Arena.PlayerCombat.World.ClearTransients();World.Host.Arena.HostileWorld.ClearTransients();player.Teleport(at,Quaternion.identity);World.Host.Arena.Binding.CameraRig.SnapToTarget();}
        void ReturnNorth(){state.inside=false;state.dungeon=-1;state.spores=0;if(region!=null)region.SetActive(false);World.Host.Actor.Session.SetContinent(2);var saved=World.Host.CaptureSnapshot();saved.nivoria.inside=true;saved.nivoria.galleryInside=false;saved.nivoria.dungeon=0;north.RestoreFrom(saved);}
        public bool SaveRefuge()
        {
            if(!CanAct||!Inside||state.dungeon>=0||!Near(XalkoraRoutes.Refuge))return false;var old=state.Copy();state.checkpoint=0;state.spores=0;try{var saved=World.Host.CaptureSnapshot();saved.restPointId="reference-entry";saved.mandateResources.health=saved.mandateResources.stamina=saved.mandateResources.mana=1;World.Host.Saves.Save(saved);vitals.RestoreAtRest();World.SetNotice("Xal’Kora: descanso guardado.");return true;}catch(Exception error)when(error is System.IO.IOException||error is ArgumentException||error is UnauthorizedAccessException){state=old;World.SetNotice("No se pudo guardar: "+error.Message);return false;}
        }
        void Update()
        {
            if(!Ready)return;if(pending&&Inside){EnsureRegion();World.Host.Actor.Session.SetContinent(3);Warp(state.dungeon>=0?XalkoraRoutes.RoomEntry(state.dungeon):XalkoraRoutes.Refuge);pending=false;}
            if(!Inside)return;if(vitals.Alive&&Time.timeScale>0&&transform.position.y< -8)Warp(state.dungeon>=0?XalkoraRoutes.RoomEntry(state.dungeon):XalkoraRoutes.Refuge);
            // Exposure is wired only after authored spore volumes exist; no invisible regional blanket hazard.
            poisonClock=0;
        }
        void LateUpdate(){if(sign!=null&&Camera.main!=null){sign.transform.rotation=Camera.main.transform.rotation;sign.GetComponent<Renderer>().enabled=north!=null&&north.Inside&&Vector3.Distance(transform.position,Gate)<25;}}
        public void CaptureInto(SaveData data){if(data.inventory==null)throw new InvalidOperationException("Jungle uses the existing campaign inventory snapshot");data.inventory.xalkora=state.Copy();if(Inside)data.restPointId="reference-entry";}
        public void ValidateRestore(SaveData data){var values=data.inventory?.xalkoraStates;if(values!=null&&(values.Length>1||values.Length==1&&values[0]==null))throw new System.IO.InvalidDataException("Invalid Xal'Kora state envelope");data.inventory?.xalkora?.Validate(data.nivoria?.frostCoreClaimed==true&&Array.IndexOf(data.inventory.claimedRewards??Array.Empty<string>(),"campaign:f10:frost-core")>=0);if(data.inventory?.xalkora?.inside==true&&data.nivoria?.inside==true)throw new System.IO.InvalidDataException("Two regions cannot own player location");}
        public void RestoreFrom(SaveData data){state=data.inventory?.xalkora?.Copy()??new XalkoraState();pending=state.inside;poisonClock=0;}
        void OnDestroy(){if(region!=null)Destroy(region);if(sign!=null)Destroy(sign);}
    }
}
