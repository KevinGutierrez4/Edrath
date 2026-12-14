using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaNaufragosJourney
    {
        string oldSave,oldAppearance,folder;VeldrathWorldDirector world;NivoriaFrontier north;
        IEnumerator Wait(Func<bool> condition,string why){float end=Time.realtimeSinceStartup+300;while(!condition()){Assert.Less(Time.realtimeSinceStartup,end,why);yield return null;}}
        IEnumerator Ready()=>Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();north=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&north!=null&&north.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Campaign ready");
        [UnitySetUp]public IEnumerator Setup()
        {
            folder=".phase-evidence/NivoriaSpatialPlans_20261208/Naufragos-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.True(Bootstrap.Instance.BeginCampaign());yield return Ready();
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
            var facts=world.Canonical.Facts;facts.EnableRegionalCampaign();for(int i=0;i<3;i++){facts.Regional.clearedEncounters[i]=3;facts.Regional.mechanismProgress[i]=3;}facts.Regional.airflowMask=5;facts.Regional.airflowTouchedMask=7;facts.totemMask=7;facts.sanctuaryCleared=3;Assert.True(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));facts.coreClaimed=true;facts.Validate();
            Use(north.GatePosition);Use(NivoriaFrontier.RouteMarker(0));north.ColdPerSecond=0;yield return null;
            yield return Wait(()=>north.FamilyEnemy(1)!=null,"Gallery guardian fixture");north.FamilyEnemy(1).Vitals.ApplyInternalDamage(99999,Time.time);yield return null;
        }
        void Use(Vector3 target){world.Host.Arena.Player.Teleport(target,Quaternion.identity);Physics.SyncTransforms();Assert.True(world.Interact(),"Interaction at "+target);}
        IEnumerator Walk(Vector3 target){var actor=world.Host.Arena.Player;yield return NivoriaSpatialRoutes.Traverse(()=>actor.transform.position,(axis,dt)=>actor.Step(axis,dt),target,()=>world.Host.Arena.PlayerVitals.Health.Restore(999));}
        void Capture(string name,Vector3 p,Vector3 look)
        {
            var go=new GameObject("NaufragosReviewCamera_TEST_ONLY");var camera=go.AddComponent<Camera>();camera.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);camera.enabled=false;camera.fieldOfView=65;camera.transform.position=NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,p);camera.transform.LookAt(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,look));VeldrathCapture.Render(camera,folder+"/"+name+".png",1600,900);Object.Destroy(go);
        }
        [UnityTest,Timeout(420000)]public IEnumerator RoomsFloodVfxAndReturnShortcutPreserveCampaignProgress()
        {
            Assert.True(north.InGallery);var view=Object.FindAnyObjectByType<NivoriaGalleryPresentation>();Assert.NotNull(view);Assert.False(view.ShortcutOpen);Assert.True(view.ShortcutGate.activeSelf);
            foreach(var room in NivoriaSpatialPlans.Get(0).rooms)Assert.NotNull(GameObject.Find("SpatialRoom_0_"+room.key));Assert.NotNull(GameObject.Find("MainRoof_0"));
            Capture("01-Boarding",new Vector3(0,4,-1),new Vector3(0,4,20));
            for(int i=0;i<2;i++)
            {
                Use(NivoriaFrontier.IceSeal(i));Assert.AreEqual(i,north.MeltingIndex);yield return null;
                if(i==0){float clock=view.Clock;Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(clock,view.Clock,"Pause freezes all gallery shader and particle clocks");Assert.AreEqual(0,north.CaptureState().meltedMask);Time.timeScale=1;Capture("02-Melting",new Vector3(-1,3,14),new Vector3(-6,2,19));}
                yield return Wait(()=>north.MeltingIndex<0,"Real timed melting");Assert.AreEqual((1<<(i+1))-1,north.CaptureState().meltedMask,"Completion must not be confused with cancellation");Assert.True(world.Host.Arena.PlayerVitals.Alive);world.Host.Arena.PlayerVitals.Health.Restore(999);
                if(i==0){world.Host.Arena.Player.Teleport(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,new Vector3(0,.05f,22)),Quaternion.identity);yield return Walk(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,new Vector3(5,.05f,22)));yield return Walk(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,new Vector3(5,.05f,32)));yield return Walk(NivoriaFrontier.IceSeal(1)+Vector3.back*1.4f);}
            }
            yield return null;Assert.True(view.Danger);Assert.Greater(north.CaptureState().water,.7f);Capture("03-Flood",new Vector3(0,4,29),new Vector3(1,2,46));
            world.Host.Arena.Player.Teleport(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,new Vector3(-9,.05f,32)),Quaternion.identity);yield return Walk(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,new Vector3(-7.9f,.65f,37)));Assert.Greater(world.Host.Arena.Player.transform.position.y,.6f,"Real controller reaches the dry side deck");float dryHealth=world.Host.Arena.PlayerVitals.Health.Value;yield return new WaitForSeconds(1.25f);Assert.AreEqual(dryHealth,world.Host.Arena.PlayerVitals.Health.Value,"Flood cannot damage feet on a dry elevated platform");
            Assert.IsNull(north.Captain,"Third passage must actually melt before Captain spawns");
            yield return Wait(()=>!world.Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Recover from flood damage");int damageEvents=world.Host.Arena.PlayerVitals.DamageEvents;Use(NivoriaFrontier.IceSeal(2));Assert.AreEqual(2,north.MeltingIndex);
            yield return Wait(()=>north.MeltingIndex<0,"Flood damage cancels unsafe melting");Assert.AreEqual(3,north.CaptureState().meltedMask);Assert.Greater(world.Host.Arena.PlayerVitals.DamageEvents,damageEvents);
            yield return Wait(()=>!world.Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Recover before opening drainage");Use(NivoriaFrontier.DrainValve(1));Use(NivoriaFrontier.DrainValve(0));Use(NivoriaFrontier.DrainValve(2));yield return Wait(()=>view.Water<=.01f,"Drain state reaches presentation");Assert.False(view.Danger,"Real drainage clears presentation warning");
            Use(NivoriaFrontier.IceSeal(2));Assert.AreEqual(2,north.MeltingIndex);yield return Wait(()=>north.MeltingIndex<0,"Safe third deshielo");Assert.AreEqual(7,north.CaptureState().meltedMask);Assert.NotNull(north.Captain);north.Captain.Attack.Cancel();north.Captain.gameObject.SetActive(false);
            north.Captain.gameObject.SetActive(true);north.Captain.Vitals.ApplyInternalDamage(99999,Time.time);yield return Wait(()=>view.ShortcutOpen,"Captain clearance unlocks return route");Assert.False(view.ShortcutGate.activeSelf);
            world.Host.Arena.Player.Teleport(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,new Vector3(0,.05f,47)),Quaternion.identity);yield return Walk(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,new Vector3(-5,.05f,47)));yield return Walk(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,new Vector3(-5,.05f,53)));yield return Walk(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,new Vector3(0,.05f,58)));world.Host.Arena.Player.Teleport(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,new Vector3(0,.05f,69)),Quaternion.identity);yield return Walk(NivoriaFrontier.GalleryOrigin+NivoriaSpatialPlans.LegacyPoint(0,new Vector3(0,.16f,77)));
            Capture("04-CaptainChamber",new Vector3(0,4,70),new Vector3(0,5,85));
            var origin=NivoriaFrontier.GalleryOrigin;var actor=world.Host.Arena.Player;actor.Teleport(NivoriaFrontier.GalleryBossPoint,Quaternion.identity);var plan=NivoriaSpatialPlans.Get(0);yield return Walk(origin+new Vector3(60,1.1f,plan.Room(plan.boss).position.z));Assert.Greater(actor.transform.position.y,.7f,"Real controller climbs the return ramp");yield return Walk(origin+new Vector3(60,1.1f,plan.Room(plan.entry).position.z));yield return Walk(NivoriaFrontier.GalleryEntry);
            actor.Teleport(NivoriaFrontier.GalleryHearth,Quaternion.identity);Assert.True(north.SaveShelter());Assert.True(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu");Assert.True(Bootstrap.Instance.ContinueCampaign());yield return Ready();yield return Wait(()=>north.InGallery,"Continue in gallery");yield return Wait(()=>{view=Object.FindAnyObjectByType<NivoriaGalleryPresentation>();return view!=null&&view.ShortcutOpen;},"Cleared flag restores shortcut without a new save field");Assert.AreEqual(7,north.CaptureState().meltedMask);Assert.True(north.CaptureState().captainDefeated);
            var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);float aliveClock=view.Clock;yield return Wait(()=>view.Clock>aliveClock+.05f,"Live clock positive control before death");
            world.Host.Arena.PlayerVitals.ApplyInternalDamage(99999,Time.time);yield return null;float stopped=view.Clock;yield return new WaitForSeconds(.2f);Assert.AreEqual(stopped,view.Clock,"Death freezes gallery effect simulation");
            File.WriteAllText(folder+"/Naufragos.json","{\"success\":true,\"rooms\":4,\"realMelting\":true,\"floodAndDrain\":true,\"physicalReturnRoute\":true,\"pause\":true,\"death\":true,\"saveContinue\":true}");
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;AudioListener.pause=false;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}
