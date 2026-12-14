using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.Learning;
using Edrath.Persistence;
using Edrath.Prologue;
using Edrath.SceneFlow;
using Edrath.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
using Input=UnityEngine.InputSystem.InputSystem;

namespace Edrath.Veldrath.Tests
{
    public sealed class PlayerLearningJourney
    {
        string root,oldRoot,oldAppearance,oldPrefix,oldControls;InputSettings priorSettings;Keyboard keyboard;Mouse mouse;Gamepad pad;InputActionAsset uiActions;InputDevice[] priorUiDevices;
        readonly List<string> errors=new List<string>();VeldrathWorldDirector world;
        PlayerLearningDirector Director=>PlayerLearningDirector.Current;
        PlayerLearningBinding Binding=>Director.Binding;
        IEnumerator Wait(Func<bool> predicate,string label,float seconds=120){float end=Time.realtimeSinceStartup+seconds;while(!predicate()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),label);yield return null;}}
        void Error(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);}
        [UnitySetUp]public IEnumerator Setup()
        {
            root=Path.GetFullPath((Environment.GetEnvironmentVariable("EDRATH_VELDRATH_QUEST_EVIDENCE")??"Docs/PlayerLearning_20261209/Evidence")+"/Learning-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            oldRoot=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;oldPrefix=EdrathOptionsSettings.KeyPrefix;oldControls=EdrathControlPreferences.StorageKey;priorSettings=Input.settings;
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;EdrathOptionsSettings.KeyPrefix="Edrath.Tests.Learning."+Guid.NewGuid()+".";EdrathControlPreferences.StorageKey=EdrathOptionsSettings.KeyPrefix+"Bindings";
            var settings=Object.Instantiate(priorSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;Input.settings=settings;
            File.WriteAllLines(root+"/DevicesBeforeInjection.txt",Input.devices.Select(d=>d.layout+" / "+d.displayName));
            keyboard=Input.AddDevice<Keyboard>();mouse=Input.AddDevice<Mouse>();pad=Input.AddDevice<Gamepad>();errors.Clear();Application.logMessageReceived+=Error;Time.timeScale=1;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Normal Boot and main menu");
        }
        IEnumerator Campaign()
        {
            Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True);
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&Director?.Binding!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative campaign and learning bound");
            world.Canonical.AutomaticEncounters=false;BindDevices();var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.UsePreviousMode(false);orbit.ResumeWorld();
            yield return Wait(()=>!Binding.Player.InputSuspended&&!Binding.Reader.GameplayBlocked,"Campaign input ready");
        }
        void BindDevices()
        {
            var camera=Binding.View;var previousActions=Binding.Reader.RuntimeActions;bool hadAtlas=previousActions.FindAction("EdrathGameplay/Atlas")!=null,hadJournal=previousActions.FindAction("EdrathGameplay/QuestJournal")!=null,hadInventory=previousActions.FindAction("EdrathGameplay/Inventory")!=null;
            Binding.Reader.Initialize(Resources.Load<EdrathControlCatalog>("EdrathControls").Source,Binding.transform,camera,new InputDevice[]{keyboard,mouse,pad});
            if(hadInventory)Binding.Reader.EnableInventoryControls();if(hadAtlas)Binding.Reader.EnableAtlasControls();if(hadJournal)Binding.Reader.EnableJournalControls();Binding.Player.BindInput(Binding.Reader,camera!=null?camera.transform:null);
            var module=Object.FindAnyObjectByType<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();if(module?.actionsAsset!=null){uiActions=module.actionsAsset;priorUiDevices=uiActions.devices?.ToArray();uiActions.devices=new InputDevice[]{keyboard,mouse,pad};}
        }
        IEnumerator PressKey(Key key,int frames=2)
        {Input.QueueStateEvent(keyboard,new KeyboardState(key));for(int i=0;i<frames;i++)yield return null;Input.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;}
        IEnumerator MouseClick(UnityEngine.UI.Button button)
        {
            Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;var canvas=button.GetComponentInParent<Canvas>();var position=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,rect.TransformPoint(rect.rect.center));
            var ray=new PointerEventData(EventSystem.current){position=position};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(ray,hits);File.AppendAllText(root+"/MouseTargets.tsv",button.name+" at="+position+" interactable="+button.interactable+" top="+string.Join(",",hits.Take(5).Select(h=>h.gameObject.name))+" screen="+Screen.width+"x"+Screen.height+"\n");Input.QueueStateEvent(mouse,new MouseState{position=position});yield return null;yield return null;
            Input.QueueStateEvent(mouse,new MouseState{position=position}.WithButton(MouseButton.Left));yield return null;yield return null;
            Input.QueueStateEvent(mouse,new MouseState{position=position});yield return null;yield return null;
        }
        UnityEngine.UI.Button Button(string name)=>Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name==name);
        [UnityTest]public IEnumerator RealKeyboardMouseMovementCombatInventoryMapAndJournalTeachActualActions()
        {
            yield return Campaign();var start=Binding.transform.position;
            Input.QueueStateEvent(keyboard,new KeyboardState(Key.W));yield return Wait(()=>Director.Progress.Learned("move"),"Actual movement learns movement",8);Input.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            Assert.That(Vector3.Distance(start,Binding.transform.position),Is.GreaterThan(2));
            Input.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)}.WithButton(MouseButton.Left));yield return null;yield return null;Input.QueueStateEvent(mouse,new MouseState());
            yield return Wait(()=>Director.Progress.Learned("basic"),"Committed basic attack",8);yield return Wait(()=>!Binding.Player.GetComponent<CharacterActions>().Busy,"Basic recovery");
            Input.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));yield return new WaitForSeconds(.8f);Input.QueueStateEvent(mouse,new MouseState());
            yield return Wait(()=>Director.Progress.Learned("strong"),"Committed strong attack",8);yield return Wait(()=>!Binding.Player.GetComponent<CharacterActions>().Busy,"Strong recovery");
            yield return PressKey(Key.Space);yield return Wait(()=>Director.Progress.Learned("dodge"),"Actual dodge",5);yield return Wait(()=>!Binding.Player.GetComponent<CharacterActions>().Busy,"Dodge recovery");
            yield return new WaitForSeconds(.3f);yield return PressKey(Key.Q);yield return Wait(()=>Director.Progress.Learned("special"),"Actual special attack",8);yield return Wait(()=>!Binding.Player.GetComponent<CharacterActions>().Busy,"Special recovery");
            Input.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift));yield return Wait(()=>Director.Progress.Learned("block"),"Actual sustained defense",5);Input.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;
            yield return PressKey(Key.I);yield return Wait(()=>world.Host.Panel.IsOpen&&Director.Progress.Learned("inventory"),"Inventory open and observed");yield return PressKey(Key.I);yield return Wait(()=>!world.Host.Panel.IsOpen,"Inventory close");
            yield return PressKey(Key.M);yield return new WaitForSecondsRealtime(1);var atlasBinding=Object.FindAnyObjectByType<Edrath.Atlas.AtlasSceneBinding>();var atlasAction=Binding.Reader.RuntimeActions.FindAction("EdrathGameplay/Atlas");File.WriteAllText(root+"/MapContext.txt","ready="+atlasBinding?.Ready+" location="+atlasBinding?.HasMapLocation+" opened="+atlasBinding?.Panel?.Opened+" learned="+Director.Progress.Learned("map")+" panel="+world.Host.Panel.IsOpen+" arena="+world.Host.Arena.State+" suspended="+Binding.Player.InputSuspended+" blocked="+Binding.Reader.GameplayBlocked+" action="+atlasAction?.enabled+" time="+Time.timeScale+" observers="+Object.FindObjectsByType<MonoBehaviour>().Count(b=>b.GetType().Name=="RegionalLearningObserver"));yield return Wait(()=>Object.FindAnyObjectByType<Edrath.Atlas.AtlasPanel>()?.Opened==true&&Director.Progress.Learned("map"),"Actual atlas open and observed; see MapContext.txt",12);Object.FindAnyObjectByType<Edrath.Atlas.AtlasPanel>().Close();yield return null;
            yield return PressKey(Key.J);yield return Wait(()=>Object.FindAnyObjectByType<VeldrathQuestWorld>().QuestContextOpen&&Director.Progress.Learned("missions"),"Actual mission journal open and observed");yield return PressKey(Key.J);yield return Wait(()=>!world.Host.Panel.IsOpen,"Journal close");
            Assert.That(Director.Progress.Learned("interact"),Is.False,"Opening a journal does not demonstrate object interaction");
            File.WriteAllText(root+"/ActualActions.json",JsonUtility.ToJson(Director.Progress.Capture(),true));
        }
        [UnityTest]public IEnumerator MouseOpensPauseGuideAndRealGamepadChangesGlyphsAndClosesWithoutDodging()
        {
            yield return Campaign();yield return PressKey(Key.Escape);yield return Wait(()=>world.Host.Arena.Binding.OrbitControl.IsPaused,"Actual pause key");
            yield return MouseClick(Button("PlayerGuide"));yield return Wait(()=>PlayerGuideView.FindOpen()!=null,"Mouse raycast opens guide");var guide=PlayerGuideView.FindOpen();
            Assert.That(Time.timeScale,Is.Zero);int dodges=Binding.Player.GetComponent<CharacterActions>().DodgeCount;
            Input.QueueStateEvent(pad,new GamepadState{leftStick=new Vector2(.7f,0)});yield return null;yield return null;Assert.That(guide.UsingGamepad,Is.True);
            Input.QueueStateEvent(pad,new GamepadState());yield return null;
            Input.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.East));yield return null;yield return null;Input.QueueStateEvent(pad,new GamepadState());
            yield return Wait(()=>PlayerGuideView.FindOpen()==null,"UI cancel from actual gamepad",6);Assert.That(Binding.Player.GetComponent<CharacterActions>().DodgeCount,Is.EqualTo(dodges));
            Assert.That(world.Host.Arena.Binding.OrbitControl.IsPaused,Is.True);yield return PressKey(Key.Escape);yield return Wait(()=>!Binding.Player.InputSuspended,"Resume keeps combat neutral");
            Input.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.West));yield return null;yield return null;Input.QueueStateEvent(pad,new GamepadState());yield return Wait(()=>Object.FindAnyObjectByType<VeldrathQuestWorld>().QuestContextOpen,"Real gamepad journal action",6);world.Host.Panel.Close();
        }
        [UnityTest]public IEnumerator LearnedAndDismissedHintsSurviveActualRestSaveReloadAndCanBeReviewed()
        {
            yield return Campaign();Director.Progress.MarkShown("roots");Director.Progress.Learn("move");Director.Progress.MarkShown("save");
            Binding.Player.Teleport(world.RestPoints[0].transform.position+Vector3.up*.035f,Quaternion.identity);yield return null;
            Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);var saved=Bootstrap.Instance.CampaignSaves.Load();Assert.That(saved.Success,Is.True);Assert.That(saved.Data.learning,Is.Not.Null);
            Director.Progress.Learn("strong");Assert.That(world.LoadSaved(),Is.True);yield return null;yield return null;
            Assert.That(Director.Progress.Shown("roots"),Is.True);Assert.That(Director.Progress.Learned("save"),Is.True);Assert.That(Director.Progress.Learned("strong"),Is.True,"World reload does not make the player forget a learned instruction");
            Binding.Dismiss();Binding.Offer("roots");yield return null;Assert.That(Binding.CurrentLesson,Is.Not.EqualTo("roots"));
            var guide=PlayerGuideView.Open();guide.SelectSection(1);guide.ShowDetail(0);Assert.That(guide.DisplayedText,Is.Not.Empty);guide.Close();yield return null;
            LearningPreferences.SkipTutorials=true;Binding.Review("roots");yield return null;Assert.That(Binding.ToastVisible,Is.False);LearningPreferences.SkipTutorials=false;
            File.WriteAllText(root+"/ReloadedLearning.json",JsonUtility.ToJson(Director.Progress.Capture(),true));
        }
        [UnityTest]public IEnumerator EncyclopediaShowsOnlyReadPeopleVisibleEnemiesAndOwnedImportantItems()
        {
            yield return Campaign();Assert.That(Director.Progress.Capture().discoveries.Any(d=>d.category=="Personajes"||d.category=="Bestiario"),Is.False);
            var quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();yield return Wait(()=>quests!=null&&quests.Ready,"Quest adapter ready");
            var at=quests.NodePositions["r.alda"];Binding.Player.Teleport(at+Vector3.back*1.25f+Vector3.up*.035f,Quaternion.identity);yield return null;yield return null;
            Assert.That(quests.OpenNode("r.alda"),Is.True);yield return Wait(()=>Director.Progress.HasDiscovery("npc:alda"),"Real dialogue discovers Alda");world.Host.Panel.Close();yield return null;
            Assert.That(Director.Progress.HasDiscovery("npc:sira"),Is.False);Assert.That(Director.Progress.HasDiscovery("lore.rootseal"),Is.False);
            Binding.Player.Teleport(world.Canonical.ApothecaryPosition+Vector3.back*1.25f+Vector3.up*.035f,Quaternion.identity);yield return null;yield return null;
            Assert.That(world.Canonical.TalkToApothecary(),Is.True);Assert.That(world.Canonical.AcceptApothecaryQuest(),Is.True);world.Host.Panel.Close();yield return null;
            var ingredient=world.Host.Sources.First(s=>s.PersistentId==CanonicalVeldrathDirector.ApothecarySourceId(0));Binding.Player.Teleport(ingredient.transform.position+Vector3.back*1.25f+Vector3.up*.035f,Quaternion.identity);yield return null;yield return null;
            Assert.That(world.Host.Interact(),Is.True);yield return Wait(()=>Director.Progress.HasDiscovery("item:quest.veldrath_roots_ingredient"),"Actually collected important item enters guide");Assert.That(Director.Progress.HasDiscovery("item:quest.nucleus_frost"),Is.False);
            var guide=PlayerGuideView.Open();guide.SelectSection(4);guide.ShowDetail(0);Assert.That(guide.DisplayedText,Does.Contain(quests.Catalogue.npcs[0].history));guide.SelectSection(5);Assert.That(guide.DisplayedText,Does.Contain("Todavía no"));
            guide.Close();yield return null;
            yield return Wait(()=>!Binding.Player.InputSuspended,"Control before actual encounter");Assert.That(world.Host.Arena.StartNextWave(),Is.True);
            yield return Wait(()=>Object.FindObjectsByType<EnemyActor>().Any(e=>e.Arena==world.Host.Arena&&e.Vitals.Alive),"Actual spawned encounter");
            var enemy=Object.FindObjectsByType<EnemyActor>().First(e=>e.Arena==world.Host.Arena&&e.Vitals.Alive);
            foreach(var observed in world.Host.Arena.Actors)if(observed!=null){observed.Brain.enabled=false;observed.Mover.Stop();}
            yield return PlaceForVisibleEnemy(enemy);
            yield return Wait(()=>Director.Progress.HasDiscovery("enemy:"+enemy.Definition.Id),"Visible actual enemy enters bestiary",8);
            guide=PlayerGuideView.Open();guide.SelectSection(5);guide.ShowDetail(0);Assert.That(guide.DisplayedText,Does.Contain("Has avistado"));guide.Close();
        }
        [UnityTest]public IEnumerator AccessibilityAudioRebindingAndSilentUiRendersUseExistingOptions()
        {
            yield return Campaign();var guide=PlayerGuideView.Open();guide.SelectSection(0);yield return Capture("Guide-Keyboard");
            Input.QueueStateEvent(pad,new GamepadState{leftStick=new Vector2(.8f,0)});yield return null;yield return null;Input.QueueStateEvent(pad,new GamepadState());yield return Capture("Guide-Gamepad");
            var options=EdrathOptionsView.Open();options.SelectSection(4);yield return null;Button("ReadingSize").onClick.Invoke();yield return null;yield return null;
            Assert.That(LearningPreferences.TextScale,Is.EqualTo(1.15f));Button("SkipLearning").onClick.Invoke();Assert.That(LearningPreferences.SkipTutorials,Is.True);yield return Capture("Options-Accessibility",options.GetComponent<Canvas>());options.Close();yield return null;
            guide.SelectSection(1);guide.ShowDetail(0);yield return Capture("Guide-LargeText");Director.RegionalObjective="Objetivo regional conocido · prueba de presentación";guide.SelectSection(2);Assert.That(guide.DisplayedText,Does.Contain("Objetivo regional conocido"));Director.RegionalObjective=null;guide.Close();yield return null;
            var preview=EdrathControlPreferences.CreatePreview();preview.FindAction("EdrathGameplay/QuestJournal").ApplyBindingOverride(0,"<Keyboard>/k");EdrathControlPreferences.Save(preview);Object.Destroy(preview);
            world.Host.Arena.Binding.OrbitControl.ResumeWorld();yield return Wait(()=>!Binding.Player.InputSuspended,"Control after guide");yield return PressKey(Key.K);yield return Wait(()=>Object.FindAnyObjectByType<VeldrathQuestWorld>().QuestContextOpen,"Reassigned journal key reaches real UI");world.Host.Panel.Close();
            EdrathOptionsSettings.SetVolume("Music",.3f);EdrathOptionsSettings.SetVolume("Effects",.2f);Assert.That(EdrathOptionsSettings.Music,Is.EqualTo(.3f));Assert.That(EdrathOptionsSettings.Effects,Is.EqualTo(.2f));
        }
        IEnumerator Capture(string label,Canvas target=null)
        {
            var canvas=target!=null?target:PlayerGuideView.FindOpen().GetComponent<Canvas>();var camera=world.Host.Arena.Binding.CameraRig.Output;var before=canvas.renderMode;var oldCamera=canvas.worldCamera;float oldDistance=canvas.planeDistance;
            try
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.25f;Canvas.ForceUpdateCanvases();yield return null;
                VeldrathCapture.Render(camera,root+"/"+label+"-offscreen.png",1600,1000);
                var glyph=PlayerGuideView.FindOpen().GetComponentInChildren<GuideDeviceGlyph>();Assert.That(glyph.GetComponent<CanvasRenderer>(),Is.Not.Null);
                var mesh=glyph.canvasRenderer.GetMesh();Assert.That(mesh,Is.Not.Null);Assert.That(mesh.vertexCount,Is.GreaterThan(0),"Device icon has real submitted UI geometry");
            }
            finally{canvas.renderMode=before;canvas.worldCamera=oldCamera;canvas.planeDistance=oldDistance;}
        }
        [UnityTest]public IEnumerator AutomaticKnowledgeSaveNeverAdvancesTheWorldCheckpoint()
        {
            yield return Campaign();Binding.Player.Teleport(world.RestPoints[0].transform.position+Vector3.up*.035f,Quaternion.identity);yield return null;
            Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);var before=Bootstrap.Instance.CampaignSaves.Load().Data;before.learning=null;string worldBefore=JsonUtility.ToJson(before);
            // Learning fixture isolates metadata persistence from the already-tested input actions.
            Director.Progress.Learn("block");yield return Wait(()=>{var saved=Bootstrap.Instance.CampaignSaves.Load();return saved.Success&&saved.Data.learning!=null&&saved.Data.learning.learned.Contains("block");},"Learning is committed without another rest",8);
            var after=Bootstrap.Instance.CampaignSaves.Load().Data;after.learning=null;Assert.That(JsonUtility.ToJson(after),Is.EqualTo(worldBefore),"Only learning changes: resources, position, inventory, enemies and quests retain their last real checkpoint");Assert.That(Director.LastPersistenceError,Is.Null);
            File.WriteAllText(root+"/KnowledgeWorldIsolation.txt","Existing atomic campaign slot updated its learning envelope only; all other serialized world fields remained byte-equivalent.");
            Director.Progress.Learn("equipment");Director.SendMessage("OnApplicationQuit");Assert.That(Bootstrap.Instance.CampaignSaves.Load().Data.learning.learned,Does.Contain("equipment"),"Graceful quit notification flushes pending learning without waiting for another rest");
        }
        [UnityTest]public IEnumerator PrologueCheckpointOffersExplorationAndPauseButNeverCombatLessons()
        {
            // Explicit narrative checkpoint fixture: do not replay or edit the independent cinematic.
            var boot=Bootstrap.Instance;var save=SaveData.AtRestPoint("prologue-ruins","prologue-exploration");save.character=boot.Character.Copy();save.weapons=boot.WeaponState.Copy();save.prologue=new PrologueSaveState();boot.CampaignSaves.Save(save);
            Assert.That(boot.ContinueCampaign(),Is.True);yield return Wait(()=>Director?.Binding!=null&&Object.FindAnyObjectByType<PrologueExplorationBinding>()?.Ready==true,"Normal prologue resume reaches first playable exploration");BindDevices();var orbit=Object.FindAnyObjectByType<PrologueExplorationBinding>().OrbitControl;orbit.ApplyApplicationFocus(true);orbit.UsePreviousMode(false);orbit.ResumeWorld();
            yield return Wait(()=>!Binding.Player.InputSuspended&&!Binding.Reader.GameplayBlocked,"Prologue control");Assert.That(Binding.CombatAllowed,Is.False);Assert.That(Director.Progress.Shown("basic"),Is.False);
            yield return PressKey(Key.Escape);yield return Wait(()=>orbit.IsPaused,"Prologue pause owns its normal menu",5);yield return MouseClick(Button("PlayerGuide"));yield return Wait(()=>PlayerGuideView.FindOpen()!=null,"Prologue pause guide opens through its actual button",5);Assert.That(Time.timeScale,Is.Zero);PlayerGuideView.FindOpen().Close();yield return null;Assert.That(orbit.IsPaused,Is.True,"Closing the guide returns to pause");yield return MouseClick(Button("ResumeWorld"));yield return Wait(()=>!Binding.Player.InputSuspended&&!Binding.Reader.GameplayBlocked,"Resume prologue",5);
            Assert.That(Time.timeScale,Is.EqualTo(1));Assert.That(boot.IsPrologue,Is.True);Assert.That(Director.Progress.Shown("special"),Is.False);
            Assert.That(boot.SavePrologue(Object.FindAnyObjectByType<PrologueCheckpoint>().Capture()),Is.True);Assert.That(boot.CampaignSaves.Load().Data.learning,Is.Not.Null);
        }
        IEnumerator PlaceForVisibleEnemy(EnemyActor enemy)
        {
            for(int i=0;i<8;i++)
            {
                var desired=enemy.transform.position+Quaternion.Euler(0,i*45,0)*Vector3.back*4;
                if(!UnityEngine.AI.NavMesh.SamplePosition(desired,out var sample,1.5f,UnityEngine.AI.NavMesh.AllAreas))continue;
                Binding.Player.Teleport(sample.position+Vector3.up*.035f,Quaternion.identity);
                world.Host.Arena.Binding.CameraRig.SnapToTarget();Physics.SyncTransforms();yield return null;
                var point=enemy.transform.position+Vector3.up*enemy.Definition.Height*.5f;
                var view=Binding.View.WorldToViewportPoint(point);
                if(view.z>0&&view.x>0&&view.x<1&&view.y>0&&view.y<1&&Edrath.Weapons.WeaponCollisionQueries.ClearOfSolids(Binding.transform.position+Vector3.up,point,Binding.gameObject,Binding.Player.Settings.GroundLayers))yield break;
            }
            Assert.Fail("No in-view unobstructed placement for actual enemy");
        }
        [UnityTest]public IEnumerator BestiaryRejectsSolidWallAndAcceptsVisibleTargetCollider()
        {
            yield return Campaign();var observer=Object.FindObjectsByType<CampaignLearningObserver>().Single(o=>o.gameObject.scene==world.gameObject.scene);observer.enabled=false;
            var enemy=world.Host.Arena.Spawn(world.Host.Arena.Profiles.First(p=>p.Role==EnemyRole.Normal),Binding.transform.position+Vector3.forward*5,Quaternion.identity);
            enemy.Brain.enabled=false;enemy.Mover.Stop();yield return PlaceForVisibleEnemy(enemy);
            var eye=Binding.transform.position+Vector3.up;var target=enemy.transform.position+Vector3.up*enemy.Definition.Height*.5f;
            Assert.That(Physics.Linecast(eye,target,out var first,Binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore),Is.True);
            Assert.That(first.collider.transform.IsChildOf(enemy.transform),Is.True,"The only first ray hit is the intended target");
            File.WriteAllText(root+"/BestiaryVisibility.txt","target="+enemy.Definition.Id+" eye="+eye+" targetPoint="+target+" firstHit="+first.collider.name+" targetCollider="+first.collider.GetType().Name+"\n");
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Bestiary solid wall regression";wall.transform.position=(eye+target)*.5f;wall.transform.rotation=Quaternion.LookRotation(target-eye);wall.transform.localScale=new Vector3(3,3,.4f);Physics.SyncTransforms();
            Assert.That(Edrath.Weapons.WeaponCollisionQueries.ClearOfSolids(eye,target,Binding.gameObject,Binding.Player.Settings.GroundLayers),Is.False);
            observer.enabled=true;yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(Director.Progress.HasDiscovery("enemy:"+enemy.Definition.Id),Is.False,"Solid walls prevent discovery");
            Object.Destroy(wall);yield return null;Physics.SyncTransforms();
            Assert.That(Edrath.Weapons.WeaponCollisionQueries.ClearOfSolids(eye,target,Binding.gameObject,Binding.Player.Settings.GroundLayers),Is.True);
            yield return Wait(()=>Director.Progress.HasDiscovery("enemy:"+enemy.Definition.Id),"Stationary visible target must not occlude itself",8);
        }

        [UnityTearDown]public IEnumerator Cleanup()
        {
            PlayerGuideView.FindOpen()?.Close();Object.FindAnyObjectByType<EdrathOptionsView>()?.Close();Time.timeScale=1;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}
            if(uiActions!=null){if(priorUiDevices==null)uiActions.devices=null;else uiActions.devices=priorUiDevices;}uiActions=null;priorUiDevices=null;
            foreach(var device in new InputDevice[]{keyboard,mouse,pad})if(device!=null&&device.added)Input.RemoveDevice(device);var current=Input.settings;Input.settings=priorSettings;if(current!=priorSettings)Object.Destroy(current);
            foreach(string key in new[]{"TextScale","SkipTutorials","Music","Effects","Bindings"})PlayerPrefs.DeleteKey(EdrathOptionsSettings.KeyPrefix+key);
            Bootstrap.TestPersistenceRoot=oldRoot;AppearanceProfileStore.TestRoot=oldAppearance;EdrathOptionsSettings.KeyPrefix=oldPrefix;EdrathControlPreferences.StorageKey=oldControls;
            Application.logMessageReceived-=Error;File.WriteAllLines(root+"/ConsoleErrors.txt",errors);Assert.That(errors,Is.Empty,"Runtime console; see isolated evidence");
        }
    }
}
