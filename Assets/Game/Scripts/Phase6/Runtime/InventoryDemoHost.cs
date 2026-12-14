using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Mandate;
using Edrath.Persistence;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Phase6
{
    [DefaultExecutionOrder(760)]public sealed class InventoryDemoHost:MonoBehaviour,Edrath.Prologue.IPrologueCampaignCheckpoint
    {
        public static string PersistenceRootOverride{get;set;}
        public InventoryScenario Scenario;
        public string CheckpointId="isolated-trial";
        string SaveSceneId=>Scenario!=null?Scenario.Id:"phase6-inventory-demo";
        public ArenaDirector Arena{get;private set;}
        public InventoryRuntimeBinding Actor{get;private set;}
        public InventoryPanel Panel{get;private set;}
        public InventoryStationPanel Stations{get;private set;}
        public InventorySpellBinding Spells{get;private set;}
        public MandateActorBinding Mandate{get;private set;}
        public SaveStore Saves{get;private set;}
        public bool Ready=>Actor!=null&&Panel!=null&&Saves!=null&&Spells!=null;
        public bool IsCampaign {get;private set;}
        public readonly List<InventoryWorldSource> Sources=new List<InventoryWorldSource>();
        Canvas controls;UnityEngine.UI.Text message,progressionHud,inputHints;MandateRules mandateRules;ArenaHud ownedHud;
        InventoryWorldSource selectedSource;UnityEngine.UI.Button interactButton;float nextSelection;
        public string LastResult{get;private set;}="Fase 6 · ensayo aislado; valores P0";
        public void SetWorldMessage(string message)=>LastResult=message;
        IEnumerator Start()
        {
            if(Scenario!=null){Scenario.Validate();LastResult=Scenario.IntroMessage;}
            foreach(var root in gameObject.scene.GetRootGameObjects()){Arena=root.GetComponentInChildren<ArenaDirector>();if(Arena!=null)break;}
            float until=Time.realtimeSinceStartup+15;while(Arena==null||Arena.PlayerCombat==null||Arena.HostileWorld==null){if(Time.realtimeSinceStartup>until)throw new TimeoutException("Inventory demo readiness");yield return null;}
            var boot=Bootstrap.Instance;IsCampaign=boot!=null&&boot.IsWorldCampaign&&PhaseSevenScenes.IsCampaignPath(gameObject.scene.path);
            mandateRules=MandateRules.Load();Mandate=Arena.Player.gameObject.AddComponent<MandateActorBinding>();Mandate.Configure(IsCampaign?boot.Mandate:new MandateSession(mandateRules),!IsCampaign);
            var curseCues=Mandate.GetComponent<Edrath.Phase5.MandateCueBinding>();if(curseCues==null)curseCues=Mandate.gameObject.AddComponent<Edrath.Phase5.MandateCueBinding>();curseCues.Configure(Mandate);
            Actor=Arena.Player.gameObject.AddComponent<InventoryRuntimeBinding>();Actor.Configure(IsCampaign?boot.InventoryState:new InventorySaveState(),IsCampaign);
            Spells=Arena.Player.gameObject.AddComponent<InventorySpellBinding>();Spells.Configure(Actor);
            Actor.Use.InCombat=()=>Arena.State==ArenaState.Fighting;
            Panel=InventoryPanel.Create(Actor);Panel.AtStation=AtStation;Panel.LegendaryEquipmentQuestId=IsCampaign?"campaign:legendary-delivery":"trial:legendary-certification";Arena.RewardSink=ClaimEnemy;
            string rootPath=PersistenceRootOverride??Path.Combine(GameIdentity.PersistentRoot,Scenario!=null?Scenario.PersistenceFolder:"Phase6Trial");Saves=IsCampaign?boot.CampaignSaves:new SaveStore(Path.Combine(rootPath,"inventory-trial.json"));
            Starter();CreateSources();BuildControls();Stations=InventoryStationPanel.Create(this);
            if(IsCampaign&&boot.PrologueState?.stage==2)Edrath.Prologue.PrologueMarkPresentation.Attach(Arena.Player.gameObject);
            Panel.ContextRequested=kind=>{var k=kind=="merchant"?ResourceSourceKind.Merchant:kind=="blacksmith"?ResourceSourceKind.Blacksmith:ResourceSourceKind.Workbench;return Stations.Open(Sources.Find(s=>s.Kind==k&&s.InReach(Actor)));};
            Panel.Controls.Interact=Interact;Actor.Session.Changed+=RefreshSourceViews;RefreshSourceViews();
        }
        void Starter()
        {
            if(IsCampaign&&Bootstrap.Instance.RestoringCampaign)return;
            if(Scenario!=null){string id="scenario:"+Scenario.Id+":starter";if(Actor.Session.HasClaimed(id))return;if(!Actor.Session.Claim(id,0,Scenario.Starter))throw new InvalidOperationException("Scenario starter inventory exceeds capacity");return;}
            var grants=new List<ItemStack>{new ItemStack("material.coins",500),new ItemStack("material.basic",15),new ItemStack("material.biome",6),new ItemStack("material.tool",4),new ItemStack("material.elite",3),new ItemStack("material.boss",3),new ItemStack("material.core",1),new ItemStack("material.plant",20),new ItemStack("material.ore",8),new ItemStack("armor.travel",1)};
            foreach(var item in ItemCatalogue.All)if(item.Effect!=ItemEffect.None)grants.Add(new ItemStack(item.Id,2));
            if(!Actor.Session.Claim("trial:starter:v1",0,grants.ToArray()))throw new InvalidOperationException("Starter inventory exceeds capacity.");
        }
        bool ClaimEnemy(EnemyActor enemy,int team)
        {
            if(team!=1||Arena.WaveIndex<0||Arena.WaveIndex>=Arena.Waves.Length)return false;
            var spawns=Arena.Waves[Arena.WaveIndex].Enemies;int index=Arena.AuthoredSpawnIndex(enemy);
            // Authored row survives identical species/origins and navigation snapping. Keep legacy lookup for direct diagnostic spawns only.
            if(index<0)index=EnemySpawnResolver.FindOriginIndex(spawns,enemy.Definition,enemy.Home);if(index<0||index>=spawns.Length)return false;
            var p=enemy.Definition;var grants=new List<ItemStack>();
            if(p.Coins>0)grants.Add(new ItemStack("material.coins",p.Coins));if(p.BasicMaterials>0)grants.Add(new ItemStack("material.basic",p.BasicMaterials));if(p.EliteMaterials>0)grants.Add(new ItemStack("material.elite",p.EliteMaterials));if(p.BossMaterials>0)grants.Add(new ItemStack("material.boss",p.BossMaterials));
            var key=(IsCampaign?"campaign:enemy:"+(p.PrototypeOnly?"":SaveSceneId+":"):"trial:enemy:")+(Arena.PatrolRoom>=0?"patrol"+Arena.PatrolRoom:Arena.WaveIndex.ToString())+":"+index;int xp=p.Experience>0?p.Experience:p.Role==EnemyRole.Boss?200:30+(int)p.Role*8;
            if(IsCampaign&&!p.PrototypeOnly&&p.Id.StartsWith("veldrath:")){
                bool repeat=Arena.Waves[Arena.WaveIndex].Label?.StartsWith("Rastro · ")==true;
                return Actor.Session.ClaimForest(repeat?key+":rest"+Actor.Session.PatrolCycle:key,xp,grants,p.Id,enemy.Level,(int)enemy.Category,repeat);
            }
            return Actor.Session.Claim(key,xp,grants.ToArray());
        }
        void CreateSources()
        {
            if(Scenario!=null){foreach(var s in Scenario.Sources){if(IsCampaign&&s.Id=="veldrath-ref:workbench")continue;Create(s.Id,s.Label,s.Kind,s.Position,s.Grants??Array.Empty<ItemStack>(),s.Prefab);}return;}
            Create("trial:chest:01","Cofre",ResourceSourceKind.Chest,new Vector3(-4,0,-7),new[]{new ItemStack("relic.ancient",1),new ItemStack("material.coins",80)});
            Create("trial:ore:01","Mineral",ResourceSourceKind.Mineral,new Vector3(-2,0,-7),new[]{new ItemStack("material.ore",4),new ItemStack("material.basic",2)});
            Create("trial:plant:01","Planta",ResourceSourceKind.Plant,new Vector3(0,0,-7),new[]{new ItemStack("material.plant",5),new ItemStack("material.region.1",4)});
            Create("trial:quest:proof","Entrega de ensayo",ResourceSourceKind.Quest,new Vector3(2,0,-7),new[]{new ItemStack("quest.proof",1)});
            Create("trial:merchant","Comerciante",ResourceSourceKind.Merchant,new Vector3(4,0,-7),Array.Empty<ItemStack>());
            Create("trial:workbench","Mesa de trabajo",ResourceSourceKind.Workbench,new Vector3(-2.2f,0,-4.8f),Array.Empty<ItemStack>());
            Create("trial:blacksmith","Herrero",ResourceSourceKind.Blacksmith,new Vector3(2.2f,0,-4.8f),Array.Empty<ItemStack>());
        }
        void Create(string id,string label,ResourceSourceKind kind,Vector3 position,ItemStack[] grants,GameObject visualPrefab=null)
        {
            var prefab=visualPrefab!=null?visualPrefab:Resources.Load<GameObject>("InventoryProps/"+kind);if(prefab==null)throw new InvalidOperationException("Missing authored inventory prop: "+kind);
            var go=Instantiate(prefab);go.name="InventorySource_"+kind;SceneManager.MoveGameObjectToScene(go,gameObject.scene);go.transform.position=position;
            var source=go.AddComponent<InventoryWorldSource>();source.PersistentId=id;source.Label=label;source.Kind=kind;source.Grants=grants;source.Experience=kind<ResourceSourceKind.Merchant?25:0;Sources.Add(source);if(kind==ResourceSourceKind.Chest)go.GetComponent<InventoryPropView>()?.SetClaimed(false,true);
        }
        public void AddWorldSource(string id,string label,ResourceSourceKind kind,Vector3 position,GameObject visualPrefab=null)
        {
            if(!Ready||Sources.Exists(s=>s.PersistentId==id))throw new InvalidOperationException("World source must be ready and unique.");
            Create(id,label,kind,position,Array.Empty<ItemStack>(),visualPrefab);
        }
        void RefreshSourceViews(){foreach(var source in Sources){var view=source.GetComponent<InventoryPropView>();if(view==null||source.Kind==ResourceSourceKind.Chest)continue;view.SetClaimed(source.Kind==ResourceSourceKind.Mineral||source.Kind==ResourceSourceKind.Plant?Actor.Session.GatherRemaining(source.PersistentId)>0:Actor.Session.HasClaimed(source.PersistentId));}}
        public InventoryWorldSource Nearest()
        {InventoryWorldSource best=null;float distance=float.PositiveInfinity;foreach(var source in Sources){if(source==null||!source.InReach(Actor)||source.Exhausted(Actor))continue;float d=Vector3.Distance(source.transform.position,Actor.transform.position);if(d<distance){best=source;distance=d;}}if(selectedSource!=null&&selectedSource.InReach(Actor)&&!selectedSource.Exhausted(Actor)&&Vector3.Distance(selectedSource.transform.position,Actor.transform.position)<=distance+.25f)return selectedSource;return best;}
        public bool Interact()
        {
            if(!Ready||Time.timeScale<=0||!Arena.PlayerVitals.Alive||Panel.IsOpen||Arena.Player.InputSuspended||Arena.Player.GetComponent<CharacterActions>().Busy)return false;var source=Nearest();if(source==null)return false;
            if(source.ShopClosed){LastResult="El comercio abre de 06 a 21.";return false;}
            if(source.Kind==ResourceSourceKind.Sign){if(!source.TryRead(Actor,out var text))return false;LastResult=text;return true;}
            if(source.Kind==ResourceSourceKind.Chest||source.Kind==ResourceSourceKind.Quest||source.Kind>=ResourceSourceKind.Merchant){
                bool opened=Stations.Open(source);
                if(opened&&(source.Kind==ResourceSourceKind.Merchant||source.Kind==ResourceSourceKind.Blacksmith))
                    Edrath.Audio.NpcConversationAudio.For(gameObject).Speak(source.Kind==ResourceSourceKind.Blacksmith?3:2,source.Label+". Comercio y equipo disponibles.",source.transform.position,()=>Panel!=null&&Panel.IsOpen&&Arena.PlayerVitals.Alive);
                return opened;
            }
            bool result=source.TryCollect(Actor);LastResult=result?source.Label+" recogido.":"No hay espacio o falta un requisito.";return result;
        }
        public bool AtStation(string kind)
        {var required=kind=="merchant"?ResourceSourceKind.Merchant:kind=="blacksmith"?ResourceSourceKind.Blacksmith:ResourceSourceKind.Workbench;foreach(var source in Sources)if(source.Kind==required&&source.InReach(Actor))return true;return false;}
        public bool CompleteTrialQuest()
        {
            if(!Ready||Time.timeScale<=0||!Arena.PlayerVitals.Alive||!Actor.Session.QuestAccepted("trial:legendary-certification")||!(AtStation("blacksmith")||Sources.Exists(s=>s.Kind==ResourceSourceKind.Quest&&s.InReach(Actor)))||!Actor.Session.DeliverQuest("trial:legendary-certification","quest.proof",1))return false;
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))Arena.PlayerCombat.Progression.CertifyQuestFromVerifiedProgression(kind);return true;
        }
        public bool SaveTrial()
        {
            if(!Ready||Time.timeScale<=0||!Arena.PlayerVitals.Alive||Actor.Use.Phase!=InventoryUsePhase.Idle)return false;
            Saves.Save(CaptureSnapshot());return true;
        }
        public SaveData CapturePrologueArrival()
        {
            if(!IsCampaign||!Ready)throw new InvalidOperationException("Campaign arrival is not ready");var snapshot=CaptureSnapshot();if(snapshot.sceneId!=PhaseSevenScenes.ReferenceId||snapshot.referenceWorld==null||snapshot.referenceWorld.completedEncounters!=0)throw new InvalidOperationException("Prologue must enter the uncompleted Veldrath entrance");snapshot.restPointId="reference-entry";CheckpointId=snapshot.restPointId;return snapshot;
        }
        public SaveData CaptureSnapshot()
        {
            if(!Ready)throw new InvalidOperationException("Inventory host is not ready");var save=SaveData.AtRestPoint(SaveSceneId,CheckpointId);save.character=Actor.GetComponent<CharacterAppearance>()?.Identity.Copy()??Bootstrap.Instance?.Character.Copy();save.inventory=Actor.Session.Capture();save.weapons=Arena.PlayerCombat.CaptureState(Time.time);save.mandate=Mandate.Session.Capture();save.mandateResources=Arena.PlayerVitals.CaptureResources(Time.time);SaveContributions.Capture(Actor.gameObject,save);if(save.prologue!=null)save.prologue.cityArrivalCheckpoint=false;return save;
        }
        public bool LoadTrial()
        {
            if(!Ready||Time.timeScale<=0)return false;var save=Saves.Load();return save.Success&&RestoreSnapshot(save.Data);
        }
        public bool RestoreSnapshot(SaveData data)
        {
            if(!Ready||Time.timeScale<=0||data==null||data.sceneId!=SaveSceneId||data.inventory==null||data.weapons==null||data.mandate==null||data.mandateResources==null)return false;
            var save=new SaveLoadResult(SaveLoadStatus.Loaded,data);
            SaveContributions.ValidateRestore(Actor.gameObject,save.Data);Actor.Use.Cancel();Arena.HostileWorld.ClearTransients();Arena.PlayerCombat.RestoreState(save.Data.weapons,Time.time);Actor.Session.Restore(save.Data.inventory);Mandate.Session.Restore(save.Data.mandate);Arena.PlayerVitals.RestoreResources(save.Data.mandateResources,Time.time);SaveContributions.Restore(Actor.gameObject,save.Data);
            if(Panel.IsOpen)Panel.Close();foreach(var source in Sources)if(source.Kind==ResourceSourceKind.Chest)source.GetComponent<InventoryPropView>()?.SetClaimed(false,true);RefreshSourceViews();
            if(data.character!=null){Actor.GetComponent<CharacterAppearance>()?.Apply(data.character);if(IsCampaign)Bootstrap.Instance.SetCharacter(data.character);}
            return true;
        }
        public bool RestockArrows()
        {
            if(!Ready||Time.timeScale<=0||!Arena.PlayerVitals.Alive||!AtStation("merchant")||Arena.PlayerCombat.Ammunition.Count>=Arena.PlayerCombat.Ammunition.Maximum)return false;
            if(!Actor.Session.Consume("material.coins",5))return false;Arena.PlayerCombat.Ammunition.Add(Math.Min(10,Arena.PlayerCombat.Ammunition.Maximum-Arena.PlayerCombat.Ammunition.Count));return true;
        }
        void BuildControls()
        {
            var hud=Arena.GetComponent<ArenaHud>();ownedHud=hud;if(hud!=null)hud.ExternalRewardsText=true;if(hud!=null&&hud.Canvas!=null)foreach(string name in new[]{"Equipment","EncounterActions"}){var found=hud.Canvas.transform.Find(name);if(found!=null)found.gameObject.SetActive(false);}
            if(hud!=null&&hud.Canvas!=null){var label=hud.Canvas.transform.Find("Rewards/SessionRewards");if(label!=null)progressionHud=label.GetComponent<UnityEngine.UI.Text>();}
            if(hud!=null&&hud.Canvas!=null){var help=hud.Canvas.transform.Find("Controls/ControlsText");if(help!=null){inputHints=help.GetComponent<UnityEngine.UI.Text>();inputHints.text="CONTROLES\nI / View: mochila\nE / A: interactuar\nWASD / stick: mover\nClic / RT: básico\nDerecho / LT: fuerte\nQ / RB: especial\nEspacio / B: esquiva\nMayús / LB: parada\nR / Y: trampa\nEsc / Start: pausa";}}
            controls=PrototypeUiFactory.Overlay("InventoryTrialControls",105);SceneManager.MoveGameObjectToScene(controls.gameObject,gameObject.scene);
            var interact=PrototypeUiFactory.Rect("InteractionPrompt",controls.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-200,72),new Vector2(200,114));interactButton=PrototypeUiFactory.Button(interact,"InteractSelected","E · Interactuar",()=>Interact());
            Edrath.UI.PadPrompt.Attach(interactButton.GetComponentInChildren<UnityEngine.UI.Text>().transform,"Interact","Interactuar");
            var promptNavigation=interactButton.navigation;promptNavigation.mode=UnityEngine.UI.Navigation.Mode.None;interactButton.navigation=promptNavigation;
            if(Scenario!=null&&!Scenario.ShowTrialControls){message=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Result",controls.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-220,135),new Vector2(220,175)),"Text",LastResult,13);return;}
            var row=PrototypeUiFactory.Rect("TrialActions",controls.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-225,60),new Vector2(225,133));
            string[] labels={"Interactuar","Encuentro","Guardar","Cargar","Certificar","Flechas: 5 m","Fragmento","Recuperar"};Func<bool>[] calls={Interact,()=>Arena.StartNextWave(),SaveTrial,LoadTrial,CompleteTrialQuest,RestockArrows,()=>Mandate.ReceiveFragment("trial:fragment"),()=>{if(Arena.State==ArenaState.Defeated)return Arena.Restart();Arena.PlayerVitals.RestoreAtRest();return true;}};
            for(int i=0;i<labels.Length;i++){int n=i;var cell=PrototypeUiFactory.Rect("Action"+i,row,new Vector2(i%4*.25f,i<4?.5f:0),new Vector2((i%4+1)*.25f,i<4?1:.5f),new Vector2(2,2),new Vector2(-2,-2));var b=PrototypeUiFactory.Button(cell,"Do"+i,labels[i],()=>{LastResult=calls[n]()?"Completado · "+labels[n]:"No disponible: alcance, estado, recursos o requisito.";});b.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=14;}
            row.gameObject.SetActive(false);var options=PrototypeUiFactory.Rect("TrialOptions",controls.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-120,18),new Vector2(120,49));PrototypeUiFactory.Button(options,"ToggleTrialOptions","Opciones de ensayo",()=>{bool show=!row.gameObject.activeSelf;row.gameObject.SetActive(show);interact.gameObject.SetActive(!show);});
            message=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Result",controls.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-220,135),new Vector2(220,175)),"Text",LastResult,13);
        }
        CanvasGroup notice;
        int lastXp=-1, lastCoins=-1, lastLevel=-1;
        float noticeUntil;

        int shownFind;
        void UpdateProgressNotice()
        {
            var inventory=Actor.Session;
            int coins=inventory.Count("material.coins");
            if(notice==null)
            {
                var owner=progressionHud.transform.parent.gameObject;
                if(!owner.TryGetComponent(out notice)) notice=owner.AddComponent<CanvasGroup>();
                notice.blocksRaycasts=false;
            }
            bool fresh=shownFind!=inventory.FindSerial;shownFind=inventory.FindSerial;
            if(fresh||lastXp!=inventory.Experience||lastLevel!=inventory.Level||lastCoins!=coins)
            {
                lastXp=inventory.Experience;
                lastLevel=inventory.Level;
                lastCoins=coins;
                progressionHud.text=fresh&&!string.IsNullOrEmpty(inventory.LastFind)?"BOTÍN\n"+inventory.LastFind:$"PROGRESIÓN\nNv. {lastLevel}/40 · EXP {lastXp}\nMonedas {coins}";
                noticeUntil=Time.time+3.5f;
            }
            notice.alpha=Mathf.Clamp01((noticeUntil-Time.time)/.45f);
        }
        void Update(){if(inputHints!=null)inputHints.text=Edrath.InputSystem.EdrathControlPreferences.ControlsSummary;if(Ready&&Time.unscaledTime>=nextSelection){nextSelection=Time.unscaledTime+.1f;var nearest=Nearest();if(nearest!=selectedSource){if(selectedSource!=null)selectedSource.GetComponent<InventoryPropView>()?.SetSelected(false);selectedSource=nearest;if(nearest!=null)nearest.GetComponent<InventoryPropView>()?.SetSelected(true);}if(interactButton!=null){interactButton.interactable=nearest!=null&&!Panel.IsOpen&&!Arena.Player.GetComponent<CharacterActions>().Busy;interactButton.GetComponentInChildren<UnityEngine.UI.Text>().text=nearest==null?Edrath.InputSystem.EdrathControlPreferences.InteractionHint+" · Acércate a un objeto":Edrath.InputSystem.EdrathControlPreferences.InteractionHint+" · "+(nearest.Kind==ResourceSourceKind.Sign?"Leer ":nearest.Kind==ResourceSourceKind.Chest?"Abrir ":nearest.Kind<ResourceSourceKind.Merchant?"Recoger ":"Usar ")+nearest.Label;}}if(message!=null)message.text=LastResult;if(progressionHud!=null&&Ready)UpdateProgressNotice();}
        void OnDestroy(){if(ownedHud!=null)ownedHud.ExternalRewardsText=false;if(Actor!=null&&Actor.Session!=null)Actor.Session.Changed-=RefreshSourceViews;if(Arena!=null)Arena.RewardSink=null;if(controls!=null)Destroy(controls.gameObject);if(mandateRules!=null&&mandateRules.hideFlags==HideFlags.HideAndDontSave)Destroy(mandateRules);}
    }
    public static class InventoryDemoMenu
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Register(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.path!=PhaseOneScenes.MainMenu||UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Phase6InventoryDemo.unity")<0)return;var canvas=PrototypeUiFactory.Overlay("Phase6MenuEntry",5);SceneManager.MoveGameObjectToScene(canvas.gameObject,scene);
            var row=PrototypeUiFactory.Rect("InventoryDemo",canvas.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-168,176),new Vector2(168,222));PrototypeUiFactory.Button(row,"BeginInventoryDemo","Inventario y progresión · Fase 6",()=>Bootstrap.Instance?.BeginInventoryDemo());
        }
    }
}
