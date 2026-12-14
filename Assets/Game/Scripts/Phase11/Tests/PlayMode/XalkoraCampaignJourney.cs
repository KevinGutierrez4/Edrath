using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using Edrath.Xalkora;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraCampaignJourney
    {
        string oldSave,oldAppearance,oldLayout,folder;VeldrathWorldDirector world;XalkoraFrontier frontier;NivoriaFrontier north;
        IEnumerator Wait(Func<bool> condition,string label){float until=Time.realtimeSinceStartup+120;while(!condition()){Assert.Less(Time.realtimeSinceStartup,until,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            // Retained linear reference regression. The separate archipelago journey owns boat/island travel.
            oldLayout=Environment.GetEnvironmentVariable("EDRATH_F11_ARCHIPELAGO");Environment.SetEnvironmentVariable("EDRATH_F11_ARCHIPELAGO","0");
            folder=(Environment.GetEnvironmentVariable("EDRATH_F11_CAPTURE_ROOT")??"Docs/Phase11/Verification/Captures")+"/Campaign/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");Assert.IsTrue(Bootstrap.Instance.BeginCampaign());yield return Ready();
        }
        IEnumerator Ready()
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<XalkoraFrontier>();north=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&north!=null&&north.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Existing campaign plus F11 adapter");
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
        }
        void EarnNorthAccessFixture()
        {
            var f=world.Canonical.Facts;f.EnableRegionalCampaign();for(int i=0;i<3;i++){f.Regional.clearedEncounters[i]=3;f.Regional.mechanismProgress[i]=3;}f.Regional.airflowMask=5;f.Regional.airflowTouchedMask=7;f.totemMask=7;f.sanctuaryCleared=3;Assert.IsTrue(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));f.coreClaimed=true;f.Validate();
        }
        IEnumerator Walk(Vector3 target)
        {
            var actor=world.Host.Arena.Player;float startDistance=Vector3.ProjectOnPlane(actor.transform.position-target,Vector3.up).magnitude;int limit=Mathf.CeilToInt(startDistance/actor.Settings.MoveSpeed*60*2)+180;int n=0;float progress=startDistance;
            while(Vector3.ProjectOnPlane(actor.transform.position-target,Vector3.up).magnitude>.65f)
            {
                Assert.Less(n++,limit,"Real motor route blocked: "+target+" current="+actor.transform.position);var delta=target-actor.transform.position;actor.Step(new Vector2(delta.x,delta.z).normalized,1f/60);Assert.Greater(actor.transform.position.y,-.5f,"Route must retain physical ground");
                if(n%120==0){float remaining=Vector3.ProjectOnPlane(actor.transform.position-target,Vector3.up).magnitude;Assert.Less(remaining,progress-.1f,"Motor must make progress rather than waiting against collision");progress=remaining;}
                if(n%8==0)yield return null;
            }
        }
        [UnityTest,Timeout(480000)]public IEnumerator CampaignBoundaryRoutesAndAtomicCheckpointPreserveNorthProgress()
        {
            Assert.IsFalse(frontier.Inside);Assert.IsFalse(frontier.CaptureState().visited);EarnNorthAccessFixture();var actor=world.Host.Arena.Player;actor.Teleport(north.GatePosition,Quaternion.identity);Assert.IsTrue(world.Interact());yield return null;Assert.IsTrue(north.Inside);
            foreach(var enemy in Object.FindObjectsByType<Edrath.Enemies.EnemyActor>()){enemy.Brain.enabled=false;enemy.Mover.Stop();}
            actor.Teleport(XalkoraFrontier.Gate,Quaternion.identity);Assert.IsTrue(world.Interact());Assert.IsFalse(frontier.Inside,"Earned Savia alone cannot enter the jungle");Assert.IsFalse(world.Host.Panel.IsOpen,"Jungle gate must not open a Nivoria service");
            // Explicit isolated fixture: validates plumbing, never certifies natural F10 balance or grants real saves.
            Assert.IsTrue(world.Host.Actor.Session.Claim("campaign:f10:frost-core",0,new[]{new ItemStack("quest.nucleus_frost",1)}),"Isolated frost-core fixture reward must be unique and fit the bag");var saved=world.Host.CaptureSnapshot();saved.nivoria.captainDefeated=true;saved.nivoria.meltedMask=7;saved.nivoria.mirrors=16;saved.nivoria.anchorsMask=7;saved.nivoria.cryptSealMask=7;saved.nivoria.regionalSolvedMask=7;saved.nivoria.regionalBossMask=7;saved.nivoria.frostCoreClaimed=true;saved.nivoria.Validate(saved.canonicalVeldrath);north.RestoreFrom(saved);yield return null;actor.Teleport(XalkoraFrontier.Gate,Quaternion.identity);Assert.IsTrue(world.Interact(),"Jungle E entry; panel="+world.Host.Panel.IsOpen+" prompt="+frontier.Prompt+" north="+north.Inside);yield return Wait(()=>frontier.Inside&&!north.Inside,"Single regional owner");yield return null;
            Assert.That(Vector3.Distance(actor.transform.position,XalkoraRoutes.ExteriorEntry),Is.LessThan(.3f));Assert.AreEqual(3,world.Host.Actor.Session.Continent);yield return CaptureArtIfRequested();
            for(int id=0;id<3;id++)
            {
                yield return Walk(XalkoraRoutes.Entrance(id));Assert.IsTrue(world.Interact());Assert.AreEqual(id,frontier.CaptureState().dungeon);yield return null;
                yield return Wait(()=>frontier.Content?.Guardian!=null,"New dungeon content staged");Assert.False(frontier.Content.Guardian.gameObject.activeSelf,"No guardian activation without real mechanisms");
                yield return Walk(XalkoraRoutes.RoomEntry(id)+Vector3.forward*4);yield return Walk(XalkoraRoutes.RoomEntry(id));
                world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/route-"+id+".png");Assert.IsTrue(world.Interact());Assert.AreEqual(-1,frontier.CaptureState().dungeon);
            }
            yield return Walk(XalkoraRoutes.Entrance(3));Assert.IsTrue(world.Interact());Assert.AreEqual(-1,frontier.CaptureState().dungeon,"Temple stays locked without three actual guardians");
            yield return Walk(XalkoraRoutes.Refuge);Assert.IsTrue(frontier.SaveRefuge());var checkpoint=world.Host.Saves.Load();Assert.IsTrue(checkpoint.Success);Assert.IsTrue(checkpoint.Data.inventory.xalkora.inside);Assert.IsFalse(checkpoint.Data.nivoria.inside);Assert.IsTrue(checkpoint.Data.nivoria.frostCoreClaimed);frontier.ValidateRestore(checkpoint.Data);
            Assert.IsTrue(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Return menu");Assert.IsTrue(Bootstrap.Instance.ContinueCampaign());yield return Ready();yield return Wait(()=>frontier.Inside&&!north.Inside&&Vector3.Distance(world.Host.Arena.Player.transform.position,XalkoraRoutes.Refuge)<.4f,"Jungle Continue checkpoint");
            Assert.That(world.Host.Actor.Session.Count("quest.nucleus_frost"),Is.EqualTo(1));Assert.IsFalse(frontier.CaptureState().coreClaimed);yield return Walk(XalkoraRoutes.ExteriorEntry);Assert.IsTrue(world.Interact());yield return Wait(()=>north.Inside&&!frontier.Inside,"Return to existing Nivoria");Assert.AreEqual(2,world.Host.Actor.Session.Continent);Assert.IsTrue(north.CaptureState().frostCoreClaimed);
            File.WriteAllText(folder+"/Result.json","{\"success\":true,\"scope\":\"Acceptance routes and campaign persistence, not final jungle art or full F11 content\",\"walkedDungeonRoutes\":3,\"templeGateEnforced\":true,\"northProgressPreserved\":true}");
        }
        IEnumerator CaptureArtIfRequested()
        {
            if(Environment.GetEnvironmentVariable("EDRATH_F11_ART")!="1")yield break;
            var art=Object.FindAnyObjectByType<XalkoraMapArt>();Assert.NotNull(art);Assert.Greater(art.Models,100);Assert.Greater(art.LeafBlades,1000);
            var rig=world.Host.Arena.Binding.CameraRig;rig.SnapToTarget();yield return null;VeldrathCapture.Render(rig.Output,folder+"/jungle-game-camera.png",1280,720);
            var root=new GameObject("F11_ReviewCamera_TEST_ONLY");var camera=root.AddComponent<Camera>();camera.CopyFrom(rig.Output);camera.enabled=false;camera.aspect=16f/9;camera.fieldOfView=55;camera.farClipPlane=350;
            camera.transform.position=XalkoraRoutes.Origin+new Vector3(30,34,-24);camera.transform.LookAt(XalkoraRoutes.Origin+new Vector3(-4,2,65));VeldrathCapture.Render(camera,folder+"/jungle-overview.png",1600,900);
            camera.transform.position=XalkoraRoutes.Origin+new Vector3(-25,8,75);camera.transform.LookAt(XalkoraRoutes.Origin+new Vector3(-49,0,95));VeldrathCapture.Render(camera,folder+"/jungle-river.png",1600,900);
            camera.transform.position=XalkoraRoutes.Origin+new Vector3(-29,9,186);camera.transform.LookAt(XalkoraRoutes.Origin+new Vector3(-43,7,211));VeldrathCapture.Render(camera,folder+"/jungle-waterfall.png",1600,900);
            camera.transform.position=XalkoraRoutes.Refuge+new Vector3(9,7,-10);camera.transform.LookAt(XalkoraRoutes.Refuge+new Vector3(-3,1,3));VeldrathCapture.Render(camera,folder+"/jungle-refuge.png",1600,900);
            for(int id=0;id<4;id++){camera.transform.position=XalkoraRoutes.Entrance(id)+new Vector3(9,7,-11);camera.transform.LookAt(XalkoraRoutes.Entrance(id)+new Vector3(0,2,3));VeldrathCapture.Render(camera,folder+"/jungle-entrance-"+id+".png",1280,720);camera.transform.position=XalkoraRoutes.RoomOrigin(id)+new Vector3(23,22,-10);camera.transform.LookAt(XalkoraRoutes.RoomOrigin(id)+new Vector3(0,1,35));VeldrathCapture.Render(camera,folder+"/jungle-room-"+id+"-editorial.png",1280,720);}
            Object.Destroy(root);File.WriteAllText(folder+"/ArtComposition.json","{\"models\":"+art.Models+",\"leafBlades\":"+art.LeafBlades+",\"humanApproved\":false,\"scope\":\"Candidate composition; dungeon3 editorial view does not grant gameplay access\"}");
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;Environment.SetEnvironmentVariable("EDRATH_F11_ARCHIPELAGO",oldLayout);}
    }
}


