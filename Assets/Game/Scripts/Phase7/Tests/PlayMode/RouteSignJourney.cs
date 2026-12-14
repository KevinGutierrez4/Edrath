using System;
using System.IO;
using System.Linq;
using System.Collections;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Phase6;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class RouteSignJourney
    {
        InputSettings previous,settings;string oldSave,oldAppearance;Keyboard keyboard;Gamepad pad;GameObject wall;VeldrathWorldDirector world;
        IEnumerator Wait(Func<bool> ready,string stage){float end=Time.realtimeSinceStartup+120;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end,stage);yield return null;}}
        IEnumerator Key(bool down){UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,down?new KeyboardState(UnityEngine.InputSystem.Key.E):new KeyboardState());yield return null;yield return null;}
        [UnityTest,Timeout(240000)]public IEnumerator ExistingEAndAReadPostsWithReachWallsPauseAndLifeGuards()
        {
            string folder="Docs/Phase9/RouteContinuity_20261201_01/Play/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);
            oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder);AppearanceProfileStore.TestRoot=Path.GetFullPath(folder);
            previous=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(previous);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=settings;
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");Assert.IsTrue(Bootstrap.Instance.BeginCampaign());
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Campaign");
            var owner=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();yield return Wait(()=>owner.Signs?.Bindings.Count>0&&owner.Continuity?.Root!=null,"Sign and continuity owners");
            world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var host=world.Host;var actor=host.Arena.Player;var ground=Object.FindAnyObjectByType<VeldrathGround>();
            var orbit=host.Arena.Binding.OrbitControl;orbit.UseFreeMode();orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();pad=UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();
            var reader=Object.FindAnyObjectByType<GameplayInputReader>();var input=UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");var json=input.ToJson();reader.Initialize(input,actor.transform,host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard,pad});actor.BindInput(reader,host.Arena.Binding.CameraRig.Output.transform);actor.GetComponent<CharacterActions>().ResetActions();
            yield return Wait(()=>!actor.InputSuspended,"Input released");
            var label=Object.FindAnyObjectByType<FirstLamentRoute>().Signs[0];var source=label.transform.parent.GetComponent<InventoryWorldSource>();Assert.NotNull(source);Assert.IsFalse(label.gameObject.activeSelf);
            var near=ground.At(new Vector2(source.transform.position.x,source.transform.position.z-1.1f))+Vector3.up*.04f;
            actor.Teleport(near,Quaternion.identity);yield return null;yield return null;Assert.That(host.Nearest(),Is.SameAs(source));
            int count=source.ReadCount,xp=host.Actor.Session.Experience,coins=host.Actor.Session.Count("material.coins");
            yield return Key(true);Assert.That(source.ReadCount,Is.EqualTo(count+1));Assert.That(host.LastResult,Is.EqualTo(source.ReadText));yield return new WaitForSeconds(.15f);Assert.That(source.ReadCount,Is.EqualTo(count+1),"Held E must be one press");yield return Key(false);
            var response=GameObject.Find("InventoryTrialControls/Result/Text")?.GetComponent<UnityEngine.UI.Text>();Assert.NotNull(response);Assert.IsTrue(response.isActiveAndEnabled);Assert.That(response.text,Is.EqualTo(source.ReadText),"Existing visible contextual UI must contain the read information");
            Assert.IsFalse(host.Panel.IsOpen||actor.InputSuspended);Assert.IsFalse(host.Stations.Open(source));Assert.IsFalse(source.TryCollect(host.Actor));
            host.SetWorldMessage("before gamepad");UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));yield return null;yield return null;Assert.That(source.ReadCount,Is.EqualTo(count+2));Assert.That(host.LastResult,Is.EqualTo(source.ReadText));UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;
            actor.Teleport(near+Vector3.back*6,Quaternion.identity);yield return Key(true);Assert.That(source.ReadCount,Is.EqualTo(count+2));yield return Key(false);actor.Teleport(near,Quaternion.identity);
            wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="DiagnosticInteractionWall";wall.transform.position=(near+source.transform.position)*.5f+Vector3.up*.8f;wall.transform.localScale=new Vector3(.8f,2,.3f);Physics.SyncTransforms();Assert.IsFalse(source.InReach(host.Actor));yield return Key(true);Assert.That(source.ReadCount,Is.EqualTo(count+2));yield return Key(false);Object.Destroy(wall);yield return null;
            Time.timeScale=0;yield return Key(true);Assert.That(source.ReadCount,Is.EqualTo(count+2));yield return Key(false);Time.timeScale=1;
            Assert.That(host.Actor.Session.Experience,Is.EqualTo(xp));Assert.That(host.Actor.Session.Count("material.coins"),Is.EqualTo(coins));Assert.That(input.ToJson(),Is.EqualTo(json));
            var bindings=owner.Signs.Bindings.Count;owner.enabled=false;Assert.IsFalse(source.enabled);owner.enabled=true;yield return null;Assert.IsTrue(source.enabled);Assert.IsFalse(label.gameObject.activeSelf);Assert.That(owner.Signs.Bindings.Count,Is.EqualTo(bindings));
            yield return RouteContinuityAcceptance.Run(world,folder+"/Continuity",(ok,text)=>Assert.IsTrue(ok,text));
            actor.GetComponent<CharacterVitals>().Health.Drain(float.MaxValue,Time.time);Assert.IsFalse(source.InReach(host.Actor));Assert.IsFalse(host.Interact());
            File.WriteAllText(folder+"/Scope.txt","Fresh isolated campaign; synthetic keyboard E and gamepad South through the production input reader. Pause, wall, range, held button, no modal, no reward and death checked. Three continuity setup teleports and paired offscreen renders; no OS focus request or artistic acceptance.");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            Time.timeScale=1;if(wall!=null)Object.Destroy(wall);if(keyboard!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);if(pad!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}
            if(previous!=null)UnityEngine.InputSystem.InputSystem.settings=previous;if(settings!=null)Object.Destroy(settings);Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;
        }
    }
}
