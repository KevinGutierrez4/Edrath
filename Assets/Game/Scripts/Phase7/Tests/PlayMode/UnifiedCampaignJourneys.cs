using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Mandate;
using Edrath.Persistence;
using Edrath.Phase5;
using Edrath.Phase6;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class UnifiedCampaignJourneys
    {
        Bootstrap boot;VeldrathWorldDirector world;InventoryDemoHost host;string root;
        IEnumerator Wait(Func<bool> ready,string name)
        {float until=Time.realtimeSinceStartup+30;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),name);yield return null;}}
        [UnitySetUp] public IEnumerator Setup()
        {
            CanonicalVeldrathContent.UseHistoricalReferenceHarness=true;
            Time.timeScale=1;root=Path.GetFullPath("Docs/Architecture/Evidence/Consolidation_20261117_01/TestSaves/"+Guid.NewGuid().ToString("N"));
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;InventoryDemoHost.PersistenceRootOverride=Path.Combine(root,"diagnostic");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Menu();boot=Bootstrap.Instance;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Menu();}Bootstrap.TestPersistenceRoot=null;AppearanceProfileStore.TestRoot=null;InventoryDemoHost.PersistenceRootOverride=null;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;yield return null;}
        IEnumerator Menu()=>Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Menu ready");
        IEnumerator NewGame(WeaponKind kind)
        {
            Object.FindAnyObjectByType<MainMenuView>().BeginButton.onClick.Invoke();yield return null;
            var creator=Object.FindAnyObjectByType<CharacterCreatorView>();Assert.That(creator.LaunchCampaign,Is.True);
            var choose=creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="ChooseWeapon");
            for(int i=0;i<(int)kind;i++)choose.onClick.Invoke();creator.ConfirmButton.onClick.Invoke();
            yield return World();
        }
        IEnumerator World()
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&!boot.Scenes.IsLoading;},"Integrated world readiness");
            host=world.Host;world.AutomaticEncounters=false;host.Arena.Binding.OrbitControl.enabled=false;host.Arena.Player.BindInput(null,null);yield return null;
        }
        void At(Vector3 point){host.Arena.Player.Teleport(point+Vector3.up*.035f,Quaternion.identity);Physics.SyncTransforms();}
        [UnityTest] public IEnumerator NativeParityRunsIntegratedGameplayBeforeBuild()
        {yield return VeldrathNativeVerification.RunUnifiedInTests(Path.Combine(root,"acceptance"));}
        [UnityTest] public IEnumerator CampaignExplorationContinuesButNewCharacterDoesNotInheritOldSlot()
        {
            const string site="veldrath.reference.herb.1";
            yield return NewGame(WeaponKind.Staff);
            yield return Wait(()=>host.CaptureSnapshot().exploration!=null,"Existing atlas contributes to unified snapshot");
            var ground=Object.FindAnyObjectByType<VeldrathGround>();At(ground.At(new Vector2(3,8)));
            yield return Wait(()=>Array.IndexOf(host.CaptureSnapshot().exploration.discoveredSites,site)>=0,"Actual position discovers reference herb");
            // The automatic GDD order is kept pending and must also survive the checkpoint.
            At(world.RestPoints[0].transform.position);Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Menu();yield return null;Object.FindAnyObjectByType<MainMenuView>().ContinueButton.onClick.Invoke();yield return World();
            yield return Wait(()=>host.CaptureSnapshot().exploration!=null,"Continued atlas ready");Assert.That(Array.IndexOf(host.CaptureSnapshot().exploration.discoveredSites,site),Is.GreaterThanOrEqualTo(0));Assert.That(host.Mandate.Session.PendingOrder,Is.Not.Null);
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Menu();yield return null;yield return NewGame(WeaponKind.Bow);
            yield return Wait(()=>host.CaptureSnapshot().exploration!=null,"New atlas ready");Assert.That(Array.IndexOf(host.CaptureSnapshot().exploration.discoveredSites,site),Is.EqualTo(-1),"Fresh identity must not read old campaign exploration from disk");
        }
        [UnityTest] public IEnumerator EightExistingRolesExecuteRealAttacksAndSharedFxOnReferenceTerrain()
        {
            yield return NewGame(WeaponKind.Staff);var ground=Object.FindAnyObjectByType<VeldrathGround>();var fx=Object.FindAnyObjectByType<CombatFxDirector>();
            Assert.That(host.Arena.StartNextWave(),Is.True);foreach(var sentry in host.Arena.Actors){sentry.Brain.enabled=false;sentry.Mover.Stop();}
            foreach(EnemyRole role in Enum.GetValues(typeof(EnemyRole)))
            {
                host.Arena.HostileWorld.ClearTransients();host.Actor.GetComponent<CombatStatusReceiver>().Clear();host.Arena.PlayerVitals.RestoreAtRest();host.Arena.Player.BindInput(null,null);
                var enemy=host.Arena.Spawn(host.Arena.Profiles.Single(p=>p.Role==role),ground.At(new Vector2(0,16)),Quaternion.identity);enemy.Brain.enabled=false;enemy.Mover.Stop();EnemyActor ally=null;
                var attack=enemy.Definition.Attacks.First(a=>a.MinimumPhase==1&&(role!=EnemyRole.Support||a.Delivery==EnemyDelivery.HealAllies));
                if(role==EnemyRole.Support){ally=host.Arena.Spawn(host.Arena.Profiles.Single(p=>p.Role==EnemyRole.Normal),ground.At(new Vector2(1.3f,16)),Quaternion.identity);ally.Brain.enabled=false;ally.Mover.Stop();ally.Vitals.Receive(new DamageHit(15,sourceTeam:1,point:ally.Muzzle));}
                float distance=Mathf.Min(attack.Range-.05f,Mathf.Max(1.4f,attack.MinimumRange+.5f));At(ground.At(new Vector2(enemy.transform.position.x,enemy.transform.position.z-distance)));yield return null;yield return null;
                fx.Clear();int release=fx.ReleaseSignals,damage=host.Arena.PlayerVitals.DamageEvents,heals=host.Arena.SupportPulses;
                float beginDeadline=Time.realtimeSinceStartup+8;
                while(!enemy.Attack.TryBegin(attack,host.Actor.transform.position))
                {Assert.That(Time.realtimeSinceStartup,Is.LessThan(beginDeadline),role+" configured attack reservation, CanUse="+enemy.Attack.CanUse(attack,host.Actor.transform.position));yield return null;}
                Assert.That(fx.ReleaseSignals,Is.EqualTo(release),"Windup is not a release");
                // The fixture disables autonomous brains, so it must drive their
                // existing attack state machine explicitly, as the F4 harness does.
                float deadline=Time.realtimeSinceStartup+8;
                while(fx.ReleaseSignals==release){enemy.Attack.Tick();Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),"Execution event "+role);yield return null;}
                Assert.That(fx.ReleaseSignals,Is.EqualTo(release+1),"One execution cue "+role);
                if(role==EnemyRole.Support)yield return Wait(()=>host.Arena.SupportPulses==heals+1,"Real ally healing on terrain");
                else {yield return Wait(()=>host.Arena.PlayerVitals.DamageEvents>damage,"Actual contact on terrain "+role);Assert.That(host.Arena.PlayerVitals.DamageEvents,Is.EqualTo(damage+1),"One damage event "+role);}
                if(role==EnemyRole.Afflicter)Assert.That(host.Actor.GetComponent<CombatStatusReceiver>().Poisoned,Is.True);
                enemy.Attack.Cancel();enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);if(ally!=null){ally.gameObject.SetActive(false);Object.Destroy(ally.gameObject);}yield return null;
            }
        }
        [UnityTest] public IEnumerator DiagnosticsAreOptInReachableAndKeepTrainingIsolated()
        {
            yield return null;var trial=Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name=="StartPhaseFourDemo");Assert.That(trial.IsInteractable(),Is.False);
            var toggle=Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name=="ShowDiagnostics");toggle.onClick.Invoke();yield return null;Assert.That(trial.IsInteractable(),Is.True);
            var corners=new Vector3[4];trial.GetComponent<RectTransform>().GetWorldCorners(corners);var centre=(corners[0]+corners[2])*.5f;
            Assert.That(RectTransformUtility.RectangleContainsScreenPoint(toggle.GetComponent<RectTransform>(),centre),Is.False,"Toggle must not intercept combat entry");
            var weapons=JsonUtility.ToJson(boot.WeaponState);trial.onClick.Invoke();yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseFourScenes.CombatDemo,"Opt-in combat diagnostic");yield return null;
            Assert.That(boot.IsWorldCampaign,Is.False);Assert.That(boot.InCombatDemo,Is.True);Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Menu();yield return null;Assert.That(JsonUtility.ToJson(boot.WeaponState),Is.EqualTo(weapons));
        }
        [UnityTest] public IEnumerator CampaignArsenalCannotGrantFixturesOrTeleportToTraining()
        {
            yield return NewGame(WeaponKind.Staff);var hud=host.Arena.Binding.GetComponent<WeaponPrototypeHud>();Assert.That(hud,Is.Not.Null);var at=host.Actor.transform.position;
            hud.Arena.Enter(false);Assert.That(host.Actor.transform.position,Is.EqualTo(at));Assert.That(hud.Arena.RequestStrike(),Is.False);Assert.That(host.Arena.PlayerCombat.Known(WeaponKind.Axe),Is.False);
            hud.OpenArsenal();yield return null;var view=Object.FindAnyObjectByType<WeaponArsenalView>();Assert.That(view,Is.Not.Null);
            var buttons=view.GetComponentsInChildren<UnityEngine.UI.Button>();Assert.That(buttons.Any(b=>b.name=="GrantTrialMaterials"||b.name=="RefillArrows"||b.name=="EnterMelee"||b.name=="EnterRanged"),Is.False);
            Assert.That(buttons.Single(b=>b.name=="UpgradeOffensive").interactable,Is.False);Assert.That(buttons.Single(b=>b.name=="EquipAxe").interactable,Is.False);Assert.That(host.Actor.Session.Count("material.coins"),Is.Zero);view.Close();yield return null;
            Assert.That(host.Arena.Player.InputSuspended,Is.False);
        }
        [UnityTest] public IEnumerator EachStartingWeaponRemainsExclusiveAndRestoresThroughMainMenu()
        {
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
            {
                yield return NewGame(kind);
                Assert.That(boot.IsWorldCampaign&&host.IsCampaign,Is.True);Assert.That(boot.InCombatDemo,Is.False);
                Assert.That(host.Saves,Is.SameAs(boot.CampaignSaves));Assert.That(host.Mandate.Session,Is.SameAs(boot.Mandate));
                Assert.That(host.Arena.PlayerCombat.Equipped,Is.EqualTo(kind));
                foreach(WeaponKind other in Enum.GetValues(typeof(WeaponKind)))Assert.That(host.Arena.PlayerCombat.Known(other),Is.EqualTo(other==kind),"No training unlock: "+other);
                Assert.That(host.Actor.Session.Count("material.coins"),Is.Zero);Assert.That(host.Actor.Session.Count("potion.health"),Is.EqualTo(2));
                Assert.That(host.Mandate.Session.FragmentReceived,Is.True);Assert.That(host.Arena.PlayerCombat.CaptureState(Time.time).LegendaryQuestCertified.All(x=>!x),Is.True);
                Assert.That(host.Actor.Session.Consume("potion.health",1),Is.True);At(world.RestPoints[0].transform.position);
                Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);var appearance=boot.Character.Copy();appearance.Name="Perfil posterior";AppearanceProfileStore.Save(appearance);
                Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Menu();yield return null;
                Assert.That(boot.IsWorldCampaign,Is.False);var menu=Object.FindAnyObjectByType<MainMenuView>();Assert.That(menu.ContinueButton.interactable,Is.True);menu.ContinueButton.onClick.Invoke();yield return World();
                Assert.That(host.Actor.Session.Count("potion.health"),Is.EqualTo(1),"No starter duplication");Assert.That(host.Arena.PlayerCombat.Equipped,Is.EqualTo(kind));Assert.That(boot.Character.Name,Is.Not.EqualTo("Perfil posterior"),"Checkpoint owns character");
                Assert.That(Vector3.Distance(host.Actor.transform.position,world.RestPoints[0].transform.position),Is.LessThan(.15f));
                Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Menu();yield return null;
            }
        }
        [UnityTest] public IEnumerator LegacyImportsAreExplicitAndPreserveSourceBytes()
        {
            var old=SaveData.AtRestPoint(PhaseOneScenes.PrototypeId,PhaseOneScenes.RestPointId);old.character=new CharacterIdentity{Name="Legado"};old.weapons=WeaponSaveState.New(WeaponKind.Bow,13);old.inventory=new InventorySaveState();
            boot.Saves.Save(old);byte[] source=File.ReadAllBytes(boot.Saves.FilePath);
            Assert.That(boot.ContinueCampaign(),Is.False);Assert.That(boot.ImportLegacyCampaign(false),Is.True);yield return World();
            Assert.That(host.Actor.Session.Count("potion.health"),Is.Zero,"Import never adds fresh starter");Assert.That(boot.Character.Name,Is.EqualTo("Legado"));Assert.That(host.Arena.PlayerCombat.Ammunition.Count,Is.EqualTo(13));Assert.That(File.Exists(boot.CampaignSaves.FilePath),Is.False);
            At(world.RestPoints[0].transform.position);Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);Assert.That(File.ReadAllBytes(boot.Saves.FilePath),Is.EqualTo(source));
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Menu();yield return null;
            var refStore=new SaveStore(Path.Combine(root,"Phase7Reference","inventory-trial.json"));var reference=boot.CampaignSaves.Load().Data;reference.weapons.Arrows=9;refStore.Save(reference);var refBytes=File.ReadAllBytes(refStore.FilePath);
            Assert.That(boot.ImportLegacyCampaign(true),Is.True);yield return World();Assert.That(host.Arena.PlayerCombat.Ammunition.Count,Is.EqualTo(9));Assert.That(File.ReadAllBytes(refStore.FilePath),Is.EqualTo(refBytes));Assert.That(File.ReadAllBytes(boot.Saves.FilePath),Is.EqualTo(source));
        }
        [UnityTest] public IEnumerator ServicesAndFiveEncountersUseExistingActorsAndStableRewards()
        {
            yield return NewGame(WeaponKind.Staff);Assert.That(host.Sources.Count,Is.EqualTo(14));Assert.That(host.Arena.Waves.Length,Is.EqualTo(5));
            var roles=host.Arena.Waves.SelectMany(w=>w.Enemies).Select(e=>e.Role).Distinct().ToArray();Assert.That(roles.Length,Is.EqualTo(8));
            foreach(var wave in host.Arena.Waves)foreach(var spawn in wave.Enemies)if(spawn.Role!=EnemyRole.Flying)Assert.That(NavMesh.SamplePosition(spawn.Position,out _,.75f,NavMesh.AllAreas),Is.True,"Navigable "+spawn.Role);
            foreach(var kind in new[]{ResourceSourceKind.Merchant,ResourceSourceKind.Blacksmith})
            {
                var source=host.Sources.Single(s=>s.Kind==kind);At(source.transform.position+Vector3.back*.9f);yield return null;
                Assert.That(source.InReach(host.Actor),Is.True,"Service reach/LOS "+kind);Assert.That(host.Interact(),Is.True,"Open actual service "+kind+" nearest="+host.Nearest()?.Kind+" busy="+host.Actor.GetComponent<CharacterActions>().Action+" suspended="+host.Arena.Player.InputSuspended+" modal="+host.Panel.IsOpen);Assert.That(host.Panel.IsOpen&&host.Arena.Player.InputSuspended,Is.True);host.Stations.Close();Assert.That(host.Arena.Player.InputSuspended,Is.False);
            }
            for(int i=0;i<5;i++)
            {
                At(world.EncounterTriggers[i]);Assert.That(host.Arena.StartNextWave(),Is.True);
                foreach(var enemy in host.Arena.Actors){enemy.Brain.enabled=false;enemy.Vitals.ReceiveAt(new DamageHit(100000,host.Actor.gameObject,1,(ulong)(i+1)),Time.time);}
                yield return Wait(()=>host.Arena.State!=ArenaState.Fighting,"Actual deaths complete encounter "+i);Assert.That(world.CompletedEncounters,Is.EqualTo(i+1));
            }
            int coins=host.Actor.Session.Count("material.coins");Assert.That(coins,Is.GreaterThan(0));At(world.RestPoints[1].transform.position);Assert.That(world.TryRest(world.RestPoints[1],out var error),Is.True,error);
            Assert.That(world.LoadSaved(),Is.True);Assert.That(world.CompletedEncounters,Is.EqualTo(5));Assert.That(host.Actor.Session.Count("material.coins"),Is.EqualTo(coins));Assert.That(host.Arena.StartNextWave(),Is.False);
            var invalid=host.Saves.Load().Data;invalid.referenceWorld.completedEncounters=-1;Assert.That(world.RestoreWorldSnapshot(invalid),Is.False);Assert.That(world.CompletedEncounters,Is.EqualTo(5));
        }
        [UnityTest] public IEnumerator SharedFxSixCursesDecisionAndRestoreDoNotReplayPresentation()
        {
            yield return NewGame(WeaponKind.Axe);var director=Object.FindAnyObjectByType<CombatFxDirector>();var cue=host.Mandate.GetComponent<MandateCueBinding>();
            Assert.That(director,Is.Not.Null);Assert.That(cue.Ready,Is.True);Assert.That(cue.Pool,Is.SameAs(director.Pool));Assert.That(Object.FindObjectsByType<CombatFxPool>().Length,Is.EqualTo(1));
            Assert.That(world.TryExplorerDecision(),Is.True);Assert.That(host.Mandate.Decide(MandateChoice.Resist),Is.True);Assert.That(world.TryExplorerDecision(),Is.False);
            yield return null;yield return null;Assert.That(cue.ActivationAccepted,Is.GreaterThan(0));Assert.That(host.Mandate.Session.HasConsequence("explorer-information-obtained"),Is.True);
            foreach(CurseEffect effect in Enum.GetValues(typeof(CurseEffect)))
            {
                host.Mandate.Session.Restore(new MandateSaveState{fragmentReceived=true});host.Arena.PlayerVitals.RestoreAtRest();yield return null;int before=cue.ActivationAccepted;
                Assert.That(host.Mandate.Apply("fixture:integrated:"+effect,0,effect),Is.True);Assert.That(host.Mandate.Session.Has(effect),Is.True);
                yield return Wait(()=>cue.ActivationAccepted>before,"C1 dispatched "+effect);Assert.That(cue.ActivationAccepted,Is.EqualTo(before+1),"Exactly one C1 "+effect);
                float clock=cue.Pool.SimulationClock;Time.timeScale=0;yield return null;yield return null;Assert.That(cue.Pool.SimulationClock,Is.EqualTo(clock));Time.timeScale=1;
                int mitigated=cue.MitigationAccepted;Assert.That(host.Mandate.Mitigate("fixture:mitigate:"+effect,.25f),Is.True);yield return null;yield return null;
                bool reducible=effect==CurseEffect.NumbHands||effect==CurseEffect.ForcedExhaustion||effect==CurseEffect.ExposedMark||effect==CurseEffect.BrokenVision;
                Assert.That(cue.MitigationAccepted,Is.EqualTo(mitigated+(reducible?1:0)),"C2 only for actual reduction "+effect);
                At(world.RestPoints[0].transform.position);yield return Wait(()=>!host.Actor.GetComponent<CharacterActions>().Busy,"Pain/hurt recovery before legal rest");Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);int activated=cue.ActivationAccepted,decisions=host.Mandate.Session.DecisionCount;Assert.That(world.LoadSaved(),Is.True);float restoredHealth=host.Arena.PlayerVitals.Health.Value;yield return null;yield return null;Assert.That(cue.ActivationAccepted,Is.EqualTo(activated),"No activation replay from save (natural expiry remains valid)");Assert.That(host.Mandate.Session.DecisionCount,Is.EqualTo(decisions));Assert.That(host.Arena.PlayerVitals.Health.Value,Is.EqualTo(restoredHealth),"No pain replay");
            }
        }
    }
}
