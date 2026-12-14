using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.Persistence;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using Edrath.Xalkora;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Edrath.Ignaroth
{
    [DefaultExecutionOrder(900)]public sealed partial class IgnarothFrontier:MonoBehaviour,ICampaignInteraction,ISaveSnapshotContributor,IRegionalAtlasLocation
    {
        public bool Ready{get;private set;}public bool Inside=>state.inside;public float Heat=>state.heat;
        public IgnarothState CaptureState()=>state.Copy();public IgnarothLandscape Landscape{get;private set;}
        public VeldrathWorldDirector World{get;private set;}
        public static Vector3 Gate=>XalkoraRoutes.Origin+new Vector3(20,2.06f,8);
        public static Vector3 Entry=>IgnarothLayout.Origin+IgnarothLayout.Entry;
        public static Vector3 Refuge=>IgnarothLayout.Origin+IgnarothLayout.Refuge;
        IgnarothState state=new IgnarothState();XalkoraFrontier jungle;ProtagonistController actor;CharacterVitals vitals;GameObject region,sign;bool pending,transitioning;float damageClock;
        bool Active=>Ready&&Time.timeScale>0&&vitals.Alive&&!actor.InputSuspended&&!World.Host.Panel.IsOpen;
        bool CanAct=>Active&&!transitioning&&!actor.GetComponent<CharacterActions>().Busy&&World.Host.Actor.Use.Phase==Edrath.Inventory.InventoryUsePhase.Idle;
        bool Near(Vector3 p,float radius=3)=>Vector3.ProjectOnPlane(transform.position-p,Vector3.up).sqrMagnitude<radius*radius&&Mathf.Abs(transform.position.y-p.y)<3;
        bool Earned=>jungle.CaptureState().coreClaimed&&World.Host.Actor.Session.HasClaimed(IgnarothRules.RequiredClaim)&&World.Host.Actor.Session.Count("quest.nucleus_germination")==1;
        public string RegionHeading=>Inside&&state.Dungeon>=0?DungeonHeading:Inside?"IGNAROTH · REINO DE LAS CENIZAS\nCalor "+state.heat.ToString("0")+"/100 · "+(Near(Refuge,8)?"Refugio seguro":IgnarothLayout.Exposure(transform.position)>0?"Aléjate de las fumarolas":"Nivel recomendado 31–40")+"\nExplora los cuatro accesos y encuentra descanso":null;
        public string Prompt{get{if(!Ready)return null;if(Inside&&state.Dungeon>=0)return DungeonPrompt;if(!Inside)return jungle.Inside&&jungle.CaptureState().dungeon<0&&Near(Gate)?(Earned?"Viajar a Ignaroth":"Ignaroth requiere el Núcleo de Germinación"):null;if(Near(Entry))return "Regresar a Xal’Kora";if(Near(Refuge,5))return "Descansar y guardar";for(int i=0;i<4;i++)if(Near(IgnarothLayout.Origin+IgnarothLayout.Mouth(i)))return "Entrar: "+AtlasCatalogue.Load().Region("ignaroth").sites[i].name;return null;}}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode){if(Environment.GetEnvironmentVariable("EDRATH_F11_DISABLED")=="1"||Bootstrap.Instance?.IsWorldCampaign!=true||!PhaseSevenScenes.IsCampaignPath(scene.path))return;foreach(var root in scene.GetRootGameObjects())foreach(var actor in root.GetComponentsInChildren<ProtagonistController>(true))if(actor.GetComponent<IgnarothFrontier>()==null)actor.gameObject.AddComponent<IgnarothFrontier>();}
        void Awake(){actor=GetComponent<ProtagonistController>();vitals=GetComponent<CharacterVitals>();}
        IEnumerator Start(){float until=Time.realtimeSinceStartup+180;while(true){jungle=GetComponent<XalkoraFrontier>();World=jungle?.World;if(jungle!=null&&jungle.Ready&&World!=null&&World.Ready)break;if(Time.realtimeSinceStartup>until)throw new TimeoutException("Ignaroth campaign services");yield return null;}Ready=true;sign=new GameObject("IgnarothContinentalSign");SceneManager.MoveGameObjectToScene(sign,gameObject.scene);sign.transform.position=Gate+Vector3.up*2;var text=sign.AddComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.GetComponent<Renderer>().sharedMaterial=text.font.material;text.text="IGNAROTH";text.fontSize=40;text.characterSize=.06f;text.anchor=TextAnchor.MiddleCenter;sign.AddComponent<Edrath.Nivoria.NivoriaRouteLabel>();}
        void EnsureRegion(){if(region!=null){region.SetActive(true);return;}region=new GameObject("Ignaroth_CumulativeExterior_v001");SceneManager.MoveGameObjectToScene(region,gameObject.scene);region.transform.position=IgnarothLayout.Origin;Landscape=region.AddComponent<IgnarothLandscape>();Landscape.Build();}
        void Warp(Vector3 p){Physics.SyncTransforms();actor.Teleport(Bootstrap.Instance.ArrivalPosition(p),Quaternion.identity);World.Host.Arena.PlayerCombat.World.ClearTransients();World.Host.Arena.HostileWorld.ClearTransients();World.Host.Arena.Binding.CameraRig.SnapToTarget();}
        public bool TryInteract(){
            if(!CanAct)return false;
            if(!Inside){if(!jungle.Inside||jungle.CaptureState().dungeon>=0||!Near(Gate))return false;if(!Earned){World.SetNotice("Recupera el Núcleo de Germinación para alcanzar Ignaroth.");return true;}StartCoroutine(Enter());return true;}
            if(state.Dungeon>=0)return InteractDungeon();if(Near(Entry)){StartCoroutine(Return());return true;}if(Near(Refuge,5))return SaveRefuge();
            for(int i=0;i<4;i++)if(Near(IgnarothLayout.Origin+IgnarothLayout.Mouth(i))){state.discoveredMask|=1<<i;EnterDungeon(i);return true;}return false;
        }
        IEnumerator Enter(){CampaignZoneTravel.Go(World,s=>{s.inventory.xalkora.inside=false;s.inventory.xalkora.dungeon=-1;s.ignaroth=s.ignaroth??new IgnarothState();s.ignaroth.visited=s.ignaroth.inside=true;s.ignaroth.interior=0;s.ignaroth.heat=0;});yield break;}
        IEnumerator Return(){CampaignZoneTravel.Go(World,s=>{s.ignaroth.inside=false;s.ignaroth.heat=0;s.inventory.xalkora.inside=true;s.inventory.xalkora.dungeon=-1;s.inventory.xalkora.dock=0;s.inventory.xalkora.checkpoint=0;},Gate+Vector3.right*3);yield break;}
        public bool SaveRefuge(){if(!CanAct||!Inside||!(state.Dungeon>=0?Near(RestPoint(state.Dungeon),2.6f):Near(Refuge,5)))return false;var old=state.Copy();state.checkpoint=true;state.heat=0;try{var saved=World.Host.CaptureSnapshot();saved.restPointId="reference-entry";bool recover=vitals.PrepareRest(saved.mandateResources);World.Host.Saves.Save(saved);if(recover)vitals.RestoreResources(saved.mandateResources,Time.time);World.SetNotice("Refugio de Ignaroth guardado. Calor disipado.");return true;}catch(Exception e)when(e is IOException||e is ArgumentException||e is UnauthorizedAccessException){state=old;World.SetNotice("No se pudo guardar: "+e.Message);return false;}}
        void Update(){if(!Ready)return;if(pending){pending=false;if(Inside){if(state.Dungeon<0)EnsureRegion();World.Host.Actor.Session.SetContinent(4);if(state.Dungeon>=0)EnterDungeon(state.Dungeon);else Warp(state.checkpoint?Refuge:Entry);}else if(region!=null)region.SetActive(false);}if(!Inside)return;float exposure=state.Dungeon>=0?DungeonExposure():IgnarothLayout.Exposure(transform.position);state.heat=IgnarothRules.StepHeat(state.heat,Time.deltaTime,Active,exposure,(state.Dungeon>=0?Near(IgnarothDungeonLayout.Entry(state.Dungeon),7):Near(Refuge,8)));if(Active&&(exposure>10||state.heat>=100)){damageClock+=Time.deltaTime;if(damageClock>=1){int ticks=Mathf.FloorToInt(damageClock);damageClock-=ticks;vitals.ApplyInternalDamage(ticks*(exposure>10?6:2),Time.time);}}else if(Active)damageClock=0;if(Active&&transform.position.y< -6){state.heat=0;Warp(state.Dungeon>=0?IgnarothDungeonLayout.Entry(state.Dungeon):state.checkpoint?Refuge:Entry);}}
        void LateUpdate(){if(!Ready||Camera.main==null)return;if(sign!=null)sign.GetComponent<Edrath.Nivoria.NivoriaRouteLabel>().Tick(Camera.main,transform,Active&&jungle.Inside&&!Inside);if(Inside){if(state.Dungeon>=0)TickDungeon();else if(Landscape!=null)Landscape.Tick(Camera.main,transform,Active,Time.deltaTime);}}
        public void CaptureInto(SaveData data){data.ignaroth=state.Copy();if(Inside)data.restPointId="reference-entry";}
        public void ValidateRestore(SaveData data){if(data.ignarothStates!=null&&(data.ignarothStates.Length>1||data.ignarothStates.Length==1&&data.ignarothStates[0]==null))throw new InvalidDataException("Ignaroth state envelope");data.ignaroth?.Validate(IgnarothRules.Earned(data));if(data.ignaroth?.inside==true&&(data.inventory?.xalkora?.inside==true||data.nivoria?.inside==true))throw new InvalidDataException("Two active regional locations");}
        public void RestoreFrom(SaveData data){state=data.ignaroth?.Copy()??new IgnarothState();pending=true;damageClock=0;foreach(var view in dungeonViews)if(view!=null)view.gameObject.SetActive(false);}
        public bool TryGetAtlasLocation(out RegionalAtlasLocation location){location=default;if(!Ready||!Inside||!vitals.Alive)return false;location=new RegionalAtlasLocation{RegionId="ignaroth",Label=state.Dungeon>=0?"Interior · Ignaroth · acceso exterior":"Ignaroth · posición física",Interior=state.Dungeon>=0,UV=IgnarothLayout.ToUV(state.Dungeon>=0?IgnarothLayout.Mouth(state.Dungeon):transform.position-IgnarothLayout.Origin)};return true;}
        public bool AtlasSiteConnected(string id)=>Ready&&Inside&&id!=null&&id.StartsWith("ignaroth.dungeon.",StringComparison.Ordinal)&&AtlasCatalogue.Load().Site(id)!=null;
        public void ObserveAtlas(ExplorationSession knowledge){if(knowledge!=null&&TryGetAtlasLocation(out var location)){jungle.ApplyAtlasProgress(knowledge);knowledge.ObserveConnectedRegion("ignaroth",location.UV,.035f);}}
        void OnDestroy(){if(region!=null)Destroy(region);foreach(var view in dungeonViews)if(view!=null)Destroy(view.gameObject);if(sign!=null)Destroy(sign);}
    }
}
