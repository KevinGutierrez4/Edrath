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
    public sealed class InventoryAtlasUiJourney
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
            try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;scaler.scaleFactor=Mathf.Min(width/900f,height/720f);for(int i=0;i<3;i++)yield return null;UnityEngine.Canvas.ForceUpdateCanvases();camera.Render();var active=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGB24,false);try{image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(folder+"/"+name+".png",image.EncodeToPNG());}finally{RenderTexture.active=active;Object.Destroy(image);}}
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
            yield return Click(Button(panel.transform,"Category0"));
            for(int i=0;i<4;i++){yield return Click(panel.transform.Find("InventoryPanel/Item"+i).GetComponentInChildren<UnityEngine.UI.Button>());var equip=Button(panel.transform,"UseSelected");if(equip.IsInteractable())yield return Click(equip);Assert.That(InventoryRuntimeBinding.WeaponId(world.Host.Arena.PlayerCombat.Equipped),Is.EqualTo(panel.Selected));}
            yield return Shot(panel.Canvas,"Inventory-Equipment",1280,720);yield return Shot(panel.Canvas,"Inventory-Wide",2560,1080);
            yield return Key(UnityEngine.InputSystem.Key.I);Assert.That(panel.IsOpen,Is.False);Assert.That(world.Host.Arena.Player.InputSuspended,Is.False);
            yield return Key(UnityEngine.InputSystem.Key.I);Assert.That(panel.IsOpen,Is.True);Time.timeScale=0;yield return null;yield return null;Assert.That(panel.IsOpen,Is.False);Time.timeScale=1;
        }
        InventoryWorldSource Approach(ResourceSourceKind kind)
        {var source=world.Host.Sources.First(s=>s!=null&&s.Kind==kind);world.Host.Arena.Player.Teleport(source.transform.position+Vector3.back*.9f,Quaternion.identity);Physics.SyncTransforms();return source;}
        [UnityTest,Timeout(300000)]public IEnumerator ServicesKeepQuantityShowRealTotalsAndUseExistingTransactions()
        {
            var bag=world.Host.Actor.Session;Assert.That(bag.Acquire("material.coins",1000),Is.True);var stations=world.Host.Stations;
            var source=Approach(ResourceSourceKind.Merchant);yield return null;Assert.That(stations.Open(source),Is.True);stations.Select("potion.health");yield return null;
            var q=stations.Canvas.GetComponentsInChildren<UnityEngine.UI.InputField>().Single();q.text="3";yield return null;
            int price=ItemCatalogue.Get("potion.health").Price,coins=bag.Count("material.coins"),owned=bag.Count("potion.health");
            Assert.That(stations.Canvas.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t=>t.transform.parent.name=="TradeTotal").text,Does.Contain((price*3)+" monedas"));
            yield return Shot(stations.Canvas,"Shop-Quantity");yield return Click(Button(stations.transform,"BuyProduct"));
            Assert.That(bag.Count("material.coins"),Is.EqualTo(coins-price*3));Assert.That(bag.Count("potion.health"),Is.EqualTo(owned+3));
            q=stations.Canvas.GetComponentsInChildren<UnityEngine.UI.InputField>().Single();Assert.That(q.text,Is.EqualTo("3"),"Transaction refresh retains amount");
            q.text="0";yield return null;Assert.That(Button(stations.transform,"BuyProduct").interactable,Is.False);Assert.That(Button(stations.transform,"SellProduct").interactable,Is.False);q.text="2";
            yield return Click(Button(stations.transform,"QuantityMore"));Assert.That(q.text,Is.EqualTo("3"));
            yield return Shot(stations.Canvas,"Shop-Result",1280,720);yield return Click(Button(stations.transform,"SellProduct"));Assert.That(bag.Count("potion.health"),Is.EqualTo(owned));Assert.That(bag.Count("material.coins"),Is.EqualTo(coins-price*3+Math.Max(1,price/3)*3));stations.Close();
            source=Approach(ResourceSourceKind.Chest);yield return null;Assert.That(stations.Open(source),Is.True);yield return Shot(stations.Canvas,"Chest");int carried=bag.Count("potion.health"),stored=bag.Stored(source.PersistentId).Where(x=>x.id=="potion.health").Sum(x=>x.count);yield return Click(Button(stations.transform,"Deposit_potion.health"));Assert.That(bag.Count("potion.health"),Is.EqualTo(carried-1));yield return Click(Button(stations.transform,"Withdraw_potion.health"));Assert.That(bag.Count("potion.health"),Is.EqualTo(carried));Assert.That(bag.Stored(source.PersistentId).Where(x=>x.id=="potion.health").Sum(x=>x.count),Is.EqualTo(stored));stations.Close();
            source=Approach(ResourceSourceKind.Workbench);yield return null;var recipe=CraftingCatalogue.Get("potion.health");foreach(var cost in recipe.Cost)Assert.That(bag.Acquire(cost.id,cost.count*2),Is.True);Assert.That(stations.Open(source),Is.True);stations.Select("potion.health");yield return Shot(stations.Canvas,"Crafting");owned=bag.Count("potion.health");yield return Click(Button(stations.transform,"CraftRecipe"));Assert.That(bag.Count("potion.health"),Is.EqualTo(owned+recipe.Count));stations.Close();
            source=Approach(ResourceSourceKind.Blacksmith);yield return null;Assert.That(stations.Open(source),Is.True);yield return Shot(stations.Canvas,"Blacksmith");stations.Close();Assert.That(world.Host.Panel.IsOpen,Is.False);Assert.That(world.Host.Arena.Player.InputSuspended,Is.False);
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
        [UnityTearDown]public IEnumerator Cleanup()
        {
            Time.timeScale=1;if(world!=null&&world.Host!=null)world.Host.Panel.Close();
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}
            foreach(var d in new InputDevice[]{keyboard,mouse,pad})if(d!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(d);
            if(oldInput!=null)UnityEngine.InputSystem.InputSystem.settings=oldInput;if(settings!=null)Object.Destroy(settings);Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;AudioListener.pause=false;
        }
    }
}
