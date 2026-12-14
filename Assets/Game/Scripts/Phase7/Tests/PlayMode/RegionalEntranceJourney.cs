using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Atlas;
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
    public sealed class RegionalEntranceJourney
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        [Serializable]sealed class Sample{public float time;public string scene,stage;public Vector3 position;public int localVictories;}
        [Serializable]sealed class Timeline{public List<Sample> samples;}
        readonly Driver driver=new Driver();readonly List<Sample> samples=new List<Sample>();
        string root,priorRoot,priorAppearance,stage;Bootstrap boot;VeldrathWorldDirector world;
        Keyboard keyboard;InputSettings previousSettings,settings;
        IEnumerator Wait(Func<bool> ready,string label,float seconds=45)
        {float until=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        IEnumerator Ready(string path)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.gameObject.scene.path==path&&!boot.Scenes.IsLoading;},"World ready "+path,120);
            world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            world.Host.Arena.Player.BindInput(driver,null);yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Input released after scene arrival");
        }
        [UnitySetUp]public IEnumerator Setup()
        {
            samples.Clear();world=null;driver.Move=Vector2.zero;priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            root=Path.GetFullPath((System.Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??"Docs/Phase9/Evidence")+"/RegionalEntrances/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root+"/Campaign");
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            if(TestContext.CurrentContext.Test.Name.StartsWith("Legacy"))File.Copy(System.Environment.GetEnvironmentVariable("EDRATH_LEGACY_ENTRANCE_SOURCE")??"Docs/Phase9/Evidence/Audit_20261119_01/baseline-campaign-01/isolated-campaign/Campaign/campaign.json",root+"/Campaign/campaign.json");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");boot=Bootstrap.Instance;
            previousSettings=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(previousSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=settings;keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
            File.WriteAllText(root+"/scope.txt","Physical-door integration fixture: teleport only to the approach area, then actual motor last metres and real isolated E. Shared loader/save/menu/Continue, four interior atlas entrance anchors and no fabricated local victories. Does NOT prove the complete exterior routes, roads, dressing, final art/performance or native F9 build.");
        }
        IEnumerator Walk(Vector3 goal)
        {
            var arena=world.Host.Arena;arena.Player.BindInput(driver,null);var path=new NavMeshPath();
            yield return Wait(()=>NavMesh.CalculatePath(arena.Player.transform.position,goal,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete&&path.corners.Length>0,"Approach navigation");
            float until=Time.realtimeSinceStartup+20;
            foreach(var corner in path.corners.Skip(1))while(Vector3.ProjectOnPlane(corner-arena.Player.transform.position,Vector3.up).sqrMagnitude>.16f)
            {
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Motor approach actual="+arena.Player.transform.position+" target="+goal);
                var d=corner-arena.Player.transform.position;driver.Move=new Vector2(d.x,d.z).normalized;
                samples.Add(new Sample{time=Time.time,scene=world.Canonical.SceneId,stage=stage,position=arena.Player.transform.position,localVictories=world.Canonical.Facts.PreviousDungeonsCompleted});yield return null;
            }
            driver.Move=Vector2.zero;yield return Wait(()=>arena.Player.RequestedPlanarVelocity.sqrMagnitude<.02f,"Movement released");
        }
        IEnumerator PressE()
        {
            var actor=world.Host.Arena.Player;var reader=Object.FindAnyObjectByType<GameplayInputReader>();Assert.That(reader,Is.Not.Null,"Use the existing scene input owner, not an assumed player component");
            reader.Initialize(UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),actor.transform,world.Host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard});
            actor.BindInput(reader,world.Host.Arena.Binding.CameraRig.Output.transform);yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;
        }
        IEnumerator Shot(string name)
        {
            world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return VeldrathCapture.WaitForCaptureFrame();var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(root+"/"+name+(Application.isBatchMode?"-camera-batch.png":"-window.png"),image.EncodeToPNG());Object.Destroy(image);
            VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,root+"/"+name+"-world.png");
        }
        [UnityTest]public IEnumerator NewCampaignCannotSkipThreeDungeonsThroughEitherSanctuaryEntrance()
        {
            Assert.That(boot.BeginCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);var c=world.Canonical;Assert.That(c.RegionalEntrancesReady,Is.True);Assert.That(c.Facts.sliceSanctuaryAccess,Is.False);
            // Explicit two-F7-encounter fixture isolates the new principal gate; no dungeon win.
            world.Host.Arena.RestoreEncounterCheckpoint(2);c.Facts.exteriorCleared=2;
            world.Host.Arena.Player.Teleport(c.PortalPosition+Vector3.back*1.3f+Vector3.up*.04f,Quaternion.identity);yield return null;
            Assert.That(c.Travel(),Is.False,"Historical access cannot bypass F9 prerequisites for a fresh campaign");
            var g=Object.FindAnyObjectByType<VeldrathGround>();var p=VeldrathRegionalLocations.ExteriorXZ(3)+Vector2.down*8;
            world.Host.Arena.Player.Teleport(g.At(p)+Vector3.up*.04f,Quaternion.identity);stage="fresh-principal-approach";
            yield return Walk(c.RegionalEntrancePosition(3)+Vector3.back*1.4f);yield return Shot("01-new-principal-locked");yield return PressE();
            Assert.That(boot.Scenes.IsLoading,Is.False);Assert.That(world.Canonical.SceneId,Is.EqualTo(PhaseSevenScenes.ReferenceId));Assert.That(c.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(c.Facts.coreClaimed,Is.False);
            var rest=world.RestPoints.Single(r=>r.Id==VeldrathRegionalLocations.EntranceRestId(3));stage="fresh-regional-rest";yield return Walk(rest.transform.position);
            Assert.That(world.TryRest(rest,out var error),Is.True,error);Assert.That(Bootstrap.CanResumeCampaign(boot.CampaignSaves.Load()),Is.True,"Fresh regional rest remains resumable before any local win");
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");Assert.That(boot.ContinueCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
            Assert.That(Vector3.Distance(world.Host.Actor.transform.position,world.Canonical.RegionalEntranceRestPosition(3)),Is.LessThan(.2f));Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);
            File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Fresh campaign both Sanctuary gates refuse missing three dungeons; physical last approach, real E, regional rest/menu/Continue without invented victories.\"}");
        }
        [UnityTest]public IEnumerator LegacySliceKeepsCoreAndRequiresFirstInvestigation()
        {
            Assert.That(boot.ContinueCampaign(),Is.True);
            yield return Ready(PhaseSevenScenes.Sanctuary);
            Assert.True(world.Canonical.Facts.coreClaimed);
            stage="legacy-exit";
            world.Host.Arena.Player.Teleport(world.Canonical.PortalPosition+Vector3.forward*1.3f+Vector3.up*.04f,Quaternion.identity);
            yield return null;yield return PressE();yield return Ready(PhaseSevenScenes.Reference);
            var c=world.Canonical;
            var ground=Object.FindAnyObjectByType<VeldrathGround>();
            var outward=Object.FindObjectsByType<FirstLamentEntrancePresentation>().Single(p=>p.Exterior).transform.forward;
            var door=c.RegionalEntrancePosition(0);
            var start=door+outward*8;
            world.Host.Arena.Player.Teleport(ground.At(new Vector2(start.x,start.z))+Vector3.up*.04f,Quaternion.identity);
            stage="first-investigation";yield return Walk(door+outward*1.4f);
            Assert.False(c.RegionalMissionEntryAllowed(0));
            yield return PressE();yield return new WaitForSecondsRealtime(1);
            Assert.False(boot.Scenes.IsLoading);
            Assert.AreEqual(PhaseSevenScenes.Reference,world.gameObject.scene.path);
            Assert.AreEqual(0,c.Facts.PreviousDungeonsCompleted);
            Assert.True(c.Facts.BossDefeated&&c.Facts.coreClaimed);
            Assert.AreEqual(1,world.Host.Actor.Session.Count("quest.nucleus_sap"));
            yield return Shot("Legacy-first-investigation");
        }
        [UnityTest]public IEnumerator LegacySaveUsesFourRealEntrancesInteriorAtlasAndCorrectPersistentReturns()
        {
            Assert.That(boot.ContinueCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Sanctuary);Assert.That(world.Canonical.Facts.sliceSanctuaryAccess,Is.True);Assert.That(world.Canonical.Facts.coreClaimed,Is.True);
            // Preserve the actual F7 victory and its old exit; do not grant the three local wins.
            stage="legacy-exit";world.Host.Arena.Player.Teleport(world.Canonical.PortalPosition+Vector3.forward*1.3f+Vector3.up*.04f,Quaternion.identity);yield return null;yield return PressE();yield return Ready(PhaseSevenScenes.Reference);
            var originalInventory=world.Host.Actor.Session.Capture();string inventory=JsonUtility.ToJson(originalInventory);var expectedQuests=new HashSet<string>(originalInventory.acceptedQuests);
            for(int i=0;i<4;i++)
            {
                var c=world.Canonical;Assert.That(world.RestPoints.Select(r=>r.Id).Distinct().Count(),Is.EqualTo(world.RestPoints.Length));
                var ground=Object.FindAnyObjectByType<VeldrathGround>();var outward=i==0?Object.FindObjectsByType<FirstLamentEntrancePresentation>().Single(p=>p.Exterior).transform.forward:Vector3.back;var start=c.RegionalEntrancePosition(i)+outward*8;var approach=new Vector2(start.x,start.z);
                world.Host.Arena.Player.Teleport(ground.At(approach)+Vector3.up*.04f,Quaternion.identity);stage="door-"+(i+1);yield return Walk(c.RegionalEntrancePosition(i)+outward*1.4f);
                AtlasSceneBinding atlas=null;yield return Wait(()=>{atlas=Object.FindAnyObjectByType<AtlasSceneBinding>();return atlas!=null&&atlas.Ready&&atlas.Session.Discovered(VeldrathRegionalLocations.SiteId(i));},"Physical entrance discovered");
                yield return Shot("D"+(i+1)+"-01-exterior");yield return PressE();yield return Ready(i==3?PhaseSevenScenes.Sanctuary:PhaseSevenScenes.LocalDungeonPath(i));
                yield return Wait(()=>{atlas=Object.FindAnyObjectByType<AtlasSceneBinding>();return atlas!=null&&atlas.Ready;},"Interior atlas installed");
                Assert.That(atlas.HasPhysicalPlayer,Is.False,"Interior coordinates are not continental coordinates");Assert.That(atlas.HasMapLocation,Is.True);Assert.That(Vector2.Distance(atlas.PlayerUV,VeldrathRegionalLocations.DungeonUV(i)),Is.LessThan(.00001f));Assert.That(atlas.PlayerLocationLabel,Does.Contain("ancla de entrada"));
                var cells=atlas.Session.Capture().exploredCells.ToArray();Assert.That(atlas.Open(),Is.True);yield return Shot("D"+(i+1)+"-02-interior-atlas");atlas.Panel.Close();yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Atlas releases input");
                Assert.That(atlas.Session.Capture().exploredCells,Is.EquivalentTo(cells),"Opening/walking interior must not explore false continental cells");
                var interiorRest=world.RestPoints[0];stage="interior-rest";yield return Walk(interiorRest.transform.position);Assert.That(world.TryRest(interiorRest,out var error),Is.True,error);
                stage="interior-exit";yield return Walk(world.Canonical.PortalPosition+Vector3.forward*1.3f);yield return PressE();yield return Ready(PhaseSevenScenes.Reference);
                Assert.That(Vector3.Distance(world.Host.Actor.transform.position,world.Canonical.RegionalEntranceRestPosition(i)),Is.LessThan(.2f),"Return to this actual entrance, not the F7 clearing");
                Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Canonical.Facts.coreClaimed&&world.Canonical.Facts.BossDefeated,Is.True);Assert.That(world.Host.Actor.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));
                if(i<3)expectedQuests.Add("campaign:f9:dungeon:"+(i+1));
                var returnedInventory=world.Host.Actor.Session.Capture();Assert.That(returnedInventory.acceptedQuests,Is.EquivalentTo(expectedQuests),"Entering a local dungeon legitimately accepts its existing quest exactly once");
                returnedInventory.acceptedQuests=originalInventory.acceptedQuests;Assert.That(JsonUtility.ToJson(returnedInventory),Is.EqualTo(inventory),"All inventory fields except the explicitly checked newly accepted quests remain identical");
                var exteriorRest=world.RestPoints.Single(r=>r.Id==VeldrathRegionalLocations.EntranceRestId(i));Assert.That(world.TryRest(exteriorRest,out error),Is.True,error);
                Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Saved exterior menu");Assert.That(boot.ContinueCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
                Assert.That(Vector3.Distance(world.Host.Actor.transform.position,world.Canonical.RegionalEntranceRestPosition(i)),Is.LessThan(.2f));yield return Shot("D"+(i+1)+"-03-return-continued");
                Assert.That(world.Host.Actor.Session.Capture().acceptedQuests,Is.EquivalentTo(expectedQuests),"New quest acceptance survives the actual rest/menu/Continue cycle");
            }
            File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Actual F7 save; four physical last-approach/E/loader/interior-atlas/rest/return/menu/Continue cycles. Core unique, inventory preserved, no local wins. Setup teleports do not prove full exterior routes.\"}");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            File.WriteAllText(root+"/timeline.json",JsonUtility.ToJson(new Timeline{samples=samples},true));driver.Move=Vector2.zero;Time.timeScale=1;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}
            if(keyboard!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);if(previousSettings!=null)UnityEngine.InputSystem.InputSystem.settings=previousSettings;if(settings!=null)Object.Destroy(settings);
            Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
        }
    }
}
