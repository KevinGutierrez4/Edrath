#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Persistence;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class WeaponSelectionSaveJourneyTests
    {
        private static IEnumerator Ready(Func<bool> condition)
        { float deadline = Time.realtimeSinceStartup + 30; while (!condition()) { Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline)); yield return null; } yield return null; }
        [UnityTest] public IEnumerator EveryInitialChoiceAndRealRestContinuePreserveWeaponSpecificProgress()
        {
            Bootstrap.TestPersistenceRoot = Path.GetFullPath("Temp/WeaponSelectionJourney/" + Guid.NewGuid().ToString("N"));
            yield return SceneManager.LoadSceneAsync(PhaseOneScenes.Boot, LoadSceneMode.Single);
            yield return Ready(() => Bootstrap.Instance != null && Bootstrap.Instance.State.Phase == GamePhase.MainMenu);
            var boot = Bootstrap.Instance;
            for (int i = 0; i < 4; i++)
            {
                Object.FindAnyObjectByType<MainMenuView>().BeginButton.onClick.Invoke(); yield return null;
                var creator = Object.FindAnyObjectByType<CharacterCreatorView>(); var button = creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == "ChooseWeapon");
                // This retains the historical prototype/training persistence contract.
                // Main-menu campaign choices now have their own integrated F7 journey.
                creator.LaunchCampaign=false;
                for (int choice = 0; choice < i; choice++) button.onClick.Invoke(); Assert.That((int)creator.StartingWeapon, Is.EqualTo(i)); creator.Confirm();
                yield return Ready(() => boot.State.Phase == GamePhase.PrototypeRoom); PreviousCameraRegression.Select();
                var combat = Object.FindAnyObjectByType<WeaponCombat>(); Assert.That((int)combat.Equipped, Is.EqualTo(i)); Assert.That(combat.CaptureState(Time.time).Known.Count(n => n), Is.EqualTo(1));
                Assert.That(combat.Ammunition.Count, Is.EqualTo(30)); Assert.That(File.Exists(boot.Saves.FilePath), Is.False, "Initial selection cannot write a save.");
                Assert.That(boot.Scenes.TryLoadMenu(), Is.True); yield return Ready(() => boot.State.Phase == GamePhase.MainMenu);
            }
            // Start a bow character, enter the real arena, then persist equipment, costs and cooldowns.
            Object.FindAnyObjectByType<MainMenuView>().BeginButton.onClick.Invoke(); yield return null;
            var lastCreator = Object.FindAnyObjectByType<CharacterCreatorView>(); var selector = lastCreator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == "ChooseWeapon");
            lastCreator.LaunchCampaign=false;
            for (int i = 0; i < 3; i++) selector.onClick.Invoke(); lastCreator.Confirm(); yield return Ready(() => boot.State.Phase == GamePhase.PrototypeRoom); PreviousCameraRegression.Select();
            var weapons = Object.FindAnyObjectByType<WeaponCombat>(); var hud = Object.FindAnyObjectByType<WeaponPrototypeHud>(); hud.Arena.Enter(true); yield return null;
            var actor = weapons.GetComponent<Edrath.Player.ProtagonistController>(); actor.BindInput(null, null); var vitals = actor.GetComponent<CharacterVitals>();
            foreach (UpgradeMaterial material in Enum.GetValues(typeof(UpgradeMaterial))) weapons.Progression.GrantFixtureMaterial(material, 1000);
            foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind))) foreach (UpgradeBranch branch in Enum.GetValues(typeof(UpgradeBranch))) Assert.That(weapons.Progression.TryUpgrade(kind, branch, out _), Is.True);
            Assert.That(weapons.TryUse(WeaponMove.Special, Vector3.forward, Time.time), Is.True);
            yield return Ready(() => !actor.GetComponent<CharacterActions>().Busy); vitals.Health.Drain(25, Time.time);
            int arrows = weapons.Ammunition.Count; var rest = Object.FindAnyObjectByType<RestPoint>(); Assert.That(rest.TryRest(out var error), Is.True, error);
            Assert.That(vitals.Health.Value, Is.EqualTo(100), "Rest must restore protagonist, even when seven other Vitals fixtures exist.");
            var saved = boot.Saves.Load().Data.weapons; Assert.That(saved.Levels.All(n => n == 1), Is.True); Assert.That(saved.Arrows, Is.EqualTo(arrows)); Assert.That(saved.SpecialCooldownRemaining[3], Is.GreaterThan(1));
            Assert.That(boot.Scenes.TryLoadMenu(), Is.True); yield return Ready(() => boot.State.Phase == GamePhase.MainMenu);
            Assert.That(boot.TryContinue(), Is.True); yield return Ready(() => boot.State.Phase == GamePhase.PrototypeRoom); PreviousCameraRegression.Select();
            weapons = Object.FindAnyObjectByType<WeaponCombat>(); var restored = weapons.CaptureState(Time.time);
            Assert.That(weapons.Equipped, Is.EqualTo(WeaponKind.Bow)); Assert.That(restored.Arrows, Is.EqualTo(arrows)); Assert.That(restored.Known.All(n => n), Is.True); Assert.That(restored.Levels, Is.EqualTo(saved.Levels)); Assert.That(restored.Materials, Is.EqualTo(saved.Materials));
            Assert.That(weapons.SpecialRemaining(Time.time), Is.GreaterThan(0)); Assert.That(restored.LegendaryQuestCertified.All(n => !n), Is.True);
            Debug.Log("[WEAPON-SAVE] Four real creator choices; rest -> menu -> continue retains 12 upgrades, materials, known weapons, arrows and special cooldown; no legendary quest fabricated.");
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            var cleanup = SceneManager.CreateScene("WeaponSaveJourneyCleanup"); SceneManager.SetActiveScene(cleanup);
            foreach (string path in new[] { PhaseOneScenes.MainMenu, PhaseOneScenes.PrototypeRoom, PhaseOneScenes.Boot }) { var scene = SceneManager.GetSceneByPath(path); if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene); }
            Bootstrap.TestPersistenceRoot = null;
        }
    }
}
#endif
