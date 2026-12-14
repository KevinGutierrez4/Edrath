using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using Edrath.Xalkora;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraArchipelagoJourney
    {
        string oldSave,oldAppearance,oldLayout,folder;VeldrathWorldDirector world;XalkoraFrontier frontier;NivoriaFrontier north;
        IEnumerator Wait(Func<bool> ready,string message){float until=Time.realtimeSinceStartup+180;while(!ready()){Assert.Less(Time.realtimeSinceStartup,until,message);yield return null;}}
        IEnumerator Ready(){yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<XalkoraFrontier>();north=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&north!=null&&north.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative readiness");world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;world.Host.Arena.Binding.OrbitControl.enabled=false;world.Host.Arena.Player.BindInput(null,null);}
        [UnityTest,Timeout(600000)]public IEnumerator ArchipelagoBoatIslandsCavesAndSaveUseTheExistingCampaign()
        {
            oldLayout=Environment.GetEnvironmentVariable("EDRATH_F11_ARCHIPELAGO");Environment.SetEnvironmentVariable("EDRATH_F11_ARCHIPELAGO","1");folder=(Environment.GetEnvironmentVariable("EDRATH_F11_CAPTURE_ROOT")??"Docs/Phase11/ArchipelagoImplementation/Captures")+"/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu content ready");Assert.True(Bootstrap.Instance.BeginCampaign());yield return Ready();
            // Explicit isolated prerequisite fixture; real saves never receive these rewards.
            var f=world.Canonical.Facts;f.EnableRegionalCampaign();for(int i=0;i<3;i++){f.Regional.clearedEncounters[i]=3;f.Regional.mechanismProgress[i]=3;}f.Regional.airflowMask=5;f.Regional.airflowTouchedMask=7;f.totemMask=7;f.sanctuaryCleared=3;Assert.True(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));f.coreClaimed=true;f.Validate();
            var actor=world.Host.Arena.Player;actor.Teleport(north.GatePosition,Quaternion.identity);Assert.True(world.Interact());yield return null;actor.Teleport(XalkoraFrontier.Gate,Quaternion.identity);Assert.True(world.Interact());Assert.False(frontier.Inside,"No unearned Frost core access");
            Assert.True(world.Host.Actor.Session.Claim("campaign:f10:frost-core",0,new[]{new ItemStack("quest.nucleus_frost",1)}));var snapshot=world.Host.CaptureSnapshot();snapshot.nivoria.captainDefeated=true;snapshot.nivoria.meltedMask=7;snapshot.nivoria.mirrors=16;snapshot.nivoria.anchorsMask=7;snapshot.nivoria.cryptSealMask=7;snapshot.nivoria.regionalSolvedMask=7;snapshot.nivoria.regionalBossMask=7;snapshot.nivoria.frostCoreClaimed=true;snapshot.nivoria.Validate(snapshot.canonicalVeldrath);north.RestoreFrom(snapshot);yield return null;actor.Teleport(XalkoraFrontier.Gate,Quaternion.identity);Assert.True(world.Interact());yield return Wait(()=>frontier.Inside&&!north.Inside,"Frost gate to jungle");yield return null;
            var art=Object.FindAnyObjectByType<XalkoraMapArt>();Assert.GreaterOrEqual(art.Houses,29);Assert.Greater(art.CoveredRooms,20);Assert.NotNull(frontier.Boat);AssertCircuitFootprints();CaptureEditorial();
            for(int dock=1;dock<5;dock++){
                yield return WalkTrail(frontier.CaptureState().dock,false);Assert.True(frontier.Boat.TravelTo(dock),"Embark only in reach");Assert.False(actor.enabled);Assert.False(actor.Motor.Capsule.enabled);Assert.True(actor.InputSuspended,"Boat must suppress attacks and dodge while sailing");
                float before=frontier.Boat.DistanceSailed;var at=frontier.Boat.Position;Time.timeScale=0;frontier.Boat.Advance(.5f);Assert.AreEqual(at,frontier.Boat.Position,"Pause must freeze the vessel");Time.timeScale=1;
                int steps=0;while(frontier.Boat.Sailing){Assert.Less(steps++,12000,"Boat must reach its destination");frontier.Boat.Advance(1f/60);if(steps==200){world.Host.Arena.Binding.CameraRig.SnapToTarget();VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/boat-to-"+dock+".png",1280,720);}if(steps%8==0)yield return null;}
                Assert.Greater(frontier.Boat.DistanceSailed,before+30);Assert.True(actor.enabled);Assert.True(actor.Motor.Capsule.enabled);Assert.AreEqual(dock,frontier.CaptureState().dock);yield return WalkTrail(dock,true);Assert.True(world.Interact());
                if(dock==4){Assert.AreEqual(-1,frontier.CaptureState().dungeon,"Temple still requires the three real guardian defeats");continue;}
                int dungeon=dock-1;Assert.AreEqual(dungeon,frontier.CaptureState().dungeon);yield return null;
                // This journey owns geography/boat/persistence, not a bypass of the newly authored fights.
                yield return Wait(()=>frontier.Content?.Guardian!=null,"Regional content staged");Assert.False(frontier.Content.Guardian.gameObject.activeSelf,"Guardian waits for genuine mechanisms");Assert.Zero(frontier.CaptureState().bossMask,"Entering never awards a victory");
                yield return Walk(XalkoraRoutes.RoomEntry(dungeon)+Vector3.forward*4);yield return Walk(XalkoraRoutes.RoomEntry(dungeon));
                world.Host.Arena.Binding.CameraRig.SnapToTarget();VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/cave-game-"+dungeon+".png",1280,720);Assert.True(world.Interact());Assert.AreEqual(-1,frontier.CaptureState().dungeon);
            }
            yield return WalkTrail(4,false);Assert.True(frontier.Boat.TravelTo(0));while(frontier.Boat.Sailing){frontier.Boat.Advance(.05f);yield return null;}
            yield return Walk(XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Landing(0)+Vector3.up*.06f);Assert.True(frontier.SaveRefuge());var saved=world.Host.Saves.Load();Assert.True(saved.Success);frontier.ValidateRestore(saved.Data);Assert.AreEqual(0,saved.Data.inventory.xalkora.dock);Assert.IsFalse(saved.Data.nivoria.inside);
            Assert.True(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu");Assert.True(Bootstrap.Instance.ContinueCampaign());yield return Ready();yield return Wait(()=>frontier.Inside&&frontier.Boat!=null,"Restored vessel");Assert.False(frontier.Boat.Sailing);Assert.True(world.Host.Arena.Player.enabled);Assert.AreEqual(1,world.Host.Actor.Session.Count("quest.nucleus_frost"));yield return Walk(XalkoraRoutes.ExteriorEntry);Assert.True(world.Interact());yield return Wait(()=>north.Inside&&!frontier.Inside,"Return north");
            File.WriteAllText(folder+"/Result.json","{\"success\":true,\"islands\":5,\"boatJourneys\":5,\"enteredCaves\":3,\"templeGatePreserved\":true,\"saveContinuePassed\":true,\"houses\":"+art.Houses+",\"scope\":\"Campaign geography/boat and dungeon entry; full interior combat/navigation is verified by the dedicated real-combat native journey\"}");
        }
        IEnumerator WalkTrail(int id,bool inland){var trail=XalkoraArchipelagoLayout.Trail(id);if(inland){foreach(var p in trail)yield return Walk(XalkoraRoutes.Origin+p+Vector3.up*.06f);}else{for(int i=trail.Length-1;i>=0;i--)yield return Walk(XalkoraRoutes.Origin+trail[i]+Vector3.up*.06f);}}
        IEnumerator Walk(Vector3 target){var actor=world.Host.Arena.Player;float start=Vector3.ProjectOnPlane(target-actor.transform.position,Vector3.up).magnitude;int limit=Mathf.CeilToInt(start/actor.Settings.MoveSpeed*120)+240,n=0;float remaining=start;while(Vector3.ProjectOnPlane(target-actor.transform.position,Vector3.up).magnitude>.7f){Assert.Less(n++,limit,"Motor blocked, target="+target+" actor="+actor.transform.position);var d=target-actor.transform.position;actor.Step(new Vector2(d.x,d.z).normalized,1f/60);Assert.Greater(actor.transform.position.y,-.5f,"Land walk cannot fall into water");if(n%120==0){float next=Vector3.ProjectOnPlane(target-actor.transform.position,Vector3.up).magnitude;Assert.Less(next,remaining-.1f,"Independent progress assertion, target="+target+" current="+actor.transform.position);remaining=next;}if(n%8==0)yield return null;}}
        void AssertCircuitFootprints()
        {
            var map=Object.FindAnyObjectByType<XalkoraMapArt>();Physics.SyncTransforms();var boxes=map.GetComponentsInChildren<BoxCollider>();for(int id=0;id<5;id++)foreach(var loop in XalkoraArchipelagoLayout.ExplorationLoops(id))for(int part=1;part<loop.Length;part++)for(int step=0;step<=50;step++){var p=Vector3.Lerp(loop[part-1],loop[part],step/50f);p.y=XalkoraArchipelagoLayout.Height(id,p);p+=XalkoraRoutes.Origin+Vector3.up;foreach(var box in boxes)if(box.enabled&&!box.isTrigger)Assert.False(box.bounds.Contains(p),"Building blocks exploration circuit "+id+": "+box.name+" at "+p);}
        }
        void CaptureEditorial(){var root=new GameObject("ArchipelagoEditorialCamera_TEST");var camera=root.AddComponent<Camera>();camera.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);camera.enabled=false;camera.fieldOfView=58;camera.farClipPlane=2400;camera.clearFlags=CameraClearFlags.Skybox;camera.layerCullDistances=new float[32];float fog=RenderSettings.fogDensity;RenderSettings.fogDensity=.0007f;Shot(camera,"archipelago",new Vector3(420,480,-470),new Vector3(0,0,205));for(int i=0;i<5;i++){var c=XalkoraArchipelagoLayout.Centers[i];Shot(camera,"island-"+i,c+new Vector3(95,90,-140),c+new Vector3(0,3,0));if(i>0){Shot(camera,"exterior-"+(i-1),c+new Vector3(55,65,-125),XalkoraArchipelagoLayout.Mouth(i-1)+Vector3.up*5);var o=XalkoraRoutes.RoomOrigin(i-1)-XalkoraRoutes.Origin;var tangent=XalkoraRoutes.Paths[i-1][1].normalized;Shot(camera,"interior-"+(i-1),o+tangent*3+Vector3.up*3,o+tangent*15+Vector3.up*3);}}RenderSettings.fogDensity=fog;Object.Destroy(root);}
        void Shot(Camera c,string name,Vector3 at,Vector3 target){c.transform.position=XalkoraRoutes.Origin+at;c.transform.LookAt(XalkoraRoutes.Origin+target);VeldrathCapture.Render(c,folder+"/"+name+".png",1600,900);}
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;Environment.SetEnvironmentVariable("EDRATH_F11_ARCHIPELAGO",oldLayout);}
    }
}
