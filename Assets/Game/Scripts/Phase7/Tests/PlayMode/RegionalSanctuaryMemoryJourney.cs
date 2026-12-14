using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Persistence;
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
    public sealed class RegionalSanctuaryMemoryJourney
    {
        sealed class Driver:IGameplayInputSource
        {
            public Vector2 Move;
            public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);
            public InputCommand ConsumePressed()=>InputCommand.None;
        }
        [Serializable]sealed class Sample{public float t,health;public Vector3 position;public bool revealed;}
        [Serializable]sealed class Timeline{public List<Sample> samples;}
        readonly List<Sample> samples=new List<Sample>();readonly Driver driver=new Driver();
        string root,priorRoot,priorAppearance;Bootstrap boot;VeldrathWorldDirector world;Keyboard keyboard;InputSettings previousSettings,isolatedSettings;
        IEnumerator Wait(Func<bool> ready,string label,float seconds=40)
        {float until=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        IEnumerator WorldReady()
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.Canonical.InSanctuary&&!boot.Scenes.IsLoading;},"Existing Sanctuary with preserved F7 save");
            world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            world.Host.Arena.Player.BindInput(driver,null);yield return null;
        }
        [UnitySetUp]public IEnumerator Setup()
        {
            samples.Clear();driver.Move=Vector2.zero;world=null;priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            root=Path.GetFullPath("Docs/Phase9/Evidence/SanctuaryMemory/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root+"/Campaign");
            const string fixture="Docs/Phase9/Evidence/Audit_20261119_01/baseline-campaign-01/isolated-campaign/Campaign/campaign.json";
            Assert.That(File.Exists(fixture),Is.True);File.Copy(fixture,root+"/Campaign/campaign.json");Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");boot=Bootstrap.Instance;
            Assert.That(boot.ContinueCampaign(),Is.True);yield return WorldReady();
            File.WriteAllText(root+"/scope.txt","Actual preserved F7 EXE save, choice1/helped explorer, memory false, boss/core true. No new victories/direct damage/teleport. Motor walks to revelation, real isolated InputSystem E, rest/save/menu/Continue. Not a native F9 build or human artistic approval.");
        }
        IEnumerator Walk(Vector3 destination)
        {
            var arena=world.Host.Arena;var path=new NavMeshPath();
            yield return Wait(()=>NavMesh.CalculatePath(arena.Player.transform.position,destination,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete&&path.corners.Length>0,"Physical memory/rest route");
            float until=Time.realtimeSinceStartup+20;
            foreach(var corner in path.corners.Skip(1))while(Vector3.ProjectOnPlane(corner-arena.Player.transform.position,Vector3.up).sqrMagnitude>.16f)
            {
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Motor reaches memory/rest, actual "+arena.Player.transform.position);
                var d=corner-arena.Player.transform.position;driver.Move=new Vector2(d.x,d.z).normalized;
                samples.Add(new Sample{t=Time.time,position=arena.Player.transform.position,health=arena.PlayerVitals.Health.Value,revealed=world.Canonical.Facts.Regional?.sanctuaryMemoryRevealed??false});yield return null;
            }
            driver.Move=Vector2.zero;yield return Wait(()=>arena.Player.RequestedPlanarVelocity.sqrMagnitude<.02f,"Release movement");
            Assert.That(Vector3.ProjectOnPlane(destination-arena.Player.transform.position,Vector3.up).magnitude,Is.LessThan(.8f));
        }
        IEnumerator Shot(string name)
        {
            world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return VeldrathCapture.WaitForCaptureFrame();
            var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(root+"/"+name+(Application.isBatchMode?"-camera-batch.png":"-window.png"),image.EncodeToPNG());Object.Destroy(image);
            VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,root+"/"+name+"-world.png");
        }
        [UnityTest]public IEnumerator GddRevelationUsesRealEAndPersistsWithoutExplorerDefianceOrDuplicateCore()
        {
            var c=world.Canonical;var host=world.Host;
            Assert.That(c.Facts.explorerChoice,Is.EqualTo(1));Assert.That(c.Facts.memoryRecalled,Is.False);Assert.That(c.Facts.BossDefeated&&c.Facts.coreClaimed,Is.True);
            Assert.That(c.Facts.Regional?.sanctuaryMemoryRevealed??false,Is.False);Assert.That(c.ExamineSanctuaryMemory(),Is.False,"No remote interaction");
            Assert.That(world.RestPoints.All(p=>Vector3.Distance(p.transform.position,c.SanctuaryMemoryPosition)>7),Is.True,"Revelation plaque must not overlap rest interactions/labels");
            string inventory=JsonUtility.ToJson(host.Actor.Session.Capture());Assert.That(host.Actor.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));
            yield return Walk(c.SanctuaryMemoryPosition+Vector3.forward*1.5f);yield return Shot("01-memory-before");
            StringAssert.Contains("Examinar memoria",c.InteractionLabel());
            previousSettings=UnityEngine.InputSystem.InputSystem.settings;isolatedSettings=Object.Instantiate(previousSettings);
            isolatedSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;isolatedSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=isolatedSettings;
            keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();var reader=Object.FindAnyObjectByType<GameplayInputReader>();
            reader.Initialize(UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),host.Actor.transform,host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard});
            host.Arena.Player.BindInput(reader,host.Arena.Binding.CameraRig.Output.transform);yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;
            Assert.That(c.DialogueOpen&&host.Panel.IsOpen&&host.Arena.Player.InputSuspended,Is.True,"Real E reaches existing interaction/modal");
            Assert.That(c.Facts.Regional.sanctuaryMemoryRevealed,Is.True);Assert.That(c.Facts.memoryRecalled,Is.False,"Do not invent explorer defiance");
            var text=Object.FindObjectsByType<UnityEngine.UI.Text>().Single(t=>t.text.StartsWith("MEMORIA DEL SANTUARIO\n"));Canvas.ForceUpdateCanvases();
            Assert.That(text.preferredHeight,Is.LessThanOrEqualTo(text.rectTransform.rect.height+.1f));yield return Shot("02-memory-canonical-revelation");
            host.Panel.Close();host.Arena.Player.BindInput(driver,null);yield return Wait(()=>!host.Arena.Player.InputSuspended,"Modal release");
            Assert.That(c.ExamineSanctuaryMemory(),Is.True,"Reading again is allowed without rewards");host.Panel.Close();yield return Wait(()=>!host.Arena.Player.InputSuspended,"Repeated reading release");
            Assert.That(JsonUtility.ToJson(host.Actor.Session.Capture()),Is.EqualTo(inventory));
            var rest=world.RestPoints.Single(p=>p.Id=="sanctuary-threshold");yield return Walk(rest.transform.position);Assert.That(world.TryRest(rest,out var error),Is.True,error);
            Assert.That(host.Saves.Load().Data.canonicalVeldrath.Regional.sanctuaryMemoryRevealed,Is.True);
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu after actual save");
            Assert.That(boot.ContinueCampaign(),Is.True);yield return WorldReady();c=world.Canonical;
            Assert.That(c.Facts.Regional.sanctuaryMemoryRevealed,Is.True);Assert.That(c.Facts.BossDefeated&&c.Facts.coreClaimed,Is.True);Assert.That(c.Facts.PreviousDungeonsCompleted,Is.Zero);
            Assert.That(world.Host.Actor.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));Assert.That(JsonUtility.ToJson(world.Host.Actor.Session.Capture()),Is.EqualTo(inventory));
            Assert.That(samples.Count,Is.GreaterThan(20));yield return Shot("03-memory-after-continue");
            File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Actual F7 save without defiance; motor traversal, real isolated E, repeat reading without rewards, rest/menu/Continue. Boss/Core and inventory preserved, no local victories created. Not a native F9 build.\"}");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            File.WriteAllText(root+"/timeline.json",JsonUtility.ToJson(new Timeline{samples=samples},true));driver.Move=Vector2.zero;Time.timeScale=1;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}
            if(keyboard!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);if(previousSettings!=null)UnityEngine.InputSystem.InputSystem.settings=previousSettings;if(isolatedSettings!=null)Object.Destroy(isolatedSettings);
            Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
        }
    }
}
