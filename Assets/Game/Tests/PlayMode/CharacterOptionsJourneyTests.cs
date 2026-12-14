using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using Input=UnityEngine.InputSystem.InputSystem;

namespace Edrath.Tests
{
    public sealed class CharacterOptionsJourneyTests
    {
        static string doc => (Environment.GetEnvironmentVariable("EDRATH_UI_EVIDENCE_ROOT")??"Docs/UI/CinematicVeldrath_20261202_01").TrimEnd('/', '\\')+"/";
        string folder,oldRoot,oldAppearance,oldKey,oldPrefix;bool oldMotion;float oldMaster,oldScale;int oldFps,oldVsync;
        EditorWindow window;object group;Type groupType;PropertyInfo selection;int previous,first,added;
        Keyboard keyboard;Gamepad pad;Mouse ambientMouse;GameObject readerRoot;
        readonly List<string> shots=new List<string>();
        IEnumerator Wait(Func<bool> ready,string message,float seconds=90){float end=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),message);yield return null;}}
        void Initialize()
        {
            added=0;shots.Clear();keyboard=null;pad=null;ambientMouse=null;readerRoot=null;
            folder=doc+"Regression/Captures/"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            oldRoot=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;oldKey=EdrathControlPreferences.StorageKey;oldPrefix=EdrathOptionsSettings.KeyPrefix;
            oldMaster=AudioListener.volume;oldMotion=EdrathUiTheme.ReducedMotion;oldScale=Time.timeScale;oldFps=Application.targetFrameRate;oldVsync=QualitySettings.vSyncCount;
            Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
            EdrathControlPreferences.StorageKey="Edrath.Options.Test."+Guid.NewGuid();EdrathOptionsSettings.KeyPrefix=EdrathControlPreferences.StorageKey+".";EdrathOptionsSettings.Apply();
            var asm=typeof(UnityEditor.Editor).Assembly;var type=asm.GetType("UnityEditor.GameViewSizes");var catalog=type.BaseType.GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);group=type.GetProperty("currentGroup").GetValue(catalog);groupType=group.GetType();first=(int)groupType.GetMethod("GetTotalCount").Invoke(group,null);
            var viewType=asm.GetType("UnityEditor.GameView");window=EditorWindow.GetWindow(viewType);selection=viewType.GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);previous=(int)selection.GetValue(window);
        }
        IEnumerator Resize(int w,int h)
        {
            var asm=typeof(UnityEditor.Editor).Assembly;var t=asm.GetType("UnityEditor.GameViewSize");var entry=Activator.CreateInstance(t,new object[]{Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),w,h,"Options diagnostic"});groupType.GetMethod("AddCustomSize").Invoke(group,new[]{entry});selection.SetValue(window,first+added++);window.Focus();window.Repaint();
            yield return Wait(()=>Screen.width==w&&Screen.height==h&&!ShaderUtil.anythingCompiling,"Offscreen resolution ready");yield return null;yield return null;
        }
        IEnumerator Capture(string name)
        {
            yield return Wait(()=>Object.FindObjectsByType<MenuScreenReveal>().All(r=>r.Complete),"Interface reveal complete");yield return null;var image=UIOffscreenCapture.Render(Screen.width,Screen.height);
            Assert.That(image.GetPixels32().Select(p=>(int)p.r<<16|(int)p.g<<8|p.b).Distinct().Take(101).Count(),Is.GreaterThan(100));
            string file=name+"-"+Screen.width+"x"+Screen.height+".png";File.WriteAllBytes(folder+"/"+file,image.EncodeToPNG());shots.Add(file);Object.Destroy(image);
        }
        static Button Button(string name)=>Object.FindObjectsByType<Button>().Single(b=>b.name==name);
        static void Click(Button button)
        {
            Canvas.ForceUpdateCanvases();var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);var e=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,(corners[0]+corners[2])*.5f),button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);Assert.That(hits.Count,Is.GreaterThan(0));Assert.That(hits[0].gameObject.GetComponentInParent<Button>(),Is.EqualTo(button),"The visible button must own its pointer hit");ExecuteEvents.Execute(button.gameObject,e,ExecuteEvents.pointerClickHandler);
        }
        static void Inside(RectTransform rect)
        {
            var c=new Vector3[4];rect.GetWorldCorners(c);foreach(var p in c){var q=RectTransformUtility.WorldToScreenPoint(null,p);Assert.That(q.x,Is.InRange(-1,Screen.width+1),rect.name);Assert.That(q.y,Is.InRange(-1,Screen.height+1),rect.name);}
        }
        IEnumerator Boot()
        {
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Object.FindAnyObjectByType<MainMenuPresentation>()?.Ready==true&&!Bootstrap.Instance.Scenes.IsLoading,"Normal Boot/menu ready");
        }
        [UnityTest,Timeout(300000)]public IEnumerator CreatorOptionsAndCumulativePause()
        {
            Initialize();yield return Boot();yield return Resize(1920,1080);
            var menu=Object.FindAnyObjectByType<MainMenuView>();var presentation=Object.FindAnyObjectByType<MainMenuPresentation>();
            Click(menu.BeginButton);yield return null;var creator=Object.FindAnyObjectByType<CharacterCreatorView>();Assert.That(creator,Is.Not.Null);
            creator.NameInput.text="Álvaro del Bosque";
            EdrathUiTheme.ReducedMotion=false;ambientMouse=Input.AddDevice<Mouse>();
            var stage=creator.GetComponentInChildren<EdrathAmbientStage>();Assert.That(stage,Is.Not.Null);yield return Wait(()=>stage.Cinematic.Ready,"Cinematic creator resources ready");
            Input.QueueStateEvent(ambientMouse,new MouseState{position=new Vector2(Screen.width*.9f,Screen.height*.8f)});yield return new WaitForSecondsRealtime(.25f);Assert.That(stage.Cinematic.CameraPan.sqrMagnitude,Is.GreaterThan(.000001f));yield return Capture("Creator-AmbientPointerRight");
            EdrathUiTheme.ReducedMotion=true;yield return null;yield return null;Assert.That(stage.Cinematic.CameraPan,Is.EqualTo(Vector2.zero));EdrathUiTheme.ReducedMotion=false;
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})
            {
                yield return Resize(size.x,size.y);Inside((RectTransform)creator.transform.Find("CreatorPanel"));Inside((RectTransform)creator.ConfirmButton.transform);Inside((RectTransform)creator.NameInput.transform);
                Assert.That(creator.PreviewSprite,Is.Not.Null);yield return Capture("Creator");
            }
            yield return Resize(1920,1080);
            for(int weapon=0;weapon<4;weapon++)
            {
                for(int direction=0;direction<8;direction++)for(int gait=0;gait<3;gait++)
                {
                    creator.SetPreviewDirection(direction);creator.SetPreviewMode(gait);yield return null;
                    Assert.That(creator.PreviewSprite,Is.Not.Null);var sprite=creator.transform.Find("CreatorPanel/AppearancePreview/Sprite").GetComponent<Image>();
                    float integerScale=sprite.rectTransform.rect.width*creator.GetComponent<Canvas>().scaleFactor/creator.PreviewSprite.rect.width;
                    Assert.That(integerScale,Is.EqualTo(Mathf.Round(integerScale)).Within(.001f));
                }
                creator.SetPreviewDirection(0);creator.SetPreviewMode(0);yield return null;yield return Capture("Creator-"+creator.StartingWeapon);
                Click(Button("ChooseWeapon"));
            }
            for(int mode=3;mode<7;mode++){creator.SetPreviewMode(mode);yield return null;Assert.That(creator.PreviewSprite,Is.Not.Null);}
            creator.SetPreviewMode(0);var categories=creator.transform.Find("CreatorPanel/AppearanceCategories");
            for(int i=0;i<categories.childCount;i++){Click(categories.GetChild(i).GetComponentInChildren<Button>());yield return null;yield return Capture("Creator-Category"+i);}
            var before=creator.Draft.Voice;Click(creator.transform.Find("CreatorPanel/AppearanceOptions/Voz/Next/NextChoice").GetComponent<Button>());Assert.That(creator.Draft.Voice,Is.Not.EqualTo(before));
            Click(creator.transform.Find("CreatorPanel/AppearanceOptions/Voz/Previous/PreviousChoice").GetComponent<Button>());Assert.That(creator.Draft.Voice,Is.EqualTo(before));
            Click(Button("Cancel"));yield return null;Assert.That(Object.FindAnyObjectByType<CharacterCreatorView>(),Is.Null);
            presentation.OpenPreferences();yield return null;var options=Object.FindAnyObjectByType<EdrathOptionsView>();Assert.That(presentation.PreferencesOpen,Is.True);
            bool motion=EdrathUiTheme.ReducedMotion;Click(Button("ReducedMotion"));Assert.That(EdrathUiTheme.ReducedMotion,Is.Not.EqualTo(motion));
            int fps=Application.targetFrameRate;Click(Button("FrameRate"));Assert.That(Application.targetFrameRate,Is.Not.EqualTo(fps));Assert.That(PlayerPrefs.GetInt(EdrathOptionsSettings.KeyPrefix+"FrameRate"),Is.EqualTo(Application.targetFrameRate));
            int vsync=QualitySettings.vSyncCount;Click(Button("VSync"));Assert.That(QualitySettings.vSyncCount,Is.Not.EqualTo(vsync));
            for(int section=0;section<4;section++)
            {
                options.SelectSection(section);yield return null;
                foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})
                {yield return Resize(size.x,size.y);Inside((RectTransform)Button("ClosePreferences").transform);foreach(var button in options.GetComponentsInChildren<Button>())Inside((RectTransform)button.transform);yield return Capture("Options-"+section);}
            }
            options.SelectSection(1);yield return null;Click(Button("MasterDown"));Assert.That(EdrathOptionsSettings.Master,Is.EqualTo(.9f).Within(.001));Assert.That(AudioListener.volume,Is.EqualTo(.9f).Within(.001));
            Click(Button("EffectsDown"));var effectsSlider=options.transform.Find("OptionsPanel/Settings/Effects/VolumeSlider").GetComponent<Slider>();
            var sliderCorners=new Vector3[4];((RectTransform)effectsSlider.transform).GetWorldCorners(sliderCorners);var sliderPoint=RectTransformUtility.WorldToScreenPoint(null,Vector3.Lerp(sliderCorners[0],sliderCorners[3],.35f)+(sliderCorners[1]-sliderCorners[0])*.5f);
            ExecuteEvents.Execute(effectsSlider.gameObject,new PointerEventData(EventSystem.current){position=sliderPoint,button=PointerEventData.InputButton.Left},ExecuteEvents.pointerDownHandler);
            Assert.That(EdrathOptionsSettings.Effects,Is.EqualTo(.35f).Within(.051f),"Dragging the real slider applies its gain");
            float effectsBefore=effectsSlider.value;ExecuteEvents.Execute(effectsSlider.gameObject,new AxisEventData(EventSystem.current){moveDir=MoveDirection.Right,moveVector=Vector2.right},ExecuteEvents.moveHandler);Assert.That(effectsSlider.value,Is.GreaterThan(effectsBefore),"UI navigation adjusts the slider");
            Click(Button("VoicesDown"));Click(Button("PreviewVoice"));yield return null;
            var voice=Object.FindObjectsByType<AudioSource>().Single(a=>a.name=="PrototypeVoicePreview");Assert.That(voice.clip,Is.Not.Null);Assert.That(voice.volume,Is.EqualTo(.9f).Within(.001));
            Click(Button("ClosePreferences"));yield return null;Assert.That(presentation.PreferencesOpen,Is.False);
            presentation.OpenPreferences();yield return null;options=Object.FindAnyObjectByType<EdrathOptionsView>();Assert.That(EdrathOptionsSettings.Master,Is.EqualTo(.9f).Within(.001));options.Close();yield return null;
            Click(menu.BeginButton);yield return null;creator=Object.FindAnyObjectByType<CharacterCreatorView>();creator.NameInput.text="Álvaro del Bosque";Click(creator.ConfirmButton);
            yield return Wait(()=>Bootstrap.Instance.Scenes.CurrentContentPath==PhaseSevenScenes.Reference&&!Bootstrap.Instance.Scenes.IsLoading,"Creator enters cumulative Veldrath",120);
            var binding=Object.FindAnyObjectByType<ProtagonistSceneBinding>();yield return Wait(()=>binding!=null&&binding.Player!=null,"Existing protagonist");
            var control=binding.OrbitControl;Assert.That(control,Is.Not.Null);control.ApplyApplicationFocus(true);control.PauseWorld();yield return null;
            Assert.That(Time.timeScale,Is.Zero);Click(Button("GameOptions"));yield return null;options=Object.FindAnyObjectByType<EdrathOptionsView>();Assert.That(options,Is.Not.Null);Assert.That(((GameplayInputReader)binding.Player.InputSource).GameplayBlocked,Is.True);
            options.SelectSection(3);yield return null;yield return Resize(1920,1080);yield return Capture("Options-InCampaignPause");Click(Button("ClosePreferences"));yield return null;
            Assert.That(control.IsPaused,Is.True);Assert.That(Time.timeScale,Is.Zero);Click(Button("ResumeWorld"));yield return Wait(()=>!binding.Player.InputSuspended,"Resume restores controls");Assert.That(Time.timeScale,Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<EventSystem>().Length,Is.EqualTo(1));
            File.WriteAllText(doc+"Regression/LatestJourney.json",JsonUtility.ToJson(new Evidence{folder=folder,shots=shots.ToArray(),offscreen=true,campaign=true},true));
        }
        [UnityTest,Timeout(120000)]public IEnumerator RebindingThroughUiAndRealInputEvents()
        {
            Initialize();yield return Boot();yield return Resize(1920,1080);keyboard=Input.AddDevice<Keyboard>();pad=Input.AddDevice<Gamepad>();
            readerRoot=new GameObject("Options isolated real input");var reader=readerRoot.AddComponent<GameplayInputReader>();var source=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");reader.Initialize(source,readerRoot.transform,null,new InputDevice[]{keyboard,pad});reader.EnableInventoryControls();reader.EnableAtlasControls();
            var options=EdrathOptionsView.Open();yield return null;options.SelectSection(2);yield return null;
            Input.QueueStateEvent(keyboard,new KeyboardState(Key.I,Key.M));yield return null;Assert.That(reader.ConsumeInterfacePressed(),Is.EqualTo(InputCommand.None));Assert.That(reader.ConsumeAtlasPressed(),Is.False);Input.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            // Eight movement parts occupy pages 1/2. Locate Interact by its actual caption.
            Button FindRebind()=>options.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Rebind"&&b.transform.parent.parent.GetComponentsInChildren<TextMeshProUGUI>().Any(t=>t.text=="Interactuar"));
            for(int i=0;i<5&&FindRebind()==null;i++){Click(Button("NextBindings"));yield return null;}
            Assert.That(FindRebind(),Is.Not.Null);Click(FindRebind());yield return Wait(()=>options.IsRebinding,"Capture started");yield return null;yield return null;
            Input.QueueStateEvent(keyboard,new KeyboardState(Key.F));yield return null;yield return new WaitForSecondsRealtime(.2f);Assert.That(options.IsRebinding,Is.False);Assert.That(options.Controls.FindActionMap(GameplayInputReader.MapName)["Interact"].bindings[0].effectivePath,Is.EqualTo("<Keyboard>/f"));
            Assert.That(reader.GameplayBlocked,Is.True);Assert.That(reader.ConsumePressed(),Is.EqualTo(InputCommand.None));Input.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            yield return Wait(()=>!keyboard.fKey.isPressed&&!reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName)["Interact"].IsPressed(),"Release F reaches the real action map");reader.Sample();
            options.Close();yield return null;reader.Sample();Assert.That(reader.GameplayBlocked,Is.False);Assert.That(reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName)["Interact"].bindings[0].effectivePath,Is.EqualTo("<Keyboard>/f"));
            Input.QueueStateEvent(keyboard,new KeyboardState(Key.F));yield return Wait(()=>reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName)["Interact"].IsPressed(),"New F press reaches the rebound action");reader.Sample();Assert.That(reader.ConsumeInterfacePressed()&InputCommand.Interact,Is.EqualTo(InputCommand.Interact));
            Input.QueueStateEvent(keyboard,new KeyboardState());yield return Wait(()=>!keyboard.fKey.isPressed&&!reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName)["Interact"].IsPressed(),"Rebound action returns to neutral");reader.Sample();Input.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return Wait(()=>keyboard.eKey.isPressed,"Old key delivered");reader.Sample();Assert.That(reader.ConsumeInterfacePressed()&InputCommand.Interact,Is.EqualTo(InputCommand.None));
            Input.QueueStateEvent(keyboard,new KeyboardState());yield return null;options=EdrathOptionsView.Open();options.SelectSection(3);yield return null;
            var special=options.Controls.FindActionMap(GameplayInputReader.MapName)["Special"];var rebind=options.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Rebind"&&b.transform.parent.parent.GetComponentsInChildren<TextMeshProUGUI>().Any(t=>t.text=="Especial"));Assert.That(rebind,Is.Not.Null);Click(rebind);yield return null;yield return null;
            Input.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.West));yield return null;yield return new WaitForSecondsRealtime(.2f);Assert.That(options.IsRebinding,Is.False);Assert.That(special.bindings[1].effectivePath,Is.EqualTo("<Gamepad>/buttonWest"));
            Input.QueueStateEvent(pad,new GamepadState());yield return null;options.Close();yield return null;reader.Sample();Input.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.West));yield return null;reader.Sample();Assert.That(reader.ConsumePressed()&InputCommand.Special,Is.EqualTo(InputCommand.Special));
            Input.QueueStateEvent(pad,new GamepadState());yield return null;options=EdrathOptionsView.Open();options.SelectSection(2);yield return null;
            for(int i=0;i<5&&FindRebind()==null;i++){Click(Button("NextBindings"));yield return null;}
            Click(FindRebind());yield return null;yield return null;Input.QueueStateEvent(keyboard,new KeyboardState(Key.Q));yield return null;yield return new WaitForSecondsRealtime(.2f);
            Assert.That(options.Controls.FindActionMap(GameplayInputReader.MapName)["Interact"].bindings[0].effectivePath,Is.EqualTo("<Keyboard>/f"),"Conflicting Special binding must be rejected");
            // Cancellation must not close the options panel or write a new override.
            for(int i=0;i<5&&FindRebind()==null;i++){Click(Button("NextBindings"));yield return null;}
            Input.QueueStateEvent(keyboard,new KeyboardState());yield return null;Click(FindRebind());yield return null;yield return null;Input.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));yield return null;yield return null;Assert.That(options!=null&&options.isActiveAndEnabled,Is.True);Assert.That(options.IsRebinding,Is.False);
            Input.QueueStateEvent(keyboard,new KeyboardState());yield return null;Click(Button("ResetDevice"));Assert.That(options.Controls.FindActionMap(GameplayInputReader.MapName)["Interact"].bindings[0].effectivePath,Is.EqualTo("<Keyboard>/e"));Assert.That(options.Controls.FindActionMap(GameplayInputReader.MapName)["Special"].bindings[1].effectivePath,Is.EqualTo("<Gamepad>/buttonWest"));
            options.Close();yield return null;reader.Initialize(source,readerRoot.transform,null,new InputDevice[]{keyboard,pad});Assert.That(reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName)["Special"].bindings[1].effectivePath,Is.EqualTo("<Gamepad>/buttonWest"));
            reader.EnableAtlasControls();reader.EnableAtlasControls();Assert.That(reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName)["Atlas"].bindings.Count,Is.EqualTo(2));
        }
        [Serializable]sealed class Evidence { public string folder;public string[] shots;public bool offscreen,campaign; }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            foreach(var options in Object.FindObjectsByType<EdrathOptionsView>())options.Close();if(readerRoot!=null)Object.Destroy(readerRoot);
            if(keyboard!=null)Input.RemoveDevice(keyboard);if(pad!=null)Input.RemoveDevice(pad);Time.timeScale=1;
            if(ambientMouse!=null)Input.RemoveDevice(ambientMouse);
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}
            if(window!=null){selection.SetValue(window,previous);for(int i=added-1;i>=0;i--)groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[]{first+i});}
            PlayerPrefs.DeleteKey(EdrathControlPreferences.StorageKey);foreach(string k in new[]{"Master","Effects","Music","Voices","FrameRate","VSync"})PlayerPrefs.DeleteKey(EdrathOptionsSettings.KeyPrefix+k);
            EdrathControlPreferences.StorageKey=oldKey;EdrathOptionsSettings.KeyPrefix=oldPrefix;EdrathUiTheme.ReducedMotion=oldMotion;AudioListener.volume=oldMaster;Application.targetFrameRate=oldFps;QualitySettings.vSyncCount=oldVsync;Time.timeScale=oldScale;
            Bootstrap.TestPersistenceRoot=oldRoot;AppearanceProfileStore.TestRoot=oldAppearance;
        }
    }
}
