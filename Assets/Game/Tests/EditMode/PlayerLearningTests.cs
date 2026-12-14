using System;
using System.Collections.Generic;
using System.IO;
using Edrath.InputSystem;
using Edrath.Learning;
using Edrath.Persistence;
using Edrath.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Edrath.Tests
{
    public sealed class PlayerLearningTests
    {
        string root,prefix,controls;
        [SetUp]public void Setup(){root="Docs/PlayerLearning_20261209/Evidence/Contracts-"+Guid.NewGuid().ToString("N");prefix=EdrathOptionsSettings.KeyPrefix;controls=EdrathControlPreferences.StorageKey;EdrathOptionsSettings.KeyPrefix="Edrath.Tests.Learning."+Guid.NewGuid()+".";EdrathControlPreferences.StorageKey=EdrathOptionsSettings.KeyPrefix+"Bindings";}
        [TearDown]public void Cleanup(){foreach(string key in new[]{"TextScale","SkipTutorials","CameraX","CameraY","CameraStickX","CameraStickY","CameraInvert","Bindings"})PlayerPrefs.DeleteKey(EdrathOptionsSettings.KeyPrefix+key);EdrathOptionsSettings.KeyPrefix=prefix;EdrathControlPreferences.StorageKey=controls;}
        public static IEnumerable<string> Lessons(){foreach(var l in LearningCatalogue.Lessons)yield return l.Id;}
        [TestCaseSource(nameof(Lessons))]public void EveryLessonIsShownLearnedAndRestoredExactlyOnce(string id)
        {
            var progress=new LearningProgress();Assert.That(progress.Shown(id),Is.False);Assert.That(progress.MarkShown(id),Is.True);Assert.That(progress.MarkShown(id),Is.False);
            Assert.That(progress.Learn(id),Is.True);Assert.That(progress.Learn(id),Is.False);var restore=new LearningProgress();restore.Restore(progress.Capture());Assert.That(restore.Shown(id)&&restore.Learned(id),Is.True);
        }
        [Test]public void UnknownLessonsAndDuplicateDiscoveriesCannotEnterTheLedger()
        {
            var p=new LearningProgress();Assert.That(p.Learn("future.unknown"),Is.False);Assert.That(p.MarkShown("future.unknown"),Is.False);
            Assert.That(p.Discover("seen:wolf","Bestiario","Criatura avistada","Sólo la observación registrada."),Is.True);Assert.That(p.Discover("seen:wolf","Bestiario","Cambio","No reemplaza el primer hallazgo."),Is.False);
            var snapshot=p.Capture();snapshot.discoveries[0].text="mutación exterior";Assert.That(p.Capture().discoveries[0].text,Is.Not.EqualTo(snapshot.discoveries[0].text));
        }
        [Test]public void FreshGuideContainsNoDiscoveredPeopleEnemiesOrLore(){Assert.That(new LearningProgress().Capture().discoveries,Is.Empty);}
        [Test]public void RestoringWorldNeverForgetsPreviouslyLearnedInstructions()
        {var p=new LearningProgress();p.Learn("move");p.MarkShown("roots");p.RestoreKeepingLessons(new PlayerLearningSaveState());Assert.That(p.Learned("move"),Is.True);Assert.That(p.Shown("roots"),Is.True);Assert.That(p.HasDiscovery("future"),Is.False);}
        [Test]public void UnknownOrMalformedSaveEnvelopesAreRejected()
        {
            var store=new SaveStore(Path.Combine(root,"invalid.json"));var data=SaveData.AtRestPoint("test-scene","test-rest");data.learning=new PlayerLearningSaveState{learned=new[]{"made-up"}};
            Assert.Throws<ArgumentException>(()=>store.Save(data));Assert.That(File.Exists(store.FilePath),Is.False);
        }
        [Test]public void ExistingAtomicStorePreservesLearningAndLoadsLegacyAbsence()
        {
            var store=new SaveStore(Path.Combine(root,"campaign.json"));var old=SaveData.AtRestPoint("test-scene","test-rest");store.Save(old);Assert.That(store.Load().Success,Is.True);Assert.That(store.Load().Data.learning,Is.Null);
            var p=new LearningProgress();p.Learn("move");p.MarkShown("camera");p.Discover("seen:clue","Glosario","Pista encontrada","Texto obtenido al explorar.");old.learning=p.Capture();store.Save(old);
            var loaded=store.Load();Assert.That(loaded.Success,Is.True);var restored=new LearningProgress();restored.Restore(loaded.Data.learning);Assert.That(restored.Learned("move"),Is.True);Assert.That(restored.Shown("camera"),Is.True);Assert.That(restored.HasDiscovery("seen:clue"),Is.True);Assert.That(File.Exists(store.BackupPath),Is.True);
        }
        [Test]public void LiveBindingDisplayUsesOverridesAndOptionalJournalSurvivesNewIds()
        {
            var preview=EdrathControlPreferences.CreatePreview();var action=preview.FindAction("EdrathGameplay/Interact");action.ApplyBindingOverride(0,"<Keyboard>/f");EdrathControlPreferences.Save(preview);
            Assert.That(GuideControls.Display(action,false),Does.Contain("F"));var journal=preview.FindAction("EdrathGameplay/QuestJournal");journal.ApplyBindingOverride(0,"<Keyboard>/k");EdrathControlPreferences.Save(preview);UnityEngine.Object.DestroyImmediate(preview);
            var reloaded=EdrathControlPreferences.CreatePreview();Assert.That(GuideControls.Display(reloaded.FindAction("EdrathGameplay/QuestJournal"),false),Does.Contain("K"));Assert.That(reloaded.FindAction("EdrathGameplay/QuestJournal").bindings[1].effectivePath,Is.EqualTo("<Gamepad>/buttonWest"));UnityEngine.Object.DestroyImmediate(reloaded);
        }
        [Test]public void AccessibilityPreferencesAreClampedAndPersistent()
        {LearningPreferences.SetTextScale(12);Assert.That(LearningPreferences.TextScale,Is.EqualTo(1.4f));LearningPreferences.SetTextScale(-1);Assert.That(LearningPreferences.TextScale,Is.EqualTo(.85f));LearningPreferences.SkipTutorials=true;Assert.That(LearningPreferences.SkipTutorials,Is.True);}
        [Test]public void OlderExplicitWestBindingKeepsPriorityOverNewJournalShortcut()
        {
            var old=EdrathControlPreferences.CreatePreview();old.FindAction("EdrathGameplay/Special").ApplyBindingOverride(1,"<Gamepad>/buttonWest");EdrathControlPreferences.Save(old);UnityEngine.Object.DestroyImmediate(old);
            var loaded=EdrathControlPreferences.CreatePreview();Assert.That(loaded.FindAction("EdrathGameplay/Special").bindings[1].effectivePath,Is.EqualTo("<Gamepad>/buttonWest"));Assert.That(loaded.FindAction("EdrathGameplay/QuestJournal").bindings[1].effectivePath,Is.Empty);UnityEngine.Object.DestroyImmediate(loaded);
        }
        [Test]public void CameraSensitivityRoundTripsWithoutEditingAnAsset()
        {
            var first=ScriptableObject.CreateInstance<Edrath.CameraSystem.ThirdPersonOrbitSettings>();first.MouseSensitivity=new Vector2(.13f,.21f);first.StickSpeed=new Vector2(140,180);first.InvertY=true;LearningPreferences.SaveCamera(first);
            var fresh=ScriptableObject.CreateInstance<Edrath.CameraSystem.ThirdPersonOrbitSettings>();LearningPreferences.ApplyCamera(fresh);Assert.That(fresh.MouseSensitivity,Is.EqualTo(first.MouseSensitivity));Assert.That(fresh.StickSpeed,Is.EqualTo(first.StickSpeed));Assert.That(fresh.InvertY,Is.True);UnityEngine.Object.DestroyImmediate(first);UnityEngine.Object.DestroyImmediate(fresh);
        }
        [Test]public void TrapIsNeverDocumentedAsAConsumableShortcut(){Assert.That(GuideControls.Label("UseItem"),Does.Contain("Trampa"));Assert.That(LearningCatalogue.Find("items").Action,Is.EqualTo("Inventory"));Assert.That(EdrathControlPreferences.ControlsSummary,Does.Contain(": trampa"));}
    }
}
