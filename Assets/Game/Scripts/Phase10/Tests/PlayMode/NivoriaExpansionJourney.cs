using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.Weapons;
using Edrath.Enemies;
using UnityEngine.AI;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaExpansionJourney
    {
        string previousRoot,previousAppearance,folder;VeldrathWorldDirector world;NivoriaFrontier frontier;
        IEnumerator Wait(Func<bool> ready,string label){float end=Time.realtimeSinceStartup+120;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder="ArtDirection/candidates/NivoriaExpansion_v001/Evidence/Campaign-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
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

        void Enter(){EarnFixtureAccess();world.Host.Arena.Player.Teleport(frontier.GatePosition,Quaternion.identity);Assert.True(world.Interact());Assert.True(frontier.Inside);frontier.ColdPerSecond=.03f;}
        IEnumerator Walk(Vector3 destination)
        {
            var actor=world.Host.Arena.Player;int steps=0;
            while(Vector3.ProjectOnPlane(actor.transform.position-destination,Vector3.up).magnitude>.65f){Assert.Less(steps++,1600,"Physical route blocked: "+destination+" at "+actor.transform.position);var d=destination-actor.transform.position;actor.Step(new Vector2(d.x,d.z).normalized,1f/60);if(steps%10==0)yield return null;}
        }
        IEnumerator Capture(string id){world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;var stage=world.Host.Arena.GetComponent<ArenaHud>().Canvas.transform.Find("Encounter/Stage").GetComponent<UnityEngine.UI.Text>();Assert.LessOrEqual(stage.preferredHeight,stage.rectTransform.rect.height+1,"Regional HUD must fit: "+id);VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/"+id+".png");}
        [UnityTest,Timeout(600000)]public IEnumerator LandscapedRoutesSuppliesEquipmentThermalAndWeatherUseTheCampaign()
        {
            Enter();yield return null;Assert.NotNull(frontier.Wolf);Assert.True(frontier.Wolf.Mover.Ready,"Real regional navigation");
            // Geometry journey has a separate combat test: remove the sentry through existing vitals.
            frontier.Wolf.Vitals.ApplyInternalDamage(999,Time.time);yield return null;
            yield return Walk(frontier.Shelter+Vector3.left*3+Vector3.back);Assert.True(world.Interact());var bag=world.Host.Actor.Session;
            Assert.That(bag.Count("armor.nivoria"),Is.EqualTo(1));Assert.That(bag.Count("potion.thermal"),Is.EqualTo(3));Assert.True(world.Interact());Assert.That(bag.Count("armor.nivoria"),Is.EqualTo(1),"Supply claim is unique");
            float unprotected=frontier.ExposureRate;Assert.True(bag.EquipArmor("armor.nivoria"));Assert.Less(frontier.ExposureRate,unprotected);
            Assert.True(world.Host.Actor.Use.TryUse("potion.thermal"));yield return Wait(()=>bag.Thermal&&world.Host.Actor.Use.Phase==InventoryUsePhase.Idle&&!world.Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Real tonic consumption");Assert.That(bag.Count("potion.thermal"),Is.EqualTo(2));Assert.Less(frontier.ExposureRate,unprotected*.3f);
            yield return Capture("Shelter");
            for(int i=0;i<4;i++){var p=NivoriaFrontier.RouteMarker(i);yield return Walk(frontier.Shelter+Vector3.forward*(p.z-frontier.Shelter.z));yield return Walk(p);Assert.NotNull(frontier.Prompt);yield return Capture("Route-"+i);yield return Walk(new Vector3(NivoriaFrontier.Origin.x,.05f,p.z));}
            var weather=Object.FindAnyObjectByType<NivoriaWeather>();Assert.NotNull(weather);Assert.That(weather.ParticleBudget,Is.EqualTo(204));Assert.That(weather.VoiceBudget,Is.EqualTo(4));
            Time.timeScale=0;yield return null;Assert.False(weather.Running);Time.timeScale=1;yield return null;Assert.True(weather.Running);
            world.Host.Arena.Player.Teleport(frontier.Shelter,Quaternion.identity);Assert.True(frontier.SaveShelter());var saved=world.Host.Saves.Load();Assert.True(saved.Success,saved.Detail);Assert.True(saved.Data.nivoria.wolfDefeated);Assert.AreEqual("armor.nivoria",saved.Data.inventory.equippedArmor);
        }
        [UnityTest,Timeout(600000)]public IEnumerator GalleryMeltingDrainsPauseCaptainPhasesRewardAndRestore()
        {
            Enter();world.Host.Arena.Player.Teleport(NivoriaFrontier.RouteMarker(0),Quaternion.identity);Assert.True(world.Interact());Assert.True(frontier.InGallery);yield return null;yield return Capture("Gallery-entry");
            for(int i=0;i<3;i++){
                world.Host.Arena.Player.Teleport(NivoriaFrontier.DrainValve(i),Quaternion.identity);Assert.True(world.Interact());
                world.Host.Arena.Player.Teleport(NivoriaFrontier.IceSeal(i),Quaternion.identity);Assert.True(world.Interact());Assert.AreEqual(i,frontier.MeltingIndex);
                if(i==0){Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);Assert.Zero(frontier.CaptureState().meltedMask);Time.timeScale=1;}
                yield return Wait(()=>frontier.MeltingIndex<0,"Timed deshielo");Assert.AreEqual((1<<(i+1))-1,frontier.CaptureState().meltedMask);Assert.Less(frontier.CaptureState().water,.7f);yield return Capture("Gallery-passage-"+i);
                // Real motor traverses the opening after the collider is removed.
                yield return Walk(GalleryPoint(0,20+i*22));yield return Walk(GalleryPoint(0,27+i*22));
            }
            Assert.NotNull(frontier.Captain);Assert.True(frontier.Captain.Mover.Ready);var boss=frontier.Captain;
            world.Host.Arena.Player.Teleport(boss.transform.position+Vector3.back*2.2f,Quaternion.identity);float health=world.Host.Arena.PlayerVitals.Health.Value;
            yield return Wait(()=>boss.Attack.Stage==EnemyAttackStage.Windup,"Captain telegraph");Assert.That(world.Host.Arena.PlayerVitals.Health.Value,Is.EqualTo(health));float elapsed=boss.Attack.Elapsed;
            Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);Assert.That(boss.Attack.Elapsed,Is.EqualTo(elapsed));Assert.That(boss.Attack.Stage,Is.EqualTo(EnemyAttackStage.Windup));Time.timeScale=1;
            yield return Capture("Captain-telegraph");yield return new WaitForSeconds(.2f);Assert.That(world.Host.Arena.PlayerVitals.Health.Value,Is.EqualTo(health),"No damage before advertised preparation");
            boss.Vitals.ApplyInternalDamage(boss.Vitals.Profile.MaximumHealth*.55f,Time.time);yield return Wait(()=>boss.Brain.Phase==2,"Captain phase two");Assert.AreEqual(6,System.Array.FindAll(boss.Definition.Attacks,a=>a.Delivery==EnemyDelivery.Choreography).Length);Assert.NotNull(System.Array.Find(boss.Definition.Attacks,a=>a.Label=="Marea de escarcha"));yield return Capture("Captain-phase-two");
            world.Host.Arena.Player.Teleport(boss.transform.position+Vector3.back*8,Quaternion.identity);
            yield return Wait(()=>boss.Attack.Current!=null&&boss.Attack.Current.MinimumPhase==2&&boss.Attack.Stage==EnemyAttackStage.Windup,"Phase two pattern selected by existing AI");
            boss.Brain.enabled=false;boss.Attack.Cancel();yield return Wait(()=>{boss.Attack.Tick();return boss.Attack.Ready;},"Retained radial cooldown");var tide=System.Array.Find(boss.Definition.Attacks,a=>a.Delivery==EnemyDelivery.Radial&&a.MinimumPhase==2);Assert.NotNull(tide);yield return Wait(()=>boss.Attack.TryBegin(tide,world.Host.Arena.Player.transform.position),"Retained frozen tide legal start");
            int launched=boss.Attack.ProjectilesLaunched;yield return Capture("Captain-tide-windup");yield return Wait(()=>{boss.Attack.Tick();return boss.Attack.ProjectilesLaunched>=launched+8;},"Actual frozen tide projectile volley");Assert.GreaterOrEqual(boss.Attack.ProjectilesLaunched,launched+8);
            boss.Vitals.ApplyInternalDamage(9999,Time.time);yield return null;Assert.True(frontier.CaptureState().captainDefeated);Assert.AreEqual(EnemyAttackStage.Idle,boss.Attack.Stage);
            world.Host.Arena.Player.Teleport(GalleryPoint(0,83),Quaternion.identity);Assert.True(world.Interact());var bag=world.Host.Actor.Session;Assert.True(bag.HasClaimed("campaign:f10:gallery:captain"));int materials=bag.Count("material.region.2");Assert.True(world.Interact());Assert.AreEqual(materials,bag.Count("material.region.2"),"No duplicate captain loot");
            world.Host.Arena.Player.Teleport(NivoriaFrontier.GalleryHearth+Vector3.back*1.4f,Quaternion.identity);Assert.True(frontier.SaveShelter(),"Normal regional rest writes a valid checkpoint");var save=world.Host.Saves.Load().Data;Assert.True(world.Canonical.RestoreSnapshot(save));yield return null;Assert.True(frontier.InGallery);Assert.True(frontier.CaptureState().captainDefeated);Assert.IsNull(frontier.Captain);Assert.Less(Vector3.Distance(world.Host.Arena.Player.transform.position,NivoriaFrontier.GalleryEntry),1);
            world.Host.Arena.Player.Teleport(NivoriaFrontier.GalleryEntry,Quaternion.identity);Assert.True(world.Interact());Assert.False(frontier.InGallery);Assert.True(frontier.Inside);
        }
        static Vector3 GalleryPoint(float x,float z)=>NivoriaFrontier.GalleryOrigin+new Vector3(x,.05f,z);
        [UnityTest,Timeout(360000)]public IEnumerator DeshieloInterruptsOnDistanceDamageAndDeathAndFloodCanBeDrained()
        {
            Enter();var actor=world.Host.Arena.Player;actor.Teleport(NivoriaFrontier.RouteMarker(0),Quaternion.identity);Assert.True(world.Interact());
            actor.Teleport(NivoriaFrontier.IceSeal(0),Quaternion.identity);Assert.True(world.Interact());actor.Teleport(NivoriaFrontier.GalleryEntry,Quaternion.identity);yield return null;Assert.AreEqual(-1,frontier.MeltingIndex);Assert.Zero(frontier.CaptureState().meltedMask);
            actor.Teleport(NivoriaFrontier.IceSeal(0),Quaternion.identity);Assert.True(world.Interact());world.Host.Arena.PlayerVitals.ApplyInternalDamage(1,Time.time);yield return null;Assert.AreEqual(-1,frontier.MeltingIndex);Assert.Zero(frontier.CaptureState().meltedMask);
            yield return Wait(()=>!actor.GetComponent<CharacterActions>().Busy,"Damage recovery");
            for(int i=0;i<2;i++){actor.Teleport(NivoriaFrontier.IceSeal(i),Quaternion.identity);Assert.True(world.Interact());yield return Wait(()=>frontier.MeltingIndex<0,"Uncontrolled deshielo");Assert.AreEqual((1<<(i+1))-1,frontier.CaptureState().meltedMask);}
            Assert.Greater(frontier.CaptureState().water,.7f);float health=world.Host.Arena.PlayerVitals.Health.Value;yield return new WaitForSeconds(1.1f);Assert.Less(world.Host.Arena.PlayerVitals.Health.Value,health);yield return Capture("Gallery-flood-risk");
            yield return Wait(()=>!actor.GetComponent<CharacterActions>().Busy,"Flood hurt recovery before interacting");
            for(int i=0;i<3;i++){actor.Teleport(NivoriaFrontier.DrainValve(i),Quaternion.identity);Assert.True(world.Interact());}Assert.Zero(frontier.CaptureState().water);health=world.Host.Arena.PlayerVitals.Health.Value;yield return new WaitForSeconds(1.1f);Assert.AreEqual(health,world.Host.Arena.PlayerVitals.Health.Value,"Drained chambers stop flood damage");
            var reset=world.Host.CaptureSnapshot();reset.nivoria.meltedMask=reset.nivoria.drainMask=0;reset.nivoria.water=0;frontier.RestoreFrom(reset);yield return null;
            actor.Teleport(NivoriaFrontier.IceSeal(0),Quaternion.identity);Assert.True(world.Interact());world.Host.Arena.PlayerVitals.ApplyInternalDamage(99999,Time.time);yield return null;Assert.AreEqual(-1,frontier.MeltingIndex);Assert.Zero(frontier.CaptureState().meltedMask);
        }
        [UnityTest,Timeout(360000)]public IEnumerator WolfTelegraphCombatPauseAndDeathCancelWithoutBreakingWeapons()
        {
            Enter();yield return null;var wolf=frontier.Wolf;world.Host.Arena.Player.Teleport(wolf.transform.position+Vector3.back*1.3f,Quaternion.identity);
            yield return Wait(()=>wolf.Attack.Stage==EnemyAttackStage.Windup,"Wolf real detection and windup");float health=world.Host.Arena.PlayerVitals.Health.Value;yield return new WaitForSeconds(.15f);Assert.AreEqual(health,world.Host.Arena.PlayerVitals.Health.Value);
            yield return Capture("Wolf-telegraph");yield return Wait(()=>wolf.Attack.Stage==EnemyAttackStage.Recovery,"Wolf readable active window");Assert.LessOrEqual(world.Host.Arena.PlayerVitals.Health.Value,health);
            wolf.Vitals.ApplyInternalDamage(999,Time.time);yield return null;Assert.AreEqual(EnemyState.Dead,wolf.Brain.State);Assert.AreEqual(EnemyAttackStage.Idle,wolf.Attack.Stage);Assert.True(frontier.CaptureState().wolfDefeated);
            var combat=world.Host.Arena.PlayerCombat;foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){combat.UnlockForTraining(kind);yield return Wait(()=>!world.Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Player ready");Assert.True(combat.TryEquip(kind));Assert.True(combat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time));yield return new WaitForSeconds(2);}
            world.Host.Arena.PlayerVitals.ApplyInternalDamage(99999,Time.time);yield return null;float cold=frontier.Exposure;yield return new WaitForSeconds(.15f);Assert.AreEqual(cold,frontier.Exposure);Assert.False(frontier.TryInteract());
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;AudioListener.pause=false;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}Bootstrap.TestPersistenceRoot=previousRoot;AppearanceProfileStore.TestRoot=previousAppearance;}
    }
    public sealed class NivoriaWeatherTests
    {
        [TestCase("wind",8)][TestCase("fire",4)][TestCase("snow",.22f)][TestCase("stepIce",.26f)][TestCase("creak",1.8f)]
        public void OriginalWeatherAudioIsDeterministicBoundedAndHasSoftEnds(string kind,float seconds)
        {var a=NivoriaWeather.Samples(kind,22050,seconds,17);var b=NivoriaWeather.Samples(kind,22050,seconds,17);Assert.AreEqual(a,b);Assert.Less(Mathf.Abs(a[0]),.001f);Assert.Less(Mathf.Abs(a[a.Length-1]),.001f);float peak=0;foreach(var sample in a){Assert.True(float.IsFinite(sample));peak=Mathf.Max(peak,Mathf.Abs(sample));}Assert.Greater(peak,.005f);Assert.LessOrEqual(peak,.7f);}
    }

}
