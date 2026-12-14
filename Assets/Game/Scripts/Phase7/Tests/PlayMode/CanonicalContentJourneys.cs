using System;
using System.IO;
using System.Linq;
using System.Collections;
using Edrath.Character;
using Edrath.Core;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Mandate;
using Edrath.Persistence;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class CanonicalContentJourneys
    {
        string root;Bootstrap boot;VeldrathWorldDirector world;
        IEnumerator Wait(Func<bool> ready,string label,float seconds=40){float until=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;root=Path.GetFullPath("Docs/Architecture/Evidence/Phase7CanonicalCompletion_20261117_01/TestSaves/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Menu");boot=Bootstrap.Instance;
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu cleanup");}Bootstrap.TestPersistenceRoot=null;AppearanceProfileStore.TestRoot=null;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;yield return null;}
        [UnityTest]public IEnumerator SmokeCreatesPhysicalExplorerAndCanonicalWaves()
        {
            Assert.That(boot.BeginCampaign(),Is.True);yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!boot.Scenes.IsLoading;},"Canonical world");
            var c=world.Canonical;c.AutomaticEncounters=false;Assert.That(world.Host.Arena.Waves.Length,Is.EqualTo(2));Assert.That(Object.FindObjectsByType<CanonicalExplorerView>().Length,Is.EqualTo(1));
            var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();
            yield return Wait(()=>Time.timeScale>0&&!world.Host.Arena.Player.InputSuspended&&!world.Host.Actor.GetComponent<CharacterActions>().Busy,"NPC interaction readiness; simulated application focus, no OS foreground change");
            world.Host.Arena.Player.Teleport(c.ExplorerPosition+new Vector3(-1.6f,.035f,-1.3f),Quaternion.identity);world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;
            yield return ExplorerShot("explorer-trapped-unobstructed");
            Assert.That(c.TalkToExplorer(),Is.True,"Physical NPC opens modal");Assert.That(world.Host.Panel.IsOpen&&world.Host.Arena.Player.InputSuspended,Is.True);Assert.That(world.Host.Actor.Session.QuestAccepted(CanonicalVeldrathDirector.ExplorerQuest),Is.True);
            Directory.CreateDirectory(root+"/Captures");yield return VeldrathCapture.WaitForCaptureFrame();var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(root+"/Captures/explorer-dialogue.png",image.EncodeToPNG());Object.Destroy(image);
            Assert.That(c.ChooseExplorer(1),Is.True);Assert.That(world.Host.Panel.IsOpen,Is.False);yield return Wait(()=>world.Host.Arena.Binding.OrbitControl.WorldControlReady&&!world.Host.Arena.Player.InputSuspended&&!world.Host.Arena.Player.GetComponent<Edrath.Character.CharacterActions>().Busy,"Decision and orbit acquisition readiness");
            Assert.That(c.FreeExplorer(),Is.True,"Free explorer; facts="+JsonUtility.ToJson(c.Facts)+" suspended="+world.Host.Arena.Player.InputSuspended+" modal="+world.Host.Panel.IsOpen+" position="+world.Host.Actor.transform.position+" npc="+c.ExplorerPosition);
            Assert.That(world.Host.Actor.Session.QuestComplete(CanonicalVeldrathDirector.ExplorerQuest),Is.True,"Quest closes after information reward");Assert.That(c.Facts.informationReceived,Is.True,"Information flag");
            yield return ExplorerShot("explorer-freed-unobstructed");
            world.Host.Arena.Player.Teleport(world.RestPoints[0].transform.position+Vector3.up*.035f,Quaternion.identity);yield return null;Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);Assert.That(world.LoadSaved(),Is.True);Assert.That(c.Facts.explorerFreed,Is.True);
        }
        IEnumerator ExplorerShot(string label)
        {
            Directory.CreateDirectory(root+"/Captures");
            for(int i=0;i<5;i++)yield return null;
            yield return VeldrathCapture.WaitForCaptureFrame();
            var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(root+"/Captures/"+label+(Application.isBatchMode?"-camera-batch.png":"-gameview.png"),image.EncodeToPNG());Object.Destroy(image);
            VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,root+"/Captures/"+label+"-world.png");
        }
        [UnityTest]public IEnumerator CanonicalFullJourneyUsesActualWeaponsAndAi()
        {
            yield return new CanonicalAcceptanceJourney(root+"/FullJourney",(ok,message)=>Assert.That(ok,Is.True,message),historicalSliceFixture:true).Run();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return new CanonicalAcceptanceJourney(root+"/ColdBoot",(ok,message)=>Assert.That(ok,Is.True,message),historicalSliceFixture:true).Resume();
        }
        IEnumerator NewCanonical()
        {
            Assert.That(boot.BeginCampaign(),Is.True);yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!boot.Scenes.IsLoading;},"New canonical campaign");world.Canonical.Facts.sliceSanctuaryAccess=true;File.WriteAllText(root+"/scope-historical-slice.txt","Explicit F7 slice-access fixture for seal/reward regressions, not a new F9 campaign or granted local victories.");world.Canonical.AutomaticEncounters=false;world.Host.Arena.Binding.OrbitControl.enabled=false;world.Host.Arena.Player.BindInput(null,null);yield return null;
        }
        void At(Vector3 p){world.Host.Arena.Player.Teleport(p+Vector3.up*.035f,Quaternion.identity);Physics.SyncTransforms();}
        [Serializable]sealed class SealSample{public int seal,direction;public string label,blocker;public Vector3 player,target;public bool keyActivated,worldActivated,blocked,inputSuspended;}
        [Serializable]sealed class SealSamples{public string method="Explicit encounter-completion fixtures isolate interaction; actual Input System E reaches existing InventoryInputBinding and World.Interact. No direct seal call substitutes for an E result.";public System.Collections.Generic.List<SealSample> samples=new System.Collections.Generic.List<SealSample>();}
        [UnityTest]public IEnumerator SealsUseRealKeyboardFromEightApproachDirections()
        {
            yield return NewCanonical();var host=world.Host;var c=world.Canonical;
            host.Arena.RestoreEncounterCheckpoint(2);c.Facts.exteriorCleared=2;
            At(c.PortalPosition+Vector3.back*1.3f);yield return null;Assert.That(c.Travel(),Is.True);
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.Canonical.InSanctuary&&!boot.Scenes.IsLoading;},"Seal room");
            host=world.Host;c=world.Canonical;c.AutomaticEncounters=false;host.Arena.Binding.OrbitControl.enabled=false;
            var previous=UnityEngine.InputSystem.InputSystem.settings;var settings=Object.Instantiate(previous);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=settings;
            var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();var trace=new SealSamples();
            try
            {
                var reader=Object.FindAnyObjectByType<Edrath.InputSystem.GameplayInputReader>();reader.Initialize(UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),host.Actor.transform,host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard});host.Arena.Player.BindInput(reader,host.Arena.Binding.CameraRig.Output.transform);host.Arena.Player.GetComponent<CharacterActions>().ResetActions();
                host.Arena.RestoreEncounterCheckpoint(0);At(c.TotemPositions[0]+Vector3.back*1.1f);for(int n=0;n<4;n++)yield return null;
                StringAssert.Contains("bloqueado",c.InteractionLabel(),"Do not advertise a usable seal before the required encounter.");
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;
                Assert.That(c.Facts.totemMask,Is.Zero);StringAssert.Contains("Derrota",world.Notice,"An unmet encounter must explain why E was refused.");
                Assert.That(Object.FindObjectsByType<TextMesh>().Count(t=>t.name=="InteractiveSealLabel"),Is.EqualTo(3));
                for(int seal=0;seal<3;seal++)for(int direction=0;direction<8;direction++)
                {
                    host.Arena.RestoreEncounterCheckpoint(seal==0?1:2);c.Facts.sanctuaryCleared=seal==0?1:2;c.Facts.totemMask=0;
                    float angle=direction*Mathf.PI/4;At(c.TotemPositions[seal]+new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle))*1.1f);host.Arena.Binding.CameraRig.SnapToTarget();for(int n=0;n<4;n++)yield return null;
                    var sample=new SealSample{seal=seal,direction=direction,label=c.InteractionLabel(),player=host.Actor.transform.position,target=c.TotemPositions[seal],blocked=reader.GameplayBlocked,inputSuspended=host.Arena.Player.InputSuspended};
                    Vector3 end=sample.target+Vector3.up+Vector3.ProjectOnPlane(sample.player-sample.target,Vector3.up).normalized*.65f;
                    if(Physics.Linecast(sample.player+Vector3.up,end,out var hit,host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))sample.blocker=hit.collider.name;
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;
                    sample.keyActivated=(c.Facts.totemMask&(1<<seal))!=0;
                    Assert.That(GameObject.Find("RootTotem"+seal).GetComponentInChildren<TextMesh>().text,Does.Contain("Sello "+(seal+1)+"/3"));
                    if(!sample.keyActivated)sample.worldActivated=world.Interact();trace.samples.Add(sample);File.WriteAllText(root+"/seal-input-trace.json",JsonUtility.ToJson(trace,true));
                    if(direction==0){Directory.CreateDirectory(root+"/Captures");yield return VeldrathCapture.WaitForCaptureFrame();var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(root+"/Captures/seal-"+seal+"-E.png",image.EncodeToPNG());Object.Destroy(image);}
                }
                Assert.That(trace.samples.Count(s=>!s.keyActivated),Is.Zero,"E failures; see "+root+"/seal-input-trace.json");
            }
            finally{UnityEngine.InputSystem.InputSystem.settings=previous;UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);Object.Destroy(settings);}
        }
        [UnityTest]public IEnumerator ThreeExplorerBranchesPersistDistinctConsequencesWithoutDuplicateRewards()
        {
            for(int choice=0;choice<3;choice++)
            {
                yield return NewCanonical();var c=world.Canonical;var host=world.Host;At(c.ExplorerPosition+Vector3.back*1.3f);yield return null;
                Assert.That(c.TalkToExplorer(),Is.True);Assert.That(c.ChooseExplorer(choice),Is.True);Assert.That(c.ChooseExplorer(choice),Is.False);
                yield return Wait(()=>!host.Arena.Player.GetComponent<CharacterActions>().Busy,"Curse pain recovery");
                if(choice>0){Assert.That(c.FreeExplorer(),Is.True);Assert.That(host.Mandate.Session.Has(CurseEffect.NumbHands),Is.True);Assert.That(c.Facts.memoryRecalled,Is.EqualTo(choice==2));Assert.That(host.Mandate.Session.Has(CurseEffect.ExposedMark),Is.EqualTo(choice==2));}
                else{Assert.That(c.FreeExplorer(),Is.False);Assert.That(c.Facts.explorerFreed,Is.False);Assert.That(c.Facts.informationReceived,Is.False);Assert.That(host.Mandate.Session.Accumulation,Is.Zero);}
                Assert.That(host.Actor.Session.QuestComplete(CanonicalVeldrathDirector.ExplorerQuest),Is.True);int decisions=host.Mandate.Session.DecisionCount;float accumulation=host.Mandate.Session.Accumulation;
                At(world.RestPoints[0].transform.position);yield return null;Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);byte[] saved=File.ReadAllBytes(host.Saves.FilePath);Assert.That(world.LoadSaved(),Is.True);Assert.That(c.Facts.explorerChoice,Is.EqualTo(choice));Assert.That(host.Mandate.Session.DecisionCount,Is.EqualTo(decisions));Assert.That(host.Mandate.Session.Accumulation,Is.EqualTo(accumulation));Assert.That(File.ReadAllBytes(host.Saves.FilePath),Is.EqualTo(saved),"Load does not write checkpoint");
                Assert.That(c.FreeExplorer(),Is.False);Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Menu between branches");yield return null;
            }
        }
        [UnityTest]public IEnumerator CoreCapacityAndDefeatGuardsUseExplicitProgressionFixtures()
        {
            yield return NewCanonical();var c=world.Canonical;var host=world.Host;
            // Fixture only for reward/defeat contracts. The separate full journey performs every actual fight.
            host.Arena.RestoreEncounterCheckpoint(2);c.Facts.exteriorCleared=2;c.Facts.sanctuaryCleared=2;c.Facts.totemMask=7;
            At(c.PortalPosition+Vector3.back*1.3f);yield return null;Assert.That(c.Travel(),Is.True);
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.gameObject.scene.path==PhaseSevenScenes.Sanctuary&&!boot.Scenes.IsLoading;},"Sanctuary fixture");c=world.Canonical;host=world.Host;c.AutomaticEncounters=false;host.Arena.Binding.OrbitControl.enabled=false;host.Arena.Player.BindInput(null,null);yield return null;
            At(world.RestPoints[1].transform.position);yield return null;Assert.That(world.TryRest(world.RestPoints[1],out var error),Is.True,error);
            c.AutomaticEncounters=true;yield return null;yield return null;Assert.That(host.Arena.State,Is.Not.EqualTo(ArenaState.Fighting),"Rest alcove does not activate boss by proximity");c.AutomaticEncounters=false;
            Assert.That(c.ClaimCore(),Is.False,"No reward before boss death");Assert.That(host.Arena.StartNextWave(),Is.True);At(new Vector3(0,0,61));
            // Deliberately take real hostile hits while standing still; no direct damage injection.
            float deadline=Time.realtimeSinceStartup+70,next=0;var trace=new System.Text.StringBuilder();
            while(host.Arena.PlayerVitals.Alive&&Time.realtimeSinceStartup<deadline)
            {
                if(Time.realtimeSinceStartup>=next){next=Time.realtimeSinceStartup+1;var boss=host.Arena.Actors[0];trace.AppendLine("t="+Time.time+" scale="+Time.timeScale+" hp="+host.Arena.PlayerVitals.Health.Value+" player="+host.Actor.transform.position+" enemy="+boss.transform.position+" state="+boss.Brain.State+" sight="+boss.Senses.SightReason+" attack="+boss.Attack.Stage+" started="+boss.Attack.AttacksStarted+" offers="+boss.Attack.MeleeOffers+" can="+boss.Attack.CanUse(boss.Definition.Attacks[0],host.Actor.transform.position));File.WriteAllText(root+"/guardian-defeat-trace.txt",trace.ToString());}
                yield return null;
            }
            Assert.That(host.Arena.PlayerVitals.Alive,Is.False,"Actual guardian defeat; "+trace.ToString().Split('\n').Reverse().FirstOrDefault(x=>!string.IsNullOrWhiteSpace(x)));
            Assert.That(host.Arena.State,Is.EqualTo(ArenaState.Defeated));Assert.That(c.Facts.BossDefeated,Is.False);Assert.That(c.ClaimCore(),Is.False);Assert.That(c.Travel(),Is.False);Assert.That(host.Actor.Session.Count("quest.nucleus_sap"),Is.Zero);
            Assert.That(world.LoadSaved(),Is.True);Assert.That(host.Arena.PlayerVitals.Alive,Is.True);Assert.That(c.Completed,Is.EqualTo(2));
            host.Arena.RestoreEncounterCheckpoint(3);c.Facts.sanctuaryCleared=3;
            At(new Vector3(0,0,63));yield return null;var inventory=host.Actor.Session.Capture();inventory.capacity=host.Actor.Session.UsedSlots;host.Actor.Session.Restore(inventory);
            Assert.That(c.ClaimCore(),Is.False,"Full backpack retains unclaimed core");Assert.That(c.Facts.coreClaimed,Is.False);Assert.That(host.Actor.Session.Consume("potion.health",1),Is.True);Assert.That(host.Actor.Session.Consume("potion.health",1),Is.True);Assert.That(c.ClaimCore(),Is.True,"Reward retries after real slot freed");Assert.That(c.ClaimCore(),Is.False);Assert.That(host.Actor.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));
            At(world.RestPoints[1].transform.position);yield return null;Assert.That(world.TryRest(world.RestPoints[1],out error),Is.True,error);var bad=host.Saves.Load().Data;bad.referenceWorld.completedEncounters=0;Assert.That(world.RestoreWorldSnapshot(bad),Is.False);Assert.That(c.Facts.coreClaimed,Is.True,"Invalid checkpoint does not partially restore world");
        }
    }
}
