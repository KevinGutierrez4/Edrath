#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Phase6;
using Edrath.Prologue;
using Edrath.SceneFlow;
using Edrath.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class UsabilityJourney
    {
        InputActionAsset testUI;InputDevice[] originalDevices;InputSettings oldSettings,settings;Keyboard keyboard;Gamepad pad;Mouse mouse;string root,priorRoot,priorAppearance;
        UnityEngine.Events.UnityAction<Scene,LoadSceneMode> sceneFixture;InventoryScenario legacyScenario;
        IEnumerator Wait(Func<bool> ready,string label,float seconds=150){float deadline=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.Less(Time.realtimeSinceStartup,deadline,label);yield return null;}}
        [UnitySetUp] public IEnumerator Setup()
        {
            root=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT"),Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;
            oldSettings=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(oldSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=settings;
            keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();pad=UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Boot menu");yield return new WaitForSecondsRealtime(.8f);
            testUI=Object.FindAnyObjectByType<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().actionsAsset;
            originalDevices=testUI.devices?.ToArray();
            testUI.devices=new InputDevice[]{keyboard,mouse,pad};yield return null;
        }
        [UnityTearDown] public IEnumerator Teardown()
        {
            if(testUI!=null){if(originalDevices==null)testUI.devices=null;else testUI.devices=originalDevices;}
            Time.timeScale=1;foreach(var device in new InputDevice[]{keyboard,pad,mouse})if(device!=null&&device.added)UnityEngine.InputSystem.InputSystem.RemoveDevice(device);
            if(sceneFixture!=null)SceneManager.sceneLoaded-=sceneFixture;if(legacyScenario!=null)Object.Destroy(legacyScenario);
            UnityEngine.InputSystem.InputSystem.settings=oldSettings;if(settings!=null)Object.Destroy(settings);Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
            yield return null;
        }
        IEnumerator KeyTap(Key key){UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;}
        IEnumerator PadTap(Vector2 dpad){UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(dpad.y>0?GamepadButton.DpadUp:GamepadButton.DpadDown));yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;yield return null;}
        void Shot(Camera camera,string name)
        {
            // The normal pixel presenter is an overlay of the world buffer. Omit
            // that second copy while rendering this off-screen camera evidence.
            var presentation=camera.GetComponent<Edrath.ArtTests.IntegerPixelPresentation>();
            var presenter=presentation!=null?presentation.PresentationCanvas:null;bool presented=presenter!=null&&presenter.gameObject.activeSelf;if(presented)presenter.gameObject.SetActive(false);
            var overlays=Object.FindObjectsByType<Canvas>().Where(c=>c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();foreach(var canvas in overlays){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.1f;}Canvas.ForceUpdateCanvases();
            var before=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(1280,720,24);Texture2D texture=null;
            try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(root,name+".png"),texture.EncodeToPNG());}
            finally{camera.targetTexture=before;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);if(texture!=null)Object.Destroy(texture);foreach(var canvas in overlays)if(canvas!=null){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}if(presented)presenter.gameObject.SetActive(true);}
        }
        [UnityTest,Timeout(240000)] public IEnumerator MenuFocusFollowsKeyboardDpadAndMouse()
        {
            Assert.AreEqual(1,Object.FindObjectsByType<EventSystem>().Length);
            var menu=Object.FindAnyObjectByType<MainMenuPresentation>();var buttons=menu.MenuRect.GetComponentsInChildren<Button>().OrderByDescending(b=>b.transform.position.y).ToArray();Assert.AreEqual(4,buttons.Length);
            var enabled=buttons.Where(b=>b.IsInteractable()).ToArray();EventSystem.current.SetSelectedGameObject(enabled[0].gameObject);
            for(int i=1;i<=enabled.Length;i++)
            {
                yield return KeyTap(Key.DownArrow);var expected=enabled[i%enabled.Length];Assert.AreEqual(expected.gameObject,EventSystem.current.currentSelectedGameObject,"Keyboard navigation follows visible order and skips unavailable Continue");
                yield return new WaitForSecondsRealtime(.18f);Assert.True(expected.GetComponent<EdrathButtonFeedback>().HasFocus);Assert.Greater(expected.GetComponentInChildren<EdrathFrame>().Emphasis,.9f);
                foreach(var other in enabled.Where(b=>b!=expected))Assert.False(other.GetComponent<EdrathButtonFeedback>().HasFocus);
            }
            yield return PadTap(Vector2.down);Assert.AreEqual(enabled[1].gameObject,EventSystem.current.currentSelectedGameObject,"Dpad selection");
            var options=buttons.Single(b=>b.name=="OpenPresentationSettings");Vector2 point=RectTransformUtility.WorldToScreenPoint(null,options.transform.position);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point,delta=new Vector2(100,80)});yield return null;yield return null;
            Assert.AreEqual(options.gameObject,EventSystem.current.currentSelectedGameObject,"Real mouse hover claims focus");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;
            yield return KeyTap(Key.UpArrow);yield return new WaitForSecondsRealtime(.2f);Assert.AreNotEqual(options.gameObject,EventSystem.current.currentSelectedGameObject,"Stationary cursor cannot steal navigation focus");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point+Vector2.right,delta=Vector2.right});yield return null;yield return null;Assert.AreEqual(options.gameObject,EventSystem.current.currentSelectedGameObject,"Moving within the same hovered button restores mouse focus");
            yield return KeyTap(Key.UpArrow);yield return new WaitForSecondsRealtime(.2f);
            Shot(Camera.main??Object.FindObjectsByType<Camera>().First(c=>c.isActiveAndEnabled),"Menu-KeyboardFocus");
            File.WriteAllText(root+"/Menu.json","{\"success\":true,\"eventSystems\":1,\"keyboardCycle\":true,\"dpad\":true,\"realPointer\":true,\"stationaryPointerDoesNotStealFocus\":true}");
        }
        [UnityTest,Timeout(240000)] public IEnumerator PrologueStickCameraPromptsAndGuidanceUseRealInput()
        {
            sceneFixture=(scene,mode)=>{if(scene.path!="Assets/Scenes/Prologue_ForbiddenRuins.unity")return;var b=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PrologueExplorationBinding>()).Single();typeof(PrologueExplorationBinding).GetField("orbitProfile",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)?.SetValue(b,null);};SceneManager.sceneLoaded+=sceneFixture;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Prologue_ForbiddenRuins.unity",new LoadSceneParameters(LoadSceneMode.Single));
            PrologueExplorationBinding binding=null;yield return Wait(()=>{binding=Object.FindAnyObjectByType<PrologueExplorationBinding>();return binding!=null&&binding.Ready&&binding.OrbitControl!=null;},"Connected orbit in actual ruins");
            var orbit=binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();yield return Wait(()=>orbit.WorldControlReady,"World control");
            float yaw=binding.CameraRig.RenderedYaw,pitch=binding.CameraRig.RenderedPitch;Vector3 position=binding.Player.transform.position;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=new Vector2(.8f,.45f)});
            yield return new WaitForSecondsRealtime(.8f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw,binding.CameraRig.RenderedYaw)),15,"Right stick turns actual Cinemachine output");Assert.Greater(Mathf.Abs(pitch-binding.CameraRig.RenderedPitch),3,"Vertical camera look");Assert.Less(Vector3.Distance(position,binding.Player.transform.position),.25f,"Look does not move actor");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;yield return null;
            binding.Player.InputSuspended=true;binding.Input.SetGameplayBlocked(true);for(int i=0;i<4;i++)yield return null;Assert.True(binding.Player.InputSuspended,"Orbit never clears external cinematic suspension");binding.Player.InputSuspended=false;binding.Input.SetGameplayBlocked(false);
            var director=binding.GetComponent<PrologueInteractionDirector>();var mechanism=director.Targets.Single(t=>t.Kind==PrologueInteractionKind.Mechanism);
            Assert.True(Physics.Raycast(mechanism.Approach.position+Vector3.up*4,Vector3.down,out var ground,15,binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore));
            Vector3 toward=Vector3.ProjectOnPlane(mechanism.Anchor.position-ground.point,Vector3.up).normalized;binding.Player.Teleport(ground.point+Vector3.up*.05f,Quaternion.LookRotation(toward));binding.CameraRig.SetOrbitAngles(Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg,17);Physics.SyncTransforms();
            for(int i=0;i<6;i++)yield return null;director.Rescan();Assert.AreEqual(mechanism,director.Selected);
            var prompt=binding.GetComponent<ProloguePromptView>();yield return Wait(()=>prompt.InteractionMarker!=null&&prompt.InteractionMarker.Visible,"Object-anchored interact marker");
            var marker=prompt.InteractionMarker.GetComponentInChildren<WorldMarkerGraphic>();Canvas.ForceUpdateCanvases();Assert.NotNull(marker.canvasRenderer);var mesh=marker.canvasRenderer.GetMesh();Assert.NotNull(mesh);Assert.Greater(mesh.vertexCount,3,"Interaction circle really draws geometry");
            Assert.IsNotEmpty(prompt.PromptText);Shot(binding.View,"Ruins-GamepadPrompt");
            orbit.PauseWorld();yield return null;Assert.False(prompt.InteractionMarker.Visible,"No interaction markers on pause screen");orbit.ResumeWorld();yield return Wait(()=>orbit.WorldControlReady,"Resume after pause");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return Wait(()=>director.MechanismActivated,"South button activates selected mechanism");Assert.AreEqual(1,director.Interactions);for(int i=0;i<4;i++)yield return null;Assert.True(prompt.ObjectiveMarker.Visible);StringAssert.Contains("cámara interior",prompt.ObjectiveMarker.Caption);Shot(binding.View,"Ruins-NextObjective");
            File.WriteAllText(root+"/Prologue.json","{\"success\":true,\"cameraYawDelta\":"+Mathf.Abs(Mathf.DeltaAngle(yaw,binding.CameraRig.RenderedYaw)).ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"mechanismInteractions\":1,\"objectiveAdvanced\":true,\"externalSuspensionPreserved\":true}");
        }
        [UnityTest,Timeout(360000)] public IEnumerator CampaignGuideAndSettlementReplaceLegacyTrialStations()
        {
            sceneFixture=(scene,mode)=>
            {
                if(scene.path!=PhaseSevenScenes.Reference)return;var h=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<InventoryDemoHost>()).Single();legacyScenario=Object.Instantiate(h.Scenario);
                legacyScenario.Sources=legacyScenario.Sources.Concat(new[]{new InventoryScenario.Source{Id="veldrath-ref:workbench",Label="Mesa histórica de la prueba",Kind=ResourceSourceKind.Workbench,Position=Vector3.zero}}).ToArray();h.Scenario=legacyScenario;
            };SceneManager.sceneLoaded+=sceneFixture;
            Assert.True(Bootstrap.Instance.BeginCampaign());VeldrathWorldDirector world=null;VeldrathQuestWorld quests=null;
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();return world!=null&&world.Ready&&quests!=null&&quests.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative campaign ready",240);
            world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var host=world.Host;var orbit=host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();yield return Wait(()=>orbit.WorldControlReady,"Campaign controls");
            Assert.False(host.Sources.Any(s=>s.PersistentId=="veldrath-ref:workbench"||s.PersistentId=="campaign:merchant:entry"||s.PersistentId=="campaign:blacksmith:entry"));
            foreach(var kind in new[]{ResourceSourceKind.Workbench,ResourceSourceKind.Merchant,ResourceSourceKind.Blacksmith})Assert.True(host.Sources.Any(s=>s.Kind==kind),"Working settlement service remains: "+kind);
            Assert.True(quests.TryGetTrackedDestination(out var destination,out var label));Assert.IsNotEmpty(label);yield return null;Assert.True(quests.ObjectiveGuide.Visible);Shot(host.Arena.Binding.CameraRig.Output,"Campaign-TrackedObjective");
            var alda=quests.Catalogue.nodes.Single(n=>n.id=="r.alda");var at=quests.NodePositions[alda.id];Vector3 stand=at+Vector3.back*1.5f;
            host.Arena.Player.Teleport(stand+Vector3.up*.04f,Quaternion.identity);host.Arena.Binding.CameraRig.SetOrbitAngles(0,17);Physics.SyncTransforms();for(int i=0;i<8;i++)yield return null;
            Assert.True(quests.TryGetPromptAnchor(out var anchor));Assert.Greater(Vector3.Distance(anchor,host.Actor.transform.position),.5f);Assert.True(world.InteractionMarker.Visible);Shot(host.Arena.Binding.CameraRig.Output,"Campaign-InteractAlda");
            Assert.True(world.Interact(),"Same interaction path opens quest conversation");yield return null;Assert.True(quests.QuestContextOpen);Assert.True(quests.Session.VeldrathFact("r.brief"));host.Panel.Close();yield return null;
            Assert.True(quests.TryGetTrackedDestination(out var next,out var nextLabel));Assert.Greater(Vector3.Distance(destination,next),1,"Guide advances with real mission fact");
            File.WriteAllText(root+"/Campaign.json","{\"success\":true,\"legacyStationsRemoved\":3,\"settlementServicesPreserved\":true,\"guideAdvancedFromConversation\":true}");
        }
    }
}
#endif
