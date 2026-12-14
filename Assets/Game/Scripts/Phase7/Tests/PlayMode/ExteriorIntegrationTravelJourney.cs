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
    public sealed class ExteriorIntegrationTravelJourney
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
            world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            world.Host.Arena.Player.BindInput(driver,null);yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Input released after scene arrival");if(path==PhaseSevenScenes.Reference){yield return Wait(()=>Object.FindAnyObjectByType<DungeonThresholdPresentation>()?.Ready==true,"Threshold presentation ready");yield return Wait(()=>Object.FindAnyObjectByType<ExteriorIntegrationPresentation>()?.Ready==true,"Integration presentation ready");}
        }
        [UnitySetUp]public IEnumerator Setup()
        {
            samples.Clear();world=null;driver.Move=Vector2.zero;priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            root=Path.GetFullPath("Docs/Phase9/ExteriorIntegration_20261206_01/Travel/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root+"/Campaign");
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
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
        [UnityTest,Timeout(360000)]public IEnumerator NewCampaignCannotSkipThreeDungeonsThroughEitherSanctuaryEntrance()
        {
            Assert.That(boot.BeginCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);var c=world.Canonical;Assert.That(c.RegionalEntrancesReady,Is.True);Assert.That(c.Facts.sliceSanctuaryAccess,Is.False);
            // Explicit two-F7-encounter fixture isolates the new principal gate; no dungeon win.
            world.Host.Arena.RestoreEncounterCheckpoint(2);c.Facts.exteriorCleared=2;
            world.Host.Arena.Player.Teleport(c.PortalPosition+Vector3.back*1.3f+Vector3.up*.04f,Quaternion.identity);yield return null;
            Assert.That(c.Travel(),Is.False,"Historical access cannot bypass F9 prerequisites for a fresh campaign");
            var g=Object.FindAnyObjectByType<VeldrathGround>();var direction=Object.FindAnyObjectByType<DungeonThresholdPresentation>().Entries[3].Outward;var p=VeldrathRegionalLocations.ExteriorXZ(3)+new Vector2(direction.x,direction.z)*8;
            world.Host.Arena.Player.Teleport(g.At(p)+Vector3.up*.04f,Quaternion.identity);stage="fresh-principal-approach";
            yield return Walk(c.RegionalEntrancePosition(3)+direction*1.4f);yield return Shot("01-new-principal-locked");yield return PressE();
            Assert.That(boot.Scenes.IsLoading,Is.False);Assert.That(world.Canonical.SceneId,Is.EqualTo(PhaseSevenScenes.ReferenceId));Assert.That(c.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(c.Facts.coreClaimed,Is.False);
            var rest=world.RestPoints.Single(r=>r.Id==VeldrathRegionalLocations.EntranceRestId(3));stage="fresh-regional-rest";yield return Walk(rest.transform.position);
            Assert.That(world.TryRest(rest,out var error),Is.True,error);Assert.That(Bootstrap.CanResumeCampaign(boot.CampaignSaves.Load()),Is.True,"Fresh regional rest remains resumable before any local win");
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");Assert.That(boot.ContinueCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
            Assert.That(Vector3.Distance(world.Host.Actor.transform.position,world.Canonical.RegionalEntranceRestPosition(3)),Is.LessThan(.2f));Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);
            File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Fresh campaign both Sanctuary gates refuse missing three dungeons; physical last approach, real E, regional rest/menu/Continue without invented victories.\"}");
        }

        [UnityTest,Timeout(180000)]public IEnumerator CatacombStairCentreApproachClimbsAndEnters()
        {
            Assert.IsTrue(boot.BeginCampaign());yield return Ready(PhaseSevenScenes.Reference);var place=Object.FindAnyObjectByType<DungeonExteriorPlacePresentation>();yield return Wait(()=>place!=null&&place.Ready,"Place ready");var entry=Object.FindAnyObjectByType<DungeonThresholdPresentation>().Entries[2];var ground=Object.FindAnyObjectByType<VeldrathGround>();var start=entry.Portal+entry.Outward*18;start=ground.At(new Vector2(start.x,start.z));world.Host.Arena.Player.Teleport(start+Vector3.up*.04f,Quaternion.LookRotation(-entry.Outward));yield return null;yield return Walk(entry.Portal+entry.Outward*9);
            var goal=entry.Portal+entry.Outward*1.5f;float until=Time.realtimeSinceStartup+25;
            while(Vector3.ProjectOnPlane(goal-world.Host.Actor.transform.position,Vector3.up).magnitude>.28f){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Centre stair climb "+world.Host.Actor.transform.position);var d=goal-world.Host.Actor.transform.position;driver.Move=new Vector2(d.x,d.z).normalized;yield return null;}
            driver.Move=Vector2.zero;for(int n=0;n<5;n++)yield return null;Assert.That(world.Host.Actor.transform.position.y-entry.Portal.y,Is.GreaterThan(.2f));Assert.That(world.Canonical.InteractionLabel(),Does.Contain(VeldrathRegionalLocations.DungeonName(2)));yield return Shot("D3-centre-stair");yield return PressE();yield return Ready(PhaseSevenScenes.LocalDungeonPath(2));File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Motor from18m to9m via navigation, final staircase physically through centre, then real E; no gameplay input or motor replacement\"}");
        }
        [UnityTest,Timeout(720000)]public IEnumerator FourEntrancesUseRealEAndPreserveRestInventoryAndReturn()
        {
            Assert.That(boot.BeginCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
            for(int i=0;i<4;i++)
            {
                var presentation=Object.FindAnyObjectByType<DungeonThresholdPresentation>();yield return Wait(()=>presentation!=null&&presentation.Ready&&Object.FindAnyObjectByType<DungeonExteriorPlacePresentation>()!=null&&Object.FindAnyObjectByType<DungeonExteriorPlacePresentation>().Ready,"Threshold names and physical posts");
                if(i==3)
                {
                    // Synthetic legacy-access fixture ONLY. No boss, core or local victories are awarded.
                    // The unavailable historical F7 file is not reconstructed or claimed as migration evidence.
                    world.Canonical.Facts.sliceSanctuaryAccess=true;yield return null;yield return null;
                    Assert.That(presentation.SanctuaryBarrier.enabled,Is.False);Assert.That(presentation.SanctuaryVeil.activeSelf,Is.False);
                }
                var entry=presentation.Entries[i];var ground=Object.FindAnyObjectByType<VeldrathGround>();var start=entry.Portal+entry.Outward*9;start=ground.At(new Vector2(start.x,start.z));
                var portalObject=world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>()).Single(t=>t.name=="RegionalDungeonEntrance_"+(i+1));var posts=portalObject.GetComponentsInChildren<CapsuleCollider>();Assert.That(posts.Length,Is.EqualTo(2));Assert.That(posts.All(c=>Mathf.Abs(c.radius-.33f)<.001f&&Mathf.Abs(c.height-2.6f)<.001f),Is.True);if(i>0)Assert.That(Quaternion.Angle(portalObject.rotation,entry.Root.rotation),Is.LessThan(.1f));
                world.Host.Arena.Player.Teleport(start+Vector3.up*.04f,Quaternion.identity);stage="entry-"+i;yield return Walk(entry.Portal+entry.Outward*1.4f);
                Assert.That(world.Canonical.InteractionLabel(),Does.Contain(VeldrathRegionalLocations.DungeonName(i)));Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);
                if(i==2)Assert.That(world.Host.Actor.transform.position.y-entry.Portal.y,Is.GreaterThan(.2f),"Production motor stands on the visible entrance stair support");
                var inventoryBefore=world.Host.Actor.Session.Capture();string inventory=JsonUtility.ToJson(inventoryBefore);
                yield return Shot("D"+(i+1)+"-threshold");if(i>0)Assert.That(entry.AlignedLandmark.GetComponentsInChildren<Renderer>().All(r=>!r.forceRenderingOff),Is.True,"Open arch must remain visible at real E distance");yield return PressE();yield return Ready(i==3?PhaseSevenScenes.Sanctuary:PhaseSevenScenes.LocalDungeonPath(i));
                Assert.That(world.Canonical.Completed,Is.Zero);Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Canonical.Facts.coreClaimed,Is.False);
                stage="interior-return-"+i;yield return Walk(world.Canonical.PortalPosition+Vector3.forward*1.3f);yield return PressE();yield return Ready(PhaseSevenScenes.Reference);
                Assert.That(Vector3.Distance(world.Host.Actor.transform.position,world.Canonical.RegionalEntranceRestPosition(i)),Is.LessThan(.25f));
                var after=world.Host.Actor.Session.Capture();Assert.That(after.acceptedQuests.Distinct().Count(),Is.EqualTo(after.acceptedQuests.Length));if(i<3)Assert.That(after.acceptedQuests,Does.Contain("campaign:f9:dungeon:"+(i+1)));
                after.acceptedQuests=inventoryBefore.acceptedQuests;Assert.That(JsonUtility.ToJson(after),Is.EqualTo(inventory),"No items/currency/progress fabricated by entry artwork");
                var rest=world.RestPoints.Single(r=>r.Id==VeldrathRegionalLocations.EntranceRestId(i));Assert.That(world.TryRest(rest,out var error),Is.True,error);
                Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Saved exterior menu");Assert.That(boot.ContinueCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
                Assert.That(Vector3.Distance(world.Host.Actor.transform.position,world.Canonical.RegionalEntranceRestPosition(i)),Is.LessThan(.25f));Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Host.Actor.Session.Count("quest.nucleus_sap"),Is.Zero);
            }
            File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Four real E entry/start-return/rest/menu/Continue cycles, zero victories/core and inventory unchanged except existing quest acceptance. D4 alone uses an explicit synthetic slice-access flag; not actual F7 migration or combat evidence.\"}");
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
