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
    public sealed class NivoriaFrontierJourney
    {
        string previousRoot,previousAppearance,folder;VeldrathWorldDirector world;NivoriaFrontier frontier;
        IEnumerator Wait(Func<bool> ready,string label){float end=Time.realtimeSinceStartup+120;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder="ArtDirection/candidates/Phase10Start_v001/Evidence/Campaign-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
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
        [UnityTest,Timeout(360000)]public IEnumerator EarnedTravelPhysicalRouteShelterSaveContinueAndReturnUseSameCampaign()
        {
            var actor=world.Host.Arena.Player;actor.Teleport(frontier.GatePosition+Vector3.up*.05f,Quaternion.identity);Assert.IsTrue(world.Interact());Assert.IsFalse(frontier.Inside,"New campaign stays locked");
            EarnFixtureAccess();var combat=world.Host.Arena.PlayerCombat;Assert.IsTrue(combat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time));yield return Wait(()=>!actor.GetComponent<CharacterActions>().Busy,"Attack recovery before travel");Assert.Greater(combat.World.ActiveShots,0,"Live projectile is the positive control for transition cleanup");var inventory=UnityEngine.JsonUtility.ToJson(world.Host.Actor.Session.Capture());Assert.IsTrue(world.Interact());Assert.IsTrue(frontier.Inside);Assert.That(combat.World.ActiveShots,Is.Zero,"No player projectile survives crossing the frontier");Assert.That(Vector3.Distance(actor.transform.position,frontier.Arrival),Is.LessThan(.2f));yield return null;
            // Drive the real motor to the shelter; visuals do not own movement.
            int steps=0;while(Vector3.ProjectOnPlane(actor.transform.position-frontier.Shelter,Vector3.up).magnitude>1){Assert.Less(steps++,900,"Physical snowy route must be traversable");var delta=frontier.Shelter-actor.transform.position;actor.Step(new Vector2(delta.x,delta.z).normalized,1f/60);if(steps%12==0)yield return null;}
            Assert.That(actor.transform.position.y,Is.InRange(-.2f,.3f));Assert.IsTrue(world.Interact());var saved=world.Host.Saves.Load();Assert.IsTrue(saved.Success,saved.Detail);Assert.IsTrue(saved.Data.nivoria.inside);Assert.That(saved.Data.nivoria.checkpoint,Is.EqualTo(1));Assert.That(saved.Data.inventory.items.Length,Is.GreaterThan(0));
            yield return null;VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/Nivoria-refuge.png");
            Assert.IsTrue(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu");Assert.IsTrue(Bootstrap.Instance.ContinueCampaign());
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&frontier.Inside&&Vector3.Distance(world.Host.Arena.Player.transform.position,frontier.Shelter)<1;},"Continue restores actual Nivoria shelter");
            var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;actor=world.Host.Arena.Player;actor.BindInput(null,null);var restoredInventory=world.Host.Actor.Session.Capture();Assert.AreEqual(2,restoredInventory.continent);restoredInventory.continent=1;
            // A save contributor can add an empty, unvisited region envelope without granting inventory.
            // Normalize only that validated empty envelope on test-local snapshots; retain the full item/XP/equipment comparison.
            var expectedInventory=JsonUtility.FromJson<InventorySaveState>(inventory);if((expectedInventory.xalkoraStates?.Length??0)==0&&(restoredInventory.xalkoraStates?.Length??0)>0){Assert.AreEqual(1,restoredInventory.xalkoraStates.Length);Assert.IsFalse(restoredInventory.xalkoraStates[0].visited);Assert.IsFalse(restoredInventory.xalkoraStates[0].inside);Assert.DoesNotThrow(()=>restoredInventory.xalkoraStates[0].Validate(false));restoredInventory.xalkoraStates=expectedInventory.xalkoraStates;}
            Assert.That(JsonUtility.ToJson(restoredInventory),Is.EqualTo(inventory),"Travel does not reset or grant inventory");
            actor.Teleport(frontier.Arrival,Quaternion.identity);Assert.IsTrue(world.Interact());Assert.IsFalse(frontier.Inside);Assert.That(Vector3.Distance(actor.transform.position,frontier.GatePosition+Vector3.back*4+Vector3.up*.05f),Is.LessThan(.2f));
            // Loading the old mainland checkpoint must honor its rest position, not force the frontier.
            var mainland=saved.Data;mainland.nivoria=new NivoriaState{visited=true};Assert.IsTrue(world.Canonical.RestoreSnapshot(mainland));yield return null;Assert.IsFalse(frontier.Inside);Assert.That(Vector3.Distance(actor.transform.position,world.RestPoints[0].transform.position),Is.LessThan(1));
            File.WriteAllText(folder+"/Summary.json","{\"lockedNewGame\":true,\"earnedFixtureTravel\":true,\"physicalWalk\":true,\"shelterSaveContinue\":true,\"return\":true,\"inventoryPreserved\":true}");
        }
        [UnityTest,Timeout(240000)]public IEnumerator ExposurePauseRecoveryAndDeathRespectExistingVitals()
        {
            EarnFixtureAccess();var actor=world.Host.Arena.Player;actor.Teleport(frontier.GatePosition+Vector3.up*.05f,Quaternion.identity);Assert.IsTrue(world.Interact());yield return new WaitForSeconds(.25f);Assert.Greater(frontier.Exposure,0);
            float exposure=frontier.Exposure;Time.timeScale=0;yield return new WaitForSecondsRealtime(.15f);Assert.That(frontier.Exposure,Is.EqualTo(exposure));Time.timeScale=1;
            actor.Teleport(frontier.Shelter,Quaternion.identity);yield return new WaitForSeconds(.4f);Assert.Less(frontier.Exposure,exposure);
            var snapshot=world.Host.CaptureSnapshot();snapshot.nivoria.cold=100;snapshot.nivoria.checkpoint=0;frontier.RestoreFrom(snapshot);yield return null;float hp=world.Host.Arena.PlayerVitals.Health.Value;int events=world.Host.Arena.PlayerVitals.DamageEvents;yield return new WaitForSeconds(1.15f);Assert.Less(world.Host.Arena.PlayerVitals.Health.Value,hp);Assert.That(world.Host.Arena.PlayerVitals.DamageEvents-events,Is.InRange(1,2),"Cold damage uses readable one-second ticks, not a hit every frame");
            world.Host.Arena.PlayerVitals.ApplyInternalDamage(99999,Time.time);exposure=frontier.Exposure;yield return new WaitForSeconds(.15f);Assert.That(frontier.Exposure,Is.EqualTo(exposure));Assert.IsFalse(frontier.TryInteract());
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;AudioListener.pause=false;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}Bootstrap.TestPersistenceRoot=previousRoot;AppearanceProfileStore.TestRoot=previousAppearance;}
    }
}
