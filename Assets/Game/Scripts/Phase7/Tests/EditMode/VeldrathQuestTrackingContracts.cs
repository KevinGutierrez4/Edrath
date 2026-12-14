using System;
using System.Linq;
using Edrath.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathQuestTrackingContracts
    {
        InventorySession New()=>new InventorySession(_=>0,_=>true,new InventorySaveState());
        VeldrathQuestCatalogue Data=>VeldrathQuestCatalogue.Load();
        [Test]public void TrackedSideQuestSurvivesJsonAndDoesNotGrantProgress()
        {
            var s=New();var q=Data.quests.First(q=>q.type=="Secundaria"&&q.requires.Length==0);var before=s.Capture();
            Assert.That(s.TrackVeldrathQuest(q),Is.True);var restored=New();restored.Restore(JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(s.Capture())));
            Assert.That(restored.TrackedVeldrathQuest,Is.EqualTo(q.id));Assert.That(restored.Experience,Is.EqualTo(before.experience));Assert.That(restored.QuestAccepted(q.id),Is.False);CollectionAssert.AreEqual(before.questFlags,restored.Capture().questFlags);
        }
        [Test]public void UndiscoveredSecretAndLockedMainCannotBeTracked()
        {
            var s=New();Assert.That(s.TrackVeldrathQuest(Data.quests.First(q=>q.type=="Secreto")),Is.False);Assert.That(s.TrackVeldrathQuest(Data.quests.First(q=>q.type=="Principal"&&q.requires.Length>0)),Is.False);Assert.That(string.IsNullOrEmpty(s.TrackedVeldrathQuest),Is.True);
        }
        [Test]public void DiscoveredFragmentCanBeTrackedWithoutAcceptingOrRewardingSecret()
        {
            var s=New();var q=Data.quests.First(q=>q.type=="Secreto"&&q.requires.Length==0);s.RecordVeldrathFact(q.objectives[0].events[0]);Assert.That(s.TrackVeldrathQuest(q),Is.True);Assert.That(s.Experience,Is.Zero);
        }
        [Test]public void OldSavesHaveNoSelectedMissionAndClearingIsExplicit()
        {
            var s=New();s.Restore(JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(new InventorySaveState())));Assert.That(string.IsNullOrEmpty(s.TrackedVeldrathQuest),Is.True);Assert.That(s.TrackVeldrathQuest(Data.quests.First(q=>q.type=="Secundaria")),Is.True);Assert.That(s.TrackVeldrathQuest(null),Is.True);Assert.That(s.TrackedVeldrathQuest,Is.Null);
        }
        [TestCase(161)][TestCase(1000)]public void MalformedTrackedIdIsRejectedByExistingSaveValidation(int length)
        {var state=new InventorySaveState{trackedVeldrathQuest=new string('x',length)};Assert.Throws<ArgumentException>(()=>state.Validate());}
        [Test]public void StoryMilestonesShareRegionalBudgetAndKeepMeaningfulRewards()
        {
            Assert.That(Data.quests.Sum(q=>q.experience),Is.InRange(1100,1500));
            foreach(var q in Data.quests)Assert.That(q.experience,Is.InRange(5,50));
            Edrath.Veldrath.Editor.VeldrathQuestPolishAuthor.AuditEconomy();
        }
    }
}
