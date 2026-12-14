using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Mandate;
using Edrath.Persistence;
using Edrath.Phase6;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    // Scene adapter: existing inventory, damage, AI, modal input and atomic save remain the owners.
    public sealed partial class CanonicalVeldrathDirector:MonoBehaviour
    {
        public const string ExplorerQuest="campaign:f7:explorer",CoreReward="campaign:f7:ciervo:sap-core";
        public CanonicalVeldrathState Facts{get;private set;}=new CanonicalVeldrathState();
        public VeldrathWorldDirector World{get;private set;}
        public InventoryDemoHost Host=>World.Host;
        public bool InSanctuary=>gameObject.scene.path==PhaseSevenScenes.Sanctuary;
        public int LocalDungeonIndex=>PhaseSevenScenes.LocalDungeonIndex(gameObject.scene.path);
        public string SceneId=>LocalDungeonIndex>=0?PhaseSevenScenes.LocalDungeonId(LocalDungeonIndex):InSanctuary?PhaseSevenScenes.SanctuaryId:PhaseSevenScenes.ReferenceId;
        public bool RegionalContext=>CampaignRegions.Region(gameObject.scene.path)>0;
        public int Completed=>RegionalContext?Facts.exteriorCleared:ActiveRegionalEncounter>=0?exteriorLegacyCheckpoint:Host.Arena.State==ArenaState.Intermission||Host.Arena.State==ArenaState.Victory?Host.Arena.WaveIndex+1:Mathf.Max(0,Host.Arena.WaveIndex);
        public bool DialogueOpen=>dialogue!=null&&dialogue.gameObject.activeSelf;
        public Vector3 ExplorerPosition{get;private set;}
        public Vector3 PortalPosition{get;private set;}
        public Vector3[] TotemPositions{get;private set;}
        public string Objective {get;private set;}
        public UnityEngine.UI.Text QuestJournalView=>journal;
        public bool NarrativeJournalOwned{get;set;}
        public string PlaceName=>RegionalContext?System.IO.Path.GetFileNameWithoutExtension(gameObject.scene.path):localDefinition!=null?localDefinition.DisplayName:InSanctuary?"Santuario de las Raíces":"Veldrath · Bosque Marchito";
        public bool AutomaticEncounters=true;
        Canvas canvas;RectTransform dialogue;UnityEngine.UI.Text dialogueText,journal;UnityEngine.UI.Button[] choices;
        GameObject[] rootGates,totems;TextMesh[] sealLabels;GameObject core;CanonicalVeldrathContent content;
        Vector3 At(float x,float z){var ground=FindAnyObjectByType<VeldrathGround>();return ground!=null?ground.At(new Vector2(x,z)):new Vector3(x,0,z);}
        bool Usable=>World.Ready&&Time.timeScale>0&&Host.Arena.PlayerVitals.Alive&&!Host.Panel.IsOpen&&!Host.Arena.Player.InputSuspended&&Host.Actor.Use.Phase==InventoryUsePhase.Idle&&!Host.Arena.Player.GetComponent<CharacterActions>().Busy;
        bool Near(Vector3 p,float range=2.4f)=>Vector3.Distance(Host.Actor.transform.position,p)<range&&!Physics.Linecast(Host.Actor.transform.position+Vector3.up,p+Vector3.up+Vector3.ProjectOnPlane(Host.Actor.transform.position-p,Vector3.up).normalized*.65f,Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore);
        public IEnumerator Initialize(VeldrathWorldDirector world,CanonicalVeldrathContent configuration)
        {
            World=world;content=configuration;content.Validate();
            var contribution=Host.Actor.gameObject.AddComponent<CanonicalWorldContribution>();contribution.World=this;
            if(RegionalContext){yield return InitializeContinentalScene();yield break;}
            if(LocalDungeonIndex>=0){yield return InitializeLocalDungeon();yield break;}
            ExplorerPosition=At(5,10);PortalPosition=InSanctuary?At(0,1):At(0,84);
            TotemPositions=new[]{At(-8,16),At(8,35),At(-8,42)};
            var arena=Host.Arena;arena.AutoStartAtDemoThreshold=false;arena.Profiles=new[]{content.Wolf,content.BarkGuardian,content.Deer};
            EnemySpawn Spawn(EnemyRole role,float x,float z)=>new EnemySpawn{Role=role,Position=At(x,z),Yaw=180};
            if(InSanctuary)
            {
                // The regional culmination reuses the existing Veldrath families;
                // retain the original canonical actors and merge only missing species.
                var families=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");
                if(families==null)throw new InvalidOperationException("Veldrath family bank required for the sanctuary.");
                var profiles=new System.Collections.Generic.List<EnemyDefinition>(arena.Profiles);
                foreach(var profile in families.Profiles)if(!profiles.Exists(p=>p.Id==profile.Id))profiles.Add(profile);
                arena.Profiles=profiles.ToArray();
            }
            EnemySpawn Species(string id,float x,float z)
            {var profile=Array.Find(arena.Profiles,p=>p.Id==id);if(profile==null)throw new InvalidOperationException("Missing sanctuary species: "+id);return new EnemySpawn{Role=profile.Role,DefinitionId=id,Position=At(x,z),Yaw=180};}
            arena.Waves=InSanctuary?new[]{
                new ArenaWave{Label="Santuario · raíces exteriores",Enemies=new[]{Species("veldrath:lobo-corrupto",-3,11),Species("veldrath:acechador-raices",4,14),Species("veldrath:druida-marchito",0,18)}},
                new ArenaWave{Label="Santuario · círculo de corteza",Enemies=new[]{Species("veldrath:guardian-corteza",-4,33),Species("veldrath:bestia-savia",4,36)}},
                new ArenaWave{Label="Ciervo de las Mil Raíces",Enemies=new[]{Spawn(EnemyRole.Boss,0,63)}}}:
                new[]{new ArenaWave{Label="Lobos corruptos · sendero",Enemies=new[]{Spawn(EnemyRole.Normal,7,25),Spawn(EnemyRole.Normal,10,28)}},new ArenaWave{Label="Guardián de Corteza · acceso al Santuario",Enemies=new[]{Spawn(EnemyRole.Elite,0,73)}}};
            world.EncounterTriggers=InSanctuary?new[]{At(0,7),At(0,28),At(0,57)}:new[]{At(8,21),At(0,68)};
            world.AutomaticEncounters=false;
            canvas=PrototypeUiFactory.Overlay("CanonicalVeldrathJournal",112);SceneManager.MoveGameObjectToScene(canvas.gameObject,gameObject.scene);
            journal=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Quest",canvas.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(18,-315),new Vector2(300,-178)),"Objective","",16);journal.alignment=TextAnchor.UpperLeft;
            Host.SetWorldMessage(InSanctuary?"Santuario de las Raíces":"Veldrath · Bosque Marchito");
            world.SetNotice(InSanctuary?"Santuario de las Raíces":"Veldrath · Bosque Marchito");
            CreateDialogue();
            if(!InSanctuary)
            {
                // The settlement owns these services now. Retain the fallback only
                // for an intentionally isolated legacy scene without settlement data.
                var settlements=Resources.Load<VeldrathSettlementContent>("F9Settlements");
                if(settlements==null){Host.AddWorldSource("campaign:merchant:entry","Comerciante",ResourceSourceKind.Merchant,At(-10,-3));Host.AddWorldSource("campaign:blacksmith:entry","Herrero",ResourceSourceKind.Blacksmith,At(-3,-3));}
                CreateExplorer();
                InitializeRegionalEntrances();
                InitializeApothecary();
            }
            if(InSanctuary||!RegionalEntrancesReady)
            {
                var portal=CanonicalSanctuaryGeometry.Portal("SanctuaryPassage",PortalPosition,arena.TelegraphMaterial,InSanctuary?"Volver al bosque":"Santuario de las Raíces");SceneManager.MoveGameObjectToScene(portal,gameObject.scene);
            }
            if(InSanctuary)
            {
                Host.Actor.Session.AcceptQuest("campaign:f7:sanctuary");
                rootGates=new GameObject[2];for(int i=0;i<2;i++){rootGates[i]=CanonicalSanctuaryGeometry.RootBarrier("RootGate"+i,At(0,i==0?24:48),22,arena.TelegraphMaterial);SceneManager.MoveGameObjectToScene(rootGates[i],gameObject.scene);var navigation=rootGates[i].AddComponent<UnityEngine.AI.NavMeshObstacle>();navigation.shape=UnityEngine.AI.NavMeshObstacleShape.Box;navigation.center=Vector3.up*1.1f;navigation.size=new Vector3(22,2.2f,.8f);navigation.carving=true;navigation.carveOnlyStationary=true;}
                totems=new GameObject[3];sealLabels=new TextMesh[3];for(int i=0;i<3;i++)
                {
                    var marker=CanonicalSanctuaryGeometry.Totem("RootTotem"+i,TotemPositions[i],arena.TelegraphMaterial);SceneManager.MoveGameObjectToScene(marker,gameObject.scene);totems[i]=marker;
                    var label=new GameObject("InteractiveSealLabel");label.transform.SetParent(marker.transform,false);label.transform.localPosition=Vector3.up*2.1f;
                    var text=label.AddComponent<TextMesh>();text.fontSize=36;text.characterSize=.035f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color32(196,210,164,255);label.AddComponent<CanonicalWorldLabel>();sealLabels[i]=text;
                }
                core=CanonicalSanctuaryGeometry.SapCore(At(0,63),arena.TelegraphMaterial);SceneManager.MoveGameObjectToScene(core,gameObject.scene);
            }
            Host.Panel.ContextClosed+=Closed;
            InitializeExteriorContent();arena.RestoreEncounterCheckpoint(0);var pending=Bootstrap.Instance.TakeCampaignSnapshot();
            if(pending!=null)
            {
                pending.inventory=Host.Actor.Session.Capture();pending.weapons=pending.weapons??arena.PlayerCombat.CaptureState(Time.time);
                pending.mandate=pending.mandate??Host.Mandate.Session.Capture();pending.mandateResources=pending.mandateResources??arena.PlayerVitals.CaptureResources(Time.time);
                if(!RestoreSnapshot(pending))throw new InvalidDataException("Canonical campaign snapshot cannot be restored.");Bootstrap.Instance.PendingMandateResources=null;
            }
            else if(!Host.Mandate.Session.FragmentReceived)Host.Mandate.Session.ReceiveFragment("campaign:f7:fragment","Fragmento del Mandato recibido.");
            if(InSanctuary)InitializeSanctuaryMemory();
            UpdatePresentation();yield return null;
        }
        void CreateExplorer()
        {
            var npc=new GameObject("Explorador atrapado");SceneManager.MoveGameObjectToScene(npc,gameObject.scene);npc.transform.position=ExplorerPosition;
            var plane=new GameObject("ExplorerBillboardY");plane.transform.SetParent(npc.transform,false);plane.AddComponent<SpriteRenderer>();plane.AddComponent<Edrath.ArtTests.SpriteYBillboard>().Bind(Host.Arena.Binding.CameraRig.Output);
            var body=new GameObject("ExplorerPixels");body.transform.SetParent(plane.transform,false);body.transform.localScale=Vector3.one*content.ExplorerVisualScale;var sprite=body.AddComponent<SpriteRenderer>();sprite.sharedMaterial=Host.Arena.SpriteMaterial;
            var shadow=GameObject.CreatePrimitive(PrimitiveType.Quad);shadow.name="ExplorerContactShadow";shadow.transform.SetParent(npc.transform,false);Destroy(shadow.GetComponent<Collider>());shadow.transform.localPosition=Vector3.up*.014f;shadow.transform.localRotation=Quaternion.FromToRotation(Vector3.forward,Vector3.up);shadow.transform.localScale=new Vector3(.8f,.5f,1);shadow.GetComponent<Renderer>().sharedMaterial=Host.Arena.ShadowMaterial;
            var roots=CanonicalSanctuaryGeometry.RootBarrier("ExplorerRootCage",ExplorerPosition,1.2f,Host.Arena.TelegraphMaterial);SceneManager.MoveGameObjectToScene(roots,gameObject.scene);
            foreach(var collider in roots.GetComponentsInChildren<Collider>())collider.enabled=false;
            var view=npc.AddComponent<CanonicalExplorerView>();view.World=this;view.Art=content.Explorer;view.Body=sprite;view.Roots=roots.transform;view.Camera=Host.Arena.Binding.CameraRig.Output;
            npc.AddComponent<HumanoidVisualGrounding>().Bind(sprite,content.Explorer.Frame(0,0),npc.transform);
        }
        void CreateDialogue()
        {
            dialogue=PrototypeUiFactory.Rect("ExplorerDialogue",canvas.transform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-310,-210),new Vector2(310,210));dialogue.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color32(15,24,26,252);
            dialogueText=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Speech",dialogue,Vector2.zero,Vector2.one,new Vector2(24,190),new Vector2(-24,-24)),"Text","",20);dialogueText.alignment=TextAnchor.UpperLeft;
            choices=new UnityEngine.UI.Button[4];string[] labels={"Obedecer · continuar","Ayudar · aceptar el castigo","Desafiar y ayudar","Volver"};
            for(int i=0;i<4;i++){int index=i;choices[i]=PrototypeUiFactory.Button(PrototypeUiFactory.Rect("Choice"+i,dialogue,Vector2.zero,Vector2.zero,new Vector2(24,20+(3-i)*44),new Vector2(596,58+(3-i)*44)),"ExplorerChoice"+i,labels[i],()=>{if(index<3)ChooseExplorer(index);else Host.Panel.Close();});}
            dialogue.gameObject.SetActive(false);
        }
        public bool InteractSpecial()
        {
            if(RegionalContext||!Usable||Host.Arena.State==ArenaState.Fighting)return false;
            if(LocalDungeonIndex>=0)return InteractLocalDungeon();
            if(apothecary!=null&&Near(ApothecaryPosition))return TalkToApothecary();
            int entrance=NearbyRegionalEntrance();if(entrance>=0)return TravelRegionalDungeon(entrance);
            if(!InSanctuary&&Near(ExplorerPosition))return Facts.explorerChoice>0&&!Facts.explorerFreed?FreeExplorer():TalkToExplorer();
            if(InSanctuary)
            {
                for(int i=0;i<3;i++)if(Near(TotemPositions[i]))return ActivateTotem(i);
                if(Near(SanctuaryMemoryPosition))return ExamineSanctuaryMemory();
                if(Facts.BossDefeated&&!Facts.coreClaimed&&Near(At(0,63),3))return ClaimCore();
            }
            if((InSanctuary||!RegionalEntrancesReady)&&Near(PortalPosition,3))return Travel();return false;
        }
        public string InteractionLabel()
        {
            if(RegionalContext||!World.Ready||Host.Panel.IsOpen)return null;
            if(LocalDungeonIndex>=0)return LocalDungeonInteractionLabel();
            if(apothecary!=null&&Near(ApothecaryPosition))return "Hablar con el boticario";
            int entrance=NearbyRegionalEntrance();if(entrance>=0)return RegionalEntranceLabel(entrance);
            if(InSanctuary&&Near(SanctuaryMemoryPosition))return Completed<2||Facts.totemMask!=7?"Memoria sellada · desactiva los tres tótems":Facts.Regional!=null&&Facts.Regional.sanctuaryMemoryRevealed?"Leer memoria del Santuario":"Examinar memoria del Santuario";
            if(!InSanctuary&&Near(ExplorerPosition))return Facts.explorerChoice>0&&!Facts.explorerFreed?"Liberar al explorador":"Hablar con el explorador";
            if(InSanctuary){for(int i=0;i<3;i++)if(Near(TotemPositions[i]))return (Facts.totemMask&(1<<i))!=0?"Sello "+(i+1)+"/3 desactivado":Completed<(i==0?1:2)||Host.Arena.State==ArenaState.Fighting?"Sello "+(i+1)+" bloqueado · despeja la sala":"Desactivar sello de raíces "+(i+1)+"/3";if(Facts.BossDefeated&&!Facts.coreClaimed&&Near(At(0,63),3))return "Recoger Núcleo de Savia";}
            if((InSanctuary||!RegionalEntrancesReady)&&Near(PortalPosition,3))return InSanctuary?"Volver a Veldrath":Completed<2?"Acceso protegido: despeja el sendero":"Entrar al Santuario";return null;
        }
        public bool TalkToExplorer()
        {
            if(InSanctuary||!Usable||!Near(ExplorerPosition)||Host.Arena.State==ArenaState.Fighting||!Host.Panel.BeginContext("Explorador"))return false;
            if(Facts.explorerChoice<0&&!Host.Actor.Session.QuestAccepted(ExplorerQuest)&&!Host.Actor.Session.AcceptQuest(ExplorerQuest)){Host.Panel.Close();return false;}
            bool choice=Facts.explorerChoice<0;
            dialogueText.text=choice?"EXPLORADOR ATRAPADO\nLas raíces no me dejan salir.\n\nMANDATO: Continúa. No te detengas.\nAyudar permite recibir información; desobedecer tiene consecuencias.":Facts.explorerChoice==0?"Decidiste continuar. No recibiste su información.":!Facts.explorerFreed?"Ayúdame a retirar las raíces.\n\nE · liberar al explorador al cerrar esta conversación.":Facts.memoryRecalled?"Las raíces obedecen a los tótems. Desactiva los tres sellos antes de enfrentar al Ciervo.\n\nRecuerdo recuperado: los sellos consumen recuerdos humanos.":"Las raíces obedecen a los tótems. Desactiva los tres sellos antes de enfrentar al Ciervo.";
            for(int i=0;i<3;i++)choices[i].gameObject.SetActive(choice);dialogue.gameObject.SetActive(true);
            Edrath.Audio.NpcConversationAudio.For(Host.gameObject).Speak(0,dialogueText.text,ExplorerPosition,()=>DialogueOpen&&Host!=null&&Host.Arena.PlayerVitals.Alive);return true;
        }
        public bool ChooseExplorer(int choice)
        {
            if(!DialogueOpen||Facts.explorerChoice>=0||choice<0||choice>2||!Near(ExplorerPosition)||Host.Mandate.Session.PendingOrder!=null)return false;
            var effects=choice==2?new[]{CurseEffect.NumbHands,CurseEffect.ObediencePain,CurseEffect.ExposedMark}:new[]{CurseEffect.NumbHands};
            var order=new MandateOrder{Id="campaign:f7:explorer:"+choice,Technical=false,Mandatory=false,Prompt="Continúa. No te detengas.",ResistAccumulation=choice==2?30:15,ResistEffects=effects,
                ObeyConsequence="f7-explorer-information-missed",ResistConsequence=choice==2?"f7-explorer-defied":"f7-explorer-helped",ObeyFeedback="Continúas sin su información.",ResistFeedback=choice==2?"Desafiaste al Mandato. El castigo se intensifica.":"Elegiste ayudar. Manos Entumecidas."};
            if(!Host.Mandate.Issue(order)||!Host.Mandate.Decide(choice==0?MandateChoice.Obey:MandateChoice.Resist))return false;
            Facts.explorerChoice=choice;
            if(choice==0){const string decision="campaign:f7:explorer:continued";Host.Actor.Session.Claim(decision,0,Array.Empty<ItemStack>());Host.Actor.Session.CompleteObjectiveQuest(ExplorerQuest,decision);}
            Host.Panel.Close();World.SetNotice(choice==0?"Decisión registrada: continuar.":"E · retira las raíces para liberar al explorador.");return true;
        }
        public bool FreeExplorer()
        {
            if(InSanctuary||!Usable||!Near(ExplorerPosition)||Facts.explorerChoice<1||Facts.explorerFreed||Host.Arena.State==ArenaState.Fighting)return false;
            Facts.explorerFreed=true;Facts.informationReceived=true;Facts.memoryRecalled=Facts.explorerChoice==2;
            Host.Actor.Session.Claim("campaign:f7:explorer:information",0,Array.Empty<ItemStack>());
            Host.Actor.Session.CompleteObjectiveQuest(ExplorerQuest,"campaign:f7:explorer:information");
            Host.Mandate.Notify("campaign:f7:explorer:hint","Los tótems mantienen las raíces del Santuario. Desactiva los tres sellos.",4);
            if(Facts.memoryRecalled)Host.Mandate.Notify("campaign:f7:explorer:memory","Recuerdo recuperado: los sellos consumen recuerdos humanos.",5);
            World.SetNotice("Explorador liberado · información recibida.");return true;
        }
        public bool ActivateTotem(int index)
        {
            if(!InSanctuary||!Usable||index<0||index>2||!Near(TotemPositions[index])||(Facts.totemMask&(1<<index))!=0)return false;
            if(Host.Arena.State==ArenaState.Fighting||Completed<(index==0?1:2)){World.SetNotice("Derrota a los enemigos de esta sala antes de desactivar el sello "+(index+1)+".");return false;}
            Facts.totemMask|=1<<index;World.SetNotice("Sello de raíces desactivado · "+CountTotems()+"/3");UpdatePresentation();return true;
        }
        public bool ClaimCore()
        {
            if(!InSanctuary||!Usable||!Facts.BossDefeated||Facts.coreClaimed||!Near(At(0,63),3))return false;
            if(!Host.Actor.Session.Claim(CoreReward,0,new[]{new ItemStack("quest.nucleus_sap",1)})){World.SetNotice("Libera espacio en la mochila; el Núcleo permanece aquí.");return false;}
            Facts.coreClaimed=true;Host.Actor.Session.CompleteObjectiveQuest("campaign:f7:sanctuary",CoreReward);World.SetNotice(Facts.RegionCompleted?"Núcleo de Savia obtenido · ruta de Nivoria disponible.":"Núcleo de Savia obtenido · completa las tres mazmorras previas para habilitar la ruta de Nivoria.");UpdatePresentation();return true;
        }
        public bool Travel()
        {
            if((!InSanctuary&&RegionalEntrancesReady)||!Usable||!Near(PortalPosition,3)||Host.Arena.State==ArenaState.Fighting||!InSanctuary&&Completed<2)return false;
            if(!InSanctuary&&!SanctuaryEntryAllowed){World.SetNotice("El Santuario requiere las tres mazmorras de Veldrath.");return false;}
            if(!InSanctuary&&!RegionalMissionEntryAllowed(3)){World.SetNotice("El diario indica la investigación necesaria para abrir el Santuario.");return false;}
            if(!InSanctuary&&Facts.Regional!=null)Facts.Regional.sanctuaryRegionalEntrance=false;
            var saved=Host.CaptureSnapshot();saved.sceneId=InSanctuary?PhaseSevenScenes.ReferenceId:PhaseSevenScenes.SanctuaryId;
            saved.restPointId=InSanctuary?(Facts.Regional?.sanctuaryRegionalEntrance==true?VeldrathRegionalLocations.EntranceRestId(3):"reference-clearing"):"sanctuary-entry";
            saved.referenceWorld=new ReferenceWorldState{sceneId=saved.sceneId,completedEncounters=InSanctuary?Facts.exteriorCleared:Facts.sanctuaryCleared};
            return Bootstrap.Instance.TravelCampaign(saved);
        }
        public void CaptureInto(SaveData data)
        {
            SyncProgress();if(!RegionalContext)SyncApothecaryFacts();data.canonicalVeldrath=Facts.Copy();data.referenceWorld=new ReferenceWorldState{sceneId=SceneId,completedEncounters=Completed};
            var exploration=new Edrath.Exploration.ExplorationSession();exploration.Restore(data.exploration??Bootstrap.Instance?.CampaignExploration);
            Edrath.Exploration.VeldrathAtlasProgress.Apply(Facts,exploration);data.exploration=exploration.Capture();
        }
        public void RestoreFacts(SaveData saved)
        {
            ResetExteriorEncounter();
            Facts=saved.canonicalVeldrath?.Copy()??new CanonicalVeldrathState{legacyReferenceEncounters=saved.referenceWorld?.completedEncounters??0};
            if(LocalDungeonIndex>=0)Facts.EnableRegionalCampaign();
        }
        public bool RestoreSnapshot(SaveData saved)
        {
            if(!CanRestoreSnapshot(saved))return false;
            if(RegionalContext){if(!Host.RestoreSnapshot(saved))return false;Host.CheckpointId=saved.restPointId;Host.Arena.Player.GetComponent<CharacterActions>().ResetActions();return true;}
            var point=Array.Find(World.RestPoints,p=>p.Id==saved.restPointId);if(point==null||!Host.RestoreSnapshot(saved))return false;
            int done=LocalDungeonIndex>=0?Facts.Regional.clearedEncounters[LocalDungeonIndex]:InSanctuary?Facts.sanctuaryCleared:Facts.exteriorCleared;if(!Host.Arena.RestoreEncounterCheckpoint(done))return false;
            Host.CheckpointId=point.Id;Host.Arena.Player.GetComponent<CharacterActions>().ResetActions();var spawn=point.transform.position+Vector3.up*.035f;var facing=Quaternion.identity;
            if(!InSanctuary&&LocalDungeonIndex<0&&saved.restPointId=="reference-entry"&&saved.prologue?.cityArrivalSeen==true&&saved.prologue.cityArrivalCheckpoint)
            {
                var arrival=World.GetComponent<VeldrathCityArrival>();if(arrival!=null&&arrival.Sequence!=null){spawn=arrival.Sequence.Landing;facing=Quaternion.LookRotation(Vector3.ProjectOnPlane(arrival.Sequence.Stop-arrival.Sequence.Start,Vector3.up));}
            }
            Host.Arena.Player.Teleport(Bootstrap.Instance.ArrivalPosition(spawn),facing);Host.Arena.Binding.CameraRig.SnapToTarget();UpdatePresentation();return true;
        }
        public bool CanRestoreSnapshot(SaveData saved)
        {
            if(LocalDungeonIndex>=0)return CanRestoreLocalDungeon(saved);
            if(saved==null||saved.sceneId!=SceneId||saved.referenceWorld==null||saved.referenceWorld.sceneId!=SceneId||saved.referenceWorld.completedEncounters<0||saved.referenceWorld.completedEncounters>(InSanctuary?3:5)||Array.Find(World.RestPoints,p=>p.Id==saved.restPointId)==null)return false;
            try{saved.canonicalVeldrath?.Validate();}catch(Exception e)when(e is InvalidDataException||e is ArgumentException){return false;}
            if(InSanctuary&&saved.canonicalVeldrath==null)return false;
            return saved.canonicalVeldrath==null||saved.referenceWorld.completedEncounters==(InSanctuary?saved.canonicalVeldrath.sanctuaryCleared:saved.canonicalVeldrath.exteriorCleared);
        }
        void SyncProgress(){if(RegionalContext)return;if(LocalDungeonIndex>=0){Facts.EnableRegionalCampaign();Facts.Regional.clearedEncounters[LocalDungeonIndex]=Completed;}else if(InSanctuary)Facts.sanctuaryCleared=Completed;else Facts.exteriorCleared=Completed;}
        public int CountTotems(){int n=0;for(int i=0;i<3;i++)if((Facts.totemMask&(1<<i))!=0)n++;return n;}
        void UpdatePresentation()
        {
            if(LocalDungeonIndex>=0){UpdateLocalDungeonPresentation();return;}
            if(InSanctuary)
            {
                if(rootGates!=null){rootGates[0].SetActive((Facts.totemMask&1)==0);rootGates[1].SetActive(Facts.totemMask!=7||Completed<2);}
                if(core!=null)core.SetActive(Facts.BossDefeated&&!Facts.coreClaimed);
                if(totems!=null)for(int i=0;i<3;i++)
                {
                    bool active=(Facts.totemMask&(1<<i))==0;
                    foreach(var renderer in totems[i].GetComponentsInChildren<MeshRenderer>())if(renderer.name.StartsWith("SapSeal"))renderer.enabled=active;
                    string label="Sello "+(i+1)+"/3"+(active?"":" · desactivado");if(sealLabels[i].text!=label)sealLabels[i].text=label;
                }
                Objective=Facts.coreClaimed?"Núcleo obtenido · vuelve al bosque":Facts.BossDefeated?"Recoge el Núcleo de Savia":Completed<2?"Santuario · despeja las salas y desactiva los sellos "+CountTotems()+"/3":Facts.totemMask!=7?"Desactiva los tres sellos "+CountTotems()+"/3":"Enfrenta al Ciervo de las Mil Raíces";
                if(Completed>=2&&Facts.totemMask==7&&!(Facts.Regional?.sanctuaryMemoryRevealed??false))Objective+="\nExamina la memoria de los sellos";
            }
            else Objective=Facts.explorerChoice<0?"Explora · habla con el explorador atrapado":Facts.explorerChoice>0&&!Facts.explorerFreed?"E · libera al explorador":RegionalEntrancesReady?"Consulta el diario para continuar la expedición":Completed<2?"Despeja el sendero y el acceso al Santuario":"E · entra al Santuario de las Raíces";
            if(!InSanctuary){var regional=RegionalExteriorObjective();if(regional!=null)Objective=regional;}
            if(journal!=null&&!NarrativeJournalOwned)journal.text=(InSanctuary?"SANTUARIO DE LAS RAÍCES":"VELDRATH · BOSQUE MARCHITO")+"\n"+Objective+"\n"+(Facts.explorerChoice<0?"Misión: Ayudar al explorador":Facts.explorerChoice==0?"Explorador: continuaste sin información":Facts.informationReceived?"Explorador: liberado · información recibida":"Explorador: retirar las raíces")+ApothecaryObjectiveLine();
        }
        void Update()
        {
            if(World==null||!World.Ready||RegionalContext)return;TickApothecary();TickExteriorEncounters();SyncProgress();UpdatePresentation();
            if(LocalDungeonIndex>=0){TickLocalDungeon();return;}
            // Existing F5 damage-channel marker: the canonical corrupted creatures can expose the Mark penalty.
            foreach(var enemy in Host.Arena.Actors)if(enemy!=null&&!enemy.Definition.PrototypeOnly&&enemy.GetComponent<CursedDamageSource>()==null)enemy.gameObject.AddComponent<CursedDamageSource>();
            if(DialogueOpen&&(!(InSanctuary?Near(SanctuaryMemoryPosition):Near(ExplorerPosition))||!Host.Arena.PlayerVitals.Alive))Host.Panel.Close();
            int next=Host.Arena.WaveIndex+1;
            // The second trigger's radius reaches through the first sealed door.
            // Starting combat there would prevent the player from operating its seal.
            bool sanctuaryPassageOpen=!InSanctuary||next==0||next==1&&(Facts.totemMask&1)!=0||next>=2&&Facts.totemMask==7;
            if(AutomaticEncounters&&Usable&&(Host.Arena.State==ArenaState.Ready||Host.Arena.State==ArenaState.Intermission)&&next<World.EncounterTriggers.Length&&sanctuaryPassageOpen&&Vector3.ProjectOnPlane(Host.Actor.transform.position-World.EncounterTriggers[next],Vector3.up).sqrMagnitude<=25)EnterChamber(next);
            if(dialogue!=null){var size=((RectTransform)canvas.transform).rect.size;dialogue.localScale=Vector3.one*Mathf.Min(1,(size.x-24)/620,(size.y-24)/420);}
        }
        void Closed(){CloseApothecary();CloseGroveWhisper();if(dialogue!=null)dialogue.gameObject.SetActive(false);}
        void OnDestroy(){ReleaseHunt();DisposeApothecary();if(World!=null&&Host!=null&&Host.Panel!=null)Host.Panel.ContextClosed-=Closed;if(canvas!=null)Destroy(canvas.gameObject);}
    }
}
