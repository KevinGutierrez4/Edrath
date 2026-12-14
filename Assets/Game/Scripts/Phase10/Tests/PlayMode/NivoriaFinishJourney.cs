using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Exploration;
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
    public sealed class NivoriaFinishJourney
    {
        string oldRoot,oldAppearance,folder;VeldrathWorldDirector world;NivoriaFrontier frontier;
        IEnumerator Wait(Func<bool> predicate,string label){float end=Time.realtimeSinceStartup+100;while(!predicate()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup(){folder="ArtDirection/candidates/NivoriaFinish_v001/Evidence/Campaign-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldRoot=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.True(Bootstrap.Instance.BeginCampaign());yield return Ready();
            var f=world.Canonical.Facts;f.EnableRegionalCampaign();for(int i=0;i<3;i++){f.Regional.clearedEncounters[i]=3;f.Regional.mechanismProgress[i]=3;}f.Regional.airflowMask=5;f.Regional.airflowTouchedMask=7;f.totemMask=7;f.sanctuaryCleared=3;Assert.True(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));f.coreClaimed=true;f.Validate();Interact(frontier.GatePosition);Assert.True(frontier.Inside);frontier.ColdPerSecond=.01f;frontier.Wolf.Vitals.ApplyInternalDamage(999,Time.time);yield return null;}
        IEnumerator Ready(){yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative services");world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);}
        void Interact(Vector3 p){world.Host.Arena.Player.Teleport(p+Vector3.back*1.4f,Quaternion.identity);Physics.SyncTransforms();Assert.True(world.Interact(),"Interaction at "+p);}
        IEnumerator Walk(Vector3 p){int count=0;var actor=world.Host.Arena.Player;while(Vector3.ProjectOnPlane(actor.transform.position-p,Vector3.up).magnitude>.8f){Assert.Less(count++,1600,"Blocked route "+p+" at "+actor.transform.position);var d=p-actor.transform.position;actor.Step(new Vector2(d.x,d.z).normalized,1f/60);if(count%10==0)yield return null;}}
        IEnumerator Capture(string id){world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;NivoriaDiagnosticCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/"+id+".png");}
        [UnityTest,Timeout(360000)]public IEnumerator FamiliesSupportCoordinationAndUniqueRewards()
        {
            var knight=frontier.FamilyEnemy(0);var priest=frontier.FamilyEnemy(4);Assert.NotNull(knight);Assert.NotNull(priest);
            foreach(var enemy in frontier.RegionalEnemies){enemy.Brain.enabled=false;enemy.Attack.Cancel();enemy.Mover.Stop();}
            world.Host.Arena.Player.Teleport(NivoriaFrontier.Origin+Vector3.forward*5,Quaternion.identity);
            knight.Vitals.ApplyInternalDamage(40,Time.time);float hp=knight.Vitals.Health.Value;
            yield return Wait(()=>priest.GetComponent<NivoriaRegionalPose>().SupportPreparing,"Priest announces healing");
            Time.timeScale=0;yield return new WaitForSecondsRealtime(.3f);Assert.AreEqual(hp,knight.Vitals.Health.Value,"Paused support cannot heal");Time.timeScale=1;
            yield return Wait(()=>knight.Vitals.Health.Value>hp,"Support actually heals");Assert.AreEqual(hp+8,knight.Vitals.Health.Value);
            int xp=world.Host.Actor.Session.Capture().experience;knight.Vitals.ApplyInternalDamage(999,Time.time);yield return null;
            Assert.AreEqual(1,frontier.CaptureState().familyDefeatedMask&1);Assert.True(world.Host.Actor.Session.HasClaimed("campaign:f10:family:0"));
            Assert.True(knight.gameObject.activeInHierarchy,"Death pose remains visible");Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);Assert.True(knight.gameObject.activeInHierarchy);Time.timeScale=1;yield return new WaitForSeconds(1);Assert.False(knight.gameObject.activeInHierarchy,"Finished corpse presentation retires");int after=world.Host.Actor.Session.Capture().experience;Assert.AreEqual(xp+160,after);yield return null;Assert.AreEqual(after,world.Host.Actor.Session.Capture().experience);
            yield return Capture("Finish-regional-knight-and-priest");
        }
        [UnityTest,Timeout(360000)]public IEnumerator MutuallyExclusiveCacheAndSecondaryCheckpointSurviveContinue()
        {
            Interact(NivoriaFrontier.SecondaryHearth(2));Assert.AreEqual(2,frontier.CaptureState().checkpoint);
            Interact(NivoriaFrontier.RouteMarker(0));Assert.NotNull(frontier.FamilyEnemy(1));
            Interact(NivoriaFrontier.CachePoint(0));Assert.Zero(frontier.CaptureState().cacheChoices,"Protected loot cannot be stolen");
            Interact(NivoriaFrontier.CachePoint(0)+Vector3.forward*4);Assert.AreEqual(2,NivoriaFinishRules.Choice(frontier.CaptureState().cacheChoices,0));
            Assert.True(world.Host.Actor.Session.HasClaimed("campaign:f10:cache:0"));
            Interact(NivoriaFrontier.GalleryEntry);Interact(NivoriaFrontier.SecondaryHearth(2));
            Assert.True(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu");Assert.True(Bootstrap.Instance.ContinueCampaign());yield return Ready();
            yield return Wait(()=>Vector3.Distance(world.Host.Arena.Player.transform.position,NivoriaFrontier.SecondaryHearth(2))<2,"Restore warp completed");Assert.AreEqual(2,frontier.CaptureState().checkpoint);Assert.AreEqual(2,NivoriaFinishRules.Choice(frontier.CaptureState().cacheChoices,0));Assert.Less(Vector3.Distance(world.Host.Arena.Player.transform.position,NivoriaFrontier.SecondaryHearth(2)),2);
        }
        [UnityTest,Timeout(360000)]public IEnumerator CurvedRoomsKeepMechanismsGroundedAndShortcutsOpen()
        {
            Interact(NivoriaFrontier.RouteMarker(1));var start=NivoriaFrontier.RegionalOrigin(1);
            foreach(var local in new[]{new Vector3(0,0,12),new Vector3(6,0,25),new Vector3(6,0,32),new Vector3(0,0,35),new Vector3(-6,0,48)})yield return Walk(start+local);
            for(int i=0;i<3;i++)Assert.True(Physics.Raycast(NivoriaFrontier.Mechanism(1,i)+Vector3.up*2,Vector3.down,4),"Mechanism floor "+i);
            foreach(int i in new[]{0,1,1,2})Interact(NivoriaFrontier.Mechanism(1,i));
            world.Host.Arena.Player.Teleport(start+new Vector3(10.8f,.05f,20),Quaternion.identity);yield return Walk(start+new Vector3(10.8f,0,30));
            yield return Capture("Finish-observatory-curved-room");
        }
        [UnityTest,Timeout(360000)]public IEnumerator ConsolidatedChunksRetainInteractiveGeometryAndExteriorWarmth()
        {
            var landscape=Object.FindAnyObjectByType<NivoriaLandscape>();Assert.Greater(landscape.CombinedSources,100);Assert.Greater(landscape.CombinedGroups,10);
            var cache=landscape.GetComponentsInChildren<NivoriaCacheView>(true);Assert.AreEqual(4,cache.Length);foreach(var item in cache)Assert.NotNull(item.Lid.GetComponentInChildren<MeshRenderer>());
            world.Host.Arena.Player.Teleport(NivoriaFrontier.SecondaryHearth(3),Quaternion.identity);yield return null;Assert.IsNotNull(frontier.Prompt);Interact(NivoriaFrontier.SecondaryHearth(3));Assert.AreEqual(3,frontier.CaptureState().checkpoint);
            yield return Capture("Finish-northern-refuge");
        }
        [UnityTest,Timeout(600000)]public IEnumerator FourWeaponsDamageEveryRegionalFamilyWithoutDuplicateHits()
        {
            frontier.enabled=false;foreach(var e in frontier.RegionalEnemies){e.Attack.Cancel();e.Brain.enabled=false;e.Mover.Stop();e.gameObject.SetActive(false);}
            var bag=world.Host.Actor.Session;Assert.True(bag.Claim("fixture:finish:level11",InventorySaveState.RequiredExperience(11),Array.Empty<ItemStack>()));for(int i=0;i<10;i++)Assert.True(bag.Allocate(i%4));
            var combat=world.Host.Arena.PlayerCombat;var player=world.Host.Arena.Player;
            foreach(Edrath.Weapons.WeaponKind weapon in Enum.GetValues(typeof(Edrath.Weapons.WeaponKind)))for(int kind=0;kind<6;kind++){
                var profile=NivoriaFamilies.Profile(kind);var home=NivoriaFrontier.Origin+new Vector3(0,.05f,57);var enemy=NivoriaRegionalActors.Spawn(profile,frontier.transform.parent,home,world.Host.Arena,(ulong)(333000+kind));yield return null;
                enemy.Brain.enabled=false;enemy.Attack.Cancel();enemy.Mover.Stop();player.Teleport(home+Vector3.back*1.3f,Quaternion.identity);player.Step(Vector2.zero,.02f);Physics.SyncTransforms();world.Host.Arena.PlayerVitals.RestoreAtRest();combat.UnlockForTraining(weapon);Assert.True(combat.TryEquip(weapon));
                float hp=enemy.Vitals.Health.Value;Assert.True(combat.TryUse(Edrath.Weapons.WeaponMove.Basic,(enemy.Muzzle-combat.Muzzle).normalized,Time.time),combat.LastMessage);yield return Wait(()=>!combat.ActiveAttack,"Real weapon recovery");yield return Wait(()=>enemy.Vitals.DamageEvents>0,weapon+" hits "+kind);
                Assert.Less(enemy.Vitals.Health.Value,hp);Assert.AreEqual(1,enemy.Vitals.DamageEvents,"One attack, one receiver event");File.AppendAllText(folder+"/WeaponFamilyDamage.csv",weapon+","+kind+","+(hp-enemy.Vitals.Health.Value).ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"\n");
                enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);Object.Destroy(profile.DirectionalArt);Object.Destroy(profile.Vitals);Object.Destroy(profile);combat.World.ClearTransients();yield return new WaitForSeconds(.4f);
            }
        }
        [UnityTest,Timeout(360000)]public IEnumerator LegacyBalanceCreditUsesEarnedLedgerAndCannotRepeat()
        {
            var bag=world.Host.Actor.Session;Assert.False(bag.HasClaimed("campaign:f10:wolf"));Assert.True(bag.Claim("campaign:f10:wolf",30,Array.Empty<ItemStack>()));int xp=bag.Experience;
            var snapshot=world.Host.CaptureSnapshot();snapshot.nivoria.balanceRevision=0;frontier.ValidateRestore(snapshot);frontier.RestoreFrom(snapshot);
            yield return Wait(()=>frontier.CaptureState().balanceRevision==1,"Earned reward migration");Assert.AreEqual(xp+90,bag.Experience);Assert.False(bag.HasClaimed("campaign:f10:balance-revision1:gallery:captain"),"Unplayed bosses grant nothing");
            snapshot=world.Host.CaptureSnapshot();snapshot.nivoria.balanceRevision=0;frontier.RestoreFrom(snapshot);yield return Wait(()=>frontier.CaptureState().balanceRevision==1,"Repeated old revision");Assert.AreEqual(xp+90,bag.Experience);
        }
        [UnityTest,Timeout(360000)]public IEnumerator RegionalAttackReservationSeparatesNearbyPreparations()
        {
            frontier.enabled=false;foreach(var e in frontier.RegionalEnemies){e.Brain.enabled=false;e.Attack.Cancel();e.Mover.Stop();}
            var knight=frontier.FamilyEnemy(0);var priest=frontier.FamilyEnemy(4);var p=NivoriaFrontier.Origin+new Vector3(0,.05f,90);Assert.True(knight.Mover.Warp(p));Assert.True(priest.Mover.Warp(p+Vector3.right*2));world.Host.Arena.Player.Teleport(p+Vector3.forward*1.8f,Quaternion.identity);Physics.SyncTransforms();yield return null;
            var target=world.Host.Arena.Player.transform.position;Assert.True(knight.Attack.TryBegin(knight.Definition.Attacks[0],target));Assert.False(priest.Attack.CanUse(priest.Definition.Attacks[0],target),"Two nearby windups cannot overlap");knight.Attack.Cancel();Assert.True(priest.Attack.CanUse(priest.Definition.Attacks[0],target),"Cancellation releases the regional turn");Time.timeScale=0;Assert.False(priest.Attack.TryBegin(priest.Definition.Attacks[0],target));Time.timeScale=1;
        }
        [UnityTest,Timeout(360000)]public IEnumerator ConversationCancelsAnEnemyPreparationAndCheckpointReloadDoesNotAccumulateProfiles()
        {
            var enemy=frontier.FamilyEnemy(0);var player=world.Host.Arena.Player;player.Teleport(enemy.transform.position+Vector3.back*1.6f,Quaternion.identity);Physics.SyncTransforms();Assert.True(enemy.Attack.TryBegin(enemy.Definition.Attacks[0],player.transform.position));Interact(NivoriaFrontier.NpcPoint(0));Assert.True(world.Host.Panel.IsOpen);yield return null;Assert.AreEqual(EnemyAttackStage.Idle,enemy.Attack.Stage,"Opening dialogue releases preparations");world.Host.Panel.Close();yield return null;
            int Count(){int n=0;foreach(var profile in Resources.FindObjectsOfTypeAll<EnemyDefinition>())if(profile.Id!=null&&profile.Id.StartsWith("nivoria:",StringComparison.Ordinal))n++;return n;}
            int before=Count();for(int i=0;i<3;i++){frontier.RestoreFrom(world.Host.CaptureSnapshot());yield return null;yield return null;yield return null;Assert.LessOrEqual(Count(),before,"Restored regional profiles are released, cycle "+i);}
        }
        [UnityTest,Timeout(360000)]public IEnumerator EnemySilhouetteAtlasAndAttackPreparationReview()
        {
            frontier.enabled=false;foreach(var e in frontier.RegionalEnemies){e.Brain.enabled=false;e.Attack.Cancel();e.Mover.Stop();}
            NivoriaSilhouetteCapture.Render(folder+"/EnemyPolish");
            var enemy=frontier.FamilyEnemy(0);var player=world.Host.Arena.Player;
            var place=NivoriaFrontier.Origin+new Vector3(0,.05f,90);Assert.True(enemy.Mover.Warp(place));
            player.Teleport(place+Vector3.forward*1.6f,Quaternion.identity);Physics.SyncTransforms();yield return null;
            Assert.True(enemy.Attack.TryBegin(enemy.Definition.Attacks[0],player.transform.position));
            float start=Time.time,health=world.Host.Arena.PlayerVitals.Health.Value;
            while(Time.time-start<.55f){enemy.Attack.Tick();yield return null;}
            Assert.AreEqual(EnemyAttackStage.Windup,enemy.Attack.Stage);Assert.AreEqual(health,world.Host.Arena.PlayerVitals.Health.Value);
            NivoriaSilhouetteCapture.Enemy(enemy,world.Host.Arena.Binding.CameraRig.Output,folder+"/EnemyPolish-knight-windup-visible.png");
            Time.timeScale=0;yield return null;var body=enemy.GetComponent<EnemyPresentation>().BodyRenderer;var frozen=body.transform.localPosition;float elapsed=enemy.Attack.Elapsed;
            yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(elapsed,enemy.Attack.Elapsed);Assert.Less(Vector3.Distance(frozen,body.transform.localPosition),.0001f);Assert.AreEqual(health,world.Host.Arena.PlayerVitals.Health.Value);Time.timeScale=1;
            // Move outside the announced sector before impact; no melee damage may follow the target.
            player.Teleport(place+Vector3.forward*5,Quaternion.identity);Physics.SyncTransforms();
            while(enemy.Attack.Elapsed<enemy.Definition.Attacks[0].Windup+.1f){enemy.Attack.Tick();yield return null;}
            Assert.AreEqual(health,world.Host.Arena.PlayerVitals.Health.Value);NivoriaSilhouetteCapture.Enemy(enemy,world.Host.Arena.Binding.CameraRig.Output,folder+"/EnemyPolish-knight-missed-strike-visible.png");
            enemy.Attack.Cancel();Assert.AreEqual(EnemyAttackStage.Idle,enemy.Attack.Stage);Assert.False(enemy.Attack.Ready);
            yield return new WaitForSeconds(enemy.Definition.Attacks[0].Cooldown+.1f);
            player.Teleport(place+Vector3.forward*1.6f,Quaternion.identity);Physics.SyncTransforms();Assert.True(enemy.Attack.TryBegin(enemy.Definition.Attacks[0],player.transform.position));enemy.Vitals.ApplyInternalDamage(9999,Time.time);Assert.AreEqual(EnemyAttackStage.Idle,enemy.Attack.Stage);yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;AudioListener.pause=false;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldRoot;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}

