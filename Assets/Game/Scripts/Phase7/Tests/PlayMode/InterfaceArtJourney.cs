using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Character;
using Edrath.SceneFlow;
using Edrath.Inventory;
using Edrath.Phase6;
using Edrath.Atlas;
using Edrath.UI;
using Edrath.InputSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    [Explicit("Process-isolated UI acceptance in the cumulative campaign; fresh C: evidence only.")]
    public sealed class InterfaceArtJourney
    {
        string folder,oldSave,oldAppearance;InputSettings oldInput,settings;Keyboard keyboard;Mouse mouse;Gamepad pad;Bootstrap boot;VeldrathWorldDirector world;
        IEnumerator Wait(Func<bool> condition,string label,float limit=140){float end=Time.realtimeSinceStartup+limit;while(!condition()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder=Environment.GetEnvironmentVariable("EDRATH_UI_AUDIT_OUTPUT");Assert.That(folder,Is.Not.Null.And.Not.Empty);Directory.CreateDirectory(folder);
            oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=folder+"/Save";AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
            CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;Time.timeScale=1;AudioListener.pause=true;
            oldInput=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(oldInput);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=settings;
            keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();pad=UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot/menu");boot=Bootstrap.Instance;Assert.That(boot.BeginCampaign(),Is.True);
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&!boot.Scenes.IsLoading;},"Cumulative world");
            world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;
            var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            var reader=world.Host.Arena.Player.InputSource as GameplayInputReader??Object.FindAnyObjectByType<GameplayInputReader>();Assert.That(reader,Is.Not.Null,"Existing scene input reader");
            reader.Initialize(UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),world.Host.Actor.transform,world.Host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard,mouse,pad});world.Host.Arena.Player.BindInput(reader,world.Host.Arena.Binding.CameraRig.Output.transform);
            yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Arrival input lease released");
            Assert.That(Object.FindObjectsByType<EventSystem>().Length,Is.EqualTo(1));yield return null;
        }
        IEnumerator Key(Key key){UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;}
        IEnumerator Click(UnityEngine.UI.Button button)
        {
            Assert.That(button,Is.Not.Null);Assert.That(button.IsActive()&&button.IsInteractable(),Is.True,button.name);UnityEngine.Canvas.ForceUpdateCanvases();
            Vector3 at=((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center);var screen=RectTransformUtility.WorldToScreenPoint(null,at);
            var data=new PointerEventData(EventSystem.current){position=screen};var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits.Any(h=>h.gameObject.transform.IsChildOf(button.transform)),Is.True,"Button has a live raycast target "+button.name);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=screen,buttons=1});yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=screen,buttons=0});yield return null;yield return null;
        }
        static UnityEngine.UI.Button Button(Transform root,string name)=>root.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name==name&&b.gameObject.activeInHierarchy);
        IEnumerator Shot(Canvas canvas,string name,int width=1920,int height=1080)
        {
            var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();var mode=canvas.renderMode;var priorCamera=canvas.worldCamera;var sizing=scaler.uiScaleMode;float factor=scaler.scaleFactor,plane=canvas.planeDistance;
            var transforms=canvas.GetComponentsInChildren<Transform>(true);var layers=transforms.Select(t=>t.gameObject.layer).ToArray();foreach(var t in transforms)t.gameObject.layer=30;
            var go=new GameObject("UiEvidenceCamera");var camera=go.AddComponent<Camera>();camera.transform.position=new Vector3(0,0,-10000);camera.orthographic=true;camera.orthographicSize=height*.5f;camera.nearClipPlane=.1f;camera.farClipPlane=20;camera.cullingMask=1<<30;camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.03f,.035f);
            var rt=new RenderTexture(width,height,24);rt.Create();camera.targetTexture=rt;
            try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;var reference=scaler.referenceResolution;scaler.scaleFactor=Mathf.Min(width/reference.x,height/reference.y);for(int i=0;i<3;i++)yield return null;UnityEngine.Canvas.ForceUpdateCanvases();camera.Render();var active=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGB24,false);try{image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(folder+"/"+name+".png",image.EncodeToPNG());}finally{RenderTexture.active=active;Object.Destroy(image);}}
            finally{canvas.renderMode=mode;canvas.worldCamera=priorCamera;canvas.planeDistance=plane;scaler.uiScaleMode=sizing;scaler.scaleFactor=factor;for(int i=0;i<transforms.Length;i++)if(transforms[i]!=null)transforms[i].gameObject.layer=layers[i];camera.targetTexture=null;rt.Release();Object.Destroy(rt);Object.Destroy(go);}yield return null;
        }
        [UnityTest,Timeout(300000)]public IEnumerator InventoryUsesRealInputAndKeepsSelectionAndEquipment()
        {
            var panel=world.Host.Panel;Assert.That(world.Host.Actor.Session.Acquire("potion.health",3),Is.True);foreach(Edrath.Weapons.WeaponKind kind in Enum.GetValues(typeof(Edrath.Weapons.WeaponKind)))Assert.That(world.Host.Actor.Session.Acquire(InventoryRuntimeBinding.WeaponId(kind),1),Is.True);
            yield return Key(UnityEngine.InputSystem.Key.I);yield return Wait(()=>panel.InventoryVisible,"I opens inventory");Assert.That(Cursor.visible,Is.True);Assert.That(Cursor.lockState,Is.EqualTo(CursorLockMode.None));Assert.That(world.Host.Arena.Player.InputSuspended,Is.True);
            yield return Click(Button(panel.transform,"AllItems"));yield return Click(panel.transform.Find("InventoryPanel/Item1").GetComponentInChildren<UnityEngine.UI.Button>());
            string chosen=panel.Selected;Assert.That(chosen,Is.Not.Null);for(int i=0;i<8;i++)yield return null;
            Assert.That(panel.transform.Find("InventoryPanel/Item1").GetComponentInChildren<EdrathFrame>().Fill,Is.EqualTo(EdrathUiTheme.Hex(0x3B3528)),"Selection survives feedback updates");
            yield return Shot(panel.Canvas,"Inventory-All");
            yield return Click(Button(panel.transform,"Category0"));var equippedBeforeHover=world.Host.Arena.PlayerCombat.Equipped;yield return Hover(panel.transform.Find("InventoryPanel/Item1").GetComponentInChildren<UnityEngine.UI.Button>());Assert.That(world.Host.Arena.PlayerCombat.Equipped,Is.EqualTo(equippedBeforeHover),"Inspection never equips");
            for(int i=0;i<4;i++){yield return Click(panel.transform.Find("InventoryPanel/Item"+i).GetComponentInChildren<UnityEngine.UI.Button>());var equip=Button(panel.transform,"UseSelected");if(equip.IsInteractable())yield return Click(equip);Assert.That(InventoryRuntimeBinding.WeaponId(world.Host.Arena.PlayerCombat.Equipped),Is.EqualTo(panel.Selected));}
            yield return Shot(panel.Canvas,"Inventory-Equipment",1280,720);yield return Shot(panel.Canvas,"Inventory-Wide",2560,1080);
            yield return Key(UnityEngine.InputSystem.Key.I);Assert.That(panel.IsOpen,Is.False);Assert.That(world.Host.Arena.Player.InputSuspended,Is.False);
            yield return Key(UnityEngine.InputSystem.Key.I);Assert.That(panel.IsOpen,Is.True);Time.timeScale=0;yield return null;yield return null;Assert.That(panel.IsOpen,Is.False);Time.timeScale=1;
        }
        [UnityTest,Timeout(300000)]public IEnumerator AtlasKeepsExplorationAndSupportsMouseAndSyntheticGamepad()
        {
            AtlasSceneBinding binding=null;yield return Wait(()=>{binding=world.Host.Actor.GetComponent<AtlasSceneBinding>();return binding!=null&&binding.Ready;},"Atlas ready");
            Assert.That(binding.Open(),Is.True);var panel=binding.Panel;yield return null;int discovered=binding.Session.DiscoveredCount;
            yield return AtlasCapture.Render(panel,folder+"/Atlas-World.png",1920,1080);
            yield return Click(Button(panel.transform,"Region0"));Assert.That(panel.Rig.RegionIndex,Is.Zero);
            yield return Click(Button(panel.transform,"SelectDungeon0"));Assert.That(panel.SelectedSite,Is.EqualTo(Edrath.Exploration.AtlasCatalogue.Load().regions[0].sites[0].id));
            yield return AtlasCapture.Render(panel,folder+"/Atlas-Veldrath.png",1920,1080,()=>{var glyph=panel.Description.GetComponentsInChildren<MonoBehaviour>().Single(c=>c.GetType().FullName=="TMPro.TextMeshProUGUI");Assert.That((bool)glyph.GetType().GetProperty("isTextOverflowing").GetValue(glyph),Is.False,"Selected-site SDF text fits its scrolling content");});
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.RightShoulder));yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;
            Assert.That(panel.Rig.RegionIndex,Is.EqualTo(1));yield return AtlasCapture.Render(panel,folder+"/Atlas-Nivoria.png",1280,960);
            panel.ShowRegion(2);yield return AtlasCapture.Render(panel,folder+"/Atlas-Xalkora.png",2560,1080);
            panel.ShowRegion(3);yield return AtlasCapture.Render(panel,folder+"/Atlas-Ignaroth.png",1920,1080);
            panel.ShowRegion(0);yield return AtlasCapture.Render(panel,folder+"/Atlas-Portrait.png",900,1600);
            panel.ShowLegend();yield return AtlasCapture.Render(panel,folder+"/Atlas-Legend.png",1920,1080);
            Assert.That(binding.Session.DiscoveredCount,Is.EqualTo(discovered),"Looking at maps cannot discover places");yield return Key(UnityEngine.InputSystem.Key.Escape);Assert.That(panel.Opened,Is.False);Assert.That(world.Host.Panel.IsOpen,Is.False);
        }

        IEnumerator Hover(UnityEngine.UI.Button button)
        {
            UnityEngine.Canvas.ForceUpdateCanvases();var r=(RectTransform)button.transform;var point=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point,delta=point-mouse.position.ReadValue()});for(int i=0;i<4;i++)yield return null;
        }
        IEnumerator Pad(GamepadButton button){UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(button));for(int i=0;i<3;i++)yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());for(int i=0;i<3;i++)yield return null;}
        [UnityTest,Timeout(300000)]public IEnumerator CodexKeepsSpoilersDialogueAndDeviceInspectionCoherent()
        {
            var quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();Assert.That(quests,Is.Not.Null);int xp=quests.Session.Experience;
            Assert.That(quests.OpenJournal(),Is.True);yield return null;var canvas=Object.FindObjectsByType<Canvas>().Single(c=>c.name=="VeldrathCampaignQuests");
            yield return Click(Button(canvas.transform,"Filter1"));var first=Button(canvas.transform,"QuestRow0");var second=Button(canvas.transform,"QuestRow1");
            yield return Hover(second);string hovered=quests.InspectedQuestId;Assert.That(hovered,Is.Not.EqualTo(quests.Catalogue.quests.First(q=>q.type=="Principal"&&q.chain==0).id));
            Assert.That(quests.Session.VeldrathQuestStatus(quests.Catalogue.Find(hovered)),Is.EqualTo(CampaignQuestStatus.Locked));Assert.That(quests.DisplayedText,Does.Contain("Requisitos"));Assert.That(quests.DisplayedText,Does.Not.Contain(quests.Catalogue.Find(hovered).story));
            yield return Shot(canvas,"Journal-Locked");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(-100,-100)});yield return null;EventSystem.current.SetSelectedGameObject(first.gameObject);yield return null;string before=quests.InspectedQuestId;
            yield return Pad(GamepadButton.DpadDown);Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(second.gameObject),"D-pad enters the next live quest row");Assert.That(quests.InspectedQuestId,Is.Not.EqualTo(before),"Focus updates the inspected page without submit");
            yield return Key(UnityEngine.InputSystem.Key.UpArrow);Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(first.gameObject));Assert.That(quests.InspectedQuestId,Is.EqualTo(before));
            yield return Click(Button(canvas.transform,"Filter3"));Assert.That(quests.DisplayedText,Does.Contain("SECRETO POR DESCUBRIR"));Assert.That(Button(canvas.transform,"TrackQuest").interactable,Is.False);yield return Shot(canvas,"Journal-Secret",1280,720);
            yield return Click(Button(canvas.transform,"Chapter3"));yield return Shot(canvas,"Journal-Sanctuary",2560,1080);world.Host.Panel.Close();yield return null;
            for(int i=0;i<16&&!quests.QuestContextOpen;i++){var p=quests.NodePositions["r.alda"]+Quaternion.Euler(0,i*22.5f,0)*Vector3.back*1.3f;if(!UnityEngine.AI.NavMesh.SamplePosition(p,out var hit,1.2f,UnityEngine.AI.NavMesh.AllAreas))continue;world.Host.Arena.Player.Teleport(hit.position+Vector3.up*.03f,Quaternion.identity);Physics.SyncTransforms();yield return null;quests.OpenNode("r.alda");}
            Assert.That(quests.QuestContextOpen,Is.True);Assert.That(quests.JournalOpen,Is.False);yield return Shot(canvas,"Dialogue-Alda");
            Assert.That(canvas.transform.Find("QuestContext/ChapterSeal").gameObject.activeInHierarchy,Is.False);world.Host.Panel.Close();yield return null;Assert.That(quests.OpenJournal(),Is.True);yield return null;
            yield return Click(Button(canvas.transform,"Chapter0"));yield return Click(Button(canvas.transform,"Filter1"));yield return Click(Button(canvas.transform,"QuestRow0"));yield return Shot(canvas,"Journal-Active");
            var scroll=canvas.GetComponentsInChildren<UnityEngine.UI.ScrollRect>().Single();scroll.verticalNormalizedPosition=1;string inspectedBeforeRead=quests.InspectedQuestId;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=new Vector2(0,-1)});for(int i=0;i<15;i++)yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;Assert.That(quests.InspectedQuestId,Is.EqualTo(inspectedBeforeRead),"Reading must not navigate to a different quest");Assert.That(scroll.verticalNormalizedPosition,Is.LessThan(.99f),"Right stick reads long pages while campaign controls remain blocked");scroll.verticalNormalizedPosition=0;yield return null;yield return null;yield return Shot(canvas,"Journal-Scrolled");
            Assert.That(scroll.content.rect.height,Is.GreaterThan(scroll.viewport.rect.height));Assert.That(quests.Session.Experience,Is.EqualTo(xp),"Inspecting UI does not award progress");world.Host.Panel.Close();Assert.That(world.Host.Arena.Player.InputSuspended,Is.False);Assert.That(EventSystem.current.sendNavigationEvents,Is.True,"UI navigation lease restored after reading");
        }

        [UnityTest,Timeout(300000)]public IEnumerator FieldWorkAcceptsRealGamepadAndMouseWithoutGameplayLeak()
        {
            var quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();var node=quests.Catalogue.nodes.Single(n=>n.id=="r.trail");var saved=quests.Session.Capture();int xp=quests.Session.Experience;
            for(int i=0;i<12&&!quests.QuestContextOpen;i++){var p=quests.NodePositions[node.id]+Quaternion.Euler(0,i*30,0)*Vector3.back*1.3f;if(!UnityEngine.AI.NavMesh.SamplePosition(p,out var hit,1,UnityEngine.AI.NavMesh.AllAreas))continue;world.Host.Arena.Player.Teleport(hit.position+Vector3.up*.03f,Quaternion.identity);Physics.SyncTransforms();yield return null;quests.OpenNode(node.id);}
            Assert.That(quests.FieldWorkPending,Is.True);Assert.That(EventSystem.current.currentSelectedGameObject.name,Is.EqualTo("NarrativeChoice0"));Assert.That(quests.Session.VeldrathFact(node.eventId),Is.False);
            yield return Pad(GamepadButton.South);yield return Wait(()=>!quests.FieldWorkBusy&&quests.Session.VeldrathFact(node.eventId),"Gamepad confirms operation, not an attack",5);Assert.That(world.Host.Arena.Player.GetComponent<Edrath.Character.CharacterActions>().Busy,Is.False);Assert.That(quests.Session.Experience,Is.EqualTo(xp));
            quests.Session.Restore(saved);yield return Wait(()=>quests.FieldWorkViews[node.id].Progress==0,"Saved physical pose restored",3);Assert.That(quests.OpenNode(node.id),Is.True);var canvas=Object.FindObjectsByType<Canvas>().Single(c=>c.name=="VeldrathCampaignQuests");yield return Shot(canvas,"Operation-Confirm");yield return Click(Button(canvas.transform,"NarrativeChoice0"));
            yield return Wait(()=>!quests.FieldWorkBusy&&quests.Session.VeldrathFact(node.eventId),"Mouse confirms physical operation",5);Assert.That(quests.Session.Experience,Is.EqualTo(xp));Assert.That(world.Host.Panel.IsOpen,Is.False);
        }
        void WorldShot(string name)
        {
            var camera=world.Host.Arena.Binding.CameraRig.Output;var pixel=camera.GetComponent<Edrath.ArtTests.IntegerPixelPresentation>();var presenter=pixel!=null?pixel.PresentationCanvas:null;bool shown=presenter!=null&&presenter.gameObject.activeSelf;if(shown)presenter.gameObject.SetActive(false);
            var overlays=Object.FindObjectsByType<Canvas>().Where(c=>c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();foreach(var c in overlays){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=camera.nearClipPlane+.1f;}Canvas.ForceUpdateCanvases();
            var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1280,720,24);Texture2D image=null;
            try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(folder+"/"+name+".png",image.EncodeToPNG());}
            finally{camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);if(image!=null)Object.Destroy(image);foreach(var c in overlays)if(c!=null){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}if(shown)presenter.gameObject.SetActive(true);}
        }
        [UnityTest,Timeout(300000)]public IEnumerator QuietHudArrivalsExpireAndInteractionsRemainAvailable()
        {
            yield return new WaitForSecondsRealtime(.6f);
            var arrival=world.Host.Arena.GetComponent<Edrath.Enemies.ArenaHud>().Canvas.GetComponentInChildren<LocationArrivalView>(true);
            Assert.That(arrival,Is.Not.Null);Assert.That(arrival.Visible,Is.True);Assert.That(arrival.Place,Is.EqualTo(world.Canonical.PlaceName));WorldShot("01-Veldrath-Llegada");
            var curse=Object.FindAnyObjectByType<Edrath.Mandate.MandateHud>();Assert.That(curse,Is.Not.Null);Assert.That(curse.transform.Find("CurseIndicator").gameObject.activeSelf,Is.False);Assert.That(curse.transform.Find("MandateDecision"),Is.Not.Null);Assert.That(curse.transform.Find("MandateVoice"),Is.Not.Null);
            Assert.That(world.Host.Arena.GetComponent<Edrath.Enemies.ArenaHud>().Canvas.transform.Find("Controls").gameObject.activeSelf,Is.False);
            var legacy=Object.FindObjectsByType<Canvas>().Single(c=>c.name=="InventoryTrialControls");Assert.That(legacy.transform.Find("Result").gameObject.activeSelf,Is.False);Assert.That(legacy.transform.Find("InteractionPrompt").gameObject.activeSelf,Is.False);
            var learning=world.Host.Arena.Player.GetComponent<Edrath.Learning.PlayerLearningBinding>();Assert.That(learning,Is.Not.Null);Assert.That(learning.QuietWorldHud,Is.True);Assert.That(learning.ToastVisible,Is.False);
            yield return new WaitForSecondsRealtime(LocationArrivalView.Duration+.3f);Assert.That(arrival.Visible,Is.False);WorldShot("02-Veldrath-Libre");
            world.SetNotice("Prueba de aviso temporal");yield return null;yield return new WaitForSecondsRealtime(3.7f);Assert.That(arrival.Visible,Is.False,"A notice never repeats the arrival title");
            var actor=world.Host.Actor.transform;var camera=world.Host.Arena.Binding.CameraRig.Output;var canvas=arrival.GetComponentInParent<Canvas>();var probe=WorldMarkerView.Create(canvas,"CompactHudVerification",true,true);
            probe.Present(camera,actor.position+Vector3.forward*15,actor,"Un objetivo largo que ya está en el diario","",true);Assert.That(probe.Visible,Is.True);Assert.That(probe.Caption,Does.EndWith(" m").And.Not.Contain("objetivo").And.Not.Contain("\n"));Object.Destroy(probe.gameObject);
            var quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();Assert.That(world.Canonical.QuestJournalView.text.Split('\n').Length,Is.LessThanOrEqualTo(2));
            var npc=quests.Catalogue.nodes.First(n=>n.scene=="outside"&&n.npc>=0&&quests.NodeAvailable(n));bool opened=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            for(int i=0;i<12&&!opened;i++)
            {
                var point=quests.NodePositions[npc.id]+Quaternion.Euler(0,i*30,0)*Vector3.back*1.3f;if(!UnityEngine.AI.NavMesh.SamplePosition(point,out var hit,1.2f,UnityEngine.AI.NavMesh.AllAreas))continue;
                world.Host.Arena.Player.Teleport(hit.position+Vector3.up*.03f,Quaternion.identity);Physics.SyncTransforms();yield return null;yield return null;
                if(!world.InteractionMarker.Visible)continue;var button=world.InteractionMarker.GetComponentInChildren<UnityEngine.UI.Button>();yield return Click(button);opened=quests.QuestContextOpen;
            }
            Assert.That(opened,Is.True,"The compact interaction circle still opens the nearest NPC by mouse");world.Host.Panel.Close();yield return null;
            world.InteractionMarker.Hide();Assert.That(world.InteractionMarker.GetComponent<CanvasGroup>().blocksRaycasts,Is.False,"An invisible prompt cannot eat attacks or menu input");
            foreach(var label in world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TextMesh>()).Where(t=>t.name=="QuestLabel"))Assert.That(label.text,Does.Not.Contain("interactuar").And.Not.Contain("Pista pendiente"));
            Assert.That(quests.OpenJournal(),Is.True);yield return null;Assert.That(quests.JournalOpen,Is.True);world.Host.Panel.Close();yield return null;
            var snapshot=world.Host.CaptureSnapshot();snapshot.canonicalVeldrath.EnableRegionalCampaign();snapshot.sceneId=PhaseSevenScenes.LocalDungeonId(0);snapshot.restPointId=PhaseSevenScenes.LocalRestId(0);snapshot.referenceWorld=new Edrath.Persistence.ReferenceWorldState{sceneId=snapshot.sceneId,completedEncounters=0};
            Assert.That(boot.TravelCampaign(snapshot),Is.True);yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.gameObject.scene.path==PhaseSevenScenes.FirstLament&&!boot.Scenes.IsLoading;},"Dungeon fixture arrival");
            world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Dungeon control returned");yield return new WaitForSecondsRealtime(.6f);
            arrival=world.Host.Arena.GetComponent<Edrath.Enemies.ArenaHud>().Canvas.GetComponentInChildren<LocationArrivalView>(true);Assert.That(arrival.Visible,Is.True);Assert.That(arrival.Place,Is.EqualTo(world.Canonical.PlaceName));Assert.That(Object.FindObjectsByType<Canvas>().Single(c=>c.name=="VeldrathWorldControls").transform.Find("WorldStatus").gameObject.activeSelf,Is.False,"Location appears only in the arrival banner");WorldShot("03-Mazmorra-Llegada");
            yield return new WaitForSecondsRealtime(LocationArrivalView.Duration+.3f);Assert.That(arrival.Visible,Is.False);WorldShot("04-Mazmorra-Libre");
            File.WriteAllText(folder+"/HudChecks.json","{\"success\":true,\"arrivalSeconds\":4,\"campaignCursePanelHidden\":true,\"voiceAndDecisionsRetained\":true,\"questGuideDistanceOnly\":true,\"dungeonEntryFixture\":true,\"buildCreated\":false}");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            Time.timeScale=1;if(world!=null&&world.Host!=null)world.Host.Panel.Close();
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}
            foreach(var d in new InputDevice[]{keyboard,mouse,pad})if(d!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(d);
            if(oldInput!=null)UnityEngine.InputSystem.InputSystem.settings=oldInput;if(settings!=null)Object.Destroy(settings);Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;AudioListener.pause=false;
        }
    }
}
