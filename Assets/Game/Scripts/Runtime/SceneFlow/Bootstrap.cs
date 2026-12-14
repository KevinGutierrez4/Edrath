using UnityEngine;
using System.IO;
using Edrath.Core;
using Edrath.Persistence;

namespace Edrath.SceneFlow
{
    [DisallowMultipleComponent, RequireComponent(typeof(SceneLoader))]
    public sealed partial class Bootstrap : MonoBehaviour
    {
        public static Bootstrap Instance { get; private set; }
        public GameState State { get; private set; }
        public SceneLoader Scenes { get; private set; }
        public SaveStore Saves { get; private set; }
        public SaveStore CampaignSaves { get; private set; }
        public bool IsWorldCampaign { get; private set; }
        public Edrath.Progression.CampaignDifficulty Difficulty {get;private set;}
        public bool SelectNewDifficulty(Edrath.Progression.CampaignDifficulty value){Edrath.Progression.CampaignChallenge.Validate(value);if(IsWorldCampaign||IsPrologue||value==Edrath.Progression.CampaignDifficulty.Absolute&&!Edrath.Progression.CampaignChallengeProfile.AbsoluteUnlocked)return false;Difficulty=value;return true;}
        public void RestoreDifficulty(SaveData data){Edrath.Progression.CampaignChallenge.Validate(data.difficulty);Difficulty=data.difficulty;}
        public bool RestoringCampaign=>IsWorldCampaign&&pendingCampaignSnapshot!=null;
        private SaveData pendingCampaignSnapshot;
        public string LastCampaignError { get; private set; }
        public Edrath.Exploration.ExplorationSaveState CampaignExploration { get; private set; }
        public Edrath.Mandate.MandateSession Mandate { get; private set; }
        public Edrath.Character.CharacterResourceSnapshot PendingMandateResources { get; set; }
        private Edrath.Mandate.MandateRules mandateRules;
        public string ResumedRestPointId { get; private set; }
        public Edrath.Character.CharacterIdentity Character { get; private set; } = new Edrath.Character.CharacterIdentity();
        public void SetCharacter(Edrath.Character.CharacterIdentity identity) { identity.Validate(); Character = identity.Copy(); }
        public Edrath.Weapons.WeaponSaveState WeaponState { get; private set; } = new Edrath.Weapons.WeaponSaveState();
        public Edrath.Inventory.InventorySaveState InventoryState { get; private set; } = new Edrath.Inventory.InventorySaveState();
        public void SetInventory(Edrath.Inventory.InventorySaveState value){value.Validate();InventoryState=JsonUtility.FromJson<Edrath.Inventory.InventorySaveState>(JsonUtility.ToJson(value));}
        private Edrath.Weapons.WeaponSaveState weaponsBeforeCombatDemo;
        public bool InCombatDemo=>weaponsBeforeCombatDemo!=null;
        public bool BeginCombatDemo()
            => BeginTrainingDemo(PhaseFourScenes.CombatDemo);
        public bool BeginMandateDemo()
            => BeginTrainingDemo(Edrath.Mandate.PhaseFiveScenes.Demo);
        public bool BeginInventoryDemo()=>BeginTrainingDemo(Edrath.Inventory.PhaseSixScenes.Demo);
        public bool BeginVeldrathReference()=>BeginTrainingDemo(PhaseSevenScenes.Reference);
        private bool BeginTrainingDemo(string path)
        {
            if(Scenes==null||Scenes.IsLoading||InCombatDemo)return false;
            var previous=WeaponState;
            var catalogue=Resources.Load<Edrath.Weapons.WeaponCatalogue>("WeaponCatalogueP0");
            WeaponState=Edrath.Weapons.WeaponSaveState.New((Edrath.Weapons.WeaponKind)previous.Equipped,catalogue!=null?catalogue.StartingArrows:30);
            for(int i=0;i<WeaponState.Known.Length;i++)WeaponState.Known[i]=true;
            if(Scenes.TryLoad(path)){weaponsBeforeCombatDemo=previous;return true;}
            WeaponState=previous;return false;
        }
        private void RestoreCombatDemoState()
        {
            if(weaponsBeforeCombatDemo!=null&&Scenes.CurrentContentPath==PhaseOneScenes.MainMenu)
            {WeaponState=weaponsBeforeCombatDemo;weaponsBeforeCombatDemo=null;}
            if(Scenes.CurrentContentPath==PhaseOneScenes.MainMenu){IsWorldCampaign=false;IsPrologue=false;}
        }
        public void SetStartingWeapon(Edrath.Weapons.WeaponKind weapon)
        {
            var catalogue = Resources.Load<Edrath.Weapons.WeaponCatalogue>("WeaponCatalogueP0");
            WeaponState = Edrath.Weapons.WeaponSaveState.New(weapon, catalogue != null ? catalogue.StartingArrows : 30);
            InventoryState=new Edrath.Inventory.InventorySaveState();
        }
        // Used only by the explicitly requested executable verification journey.
        public static string PersistenceRootOverride { get; set; }
#if UNITY_EDITOR
        public static string TestPersistenceRoot { get; set; }
#endif

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("Duplicate Edrath Boot scene detected.");
                enabled = false;
                return;
            }
            Instance = this;
            State = new GameState();
            string persistenceRoot = PersistenceRootOverride;
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(TestPersistenceRoot)) persistenceRoot = TestPersistenceRoot;
#endif
            if (string.IsNullOrEmpty(persistenceRoot)) persistenceRoot = GameIdentity.PersistentRoot;
            if(GetComponent<Edrath.Prologue.ProloguePreviewContext>()!=null) persistenceRoot=Path.Combine(persistenceRoot,"ProloguePreview");
            Saves = new SaveStore(Path.Combine(persistenceRoot, "Phase1", "rest-point.json"));
            CampaignSaves = new SaveStore(Path.Combine(persistenceRoot, "Campaign", "campaign.json"));
            SaveStore.PreparingSave+=StampOath;
            Character = Edrath.Character.AppearanceProfileStore.Load();
            Scenes = GetComponent<SceneLoader>();
            Scenes.Initialize(State);
            Scenes.ContentChanged+=RestoreCombatDemoState;
            mandateRules = Edrath.Mandate.MandateRules.Load(); Mandate = new Edrath.Mandate.MandateSession(mandateRules);
            gameObject.AddComponent<Edrath.Mandate.MandateSceneAdapter>().Initialize(this);
            gameObject.AddComponent<Edrath.Inventory.InventorySceneAdapter>().Initialize(this);
            gameObject.AddComponent<Edrath.Learning.PlayerLearningDirector>().Initialize(this);
        }
        private void Start() { if (Instance == this && GetComponent<Edrath.Prologue.ProloguePreviewContext>()==null) Scenes.TryLoadMenu(); }
        public bool PendingResurrection {get;set;}
        public bool FirstDeathHeard {get;set;}
        public int MandateRetorts {get;set;}
        void StampOath(SaveStore store,SaveData data)
        {
            if(ReferenceEquals(store,CampaignSaves)&&IsWorldSnapshot(data))data.firstDeathHeard|=FirstDeathHeard;
        }
        private void OnDestroy() { SaveStore.PreparingSave-=StampOath; if(Scenes!=null)Scenes.ContentChanged-=RestoreCombatDemoState;if (Instance == this) Instance = null;
            if(mandateRules!=null&&mandateRules.hideFlags==HideFlags.HideAndDontSave)Destroy(mandateRules); }

        public bool BeginPrototype()
        {
            if(Scenes==null||Scenes.IsLoading)return false;
            var prior=Mandate.Capture();var resources=PendingMandateResources;var rest=ResumedRestPointId;
            ResumedRestPointId = null;
            Mandate.Restore(new Edrath.Mandate.MandateSaveState()); PendingMandateResources = null;
            if(Scenes.TryLoadPrototype())return true;
            Mandate.Restore(prior);PendingMandateResources=resources;ResumedRestPointId=rest;return false;
        }

        // The legacy entry points remain available to diagnostics. Production never enters
        // through BeginTrainingDemo: that path intentionally grants every training weapon.
        public bool BeginCampaign()
        {
            var catalogue=Resources.Load<Edrath.Weapons.WeaponCatalogue>("WeaponCatalogueP0");
            var fresh=SaveData.AtRestPoint(PhaseSevenScenes.ReferenceId,"reference-entry");
            fresh.character=Character.Copy();fresh.difficulty=Difficulty;
            fresh.weapons=Edrath.Weapons.WeaponSaveState.New((Edrath.Weapons.WeaponKind)WeaponState.Equipped,catalogue!=null?catalogue.StartingArrows:30);
            fresh.inventory=new Edrath.Inventory.InventorySaveState();fresh.mandate=new Edrath.Mandate.MandateSaveState();
            if(completingPrologueHandoff&&PrologueState!=null&&PrologueState.stage==2){fresh.prologue=PrologueState.Copy();fresh.mandate=Mandate.Capture();}
            fresh.referenceWorld=new ReferenceWorldState{sceneId=PhaseSevenScenes.ReferenceId,completedEncounters=0};
            return EnterCampaign(fresh,false);
        }
        public static bool CanResumeCampaign(SaveLoadResult saved)=>saved.Success&&(IsWorldSnapshot(saved.Data)||IsPrologueSnapshot(saved.Data));
        public static bool IsWorldSnapshot(SaveData saved)=>saved!=null&&saved.referenceWorld!=null&&saved.referenceWorld.sceneId==saved.sceneId&&
            (saved.sceneId==PhaseSevenScenes.ReferenceId&&(saved.restPointId=="reference-entry"||saved.restPointId=="reference-clearing"||saved.canonicalVeldrath!=null&&(saved.restPointId=="veldrath-town-plaza"||VeldrathRegionalLocations.EntranceRestIndex(saved.restPointId)>=0))&&saved.referenceWorld.completedEncounters>=0&&saved.referenceWorld.completedEncounters<=5||
             saved.sceneId==PhaseSevenScenes.SanctuaryId&&(saved.restPointId=="sanctuary-entry"||saved.restPointId=="sanctuary-threshold")&&saved.canonicalVeldrath!=null&&saved.referenceWorld.completedEncounters>=0&&saved.referenceWorld.completedEncounters<=3||
             IsRegionalDungeonSnapshot(saved));
        static bool IsRegionalDungeonSnapshot(SaveData saved)
        {
            int index=PhaseSevenScenes.LocalDungeonIndex(saved.sceneId);
            return index>=0&&saved.canonicalVeldrath?.Regional!=null&&
                (saved.restPointId==PhaseSevenScenes.LocalRestId(index)||saved.restPointId==PhaseSevenScenes.LocalRestId(index,true))&&
                saved.referenceWorld.completedEncounters==saved.canonicalVeldrath.Regional.clearedEncounters[index];
        }
        public bool ContinueCampaign()
        {
            var saved=CampaignSaves.Load();
            if(!CanResumeCampaign(saved)){LastCampaignError="No hay una campaña integrada compatible. Los archivos anteriores se conservan.";return false;}
            if(IsPrologueSnapshot(saved.Data))return ResumePrologue(saved.Data);
            return EnterCampaign(saved.Data,true);
        }
        public SaveLoadResult LegacyReferenceSave()=>new SaveStore(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(CampaignSaves.FilePath)),"Phase7Reference","inventory-trial.json")).Load();
        // An explicit player choice; source files are only read. Commit to the new slot
        // happens later at a rest point, through the same atomic SaveStore.
        public bool ImportLegacyCampaign(bool referenceWorld)
        {
            var loaded=referenceWorld?LegacyReferenceSave():Saves.Load();
            if(referenceWorld?!IsWorldSnapshot(loaded.Success?loaded.Data:null):!CanResume(loaded)){LastCampaignError="La partida elegida no se puede importar.";return false;}
            var saved=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(loaded.Data));
            saved.character=saved.character??Character.Copy();
            saved.sceneId=PhaseSevenScenes.ReferenceId;
            if(!referenceWorld){saved.restPointId="reference-entry";saved.referenceWorld=new ReferenceWorldState{sceneId=PhaseSevenScenes.ReferenceId};}
            return EnterCampaign(saved,true);
        }
        private bool EnterCampaign(SaveData snapshot,bool restore)
        {
            if(Scenes==null||Scenes.IsLoading||InCombatDemo||IsWorldCampaign)return false;
            var previousDifficulty=Difficulty;Difficulty=snapshot.difficulty;
            var previousCharacter=Character.Copy();var previousWeapons=WeaponState;var previousInventory=InventoryState;
            var previousMandate=Mandate.Capture();var previousResources=PendingMandateResources;var previousRest=ResumedRestPointId;var previousExploration=CampaignExploration;
            var previousPrologue=PrologueState;PrologueState=snapshot.prologue?.Copy();
            SetCharacter(snapshot.character??Character);WeaponState=(snapshot.weapons??new Edrath.Weapons.WeaponSaveState()).Copy();
            SetInventory(snapshot.inventory??new Edrath.Inventory.InventorySaveState());Mandate.Restore(snapshot.mandate??new Edrath.Mandate.MandateSaveState());
            PendingMandateResources=snapshot.mandateResources;ResumedRestPointId=restore?snapshot.restPointId:null;
            CampaignExploration=snapshot.exploration?.Copy();
            pendingCampaignSnapshot=restore?JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(snapshot)):null;IsWorldCampaign=true;
            if(Scenes.TryLoad(CampaignRegions.Resolve(snapshot))){PendingResurrection=false;FirstDeathHeard=snapshot.firstDeathHeard;MandateRetorts=0;GetComponent<Edrath.Learning.PlayerLearningDirector>()?.BeginCampaign(snapshot,completingPrologueHandoff,restore);LastCampaignError=null;return true;}
            Difficulty=previousDifficulty;IsWorldCampaign=false;pendingCampaignSnapshot=null;Character=previousCharacter;WeaponState=previousWeapons;InventoryState=previousInventory;PrologueState=previousPrologue;
            Mandate.Restore(previousMandate);PendingMandateResources=previousResources;ResumedRestPointId=previousRest;CampaignExploration=previousExploration;LastCampaignError=Scenes.LastError;return false;
        }
        public Vector3 ArrivalPosition(Vector3 fallback){var p=TravelArrival;TravelArrival=null;return p??fallback;}
        public SaveData TakeCampaignSnapshot(){var value=pendingCampaignSnapshot;pendingCampaignSnapshot=null;return value;}
        // Travel carries an in-memory snapshot through the same additive loader. Disk commits remain at rest points.
        public Vector3? TravelArrival {get;private set;}
        public bool TravelCampaign(SaveData snapshot,Vector3? arrival=null)
        {
            if(!IsWorldCampaign||Scenes==null||Scenes.IsLoading||!IsWorldSnapshot(snapshot)||snapshot.difficulty!=Difficulty)return false;
            string path=CampaignRegions.Resolve(snapshot);if(path==Scenes.CurrentContentPath)return false;
            var previous=pendingCampaignSnapshot;var oldInventory=InventoryState;var oldCharacter=Character;SetCharacter(snapshot.character??Character);var oldArrival=TravelArrival;TravelArrival=arrival;SetInventory(snapshot.inventory);var oldWeapons=WeaponState;var oldResources=PendingMandateResources;var oldExploration=CampaignExploration;
            pendingCampaignSnapshot=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(snapshot));WeaponState=snapshot.weapons.Copy();PendingMandateResources=snapshot.mandateResources;
            CampaignExploration=snapshot.exploration?.Copy();
            if(Scenes.TryLoad(path))return true;pendingCampaignSnapshot=previous;InventoryState=oldInventory;Character=oldCharacter;TravelArrival=oldArrival;WeaponState=oldWeapons;PendingMandateResources=oldResources;CampaignExploration=oldExploration;LastCampaignError=Scenes.LastError;return false;
        }

        public bool TryContinue()
        {
            var saved = Saves.Load();
            if (!CanResume(saved)) return false;
            string previous = ResumedRestPointId;
            var previousCharacter = Character.Copy(); var previousWeapons = WeaponState.Copy();
            var previousMandate = Mandate.Capture(); var previousResources = PendingMandateResources;
            var previousInventory=InventoryState;
            ResumedRestPointId = saved.Data.restPointId;
            SetCharacter(saved.Data.character ?? new Edrath.Character.CharacterIdentity());
            var appearanceProfile=Edrath.Character.AppearanceProfileStore.Open().Load();
            if(appearanceProfile.Success&&appearanceProfile.Data.character!=null)SetCharacter(appearanceProfile.Data.character);
            WeaponState = (saved.Data.weapons ?? new Edrath.Weapons.WeaponSaveState()).Copy();
            Mandate.Restore(saved.Data.mandate); PendingMandateResources = saved.Data.mandateResources;
            SetInventory(saved.Data.inventory??new Edrath.Inventory.InventorySaveState());
            if (Scenes.TryLoadPrototype()) return true;
            ResumedRestPointId = previous;
            Character = previousCharacter; WeaponState = previousWeapons;
            Mandate.Restore(previousMandate); PendingMandateResources = previousResources;
            InventoryState=previousInventory;
            return false;
        }

        public static bool CanResume(SaveLoadResult saved) => saved.Success &&
            saved.Data.sceneId == PhaseOneScenes.PrototypeId && saved.Data.restPointId == PhaseOneScenes.RestPointId;
    }
}
