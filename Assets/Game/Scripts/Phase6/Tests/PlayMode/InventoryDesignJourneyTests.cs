#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Inventory;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Phase6.Tests
{
    public sealed class InventoryDesignJourneyTests
    {
        InventoryDemoHost host;Keyboard keyboard;Gamepad pad;Mouse mouse;GameplayInputReader reader;InputSettings before,settings;string sourceJson;
        IEnumerator Wait(Func<bool> condition,string stage="ready",float seconds=25){float until=Time.realtimeSinceStartup+seconds;while(!condition()){Assert.Less(Time.realtimeSinceStartup,until,"Stage "+stage+"; host="+(host!=null&&host.Ready)+"; scale="+Time.timeScale+"; orbit="+(host!=null&&host.Arena!=null&&host.Arena.Binding.OrbitControl!=null?"enabled="+host.Arena.Binding.OrbitControl.enabled+", focus="+host.Arena.Binding.OrbitControl.HasApplicationFocus+", paused="+host.Arena.Binding.OrbitControl.IsPaused+", ready="+host.Arena.Binding.OrbitControl.WorldControlReady:"none"));yield return null;}Debug.Log("[INVENTORY-TEST-READY] "+stage);}
        [UnitySetUp]public IEnumerator Setup()
        {
            Time.timeScale=1;InventoryDemoHost.PersistenceRootOverride=Path.GetFullPath("Docs/Phase6/Evidence/DesignSaves/"+Guid.NewGuid().ToString("N"));var previous=SceneManager.GetActiveScene().handle;
            before=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(before);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=settings;
            EditorSceneManager.LoadSceneInPlayMode(PhaseSixScenes.Demo,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>{host=Object.FindAnyObjectByType<InventoryDemoHost>();return host!=null&&host.gameObject.scene.handle!=previous&&host.Ready;},"scene",60);host.Arena.Binding.OrbitControl.enabled=false;
            keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();pad=UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();var source=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");sourceJson=source.ToJson();reader=Object.FindAnyObjectByType<GameplayInputReader>();reader.Initialize(source,host.Actor.transform,host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard,pad});host.Arena.Player.BindInput(reader,host.Arena.Binding.CameraRig.Output.transform);host.Arena.Player.GetComponent<CharacterActions>().ResetActions();yield return null;yield return null;
        }
        IEnumerator Key(UnityEngine.InputSystem.Key key,bool down){UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,down?new KeyboardState(key):new KeyboardState());yield return null;yield return null;}
        IEnumerator Near(ResourceSourceKind kind){var source=host.Sources.Find(s=>s.Kind==kind);host.Arena.Player.Teleport(source.transform.position+Vector3.back*.95f,Quaternion.identity);yield return new WaitForSeconds(.15f);}
        UnityEngine.UI.Button Button(string name){if(host.Stations.ActiveKind.HasValue){name=name=="BuySelected"?"BuyProduct":name=="CraftSelected"?"CraftRecipe":name=="CloseInventory"?"CloseStation":name;return Array.Find(host.Stations.GetComponentsInChildren<UnityEngine.UI.Button>(),b=>b.name==name);}return Array.Find(host.Panel.GetComponentsInChildren<UnityEngine.UI.Button>(true),b=>b.name==name);}
        IEnumerator MouseClick(UnityEngine.UI.Button button)
        {
            Canvas.ForceUpdateCanvases();var point=RectTransformUtility.WorldToScreenPoint(null,button.transform.position);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
        }
        [UnityTest]public IEnumerator FreeLookShopReleasesPointerAndRealMouseSelectsBuysAndClosesWithoutAttacking()
        {
            mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();reader.Initialize(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),host.Actor.transform,host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard,pad,mouse});host.Arena.Player.BindInput(reader,host.Arena.Binding.CameraRig.Output.transform);
            var orbit=host.Arena.Binding.OrbitControl;orbit.enabled=true;orbit.ApplyApplicationFocus(true);orbit.UseFreeMode(true);yield return Wait(()=>orbit.WorldControlReady,"world control",10);yield return Near(ResourceSourceKind.Merchant);int attacks=host.Arena.PlayerCombat.Activations;
            yield return Key(UnityEngine.InputSystem.Key.E,true);yield return Key(UnityEngine.InputSystem.Key.E,false);
            Assert.That(host.Panel.IsOpen,Is.True);Assert.That(Cursor.lockState,Is.EqualTo(CursorLockMode.None));Assert.That(Cursor.visible,Is.True,"Shop must release the mouse while the existing world control is active");Assert.That(reader.GameplayBlocked,Is.True);
            float yaw=orbit.Rig.RenderedYaw,pitch=orbit.Rig.RenderedPitch;
            var life=Array.Find(host.Stations.GetComponentsInChildren<UnityEngine.UI.Button>(),b=>b.name=="Product_potion.health");Assert.That(life,Is.Not.Null);
            yield return MouseClick(life);Assert.That(host.Stations.Selected,Is.EqualTo("potion.health"),"Pointer must traverse the live EventSystem, not invoke onClick directly");int quantity=host.Actor.Session.Count("potion.health"),coins=host.Actor.Session.Count("material.coins");
            yield return MouseClick(Button("BuySelected"));Assert.That(host.Actor.Session.Count("potion.health"),Is.EqualTo(quantity+1));Assert.That(host.Actor.Session.Count("material.coins"),Is.EqualTo(coins-25));Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw,orbit.Rig.RenderedYaw)),Is.LessThan(.1f));Assert.That(Mathf.Abs(pitch-orbit.Rig.RenderedPitch),Is.LessThan(.1f));
            yield return MouseClick(Button("CloseInventory"));Assert.That(host.Panel.IsOpen,Is.False);Assert.That(orbit.enabled,Is.True);yield return Wait(()=>orbit.WorldControlReady);Assert.That(host.Arena.PlayerCombat.Activations,Is.EqualTo(attacks),"Closing click must not become a world attack");Assert.That(Time.timeScale,Is.EqualTo(1));
            Assert.That(orbit.Rig.IsFreeOrbit,Is.True);orbit.PauseWorld();yield return null;yield return null;Assert.That(UnityEngine.EventSystems.EventSystem.current.sendNavigationEvents,Is.True,"Inventory must not damage pause-menu navigation");Assert.That(Cursor.visible,Is.True);orbit.ResumeWorld();yield return Wait(()=>orbit.WorldControlReady);
            yield return Key(UnityEngine.InputSystem.Key.I,true);yield return Key(UnityEngine.InputSystem.Key.I,false);Assert.That(host.Panel.IsOpen,Is.True);yield return Key(UnityEngine.InputSystem.Key.Escape,true);yield return Key(UnityEngine.InputSystem.Key.Escape,false);Assert.That(host.Panel.IsOpen,Is.False);yield return Wait(()=>orbit.WorldControlReady);Assert.That(orbit.IsPaused,Is.False);Assert.That(Time.timeScale,Is.EqualTo(1));
        }
        [UnityTest]public IEnumerator IOpensOnceWhileHeldAndClosesThroughSameBlockedReader()
        {
            Assert.That(reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName).FindAction("Inventory"),Is.Not.Null);yield return Key(UnityEngine.InputSystem.Key.I,true);Assert.That(host.Panel.IsOpen,Is.True);Assert.That(host.Arena.Player.InputSuspended,Is.True);Assert.That(reader.GameplayBlocked,Is.True);yield return new WaitForSeconds(.15f);Assert.That(host.Panel.IsOpen,Is.True);
            yield return Key(UnityEngine.InputSystem.Key.I,false);yield return Key(UnityEngine.InputSystem.Key.I,true);Assert.That(host.Panel.IsOpen,Is.False);Assert.That(reader.GameplayBlocked,Is.False);Assert.That(host.Arena.Player.GetComponent<CharacterActions>().Busy,Is.False);Assert.That(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions").ToJson(),Is.EqualTo(sourceJson));
        }
        [UnityTest]public IEnumerator EOpensChestExactlyOnceAndSavedClaimDrivesItsLid()
        {
            yield return Near(ResourceSourceKind.Chest);var chest=host.Sources.Find(s=>s.Kind==ResourceSourceKind.Chest);var view=chest.GetComponent<InventoryPropView>();int money=host.Actor.Session.Count("material.coins");
            yield return Key(UnityEngine.InputSystem.Key.E,true);Assert.That(host.Panel.IsOpen,Is.True);Assert.That(host.Actor.Session.Count("material.coins"),Is.EqualTo(money));yield return Wait(()=>!view.IsOpening,"lid open",5);
            Assert.That(Quaternion.Angle(view.Lid.localRotation,Quaternion.Euler(view.LidOpenEuler)),Is.LessThan(.01f));Assert.That(host.Actor.Session.Transfer(chest.PersistentId,"material.coins",80,false),Is.True);Assert.That(host.Actor.Session.Transfer(chest.PersistentId,"material.coins",1,false),Is.False);
            Assert.That(host.SaveTrial()&&host.LoadTrial(),Is.True);yield return Key(UnityEngine.InputSystem.Key.E,false);yield return Key(UnityEngine.InputSystem.Key.E,true);Assert.That(host.Actor.Session.Count("material.coins"),Is.EqualTo(money+80));Assert.That(host.Actor.Session.Stored(chest.PersistentId).Length,Is.EqualTo(1));
        }
        [UnityTest]public IEnumerator ChestPausesMidOpeningAndLoadRestoresClosedFactWithoutDuplicateLoot()
        {
            yield return Near(ResourceSourceKind.Chest);var chest=host.Sources.Find(s=>s.Kind==ResourceSourceKind.Chest);var view=chest.GetComponent<InventoryPropView>();Assert.That(host.SaveTrial(),Is.True);int money=host.Actor.Session.Count("material.coins");
            Assert.That(host.Stations.Open(chest),Is.True);var rotation=view.Lid.localRotation;Time.timeScale=0;yield return new WaitForSecondsRealtime(.18f);Assert.That(view.Lid.localRotation,Is.EqualTo(rotation));Time.timeScale=1;
            Assert.That(host.LoadTrial(),Is.True);Assert.That(view.IsOpening,Is.False);Assert.That(Quaternion.Angle(view.Lid.localRotation,Quaternion.Euler(view.LidClosedEuler)),Is.LessThan(.01f));Assert.That(host.Actor.Session.Count("material.coins"),Is.EqualTo(money));
            Assert.That(host.Stations.Open(chest),Is.True);yield return Wait(()=>!view.IsOpening,"reopen stored chest",5);Assert.That(host.Actor.Session.Count("material.coins"),Is.EqualTo(money));
        }
        [UnityTest]public IEnumerator StationInteractionShowsOnlyItsActionsAndLargeDistinctIcons()
        {
            yield return Near(ResourceSourceKind.Merchant);yield return Key(UnityEngine.InputSystem.Key.E,true);Assert.That(host.Panel.Mode,Is.EqualTo("Comerciante"));Assert.That(Button("BuySelected").gameObject.activeInHierarchy,Is.True);Assert.That(Button("CraftSelected"),Is.Null);yield return Key(UnityEngine.InputSystem.Key.E,false);yield return Key(UnityEngine.InputSystem.Key.I,true);yield return Key(UnityEngine.InputSystem.Key.I,false);
            yield return Near(ResourceSourceKind.Workbench);yield return Key(UnityEngine.InputSystem.Key.E,true);Assert.That(host.Panel.Mode,Is.EqualTo("Fabricación"));Assert.That(Button("CraftSelected").gameObject.activeInHierarchy,Is.True);Assert.That(Button("BuySelected"),Is.Null);var images=host.Stations.GetComponentsInChildren<UnityEngine.UI.Image>();Assert.That(Array.Exists(images,i=>i.sprite!=null&&i.sprite.texture.width==64),Is.True);
        }
        [UnityTest]public IEnumerator InteractionRefusesWallsPauseAndRange()
        {
            host.Arena.Player.Teleport(new Vector3(-8,0,-10),Quaternion.identity);yield return Key(UnityEngine.InputSystem.Key.E,true);Assert.That(host.Actor.Session.Count("relic.ancient"),Is.Zero);yield return Key(UnityEngine.InputSystem.Key.E,false);yield return Near(ResourceSourceKind.Chest);
            var chest=host.Sources.Find(s=>s.Kind==ResourceSourceKind.Chest);var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=(chest.transform.position+host.Actor.transform.position)*.5f+Vector3.up;wall.transform.localScale=new Vector3(1,2,.1f);Physics.SyncTransforms();yield return Key(UnityEngine.InputSystem.Key.E,true);Assert.That(host.Actor.Session.Count("relic.ancient"),Is.Zero);wall.transform.position=host.Actor.transform.position+Vector3.up;Physics.SyncTransforms();Assert.That(chest.InReach(host.Actor),Is.False,"Origin inside a solid must not bypass occlusion");Object.Destroy(wall);yield return Key(UnityEngine.InputSystem.Key.E,false);Time.timeScale=0;yield return Key(UnityEngine.InputSystem.Key.E,true);Assert.That(host.Actor.Session.Count("relic.ancient"),Is.Zero);yield return Key(UnityEngine.InputSystem.Key.E,false);yield return Key(UnityEngine.InputSystem.Key.I,true);Assert.That(host.Panel.IsOpen,Is.False);
        }
        [UnityTest]public IEnumerator GamepadViewAndSouthReachSameInventoryAndSelectedStation()
        {
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.Select));yield return null;yield return null;Assert.That(host.Panel.IsOpen,Is.True);UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.Select));yield return null;yield return null;Assert.That(host.Panel.IsOpen,Is.False);UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());yield return Near(ResourceSourceKind.Blacksmith);UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));yield return null;yield return null;Assert.That(host.Panel.Mode,Is.EqualTo("Herrero"));
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(host!=null)host.Panel.Close();if(keyboard!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);if(pad!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);if(mouse!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);if(before!=null)UnityEngine.InputSystem.InputSystem.settings=before;if(settings!=null)Object.Destroy(settings);InventoryDemoHost.PersistenceRootOverride=null;yield return null;}
    }
}
#endif
