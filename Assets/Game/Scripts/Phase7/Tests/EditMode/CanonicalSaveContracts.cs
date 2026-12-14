using System;
using System.IO;
using Edrath.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class CanonicalSaveContracts
    {
        string folder, path;
        const string Legacy = "{\"schemaVersion\":1,\"sceneId\":\"veldrath-reference-v001\",\"restPointId\":\"reference-entry\"}";
        [SetUp] public void Setup()
        {
            folder = Path.Combine(Path.GetTempPath(), "EdrathCanonicalSave", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder); path = Path.Combine(folder, "campaign.json");
        }
        // Evidence remains under the test's isolated path; no user checkpoint is deleted.
        [Test] public void LegacyLoadMigratesInMemoryWithoutWritingOrCreatingNarrativeCompletion()
        {
            File.WriteAllText(path, Legacy); var bytes = File.ReadAllBytes(path);
            var read = new SaveStore(path).Load();
            Assert.That(read.Success, Is.True); Assert.That(read.Data.schemaVersion, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(read.Data.canonicalVeldrath, Is.Null);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(bytes)); Assert.That(File.Exists(path + ".bak"), Is.False);
        }
        [Test] public void FirstExplicitSaveKeepsTheExactLegacyCheckpointAsAtomicBackup()
        {
            File.WriteAllText(path, Legacy); var original = File.ReadAllBytes(path); var store = new SaveStore(path);
            var read = store.Load(); read.Data.canonicalVeldrath = new CanonicalVeldrathState(); store.Save(read.Data);
            Assert.That(store.Load().Data.canonicalVeldrath.PreviousDungeonsCompleted, Is.Zero);
            Assert.That(store.Load().Data.canonicalVeldrath.NivoriaUnlocked, Is.False);
            Assert.That(File.ReadAllBytes(path + ".bak"), Is.EqualTo(original));
            Assert.That(JsonUtility.FromJson<SaveData>(File.ReadAllText(path)).schemaVersion, Is.EqualTo(SaveData.CurrentVersion));
        }
        [Test] public void FutureSchemaIsNeverDowngradedThroughAnOlderBackupOrOverwritten()
        {
            File.WriteAllText(path, Legacy.Replace(":1,", ":99,")); File.WriteAllText(path + ".bak", Legacy);
            var before = File.ReadAllBytes(path); var store = new SaveStore(path);
            Assert.That(store.Load().Status, Is.EqualTo(SaveLoadStatus.UnsupportedVersion));
            Assert.Throws<InvalidDataException>(() => store.Save(SaveData.AtRestPoint("world", "entry")));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
        }
        [Test] public void CanonicalEnvelopeMustBeSingleAndCannotHideUnknownNestedVersions()
        {
            var save = SaveData.AtRestPoint("world", "entry"); save.canonicalVeldrathStates = new[] {new CanonicalVeldrathState(),new CanonicalVeldrathState()};
            Assert.Throws<InvalidDataException>(() => new SaveStore(path).Save(save));
            save.canonicalVeldrath = new CanonicalVeldrathState { version = 99 }; File.WriteAllText(path, JsonUtility.ToJson(save));
            Assert.That(new SaveStore(path).Load().Status, Is.EqualTo(SaveLoadStatus.UnsupportedVersion));
        }
        [TestCase(0, false, true, false)] [TestCase(1, true, true, false)] [TestCase(2, true, true, true)]
        public void InvalidStoryRewardRelationshipsAreRejected(int choice,bool freed,bool info,bool core)
        {
            var state = new CanonicalVeldrathState { explorerChoice=choice,explorerFreed=freed,informationReceived=info,coreClaimed=core };
            if(choice==1) state.memoryRecalled=true;
            Assert.Throws<InvalidDataException>(state.Validate);
        }
        [Test] public void RealIntegratedV1CheckpointPreservesInventoryWeaponsAndLegacyEncounters()
        {
            const string source="Docs/Architecture/Evidence/Consolidation_20261117_01/native-integrated-01/campaign-isolated/Campaign/campaign.json";
            Assert.That(File.Exists(source), Is.True, "Historical integrated fixture must exist");
            var bytes=File.ReadAllBytes(source); File.WriteAllBytes(path,bytes);
            var prior=JsonUtility.FromJson<SaveData>(File.ReadAllText(source)); var loaded=new SaveStore(path).Load();
            Assert.That(loaded.Success, Is.True);
            Assert.That(JsonUtility.ToJson(loaded.Data.inventory), Is.EqualTo(JsonUtility.ToJson(prior.inventory)));
            Assert.That(JsonUtility.ToJson(loaded.Data.weapons), Is.EqualTo(JsonUtility.ToJson(prior.weapons)));
            Assert.That(loaded.Data.referenceWorld.completedEncounters, Is.EqualTo(prior.referenceWorld.completedEncounters));
            Assert.That(loaded.Data.canonicalVeldrath, Is.Null); Assert.That(File.ReadAllBytes(source), Is.EqualTo(bytes));
        }
    }
}
