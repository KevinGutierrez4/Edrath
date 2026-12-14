using System;
using System.Collections;
using System.IO;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.InputSystem;
using Edrath.Persistence;
using Edrath.Phase6;
using Edrath.UI;
using Edrath.Veldrath;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Edrath.Atlas
{
    [DefaultExecutionOrder(850)]
    public sealed class AtlasSceneBinding:MonoBehaviour,ISaveSnapshotContributor,Edrath.UI.ICampaignPage
    {
        int Edrath.UI.ICampaignPage.PageSlot=>2;
        string Edrath.UI.ICampaignPage.PageTitle=>"Mapa";
        bool Edrath.UI.ICampaignPage.OpenPage()=>Open();

        public ExplorationSession Session{get;private set;}public AtlasPanel Panel{get;private set;}public InventoryDemoHost Host{get;private set;}
        public bool Ready{get;private set;}public bool IsMenu{get;private set;}public string LoadNotice{get;private set;}="";
        public int InteriorDungeon=>Host!=null&&Host.IsCampaign?VeldrathRegionalLocations.DungeonIndexForScene(Host.gameObject.scene.path):-1;
        public bool HasMapLocation=>RegionalLocation(out _)||HasPhysicalPlayer||Ready&&Host!=null&&Host.Arena.PlayerVitals.Alive&&InteriorDungeon>=0;
        public string PlayerLocationLabel=>RegionalLocation(out var active)?active.Label:InteriorDungeon>=0?"Interior · "+VeldrathRegionalLocations.DungeonName(InteriorDungeon)+" · ancla de entrada exterior":"Bosque Marchito · posición física";
        public bool HasPhysicalPlayer
        {
            get
            {
                if(RegionalLocation(out _)||Host==null||!Host.Ready||!Host.Arena.PlayerVitals.Alive||Host.gameObject.scene.path!=PhaseSevenScenes.Reference)return false;
                var p=new Vector2(Host.Actor.transform.position.x,Host.Actor.transform.position.z);
                return AtlasCatalogue.InReference(p)||ground!=null&&ground.RegionalSurface!=null&&ground.RegionalSurface.TrySample(p,out _);
            }
        }
        public Vector2 PlayerUV=>RegionalLocation(out var active)?active.UV:InteriorDungeon>=0&&HasMapLocation?VeldrathRegionalLocations.DungeonUV(InteriorDungeon):HasPhysicalPlayer?AtlasCatalogue.ReferenceToUV(new Vector2(Host.Actor.transform.position.x,Host.Actor.transform.position.z)):Vector2.zero;
        public bool ConnectedDungeon(string id)=>RegionallyConnected(id)||Host!=null&&Host.IsCampaign&&id!=null&&id.StartsWith("veldrath.dungeon.",StringComparison.Ordinal)&&(InteriorDungeon>=0||world?.Canonical?.RegionalEntrancesReady==true);
        MonoBehaviour[] regionalProviders;
        bool RegionalLocation(out RegionalAtlasLocation location){if(regionalProviders!=null)foreach(var provider in regionalProviders)if(provider!=null&&provider is IRegionalAtlasLocation adapter&&adapter.TryGetAtlasLocation(out location))return true;location=default;return false;}
        public int PlayerRegionIndex=>RegionalLocation(out var location)?AtlasCatalogue.Load().Index(location.RegionId):0;
        bool RegionallyConnected(string id){if(regionalProviders!=null)foreach(var provider in regionalProviders)if(provider!=null&&provider is IRegionalAtlasLocation adapter&&adapter.AtlasSiteConnected(id))return true;return false;}
        VeldrathApothecaryDefinition questDefinition;
        // Presentation of known quest targets only. Reading this never mutates exploration/save.
        public bool ApothecaryMarker(int index,out Vector2 uv,out string caption,out string description,bool details=true)
        {
            uv=Vector2.zero;caption=description="";
            if(!Ready||Host==null||!Host.IsCampaign||index<0||index>3||!HasMapLocation)return false;
            if(questDefinition==null)questDefinition=Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary");if(questDefinition==null)return false;
            var s=Host.Actor.Session;bool accepted=s.QuestAccepted(CanonicalVeldrathDirector.ApothecaryQuest),complete=s.QuestComplete(CanonicalVeldrathDirector.ApothecaryQuest);
            var position=VeldrathRegionalLocations.ApothecaryXZ;
            if(!details)
            {
                if(index>0){int source=index-1;if(!accepted||complete||s.Count(questDefinition.IngredientItems[source])>0)return false;position=VeldrathRegionalLocations.ApothecaryIngredientXZ(source);}
                caption=index==0?"Boticario":index==1?"Ingrediente D1":index==2?"Ingrediente D2":"Ingrediente D3";uv=AtlasCatalogue.ReferenceToUV(position);return true;
            }
            if(index==0)
            {
                caption="Boticario";int count=0;foreach(string id in questDefinition.IngredientItems)if(s.Count(id)>0)count++;
                description="EL ÚLTIMO BOTICARIO\n\nBoticario de Veldrath, junto al cruce de caminos cercano a la ciudad.\n\n"+(complete?"Ingredientes entregados. El encargo está completado.":!accepted?"Acércate y pulsa E / A para hablar y aceptar su encargo.":count==3?"Ya tienes los tres ingredientes. Vuelve y habla con el boticario para entregarlos.":"Ingredientes reunidos: "+count+"/3. Los diamantes del encargo señalan las fuentes que faltan, junto a D1, D2 y D3.");
            }
            else
            {
                int source=index-1;if(!accepted||complete||s.Count(questDefinition.IngredientItems[source])>0)return false;
                position=VeldrathRegionalLocations.ApothecaryIngredientXZ(source);caption="Ingrediente D"+index;
                description="EL ÚLTIMO BOTICARIO\n\nIngrediente junto a D"+index+" · "+VeldrathRegionalLocations.DungeonName(source)+".\n\nBusca la planta señalada cerca de la entrada exterior. Acércate y pulsa E / A para recogerla una vez.\n\nNo es necesario vencer al guardián para recoger este ingrediente.";
            }
            uv=AtlasCatalogue.ReferenceToUV(position);description+="\n\nLa línea une el símbolo con su posición en el terreno.";return true;
        }
        GameplayInputReader reader;Canvas launcher;bool closing;VeldrathWorldDirector world;VeldrathGround ground;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Register(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.path!=PhaseOneScenes.MainMenu&&!PhaseSevenScenes.IsCampaignPath(scene.path))return;
            foreach(var root in scene.GetRootGameObjects())if(root.GetComponentInChildren<AtlasSceneBinding>(true)!=null)return;
            if(scene.path==PhaseOneScenes.MainMenu){var go=new GameObject("AtlasMenuBinding");SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<AtlasSceneBinding>().IsMenu=true;}
            else new GameObject("AtlasSceneInstaller").AddComponent<AtlasSceneInstaller>().Install(scene);
        }
        public static AtlasSceneBinding Attach(InventoryDemoHost host)
        {var binding=host.Actor.GetComponent<AtlasSceneBinding>();if(binding==null)binding=host.Actor.gameObject.AddComponent<AtlasSceneBinding>();binding.Host=host;return binding;}
        IEnumerator Start()
        {
            Session=new ExplorationSession();
            if(!IsMenu){float until=Time.realtimeSinceStartup+25;while(Host==null||!Host.Ready||(world=FindAnyObjectByType<VeldrathWorldDirector>())==null||!world.Ready){if(Time.realtimeSinceStartup>until)throw new TimeoutException("Atlas waits for existing world");yield return null;}
                regionalProviders=Host.Actor.GetComponents<MonoBehaviour>();ground=FindAnyObjectByType<VeldrathGround>();reader=Host.Arena.Player.InputSource as GameplayInputReader;reader?.EnableAtlasControls();Host.Panel.ContextClosed+=ContextClosed;
                if(Host.IsCampaign)Session.Restore(Edrath.SceneFlow.Bootstrap.Instance.CampaignExploration);
                else {var save=Host.Saves.Load();if(save.Success)RestoreFrom(save.Data);else LoadNotice=save.Status.ToString();}
            }else{
                // The main menu reflects only the selected campaign slot. Legacy saves
                // remain available through explicit import, never as a silent fallback.
                var boot=Edrath.SceneFlow.Bootstrap.Instance;
                var loaded=boot.CampaignSaves.Load();if(Edrath.SceneFlow.Bootstrap.CanResumeCampaign(loaded))Session.Restore(loaded.Data.exploration);LoadNotice=loaded.Status.ToString();
            }
            launcher=PrototypeUiFactory.Overlay("AtlasLauncher",108);SceneManager.MoveGameObjectToScene(launcher.gameObject,gameObject.scene);
            var anchor=IsMenu?new Vector2(1,0):Vector2.one;
            var row=PrototypeUiFactory.Rect("AtlasEntry",launcher.transform,anchor,anchor,IsMenu?new Vector2(-195,18):new Vector2(-185,-333),IsMenu?new Vector2(-15,61):new Vector2(-15,-290));var button=PrototypeUiFactory.Button(row,"OpenAtlas",IsMenu?"Atlas del mundo":"M · Mapa",()=>Toggle());button.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=17;
            if(!IsMenu)Edrath.UI.PadPrompt.Attach(button.GetComponentInChildren<UnityEngine.UI.Text>().transform,"Atlas","Mapa");
            Ready=true;
        }
        public bool Open()
        {
            if(!Ready||Panel!=null&&Panel.Opened)return false;
            if(Host!=null&&(!HasMapLocation||!Host.Panel.BeginContext("Atlas")))return false;
            try{if(Panel==null){Panel=AtlasPanel.Create(this,Session);Panel.Closed+=PanelClosed;}Panel.Open();return true;}
            catch{if(Host!=null&&Host.Panel!=null)Host.Panel.Close();throw;}
        }
        public bool CanUseWaypoints=>FieldZone==0&&world!=null&&world.RestPanel!=null&&world.RestPanel.Exterior;
        internal VeldrathRestPanel Waypoints=>CanUseWaypoints?world.RestPanel:null;
        public bool OpenWaypoints(int slot=-1){
            if(!CanUseWaypoints||Panel==null||!Panel.Opened)return false;
            var rest=world.RestPanel;
            if(slot>=0&&(!rest.MapStop(slot,out var pos,out _)||Vector3.Distance(Host.Actor.transform.position,pos)<=2.2f))return false;
            Panel.Close();return rest.Routes()&&(slot<0||rest.SelectStop(slot));
        }
        public void Toggle(){if(Panel!=null&&Panel.Opened)Panel.Close();else Open();}
        void ContextClosed(){if(Panel!=null&&Panel.Opened)Panel.Close();}
        void PanelClosed(){if(closing)return;closing=true;if(Host!=null&&Host.Panel!=null&&Host.Panel.IsOpen)Host.Panel.Close();closing=false;}
        void Update(){if(!Ready)return;if(Host!=null){reader=Host.Arena.Player.InputSource as GameplayInputReader;reader?.EnableAtlasControls();}
            if(reader!=null&&reader.ConsumeAtlasPressed())Toggle();if(Panel!=null&&Panel.Opened&&Host!=null&&!Host.Arena.PlayerVitals.Alive)Panel.Close();}
        public int FieldZone=>InteriorDungeon>=0?InteriorDungeon+1:HasPhysicalPlayer?0:-1;
        float nextSurvey;
        void LateUpdate(){
            if(Ready&&Host!=null&&Host.Ready&&Host.Arena.PlayerVitals.Alive&&Time.timeScale>0&&Time.time>=nextSurvey)
            {
                nextSurvey=Time.time+.16f;
                int zone=FieldZone;
                if(zone>=0)
                {
                    Vector3 origin=Host.Actor.transform.position;
                    Session.Survey(zone,origin);
                    // Survey reachable ground in sight, not the entire room or secret doors.
                    for(int i=0;i<12;i++)
                    {
                        float angle=i*2.399963f+nextSurvey*3;
                        var offset=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(2+i%4*1.85f);
                        if(!UnityEngine.AI.NavMesh.SamplePosition(origin+offset,out var surface,1.6f,UnityEngine.AI.NavMesh.AllAreas))continue;
                        if(UnityEngine.AI.NavMesh.Raycast(origin,surface.position,out _,UnityEngine.AI.NavMesh.AllAreas))continue;
                        if(Physics.Linecast(origin+Vector3.up*1.3f,surface.position+Vector3.up*.6f,Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))continue;
                        Session.Survey(zone,surface.position);
                    }
                }
            }
            if(Ready&&regionalProviders!=null)foreach(var provider in regionalProviders)if(provider!=null&&provider is IRegionalAtlasLocation adapter)adapter.ObserveAtlas(Session);if(Ready&&HasPhysicalPlayer){var p=Host.Actor.transform.position;var xz=new Vector2(p.x,p.z);if(ground!=null&&ground.RegionalSurface!=null)Session.ObserveRegionalExterior(xz);else Session.Observe(PhaseSevenScenes.ReferenceId,xz);if(world?.Canonical?.RegionalEntrancesReady==true)for(int i=0;i<4;i++)Session.ObserveRegionalEntrance(i,xz);}}
        public void CaptureInto(SaveData snapshot){VeldrathAtlasProgress.Apply(world?.Canonical?.Facts,Session);snapshot.exploration=Session?.Capture();}
        public void ValidateRestore(SaveData snapshot){snapshot.exploration?.Validate();}
        public void RestoreFrom(SaveData snapshot){Session?.Restore(snapshot.exploration);}
        void OnDisable(){if(Panel!=null&&Panel.Opened)Panel.Close();}
        void OnDestroy(){if(Host!=null&&Host.Panel!=null)Host.Panel.ContextClosed-=ContextClosed;if(Panel!=null)Destroy(Panel.gameObject);if(launcher!=null)Destroy(launcher.gameObject);}
    }
    public sealed class AtlasSceneInstaller:MonoBehaviour
    {
        public void Install(Scene scene){SceneManager.MoveGameObjectToScene(gameObject,scene);StartCoroutine(Wait(scene));}
        IEnumerator Wait(Scene scene)
        {
            float until=Time.realtimeSinceStartup+25;InventoryDemoHost host=null;
            while(scene.isLoaded){foreach(var root in scene.GetRootGameObjects()){host=root.GetComponentInChildren<InventoryDemoHost>();if(host!=null&&host.Ready)break;}if(host!=null&&host.Ready){AtlasSceneBinding.Attach(host);Destroy(gameObject);yield break;}if(Time.realtimeSinceStartup>until){Debug.LogError("Atlas scene installer timed out");Destroy(gameObject);yield break;}yield return null;}
        }
    }
}
