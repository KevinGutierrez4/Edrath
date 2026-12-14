using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.Phase6;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    // Scene adapter over existing combat, inventory, RestPoint and atomic SaveStore.
    [DefaultExecutionOrder(800)]
    public sealed class VeldrathWorldDirector:MonoBehaviour,IRestPointContext
    {
        public InventoryDemoHost Host;
        public RestPoint[] RestPoints;
        public Vector3[] EncounterTriggers;
        public bool AutomaticEncounters=true;
        public bool Ready{get;private set;}
        public VeldrathRestPanel RestPanel{get;private set;}
        public string Notice{get;private set;}="Veldrath · Bosque Marchito";
        public CanonicalVeldrathDirector Canonical{get;private set;}
        public void SetNotice(string value)=>Notice=value;
        Canvas controls;UnityEngine.UI.Text status,stage;UnityEngine.UI.Button interact;
        LocationArrivalView arrival;string shownNotice;float noticeAge;
        string previousHostResult;
        WorldMarkerView interactionMarker;Vector3 interactionPosition;string interactionLabel;bool interactionAvailable;
        public WorldMarkerView InteractionMarker=>interactionMarker;
        public int CompletedEncounters=>Canonical!=null?Canonical.Completed:Host.Arena.State==ArenaState.Intermission||Host.Arena.State==ArenaState.Victory?Host.Arena.WaveIndex+1:Mathf.Max(0,Host.Arena.WaveIndex);
        IEnumerator Start()
        {
            float until=Time.realtimeSinceStartup+20;
            while(Host==null||!Host.Ready){if(Time.realtimeSinceStartup>until)throw new TimeoutException("Veldrath inventory/combat readiness");yield return null;}
            foreach(var point in RestPoints)point.BindContext(point.Id,this);
            Host.Panel.Controls.Interact=Interact;
            foreach(var button in FindObjectsByType<UnityEngine.UI.Button>())if(button.name=="InteractSelected"){interact=button;button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>Interact());break;}
            controls=PrototypeUiFactory.Overlay("VeldrathWorldControls",106);SceneManager.MoveGameObjectToScene(controls.gameObject,gameObject.scene);
            interactionMarker=WorldMarkerView.Create(controls,"Interacción del mundo",false,true);
            interactionMarker.BindInteraction(()=>Interact());
            if(Host.IsCampaign)
            {
                if(interact!=null)interact.transform.parent.gameObject.SetActive(false);
                foreach(var canvas in FindObjectsByType<Canvas>())if(canvas.name=="InventoryTrialControls"&&canvas.gameObject.scene==gameObject.scene){var result=canvas.transform.Find("Result");if(result!=null)result.gameObject.SetActive(false);}
                var arenaHud=Host.Arena.GetComponent<ArenaHud>();if(arenaHud!=null&&arenaHud.Canvas!=null){var help=arenaHud.Canvas.transform.Find("Controls");if(help!=null)help.gameObject.SetActive(false);}
                previousHostResult=Host.LastResult;
            }
            // The existing E interaction prompt also owns rest. Keep the curse HUD clear.
            status=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("WorldStatus",controls.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-160,16),new Vector2(160,54)),"Text",Notice,13);status.alignment=TextAnchor.MiddleCenter;
            var hud=Host.Arena.GetComponent<ArenaHud>();if(hud?.Canvas!=null){var label=hud.Canvas.transform.Find("Encounter/Stage");if(label!=null)stage=label.GetComponent<UnityEngine.UI.Text>();}
            if(Host.IsCampaign&&CanonicalVeldrathContent.Active!=null)
            {
                Canonical=gameObject.AddComponent<CanonicalVeldrathDirector>();yield return Canonical.Initialize(this,CanonicalVeldrathContent.Active);
                InstallBeacons();Ready=true;
                if(!Canonical.RegionalContext)Host.Actor.gameObject.AddComponent<ForestPulse>().Bind(this);RestPanel=VeldrathRestPanel.Create(this);yield break;
            }
            if(Host.IsCampaign)ConfigureCampaignWorld();
            Ready=true;RestPanel=VeldrathRestPanel.Create(this);Host.Arena.RestoreEncounterCheckpoint(0);
            if(Host.IsCampaign)
            {
                var pending=Bootstrap.Instance.TakeCampaignSnapshot();
                if(pending!=null)
                {
                    // Legacy optional fields are normalized from the same configured actor;
                    // no items, materials, experience or certification are fabricated.
                    pending.inventory=Host.Actor.Session.Capture();
                    pending.weapons=pending.weapons??Host.Arena.PlayerCombat.CaptureState(Time.time);
                    pending.mandate=pending.mandate??Host.Mandate.Session.Capture();
                    pending.mandateResources=pending.mandateResources??Host.Arena.PlayerVitals.CaptureResources(Time.time);
                    if(!RestoreWorldSnapshot(pending))throw new InvalidDataException("Campaign checkpoint cannot be restored.");
                    Bootstrap.Instance.PendingMandateResources=null;
                }
                else Host.Mandate.ReceiveFragment("campaign:reference-start:fragment");
            }
            else if(Host.Saves.Load().Success)LoadSaved();
        }
        void ConfigureCampaignWorld()
        {
            var ground=FindAnyObjectByType<VeldrathGround>();
            Host.AddWorldSource("campaign:merchant:entry","Comerciante",ResourceSourceKind.Merchant,ground.At(new Vector2(-10,-3)));
            Host.AddWorldSource("campaign:blacksmith:entry","Herrero",ResourceSourceKind.Blacksmith,ground.At(new Vector2(-3,-3)));
            // Existing P0 profiles; labels explicitly keep these reference encounters
            // distinct from the canonical dungeon guardians in the GDD.
            var waves=new System.Collections.Generic.List<ArenaWave>(Host.Arena.Waves);
            waves.Add(new ArenaWave{Label="Encuentro de referencia · vuelo y apoyo",Enemies=new[]{new EnemySpawn{Role=EnemyRole.Flying,Position=ground.At(new Vector2(-4,72)),Yaw=180},new EnemySpawn{Role=EnemyRole.Support,Position=ground.At(new Vector2(3,73)),Yaw=180}}});
            waves.Add(new ArenaWave{Label="Custodio · jefe de ensayo",Enemies=new[]{new EnemySpawn{Role=EnemyRole.Boss,Position=ground.At(new Vector2(8,83)),Yaw=180}}});
            Host.Arena.Waves=waves.ToArray();
            var triggers=new System.Collections.Generic.List<Vector3>(EncounterTriggers){ground.At(new Vector2(0,68)),ground.At(new Vector2(8,76))};EncounterTriggers=triggers.ToArray();
        }
        public bool TryExplorerDecision()
        {
            if(Canonical!=null)return false;
            if(!Ready||!Host.IsCampaign||!Host.Mandate.Session.FragmentReceived||Host.Panel.IsOpen||!Host.Arena.PlayerVitals.Alive||Time.timeScale<=0||Host.Arena.State==ArenaState.Fighting)return false;
            const string id="campaign:reference:explorer-decision";
            var data=Host.Mandate.Session.Capture();if(data.pendingOrder!=null||Array.Exists(data.decisions,d=>d.OrderId==id))return false;
            return Host.Mandate.Issue(new Edrath.Mandate.MandateOrder{Id=id,Mandatory=false,Technical=true,
                Prompt="Ejemplo jugable del GDD: un explorador está atrapado por raíces. El Mandato ordena continuar. Obedecer pierde información; resistir permite ayudar con un castigo.",
                ResistEffects=new[]{Edrath.Mandate.CurseEffect.NumbHands},ObeyConsequence="explorer-information-missed",ResistConsequence="explorer-information-obtained",
                ObeyFeedback="Referencia: continúas sin esa información.",ResistFeedback="Referencia: ayudas y recibes Manos Entumecidas."});
        }
        public RestPoint NearestRest()
        {
            if(!Ready)return null;RestPoint best=null;float distance=2.2f;
            foreach(var point in RestPoints)
            {
                float d=Vector3.Distance(Host.Actor.transform.position,point.transform.position);if(d>distance)continue;
                if(Physics.Linecast(Host.Actor.transform.position+Vector3.up,point.transform.position+Vector3.up,Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))continue;
                distance=d;best=point;
            }
            return best;
        }
        public bool Interact()
        {
            if(!Ready)return false;foreach(var extension in Host.Actor.GetComponents<Edrath.Exploration.ICampaignInteraction>())if(extension.TryInteract())return true;if(Canonical!=null&&Canonical.InteractSpecial())return true;if(Host.Nearest()!=null)return Host.Interact();var point=NearestRest();return point!=null&&RestPanel.Open(point);
        }
        public bool TryRest(RestPoint point,out string error)
        {
            error=null;
            bool ownsModal=RestPanel!=null&&RestPanel.Opened&&RestPanel.Point==point;
            if(!Ready||point==null||point!=NearestRest()||point.gameObject.scene!=gameObject.scene||Time.timeScale<=0||!Host.Arena.PlayerVitals.Alive||Host.Panel.IsOpen&&!ownsModal||Host.Arena.Player.InputSuspended&&!ownsModal||Host.Arena.State==ArenaState.Fighting||Host.Actor.Use.Phase!=InventoryUsePhase.Idle||Host.Arena.Player.GetComponent<CharacterActions>().Busy)
            {error="Acércate al descanso fuera de combate.";return false;}
            try
            {
                RestPanel?.Discover(point);var saved=Host.CaptureSnapshot();saved.restPointId=point.Id;
                saved.referenceWorld=new ReferenceWorldState{sceneId=Canonical!=null?Canonical.SceneId:PhaseSevenScenes.ReferenceId,completedEncounters=CompletedEncounters};
                var stats=Host.Arena.PlayerVitals;
                bool heal=stats.PrepareRest(saved.mandateResources);
                Host.Saves.Save(saved);Host.CheckpointId=point.Id;
                if(heal)stats.RestoreResources(saved.mandateResources,Time.time);
                Notice=heal?"Guardado · recuperación de hasta 25 %":stats.RestRemaining>0?"Guardado · próxima recuperación en "+stats.RestRemaining+" s":"Guardado · recursos completos";
                return true;
            }
            catch(Exception e)when(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException||e is ArgumentException){error=e.Message;return false;}
        }
        public bool LoadSaved()
        {
            if(!Ready||Time.timeScale<=0||Host.Panel.IsOpen||Host.Actor.Use.Phase!=InventoryUsePhase.Idle)return false;
            var saved=Host.Saves.Load();if(!saved.Success)return false;
            string currentSceneId=Canonical!=null?Canonical.SceneId:PhaseSevenScenes.ReferenceId;
            if(Host.IsCampaign&&CampaignRegions.Resolve(saved.Data)!=Bootstrap.Instance.Scenes.CurrentContentPath)
                return Bootstrap.Instance!=null&&Bootstrap.CanResumeCampaign(saved)&&Bootstrap.Instance.TravelCampaign(saved.Data);
            if(Canonical!=null)return Canonical.RestoreSnapshot(saved.Data);
            if(saved.Data.sceneId!=PhaseSevenScenes.ReferenceId||saved.Data.referenceWorld==null||saved.Data.referenceWorld.completedEncounters>Host.Arena.Waves.Length)return false;
            return RestoreWorldSnapshot(saved.Data);
        }
        public bool RestoreWorldSnapshot(SaveData saved)
        {
            if(Canonical!=null)return Canonical.RestoreSnapshot(saved);
            if(!Ready||saved==null||saved.sceneId!=PhaseSevenScenes.ReferenceId||saved.referenceWorld==null||saved.referenceWorld.sceneId!=saved.sceneId||saved.referenceWorld.completedEncounters<0||saved.referenceWorld.completedEncounters>Host.Arena.Waves.Length)return false;
            var point=Array.Find(RestPoints,p=>p.Id==saved.restPointId);if(point==null||!Host.RestoreSnapshot(saved))return false;
            if(!Host.Arena.RestoreEncounterCheckpoint(saved.referenceWorld.completedEncounters))return false;
            Host.CheckpointId=point.Id;Host.Arena.Player.GetComponent<CharacterActions>().ResetActions();Host.Arena.Player.Teleport(point.transform.position+Vector3.up*.035f,Quaternion.identity);Host.Arena.Binding.CameraRig.SnapToTarget();Notice="Descanso recuperado.";return true;
        }
        void Update()
        {
            if(!Ready)return;bool usable=Time.timeScale>0&&Host.Arena.PlayerVitals.Alive&&!Host.Panel.IsOpen;
            if(Host.IsCampaign&&previousHostResult!=Host.LastResult){previousHostResult=Host.LastResult;if(Canonical!=null&&Host.LastResult!=Canonical.PlaceName&&!string.IsNullOrEmpty(Host.LastResult))SetNotice(Host.LastResult);}
            if(status!=null){if(shownNotice!=Notice){shownNotice=Notice;noticeAge=0;}noticeAge+=Time.unscaledDeltaTime;status.text=Notice;status.transform.parent.gameObject.SetActive(noticeAge<3.5f&&Notice!="Veldrath · Bosque Marchito"&&(Canonical==null||Notice!=Canonical.PlaceName)&&!Host.Panel.IsOpen);}
            if(Canonical!=null)
            {
                string label=null;interactionPosition=Host.Actor.transform.position+Vector3.up*2.1f;
                foreach(var extension in Host.Actor.GetComponents<Edrath.Exploration.ICampaignInteraction>())if(extension.Prompt!=null){label=extension.Prompt;if(extension is VeldrathQuestWorld quests&&quests.TryGetPromptAnchor(out var at))interactionPosition=at;break;}
                if(label==null){label=Canonical.InteractionLabel();if(label!=null&&Canonical.TryGetInteractionAnchor(out var canonicalAt))interactionPosition=canonicalAt;}
                var source=Host.Nearest();var rest=NearestRest();
                if(label==null&&source!=null){label=source.ShopClosed?"Cerrado · 06 a 21 h":source.Label;interactionPosition=source.transform.position+Vector3.up*1.5f;}
                else if(label==null&&rest!=null){label=Host.Arena.PlayerVitals.RestRemaining>0?"Guardar · recuperación en "+Host.Arena.PlayerVitals.RestRemaining+" s":"Descansar · +25 %";interactionPosition=rest.transform.position+Vector3.up*1.5f;}
                interactionLabel=label;interactionAvailable=usable&&Host.Arena.State!=ArenaState.Fighting&&!Host.Arena.Player.InputSuspended&&!Host.Arena.Player.GetComponent<CharacterActions>().Busy&&label!=null;
                if(interact!=null&&(label!=null||Host.Nearest()==null)){interact.interactable=usable;interact.GetComponentInChildren<UnityEngine.UI.Text>().text=Edrath.InputSystem.EdrathControlPreferences.InteractionHint+" · "+(label??(NearestRest()!=null?"Descanso":"Interactuar"));}
                return;
            }
            if(Host.IsCampaign&&usable&&Vector3.ProjectOnPlane(Host.Actor.transform.position-new Vector3(3,Host.Actor.transform.position.y,8),Vector3.up).sqrMagnitude<16)TryExplorerDecision();
            if(interact!=null&&Host.Nearest()==null){var point=NearestRest();if(point!=null){interact.interactable=usable&&Host.Arena.State!=ArenaState.Fighting;interact.GetComponentInChildren<UnityEngine.UI.Text>().text=Edrath.InputSystem.EdrathControlPreferences.InteractionHint+" · Descanso";}}
            int next=Host.Arena.WaveIndex+1;
            if(AutomaticEncounters&&usable&&!Host.Arena.Player.InputSuspended&&(Host.Arena.State==ArenaState.Ready||Host.Arena.State==ArenaState.Intermission)&&next<EncounterTriggers.Length&&Vector3.ProjectOnPlane(Host.Actor.transform.position-EncounterTriggers[next],Vector3.up).sqrMagnitude<=25)Host.Arena.StartNextWave();
        }
        void LateUpdate()
        {
            if(Ready&&interactionMarker!=null)interactionMarker.Present(Host.Arena.Binding.CameraRig.Output,interactionPosition,Host.Actor.transform,interactionLabel,Edrath.InputSystem.EdrathControlPreferences.InteractionHint,interactionAvailable);
            if(!Ready||stage==null)return;
            if(Canonical!=null&&!Canonical.RegionalContext)
            {
                var learning=Host.Arena.Player.GetComponent<Edrath.Learning.PlayerLearningBinding>();if(learning!=null)learning.QuietWorldHud=false;
                if(arrival==null)arrival=LocationArrivalView.Attach(stage);
                arrival.Present(Canonical.PlaceName,Time.timeScale>0&&!Host.Panel.IsOpen&&!Host.Arena.Player.InputSuspended&&Host.Arena.State!=ArenaState.Fighting);
                return;
            }
            foreach(var extension in Host.Actor.GetComponents<Edrath.Exploration.ICampaignInteraction>())if(extension.RegionHeading!=null){stage.text=extension.RegionHeading;return;}
            if(Canonical!=null){stage.text=Canonical.PlaceName.ToUpperInvariant()+"\n"+(Host.Arena.State==ArenaState.Fighting?Host.Arena.Waves[Host.Arena.WaveIndex].Label:Host.Arena.State==ArenaState.Defeated?"Has caído · carga el último descanso":Canonical.Objective)+" · "+Host.Arena.PlayerCombat.Definition.DisplayName;return;}
            stage.text="VELDRATH · BOSQUE MARCHITO\n"+(Host.Arena.State==ArenaState.Fighting?"Encuentro "+(Host.Arena.WaveIndex+1)+" / "+Host.Arena.Waves.Length:Host.Arena.State==ArenaState.Defeated?"Has caído · carga un descanso":Host.Arena.State==ArenaState.Victory?"Encuentros de referencia despejados":"Explora los senderos")+" · "+Host.Arena.PlayerCombat.Definition.DisplayName;
        }
        readonly System.Collections.Generic.List<Material> beaconStone=new();
        void InstallBeacons()
        {
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            var glow=Shader.Find("Universal Render Pipeline/Unlit");
            if(!lit||!glow)return;
            Material Finish(Color tint,bool radiant=false){
                var m=new Material(radiant?glow:lit);
                m.SetColor("_BaseColor",tint);beaconStone.Add(m);return m;
            }
            var basalt=Finish(new Color(.19f,.25f,.24f));
            var brass=Finish(new Color(.68f,.47f,.22f));
            var flame=Finish(new Color(.47f,1,.89f),true);
            var moss=Finish(new Color(.31f,.38f,.22f));
            foreach(var point in RestPoints){
                if(!point||point.transform.Find("Hito de savia"))continue;
                var origin=point.transform.position;
                Vector3 site=origin;
                for(int j=0;j<8;j++){
                    var trial=origin+Quaternion.Euler(0,j*45,0)*Vector3.right*1.18f;
                    if(!Physics.Raycast(trial+Vector3.up*.7f,Vector3.down,out var hit,1.4f,Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore)||hit.normal.y<.8f)continue;
                    if(Physics.CheckCapsule(hit.point+Vector3.up*.49f,hit.point+Vector3.up*2.9f,.4f,Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))continue;
                    site=hit.point;break;
                }
                if(site==origin)site+=Vector3.right*.92f;
                var tower=new GameObject("Hito de savia").transform;
                tower.SetParent(point.transform,true);tower.position=site;tower.rotation=Quaternion.identity;
                void Stone(string label,Vector3 loc,Vector3 size,Quaternion angle,Material mat){
                    var piece=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    piece.name=label;piece.transform.SetParent(tower,false);
                    piece.transform.localPosition=loc;piece.transform.localScale=size;piece.transform.localRotation=angle;
                    var shape=piece.GetComponent<Collider>();shape.enabled=false;Destroy(shape);
                    piece.GetComponent<Renderer>().sharedMaterial=mat;
                }
                void Block(float h,float width,float height,Material mat)=>Stone("Sillar",Vector3.up*h,new Vector3(width,height,width),Quaternion.identity,mat);
                Block(.08f,.86f,.32f,basalt);Block(.31f,.69f,.17f,moss);Block(.45f,.56f,.11f,brass);
                Block(1.14f,.45f,1.32f,basalt);Block(1.77f,.59f,.1f,brass);Block(1.87f,.68f,.12f,basalt);
                for(int j=0;j<4;j++){
                    var turn=Quaternion.Euler(0,90*j,0);
                    Stone("Inscripción",turn*new Vector3(0,1.12f,.23f),new Vector3(.038f,.85f,.02f),turn,flame);
                    Stone("Sello",turn*new Vector3(0,1.33f,.24f),new Vector3(.21f,.21f,.024f),turn*Quaternion.Euler(0,0,45),brass);
                    Stone("Brote",turn*new Vector3(0,2.17f,.34f),new Vector3(.14f,.65f,.14f),turn*Quaternion.Euler(15,0,0),moss);
                }
                Stone("Ámbar",Vector3.up*2.52f,Vector3.one*.42f,Quaternion.Euler(35,0,45),flame);
                var lamp=new GameObject("Lumbre").AddComponent<Light>();lamp.transform.SetParent(tower,false);
                lamp.transform.localPosition=Vector3.up*2.5f;lamp.color=new Color(.38f,1,.81f);lamp.range=4;lamp.intensity=2;
            }
        }
        void OnDestroy()
        {
            foreach(var material in beaconStone)if(material)Destroy(material);
            if(RestPoints!=null)foreach(var point in RestPoints)if(point!=null)point.UnbindContext(this);
            if(Host!=null&&Host.Panel!=null)Host.Panel.Controls.Interact=Host.Interact;if(controls!=null)Destroy(controls.gameObject);
        }
    }
    public static class VeldrathMenuEntry
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Register(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.path!=PhaseOneScenes.MainMenu||!Application.isEditor)return;var canvas=PrototypeUiFactory.Overlay("VeldrathMenuEntry",6);SceneManager.MoveGameObjectToScene(canvas.gameObject,scene);var row=PrototypeUiFactory.Rect("Veldrath",canvas.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-168,230),new Vector2(168,276));PrototypeUiFactory.Button(row,"BeginVeldrathReference","Veldrath · primer tramo",()=>Bootstrap.Instance?.BeginVeldrathReference());
        }
    }
}
