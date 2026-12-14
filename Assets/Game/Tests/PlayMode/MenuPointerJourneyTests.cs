using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.SceneFlow;
using Edrath.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using Input=UnityEngine.InputSystem.InputSystem;

namespace Edrath.Tests
{
    public sealed class MenuPointerJourneyTests
    {
        Mouse mouse;Keyboard keyboard;string oldRoot,folder;InputActionAsset actions;InputFocusTestScope inputScope;
        UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputDevice>? oldDevices;
        static string Doc=>(Environment.GetEnvironmentVariable("EDRATH_UI_EVIDENCE_ROOT")??"Docs/UI/MenuPointer_20261203_01").TrimEnd('/','\\');
        IEnumerator Wait(Func<bool> ready,string reason)
        {float end=Time.realtimeSinceStartup+90;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),reason);yield return null;}}
        IEnumerator Frames(){yield return null;yield return null;yield return null;}
        Vector2 Center(Button b)
        {
            Canvas.ForceUpdateCanvases();var label=b.transform.Find("IdentityLabel");var rect=label!=null?(RectTransform)label:(RectTransform)b.transform;
            var corners=new Vector3[4];rect.GetWorldCorners(corners);return RectTransformUtility.WorldToScreenPoint(null,(corners[0]+corners[2])*.5f);
        }
        IEnumerator Move(Button b)
        {var pos=Center(b);Input.QueueStateEvent(mouse,new MouseState{position=pos,delta=pos-mouse.position.ReadValue()});yield return Frames();}
        IEnumerator Click(Button b)
        {
            var pos=Center(b);Input.QueueStateEvent(mouse,new MouseState{position=pos});yield return Frames();
            Input.QueueStateEvent(mouse,new MouseState{position=pos}.WithButton(MouseButton.Left));yield return Frames();
            Input.QueueStateEvent(mouse,new MouseState{position=pos});yield return Frames();
        }
        IEnumerator Snapshot(string name)
        {
            yield return Frames();var image=UIOffscreenCapture.Render(Screen.width,Screen.height);
            File.WriteAllBytes(folder+"/"+name+".png",image.EncodeToPNG());Object.Destroy(image);
        }
        [UnityTest,Timeout(180000)]public IEnumerator MouseHoverClickAndArrowsShareOneSelection()
        {
            inputScope=new InputFocusTestScope();oldRoot=Bootstrap.TestPersistenceRoot;folder=Doc+"/Pointer/"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Object.FindAnyObjectByType<MainMenuPresentation>()?.ArrivalComplete==true&&!Bootstrap.Instance.Scenes.IsLoading,"Boot menu ready");
            mouse=Input.AddDevice<Mouse>();keyboard=Input.AddDevice<Keyboard>();
            var module=EventSystem.current.GetComponent<InputSystemUIInputModule>();Assert.That(module.enabled,Is.True);
            actions=module.actionsAsset;oldDevices=actions.devices;actions.devices=new InputDevice[]{mouse,keyboard};
            Input.QueueStateEvent(mouse,new MouseState{position=Vector2.zero});yield return Frames();
            var menu=Object.FindAnyObjectByType<MainMenuView>();var p=Object.FindAnyObjectByType<MainMenuPresentation>();
            var options=p.GetComponentsInChildren<Button>().Single(b=>b.name=="OpenPresentationSettings");
            Assert.That(menu.ContinueButton.interactable,Is.False,"Empty isolated save");
            yield return Move(options);yield return Snapshot("Hover-Options");
            Assert.That(module.point.action.ReadValue<Vector2>(),Is.EqualTo(Center(options)),"Queued pointer reached the real UI action");
            var hit=module.GetLastRaycastResult(mouse.deviceId).gameObject;
            Assert.That(hit,Is.Not.Null,"Input module performed the pointer raycast");
            Assert.That(hit.GetComponentInParent<Button>(),Is.EqualTo(options),"Pointer hit the actual Options button");
            Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(options.gameObject),"Real mouse hover over the text transfers focus");
            yield return Wait(()=>options.GetComponentInChildren<EdrathFrame>().Emphasis>.95f,"Hover feedback visible");
            Assert.That(menu.BeginButton.GetComponentInChildren<EdrathFrame>().Emphasis,Is.LessThan(.1f),"Only the pointed option remains emphasized");
            Assert.That(p.transform.Find("IdentityComposition/Footer/InputHint").GetComponent<TMPro.TextMeshProUGUI>().text,Does.Contain("MOUSE"));
            yield return Move(menu.ContinueButton);
            Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(options.gameObject),"Disabled Continue cannot steal focus");
            var quit=p.GetComponentsInChildren<Button>().Single(b=>b!=menu.BeginButton&&b!=menu.ContinueButton&&b!=options);
            yield return Move(quit);Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(quit.gameObject),"Exit is reachable by mouse without invoking Quit in the test");
            yield return Click(options);yield return Wait(()=>p.PreferencesOpen,"Actual mouse click opens Options");
            var settings=Object.FindAnyObjectByType<EdrathOptionsView>();yield return Wait(()=>settings.GetComponent<MenuScreenReveal>()==null||settings.GetComponent<MenuScreenReveal>().Complete,"Options reveal");
            yield return Click(settings.GetComponentsInChildren<Button>().Single(b=>b.name=="ClosePreferences"));yield return Wait(()=>!p.PreferencesOpen,"Mouse closes Options");
            yield return Move(menu.BeginButton);yield return Wait(()=>EventSystem.current.currentSelectedGameObject==menu.BeginButton.gameObject,"Mouse returns focus to New Game");
            Input.QueueStateEvent(keyboard,new KeyboardState(Key.DownArrow));yield return Frames();
            Input.QueueStateEvent(keyboard,new KeyboardState());yield return Frames();
            Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(options.gameObject),"Down arrow works and skips disabled Continue");
            Assert.That(p.transform.Find("IdentityComposition/Footer/InputHint").GetComponent<TMPro.TextMeshProUGUI>().text,Does.Contain("INTRO"));
            yield return Wait(()=>menu.BeginButton.GetComponentInChildren<EdrathFrame>().Emphasis<.1f,"Keyboard focus replaces stationary hover");
            Input.QueueStateEvent(keyboard,new KeyboardState(Key.UpArrow));yield return Frames();
            Input.QueueStateEvent(keyboard,new KeyboardState());yield return Frames();
            Assert.That(EventSystem.current.currentSelectedGameObject,Is.EqualTo(menu.BeginButton.gameObject));
            yield return Move(options);yield return Move(menu.BeginButton);yield return Click(menu.BeginButton);
            yield return Wait(()=>Object.FindAnyObjectByType<CharacterCreatorView>()!=null,"Mouse opens creator");
            var creator=Object.FindAnyObjectByType<CharacterCreatorView>();yield return Click(creator.GetComponentsInChildren<Button>().Single(b=>b.name=="Cancel"));
            yield return Wait(()=>Object.FindAnyObjectByType<CharacterCreatorView>()==null,"Mouse cancels creator");
            yield return Snapshot("Returned-To-Menu");
            Assert.That(Bootstrap.Instance.CampaignSaves.Load().Success,Is.False,"Navigation does not create a save");
            File.WriteAllText(folder+"/Result.json","{\"realInputSystemEvents\":true,\"directButtonInvocation\":false,\"hover\":true,\"click\":true,\"arrows\":true,\"saveUnchanged\":true}");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            if(actions!=null)actions.devices=oldDevices;
            if(mouse!=null)Input.RemoveDevice(mouse);if(keyboard!=null)Input.RemoveDevice(keyboard);
            foreach(var options in Object.FindObjectsByType<EdrathOptionsView>())options.Close();
            foreach(var creator in Object.FindObjectsByType<CharacterCreatorView>())Object.Destroy(creator.gameObject);
            Bootstrap.TestPersistenceRoot=oldRoot;inputScope?.Dispose();yield return null;
        }
    }
}
