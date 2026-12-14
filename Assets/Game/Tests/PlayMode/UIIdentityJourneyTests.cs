using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Edrath.Character;
using Edrath.Core;
using Edrath.Player;
using Edrath.Persistence;
using Edrath.SceneFlow;
using Edrath.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class UIIdentityJourneyTests
    {
        string folder,priorRoot,priorAppearance;bool oldMotion;float oldScale;EditorWindow window;object group;Type groupType;PropertyInfo selection;int previous,first,added;
        readonly List<string> shots=new List<string>();
        IEnumerator Wait(Func<bool> ready,string message,float seconds=60){float end=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),message);yield return null;}}
        void GameView()
        {
            var asm=typeof(UnityEditor.Editor).Assembly;var type=asm.GetType("UnityEditor.GameViewSizes");var catalog=type.BaseType.GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);group=type.GetProperty("currentGroup").GetValue(catalog);groupType=group.GetType();first=(int)groupType.GetMethod("GetTotalCount").Invoke(group,null);
            var viewType=asm.GetType("UnityEditor.GameView");window=EditorWindow.GetWindow(viewType);selection=viewType.GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);previous=(int)selection.GetValue(window);
        }
        IEnumerator Resize(int w,int h)
        {
            var asm=typeof(UnityEditor.Editor).Assembly;var t=asm.GetType("UnityEditor.GameViewSize");var mode=asm.GetType("UnityEditor.GameViewSizeType");var entry=Activator.CreateInstance(t,new object[]{Enum.Parse(mode,"FixedResolution"),w,h,"Edrath UI identity temporary"});groupType.GetMethod("AddCustomSize").Invoke(group,new[]{entry});selection.SetValue(window,first+added++);window.Focus();window.Repaint();
            yield return Wait(()=>Screen.width==w&&Screen.height==h&&!ShaderUtil.anythingCompiling,"Real GameView size/shader readiness "+w+"x"+h,90);yield return null;yield return null;
        }
        IEnumerator Capture(string state)
        {
            Texture2D t;
            if(Application.isBatchMode){yield return null;t=UIOffscreenCapture.Render(Screen.width,Screen.height);}
            else{yield return new WaitForEndOfFrame();t=ScreenCapture.CaptureScreenshotAsTexture();}
            Assert.That(t.width,Is.EqualTo(Screen.width));Assert.That(t.height,Is.EqualTo(Screen.height));
            Assert.That(t.GetPixels32().Select(p=>(int)p.r<<16|(int)p.g<<8|p.b).Distinct().Take(101).Count(),Is.GreaterThan(100),"Capture must contain actual rendered content");
            string name=state+"-"+t.width+"x"+t.height+".png";File.WriteAllBytes(folder+"/"+name,t.EncodeToPNG());Object.Destroy(t);shots.Add(name);Debug.Log("[UI-IDENTITY SHOT] "+state+" "+Screen.width+"x"+Screen.height+" offscreen="+Application.isBatchMode);
        }
        static void Click(Button button)
        {
            Canvas.ForceUpdateCanvases();var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);var position=RectTransformUtility.WorldToScreenPoint(null,(corners[0]+corners[2])*.5f);var e=new PointerEventData(EventSystem.current){position=position,button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);Assert.That(hits.Count,Is.GreaterThan(0));Assert.That(hits[0].gameObject.GetComponentInParent<Button>(),Is.EqualTo(button),"Decorative art must not intercept this click");ExecuteEvents.Execute(button.gameObject,e,ExecuteEvents.pointerClickHandler);
        }
        static void AssertInside(RectTransform rect)
        {
            var corners=new Vector3[4];rect.GetWorldCorners(corners);foreach(var p in corners){var s=RectTransformUtility.WorldToScreenPoint(null,p);Assert.That(s.x,Is.InRange(-1,Screen.width+1));Assert.That(s.y,Is.InRange(-1,Screen.height+1));}
        }
        static void AssertBlocked(Button underlying)
        {
            if(underlying==null)return;var corners=new Vector3[4];((RectTransform)underlying.transform).GetWorldCorners(corners);var e=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,(corners[0]+corners[2])*.5f)};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);Assert.That(hits.Count,Is.GreaterThan(0));Assert.That(hits[0].gameObject.GetComponentInParent<Button>(),Is.Not.EqualTo(underlying),"Modal must own the pointer above global shortcuts");
        }
        [UnityTest,Timeout(240000)]public IEnumerator MenuDepthOnly()
        {
            folder="Docs/UI/CinematicVeldrath_20261202_01/CampaignRegression/Captures/"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            oldScale=Time.timeScale;oldMotion=EdrathUiTheme.ReducedMotion;EdrathUiTheme.ReducedMotion=false;
            priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;GameView();
            new SaveStore(Path.Combine(Bootstrap.TestPersistenceRoot,"Phase1","rest-point.json")).Save(SaveData.AtRestPoint(PhaseOneScenes.PrototypeId,PhaseOneScenes.RestPointId));
            yield return EditorSceneManagerLoadBoot();
            yield return Wait(()=>Object.FindAnyObjectByType<MainMenuPresentation>()?.Ready==true&&!Bootstrap.Instance.Scenes.IsLoading,"Menu ready");
            var presentation=Object.FindAnyObjectByType<MainMenuPresentation>();var menu=Object.FindAnyObjectByType<MainMenuView>();
            Time.timeScale=0;yield return Wait(()=>presentation.ArrivalComplete,"Arrival progresses at timeScale zero",4);Time.timeScale=1;
            Assert.That(Object.FindObjectsByType<EventSystem>().Length,Is.EqualTo(1));Assert.That(menu.ContinueButton.interactable,Is.False);Assert.That(presentation.ContinueCard,Is.Null);
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})
            {
                yield return Resize(size.x,size.y);presentation.ApplyLayout(true);AssertInside(presentation.MenuRect);Assert.That(Object.FindObjectsByType<RectTransform>().Any(r=>r.name=="PreviousGames"),Is.False);yield return Capture("MainMenu");
            }
            yield return Resize(1920,1080);Click(Object.FindObjectsByType<Button>().Single(b=>b.name=="OpenPresentationSettings"));yield return null;
            Assert.That(presentation.PreferencesOpen,Is.True);AssertBlocked(menu.BeginButton);yield return Capture("Preferences");
            Time.timeScale=0;Click(Object.FindObjectsByType<Button>().Single(b=>b.name=="ReducedMotion"));yield return null;Assert.That(EdrathUiTheme.ReducedMotion,Is.True);
            yield return new WaitForSecondsRealtime(.2f);Assert.That(presentation.Cinematic.CameraPan,Is.EqualTo(Vector2.zero));
            Click(Object.FindObjectsByType<Button>().Single(b=>b.name=="ClosePreferences"));Time.timeScale=1;yield return null;
            Click(menu.BeginButton);yield return Wait(()=>Object.FindAnyObjectByType<CharacterCreatorView>()!=null,"Original New Game callback");var creator=Object.FindAnyObjectByType<CharacterCreatorView>();Assert.That(creator.LaunchCampaign,Is.True);yield return null;yield return Capture("CharacterCreator");
            // Use a supported isolated checkpoint to inspect Continue; no personal slot or world state is touched.
            var save=SaveData.AtRestPoint(PhaseSevenScenes.ReferenceId,"reference-entry");save.character=new CharacterIdentity{Name="Álvaro del Bosque"};save.referenceWorld=new ReferenceWorldState{sceneId=save.sceneId,completedEncounters=0};
            Bootstrap.Instance.CampaignSaves.Save(save);string before=File.ReadAllText(Bootstrap.Instance.CampaignSaves.FilePath);
            yield return EditorSceneManagerLoadBoot();yield return Wait(()=>Object.FindAnyObjectByType<MainMenuPresentation>()?.Ready==true&&!Bootstrap.Instance.Scenes.IsLoading,"Menu reads actual saved slot");
            presentation=Object.FindAnyObjectByType<MainMenuPresentation>();menu=Object.FindAnyObjectByType<MainMenuView>();
            Assert.That(menu.ContinueButton.interactable,Is.True);Assert.That(Bootstrap.Instance.CampaignSaves.Load().Data.character.Name,Is.EqualTo("Álvaro del Bosque"));
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})
            {
                yield return Resize(size.x,size.y);presentation.ApplyLayout(true);Assert.That(presentation.ContinueCard,Is.Null);Assert.That(Object.FindObjectsByType<RectTransform>().Any(r=>r.name=="PreviousGames"),Is.False);yield return Capture("MainMenuWithSave");
            }
            Assert.That(File.ReadAllText(Bootstrap.Instance.CampaignSaves.FilePath),Is.EqualTo(before));
            File.WriteAllText("Docs/UI/CinematicVeldrath_20261202_01/CampaignRegression/LatestJourney.json",JsonUtility.ToJson(new Evidence{folder=folder,shots=shots.ToArray(),menuResolutions=4,eventSystems=1,isolatedSave=true,realCampaign=false,creatorResolutions=1,positiveContinue=false,offscreen=Application.isBatchMode},true));
        }
        [UnityTest,Timeout(480000)]public IEnumerator MenuCreatorCampaignPauseAndFourResolutionPresentation()
        {
            folder="Docs/UI/CinematicVeldrath_20261202_01/CampaignRegression/Captures/"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldScale=Time.timeScale;oldMotion=EdrathUiTheme.ReducedMotion;EdrathUiTheme.ReducedMotion=false;priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;GameView();
            // A legacy slot must not recreate the removed public import UI.
            new SaveStore(Path.Combine(Bootstrap.TestPersistenceRoot,"Phase1","rest-point.json")).Save(SaveData.AtRestPoint(PhaseOneScenes.PrototypeId,PhaseOneScenes.RestPointId));
            yield return EditorSceneManagerLoadBoot();
            yield return Wait(()=>Object.FindAnyObjectByType<MainMenuPresentation>()?.Ready==true&&!Bootstrap.Instance.Scenes.IsLoading,"Main menu ready");
            var menu=Object.FindAnyObjectByType<MainMenuView>();var presentation=Object.FindAnyObjectByType<MainMenuPresentation>();
            Assert.That(presentation.ContinueCard,Is.Null);Time.timeScale=0;
            yield return Wait(()=>presentation.ArrivalComplete,"Unscaled staggered menu arrival",4);Assert.That(Time.timeScale,Is.EqualTo(0));Time.timeScale=1;
            Assert.That(Object.FindObjectsByType<EventSystem>().Length,Is.EqualTo(1));Assert.That(menu.ContinueButton.interactable,Is.False,"Isolated new account has no fabricated save");
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})
            {
                yield return Resize(size.x,size.y);presentation.ApplyLayout(true);yield return null;AssertInside(presentation.MenuRect);AssertInside(menu.BeginButton.GetComponent<RectTransform>());Assert.That(menu.BeginButton.GetComponentInChildren<EdrathFrame>(),Is.Not.Null);yield return Capture("MainMenu");
                Assert.That(Object.FindObjectsByType<RectTransform>().Any(r=>r.name=="PreviousGames"),Is.False);
            }
            yield return Resize(1920,1080);var preferences=Object.FindObjectsByType<Button>().Single(b=>b.name=="OpenPresentationSettings");Click(preferences);yield return null;Assert.That(presentation.PreferencesOpen,Is.True);AssertBlocked(menu.BeginButton);yield return Capture("Preferences");
            var reduced=Object.FindObjectsByType<Button>().Single(b=>b.name=="ReducedMotion");Time.timeScale=0;Click(reduced);Assert.That(EdrathUiTheme.ReducedMotion,Is.True);yield return new WaitForSecondsRealtime(.3f);var pausedPosition=presentation.BackgroundRect.anchoredPosition;yield return new WaitForSecondsRealtime(.3f);Assert.That(presentation.BackgroundRect.anchoredPosition.magnitude,Is.LessThanOrEqualTo(pausedPosition.magnitude+.01f));Click(Object.FindObjectsByType<Button>().Single(b=>b.name=="ClosePreferences"));yield return null;Assert.That(presentation.PreferencesOpen,Is.False);Time.timeScale=1;
            Click(menu.BeginButton);yield return Wait(()=>Object.FindAnyObjectByType<CharacterCreatorView>()!=null,"Existing creator callback");var creator=Object.FindAnyObjectByType<CharacterCreatorView>();Assert.That(creator.LaunchCampaign,Is.True);Assert.That(creator.PreviewSprite,Is.Not.Null);creator.NameInput.text="Álvaro del Bosque";yield return null;AssertBlocked(Object.FindObjectsByType<Button>().SingleOrDefault(b=>b.name=="OpenAtlas"));
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})
            {
                yield return Resize(size.x,size.y);AssertInside(creator.ConfirmButton.GetComponent<RectTransform>());var sprite=creator.GetComponentsInChildren<Image>().Single(i=>i.name=="Sprite");float pixels=sprite.rectTransform.rect.width*creator.GetComponent<Canvas>().scaleFactor/sprite.sprite.rect.width;Assert.That(pixels,Is.EqualTo(Mathf.Round(pixels)).Within(.01f));yield return Capture("CharacterCreator");
            }
            yield return Resize(1920,1080);
            foreach(var button in creator.GetComponentsInChildren<Button>())Assert.That(button.GetComponentInChildren<EdrathFrame>(),Is.Not.Null,"Shared visual button kit "+button.name);
            Click(creator.ConfirmButton);yield return null;if(Bootstrap.Instance.Scenes.IsLoading)yield return Capture("TravelLoading");yield return Wait(()=>Bootstrap.Instance.Scenes.CurrentContentPath==PhaseSevenScenes.Reference&&!Bootstrap.Instance.Scenes.IsLoading,"Existing cumulative campaign",120);
            yield return Wait(()=>Object.FindAnyObjectByType<ProtagonistSceneBinding>()?.Player!=null,"Actor ready",60);yield return new WaitForSecondsRealtime(1);yield return Capture("CampaignHUD");
            var binding=Object.FindAnyObjectByType<ProtagonistSceneBinding>();Assert.That(binding.Player.GetComponent<CharacterVitals>().Alive,Is.True);var control=binding.OrbitControl;control.ApplyApplicationFocus(true);control.PauseWorld();yield return null;Assert.That(Object.FindAnyObjectByType<CameraPauseView>(),Is.Not.Null);Assert.That(Time.timeScale,Is.EqualTo(0));yield return Capture("Pause");
            var resume=Object.FindObjectsByType<Button>().Single(b=>b.name=="ResumeWorld");Click(resume);yield return null;Assert.That(control.IsPaused,Is.False);Assert.That(Time.timeScale,Is.EqualTo(1));
            yield return Wait(()=>!binding.Player.InputSuspended,"Resume releases gameplay input");
            // Diagnostic placement at the existing rest point, not a claim of walking the world.
            var rest=Object.FindObjectsByType<RestPoint>().Single(p=>p.Id=="reference-entry");binding.Player.Teleport(rest.transform.position,Quaternion.identity);yield return null;yield return null;
            Assert.That(rest.TryRest(out var restError),Is.True,restError);Assert.That(Bootstrap.Instance.CampaignSaves.Load().Success,Is.True);
            control.ReturnToMenu();yield return Wait(()=>Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuPresentation>()?.Ready==true,"Return to campaign menu");yield return new WaitForSecondsRealtime(.8f);
            menu=Object.FindAnyObjectByType<MainMenuView>();presentation=Object.FindAnyObjectByType<MainMenuPresentation>();Assert.That(menu.ContinueButton.interactable,Is.True);
            Assert.That(presentation.ContinueCard,Is.Null);Assert.That(Bootstrap.Instance.CampaignSaves.Load().Data.character.Name,Is.EqualTo("Álvaro del Bosque"));
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})
            {yield return Resize(size.x,size.y);presentation.ApplyLayout(true);Assert.That(presentation.ContinueCard,Is.Null);Assert.That(Object.FindObjectsByType<RectTransform>().Any(r=>r.name=="PreviousGames"),Is.False);yield return Capture("MainMenuWithSave");}
            yield return Resize(1920,1080);Click(menu.ContinueButton);yield return Wait(()=>Bootstrap.Instance.Scenes.CurrentContentPath==PhaseSevenScenes.Reference&&!Bootstrap.Instance.Scenes.IsLoading,"Continue reads isolated actual rest save",120);
            File.WriteAllText("Docs/UI/CinematicVeldrath_20261202_01/CampaignRegression/LatestJourney.json",JsonUtility.ToJson(new Evidence{folder=folder,shots=shots.ToArray(),menuResolutions=4,eventSystems=1,isolatedSave=true,realCampaign=true,creatorResolutions=4,positiveContinue=true,offscreen=Application.isBatchMode},true));
        }
        IEnumerator EditorSceneManagerLoadBoot(){yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));}
        [Serializable]sealed class Evidence{public string folder;public string[] shots;public int menuResolutions,eventSystems,creatorResolutions;public bool isolatedSave,realCampaign,positiveContinue,offscreen;}
        [UnityTearDown]public IEnumerator Cleanup()
        {
            Time.timeScale=1;EdrathUiTheme.ReducedMotion=oldMotion;
            if(window!=null){selection.SetValue(window,previous);for(int i=added-1;i>=0;i--)groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[]{first+i});window.Repaint();}
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();float end=Time.realtimeSinceStartup+60;while(Bootstrap.Instance.Scenes.IsLoading&&Time.realtimeSinceStartup<end)yield return null;}
            Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;Time.timeScale=oldScale;
        }
    }
}
