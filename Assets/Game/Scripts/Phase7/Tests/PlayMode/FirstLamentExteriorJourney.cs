using System;
using System.IO;
using System.Linq;
using System.Collections;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class FirstLamentExteriorJourney
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        readonly Driver driver=new Driver();
        string folder,oldSave,oldAppearance;VeldrathWorldDirector world;Keyboard keyboard;InputSettings oldSettings,settings;
        IEnumerator Wait(Func<bool> predicate,string label)
        {float end=Time.realtimeSinceStartup+80;while(!predicate()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        IEnumerator Ready(string path)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.gameObject.scene.path==path&&!Bootstrap.Instance.Scenes.IsLoading;},path);
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;
            var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UseFreeMode();orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            world.Host.Arena.Player.BindInput(driver,null);yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Input released");
        }
        [UnitySetUp]public IEnumerator Setup()
        {
            folder="Docs/Phase9/FirstLamentExterior_20261129_01/Play/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);
            oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;
            Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder);AppearanceProfileStore.TestRoot=Path.GetFullPath(folder);Time.timeScale=1;driver.Move=Vector2.zero;
            CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            oldSettings=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(oldSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=settings;
            keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");
            Assert.IsTrue(Bootstrap.Instance.BeginCampaign());yield return Ready(PhaseSevenScenes.Reference);
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            Time.timeScale=1;driver.Move=Vector2.zero;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu cleanup");}
            if(keyboard!=null&&keyboard.added)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
            UnityEngine.InputSystem.InputSystem.settings=oldSettings;if(settings!=null)Object.Destroy(settings);
            Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;
        }
        IEnumerator PressE()
        {
            var actor=world.Host.Arena.Player;var reader=Object.FindAnyObjectByType<GameplayInputReader>();Assert.IsNotNull(reader);
            reader.Initialize(UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),actor.transform,world.Host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard});actor.BindInput(reader,world.Host.Arena.Binding.CameraRig.Output.transform);
            yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;
        }
        [UnityTest,Timeout(240000)]public IEnumerator FacadeKeepsMotorApproachKeyboardEntrancePauseAndPersistentReturnWorking()
        {
            var entry=Object.FindObjectsByType<FirstLamentEntrancePresentation>().Single(p=>p.Exterior);yield return Wait(()=>entry.Bound,"Exterior binding");
            yield return FirstLamentExteriorAcceptance.Run(world,folder,(ok,label)=>Assert.IsTrue(ok,label));
            var flames=entry.GetComponentsInChildren<ParticleSystem>();
            Time.timeScale=0;yield return null;float clock=flames[0].time;float end=Time.realtimeSinceStartup+.15f;while(Time.realtimeSinceStartup<end)yield return null;
            Assert.That(flames[0].time,Is.EqualTo(clock).Within(.0001f));Time.timeScale=1;
            var portal=world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>()).Single(t=>t.name=="RegionalDungeonEntrance_1");
            var old=portal.GetComponentsInChildren<Renderer>().Where(r=>r.name=="RootArchPillar").ToArray();
            entry.enabled=false;Assert.IsTrue(old.All(r=>r.enabled));Assert.IsFalse(entry.Architecture.activeSelf);Assert.That(Quaternion.Angle(portal.rotation,Quaternion.identity),Is.LessThan(.01f),"Disabling the facade restores canonical frame orientation");
            Assert.That(portal.GetComponentInChildren<TextMesh>().transform.localPosition,Is.EqualTo(new Vector3(-2.1f,1.7f,0)));
            entry.enabled=true;yield return null;Assert.IsTrue(entry.Bound&&old.All(r=>!r.enabled));Assert.That(Quaternion.Angle(portal.rotation,entry.transform.rotation),Is.LessThan(.01f));
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var start=entry.transform.TransformPoint(new Vector3(0,0,8));start=ground.At(new Vector2(start.x,start.z));
            var goal=entry.transform.TransformPoint(new Vector3(0,0,1.8f));goal=ground.At(new Vector2(goal.x,goal.z));
            var actor=world.Host.Arena.Player;actor.Teleport(start+Vector3.up*.04f,Quaternion.identity);world.Host.Arena.Binding.CameraRig.SetOrbitAngles(0,12);
            actor.BindInput(driver,null);float until=Time.realtimeSinceStartup+25;
            while(Vector3.ProjectOnPlane(actor.transform.position-goal,Vector3.up).magnitude>.2f)
            {
                Assert.Less(Time.realtimeSinceStartup,until,"Motor approach stalled at "+actor.transform.position+" goal "+goal);
                var delta=goal-actor.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;yield return null;
            }
            driver.Move=Vector2.zero;yield return null;
            Assert.That(Vector3.Distance(actor.transform.position,world.Canonical.RegionalEntrancePosition(0)),Is.LessThan(3),"E range reached through real motor movement");
            yield return PressE();yield return Ready(PhaseSevenScenes.FirstLament);
            yield return Wait(()=>Object.FindAnyObjectByType<FirstLamentEntrancePresentation>()?.Bound==true,"Interior reference entrance remains bound");
            Assert.IsFalse(Object.FindAnyObjectByType<FirstLamentEntrancePresentation>().Exterior);
            world.Host.Arena.Player.Teleport(world.Canonical.PortalPosition+Vector3.forward*1.3f,Quaternion.identity);
            yield return PressE();yield return Ready(PhaseSevenScenes.Reference);
            yield return Wait(()=>Object.FindObjectsByType<FirstLamentEntrancePresentation>().Any(p=>p.Exterior&&p.Bound),"Exterior rebinds after return");
            Assert.That(Vector3.Distance(world.Host.Arena.Player.transform.position,world.Canonical.RegionalEntranceRestPosition(0)),Is.LessThan(.2f));
            Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero,"No dungeon victories or progression fabricated");
            File.WriteAllText(folder+"/Scope.txt","Fresh campaign, actual motor last6m and isolated keyboard E both directions, scaled pause, visual fallback, three offscreen camera captures. Does not prove the entire continental route or human artistic acceptance. No actual window focus changes.");
        }
    }
}
