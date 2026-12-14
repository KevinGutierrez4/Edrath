using Edrath.Enemies;
using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.Weapons;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaEntranceJourney
    {
        string previousRoot,previousAppearance,folder;VeldrathWorldDirector world;NivoriaFrontier frontier;
        IEnumerator Wait(Func<bool> ready,string label){float end=Time.realtimeSinceStartup+120;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder=".phase-work/NivoriaAtlasExpansion_20261207/Evidence/Entrances-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            previousRoot=Bootstrap.TestPersistenceRoot;previousAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot/menu");Assert.IsTrue(Bootstrap.Instance.BeginCampaign());
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative frontier registration");
            world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
        }
        void EarnFixtureAccess()
        {
            var f=world.Canonical.Facts;f.EnableRegionalCampaign();for(int i=0;i<3;i++){f.Regional.clearedEncounters[i]=3;f.Regional.mechanismProgress[i]=3;}f.Regional.airflowMask=5;f.Regional.airflowTouchedMask=7;f.totemMask=7;f.sanctuaryCleared=3;
            Assert.IsTrue(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));f.coreClaimed=true;f.Validate();Assert.IsTrue(f.NivoriaUnlocked);
        }

        IEnumerator Walk(Vector3 target)
        {
            var actor=world.Host.Arena.Player;int steps=0;
            while(Vector3.ProjectOnPlane(actor.transform.position-target,Vector3.up).magnitude>.65f){Assert.Less(steps++,1800,"Blocked entrance/ascent target "+target+" actual "+actor.transform.position);var delta=target-actor.transform.position;actor.Step(new Vector2(delta.x,delta.z).normalized,1f/60);if(steps%10==0)yield return null;}
        }
        void CaptureTown(string name,Vector3 position,Vector3 look)
        {
            var go=new GameObject("TownReviewCamera_TEST_ONLY");var camera=go.AddComponent<Camera>();camera.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);camera.enabled=false;camera.fieldOfView=52;camera.transform.position=NivoriaFrontier.Origin+position;camera.transform.LookAt(NivoriaFrontier.Origin+look);
            VeldrathCapture.Render(camera,folder+"/"+name+".png",1280,720);Object.Destroy(go);
        }
        [UnityTest,Timeout(360000)]public IEnumerator FourEntrancesAndMountainAscentPreservePhysicalCampaignFlow()
        {
            EarnFixtureAccess();var actor=world.Host.Arena.Player;actor.Teleport(frontier.GatePosition,Quaternion.identity);Assert.IsTrue(world.Interact());yield return null;
            foreach(string name in new[]{"NaufragosFrozenShipEntrance","QuietSkyObservatoryEntrance","AncientBearerCryptEntrance","PermafrostExpeditionThreshold"})Assert.NotNull(GameObject.Find(name));
            foreach(string name in new[]{"Model_Ship","Model_Observatory","Model_Crypt"}){var model=GameObject.Find(name);Assert.NotNull(model,"Generated model integrated in cumulative campaign");Assert.AreEqual(0,model.GetComponentsInChildren<Collider>().Length,"Hero art must not replace collision proxies");Assert.IsTrue(model.GetComponentInChildren<MeshRenderer>().enabled);}
            Physics.SyncTransforms();var cryptRoot=GameObject.Find("AncientBearerCryptEntrance");int visibleCryptProps=0;
            foreach(var collision in cryptRoot.GetComponentsInChildren<Collider>(true))if(collision.name=="CarvedWinterSarcophagus")
            {bool covered=false;foreach(var renderer in cryptRoot.GetComponentsInChildren<MeshRenderer>())if(renderer.enabled&&renderer.bounds.Contains(collision.bounds.center)){covered=true;break;}Assert.IsTrue(covered,"Existing side sarcophagus must remain visible, including after consolidation");visibleCryptProps++;}Assert.AreEqual(6,visibleCryptProps);
            var observatory=GameObject.Find("QuietSkyObservatoryEntrance");var telescope=observatory.GetComponentsInChildren<Transform>(true);Transform scope=null;foreach(var t in telescope)if(t.name=="AstronomicalTelescope")scope=t;Assert.NotNull(scope);bool telescopeShown=false;foreach(var renderer in observatory.GetComponentsInChildren<MeshRenderer>())if(renderer.enabled&&renderer.bounds.Contains(scope.position)){telescopeShown=true;break;}Assert.IsTrue(telescopeShown,"Exterior telescope remains visibly represented");
            var names=new[]{"NaufragosFrozenShipEntrance","QuietSkyObservatoryEntrance","PermafrostExpeditionThreshold","AncientBearerCryptEntrance"};
            for(int route=0;route<4;route++){var root=GameObject.Find(names[route]);Assert.NotNull(root.transform.Find("Construction_"+names[route]));Assert.Less(Vector3.Distance(root.transform.localPosition,NivoriaAtlasLayout.Entrance(route)),.001f,"Entrance follows the approved atlas anchor");Assert.Less(Vector2.Distance(NivoriaAtlasLayout.ToUV(NivoriaFrontier.RouteMarker(route)-NivoriaFrontier.Origin),AtlasCatalogue.Load().Region("nivoria").sites[route].uv),.00001f,"Physical marker matches approved atlas");}
            foreach(var name in names)Assert.AreEqual(Vector3.one*1.3f,GameObject.Find(name).transform.localScale,"All four architectural assemblies enlarged uniformly; actor unchanged");
            var exteriorDeck=GameObject.Find("PermafrostExteriorContinuousDeck");Assert.NotNull(exteriorDeck);Assert.NotNull(exteriorDeck.GetComponent<Collider>());Assert.NotNull(GameObject.Find("PermafrostWesternBridgeApron"));
            Assert.IsNull(GameObject.Find("Model_Bridge"),"No decorative winch model blocks the exterior approach");
            for(int i=0;i<4;i++){var rear=GameObject.Find("RearScenery_"+i);Assert.NotNull(rear);Assert.AreEqual(0,rear.GetComponentsInChildren<Collider>().Length,"Scenery never owns route collision");}
            CaptureTown("Map-order",new Vector3(0,480,184),new Vector3(0,0,184.01f));
            for(int i=0;i<4;i++){var p=NivoriaFrontier.RouteMarker(i)-NivoriaFrontier.Origin;actor.Teleport(NivoriaFrontier.RouteMarker(i)+Vector3.back*2,Quaternion.identity);yield return null;CaptureTown("Entrance-"+i,p+new Vector3(i==2?-24:i==0?24:22,12,-23),p+new Vector3(i%2==0?-6:0,6,5));}
            CaptureTown("Naufragos-detail",NivoriaAtlasLayout.Dungeon(0)+new Vector3(13,9,-9),NivoriaAtlasLayout.Dungeon(0)+new Vector3(-9,8,0));CaptureTown("Observatory-detail",NivoriaAtlasLayout.Dungeon(1)+new Vector3(13,13,-13),NivoriaAtlasLayout.Dungeon(1)+new Vector3(0,10,10));CaptureTown("Crypt-detail",NivoriaAtlasLayout.Dungeon(3)+new Vector3(14,9,-18),NivoriaAtlasLayout.Dungeon(3)+new Vector3(0,4,7));
            actor.Teleport(NivoriaFrontier.RouteMarker(2),Quaternion.identity);Assert.IsTrue(world.Interact());Assert.IsTrue(frontier.InPermafrostAscent);yield return null;
            var bridge=GameObject.Find("Model_PermafrostBridge");Assert.NotNull(bridge);Assert.AreEqual(0,bridge.GetComponentsInChildren<Collider>().Length);Assert.NotNull(GameObject.Find("BridgeLongitudinalUnderbeam"));Assert.NotNull(GameObject.Find("AscentRearScenery3D"));var bridgeOrigin=NivoriaFrontier.AscentOrigin-NivoriaFrontier.Origin;CaptureTown("Mountain-bridge",bridgeOrigin+new Vector3(12,7,-10),bridgeOrigin+new Vector3(0,1,6));
            var dressing=GameObject.Find("PermafrostMountainConstruction");Assert.NotNull(dressing);var volumes=dressing.GetComponentsInChildren<NivoriaEntranceVolume>();Assert.GreaterOrEqual(volumes.Length,6);yield return null;float fxClock=volumes[0].Clock;Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(fxClock,volumes[0].Clock,"3D ambient mesh effects freeze while paused");Time.timeScale=1;yield return new WaitForSeconds(.1f);Assert.Greater(volumes[0].Clock,fxClock,"3D effects resume normally");
            Assert.AreEqual(3,System.Array.FindAll(new[]{frontier.AscentSpecter(0),frontier.AscentSpecter(1),frontier.AscentSpecter(2)},e=>e!=null&&e.Definition.Role==EnemyRole.Flying&&e.Mover.Ready).Length);
            Assert.GreaterOrEqual(actor.GetComponent<Edrath.Player.CharacterMotor3D>().Capsule.slopeLimit,10);
            var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="AscentMotorPositiveControl_TEST_ONLY";blocker.transform.position=NivoriaFrontier.AscentOrigin+new Vector3(0,1.5f,6);blocker.transform.localScale=new Vector3(9,3,.4f);Physics.SyncTransforms();
            for(int step=0;step<180;step++){actor.Step(Vector2.up,1f/60);if(step%10==0)yield return null;}Assert.Less(actor.transform.position.z-NivoriaFrontier.AscentOrigin.z,5.7f,"Control wall must stop the actual player motor");blocker.SetActive(false);Object.Destroy(blocker);yield return null;Physics.SyncTransforms();
            for(int i=1;i<NivoriaFrontier.AscentWaypointCount;i++)
            {
                yield return Walk(NivoriaFrontier.AscentWaypoint(i));Assert.Less(Mathf.Abs(actor.transform.position.y-NivoriaFrontier.AscentWaypoint(i).y),.6f,"Actual player reaches ramp height "+i);
                if(i>=2&&i<=4){var ghost=frontier.AscentSpecter(i-2);yield return Wait(()=>ghost.Attack.Stage==EnemyAttackStage.Windup,"Aerial specter telegraphs on the ascent");if(i==2){var p=NivoriaFrontier.AscentWaypoint(i)-NivoriaFrontier.Origin;CaptureTown("Mountain-aerial-combat",p+new Vector3(12,8,-13),p+Vector3.up*1.3f);}float clock=ghost.Attack.Elapsed;Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(clock,ghost.Attack.Elapsed);Time.timeScale=1;if(i==2){ghost.Mover.Suspend(true);var spot=ghost.transform.position+Vector3.left*1.35f;spot.y=NivoriaFrontier.AscentWaypoint(i).y+.05f;actor.Teleport(spot,Quaternion.identity);float hp=ghost.Vitals.Health.Value;var combat=world.Host.Arena.PlayerCombat;combat.UnlockForTraining(WeaponKind.Axe);Assert.IsTrue(combat.TryEquip(WeaponKind.Axe));Assert.IsTrue(combat.TryUse(WeaponMove.Basic,Vector3.right,Time.time));float end=Time.time+4;while(ghost.Vitals.Health.Value>=hp&&Time.time<end)yield return null;Assert.Less(ghost.Vitals.Health.Value,hp,"A real axe swing reaches the hovering specter collider");}ghost.Vitals.ApplyInternalDamage(9999,Time.time);yield return null;int shots=ghost.Attack.ProjectilesLaunched;yield return new WaitForSeconds(.15f);Assert.AreEqual(EnemyAttackStage.Idle,ghost.Attack.Stage);Assert.AreEqual(shots,ghost.Attack.ProjectilesLaunched);}
            }
            Assert.AreEqual(7,frontier.CaptureState().ascentDefeatedMask);Assert.Greater(actor.transform.position.y,19);
            var origin=NivoriaFrontier.AscentOrigin-NivoriaFrontier.Origin;CaptureTown("Mountain-overview",origin+new Vector3(80,65,-25),origin+new Vector3(0,10,60));CaptureTown("Mountain-summit",origin+new Vector3(17,29,96),origin+new Vector3(0,24,120));
            Assert.IsTrue(world.Interact());Assert.IsFalse(frontier.InPermafrostAscent);Assert.AreEqual(2,frontier.CurrentRegionalDungeon);
            actor.Teleport(NivoriaFrontier.FreezeSwitch,Quaternion.identity);Assert.IsTrue(world.Interact());Assert.Greater(frontier.CaptureState().freezeRemaining,19);
            actor.Teleport(NivoriaFrontier.RegionalEntry(2),Quaternion.identity);Assert.IsTrue(world.Interact());Assert.IsTrue(frontier.InPermafrostAscent);float frozen=frontier.CaptureState().freezeRemaining;yield return new WaitForSeconds(.2f);Assert.AreEqual(frozen,frontier.CaptureState().freezeRemaining,"Underground freeze timer does not run during the ascent");
            for(int i=NivoriaFrontier.AscentWaypointCount-2;i>=0;i--)yield return Walk(NivoriaFrontier.AscentWaypoint(i));Assert.IsTrue(world.Interact());Assert.AreEqual(0,frontier.CurrentRegionalDungeon);
            actor.Teleport(NivoriaFrontier.RouteMarker(2),Quaternion.identity);Assert.IsTrue(world.Interact());Assert.IsTrue(frontier.InPermafrostAscent);for(int i=0;i<3;i++)Assert.IsFalse(frontier.AscentSpecter(i)!=null&&frontier.AscentSpecter(i).isActiveAndEnabled&&frontier.AscentSpecter(i).Vitals.Alive);
            actor.Teleport(NivoriaFrontier.AscentOrigin+new Vector3(0,-5,20),Quaternion.identity);yield return null;Assert.Less(Vector3.Distance(actor.transform.position,NivoriaFrontier.AscentEntry+Vector3.forward*3),1,"Ascent fall recovery");yield return Wait(()=>!actor.GetComponent<CharacterActions>().Busy,"Recovery from fall damage");
            actor.Teleport(NivoriaFrontier.AscentRest,Quaternion.identity);Assert.IsTrue(frontier.SaveShelter());Assert.IsTrue(world.Host.Saves.Load().Success);
            Assert.IsTrue(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu");Assert.IsTrue(Bootstrap.Instance.ContinueCampaign());
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&frontier.InPermafrostAscent&&!Bootstrap.Instance.Scenes.IsLoading;},"Mountain Continue");yield return null;
            Assert.AreEqual(7,frontier.CaptureState().ascentDefeatedMask);Assert.Less(Vector3.Distance(world.Host.Arena.Player.transform.position,NivoriaFrontier.AscentRest),1,"Continue restores the actual ascent checkpoint");for(int i=0;i<3;i++)Assert.IsNull(frontier.AscentSpecter(i),"Dead ascent enemies stay cleared after Continue");
            File.WriteAllText(folder+"/Entrances.json","{\"success\":true,\"entrances\":4,\"physicalAscentAndDescent\":true,\"aerialEnemies\":3,\"pause\":true,\"deathCancels\":true,\"fallRecovery\":true,\"saveContinue\":true,\"positiveControl\":true}");
        }

        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;AudioListener.pause=false;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}Bootstrap.TestPersistenceRoot=previousRoot;AppearanceProfileStore.TestRoot=previousAppearance;}
    }
}
