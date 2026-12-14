using System;
using System.IO;
using Edrath.Persistence;
using Edrath.Exploration;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalProgressContracts
    {
        const string Fixture = "Docs/Phase9/Evidence/Audit_20261119_01/baseline-campaign-01/isolated-campaign/Campaign/campaign.json";
        string folder, path;
        [SetUp] public void Setup()
        {
            folder = Path.GetFullPath("Docs/Phase9/Evidence/SaveContracts/" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, "campaign.json");
        }

        SaveData LoadActualLegacy()
        {
            Assert.That(File.Exists(Fixture), Is.True, "Actual F7 native run is required");
            var bytes = File.ReadAllBytes(Fixture);
            File.WriteAllBytes(path, bytes);
            var old = JsonUtility.FromJson<SaveData>(File.ReadAllText(Fixture));
            Assert.That(old.canonicalVeldrath.version, Is.EqualTo(1), "Frozen old executable fixture");
            var loaded = new SaveStore(path).Load();
            Assert.That(loaded.Success, Is.True, loaded.Detail);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(bytes), "Continue is read-only");
            Assert.That(File.Exists(path + ".bak"), Is.False);
            Assert.That(JsonUtility.ToJson(loaded.Data.inventory), Is.EqualTo(JsonUtility.ToJson(old.inventory)));
            Assert.That(JsonUtility.ToJson(loaded.Data.weapons), Is.EqualTo(JsonUtility.ToJson(old.weapons)));
            Assert.That(JsonUtility.ToJson(loaded.Data.character), Is.EqualTo(JsonUtility.ToJson(old.character)));
            Assert.That(JsonUtility.ToJson(loaded.Data.mandate), Is.EqualTo(JsonUtility.ToJson(old.mandate)));
            return loaded.Data;
        }

        [Test] public void ActualF7WinAndCoreMigrateWithoutInventingPreviousDungeonWins()
        {
            var saved = LoadActualLegacy(); var facts = saved.canonicalVeldrath;
            Assert.That(facts.version, Is.EqualTo(CanonicalVeldrathState.CurrentVersion));
            Assert.That(facts.BossDefeated && facts.coreClaimed && facts.sliceSanctuaryAccess, Is.True);
            facts.EnableRegionalCampaign();
            Assert.That(facts.PreviousDungeonsCompleted, Is.Zero);
            Assert.That(facts.NivoriaUnlocked, Is.False);
            Assert.That(facts.Regional.mechanismProgress, Is.EqualTo(new int[3]));
            Assert.That(facts.Regional.clearedEncounters, Is.EqualTo(new int[3]));
            var original = File.ReadAllBytes(path); new SaveStore(path).Save(saved);
            Assert.That(File.ReadAllBytes(path + ".bak"), Is.EqualTo(original));
            Assert.That(new SaveStore(path).Load().Data.canonicalVeldrath.coreClaimed, Is.True);
        }

        [Test] public void LegacyCoreClosesRegionOnlyAfterAllThreeActualDungeonFactsWithoutAnotherCoreGrant()
        {
            var saved = LoadActualLegacy(); var before = JsonUtility.ToJson(saved.inventory);
            var facts = saved.canonicalVeldrath; facts.EnableRegionalCampaign();
            for (int i = 0; i < 3; i++)
            {
                facts.Regional.mechanismProgress[i] = 3; facts.Regional.clearedEncounters[i] = 3;
                if(i==2){facts.Regional.airflowMask=5;facts.Regional.airflowTouchedMask=7;}
                facts.Validate();
                Assert.That(facts.PreviousDungeonsCompleted, Is.EqualTo(i + 1));
                Assert.That(facts.RegionCompleted, Is.EqualTo(i == 2));
            }
            Assert.That(JsonUtility.ToJson(saved.inventory), Is.EqualTo(before), "Facts never grant inventory rewards");
            var copy = facts.Copy();
            copy.Regional.clearedEncounters[0] = 2;
            Assert.That(copy.RegionCompleted, Is.False);
            Assert.That(facts.RegionCompleted, Is.True, "Snapshot arrays must be independent");
        }

        [Test] public void FreshCampaignHasNoLegacySanctuaryBypassOrProgress()
        {
            var facts = new CanonicalVeldrathState(); facts.EnableRegionalCampaign(); facts.Validate();
            Assert.That(facts.sliceSanctuaryAccess, Is.False);
            Assert.That(facts.PreviousDungeonsCompleted, Is.Zero);
            Assert.That(facts.BossDefeated || facts.RegionCompleted || facts.coreClaimed, Is.False);
        }

        [Test] public void GuardianCompletionWithoutItsResolvedMechanismIsRejected()
        {
            var facts = new CanonicalVeldrathState(); facts.EnableRegionalCampaign();
            facts.Regional.clearedEncounters[1] = 3;
            Assert.Throws<InvalidDataException>(facts.Validate);
            facts.Regional.mechanismProgress[1] = 3; facts.Validate();
            facts.Regional.clearedEncounters = new int[4];
            Assert.Throws<InvalidDataException>(facts.Validate);
        }

        [Test] public void FutureRegionalVersionCannotFallBackToOlderBackupOrOverwriteFile()
        {
            var saved = LoadActualLegacy(); File.Copy(path, path + ".bak");
            saved.canonicalVeldrath.EnableRegionalCampaign(); saved.canonicalVeldrath.Regional.version = 99;
            File.WriteAllText(path, JsonUtility.ToJson(saved)); var before = File.ReadAllBytes(path);
            var store = new SaveStore(path);
            Assert.That(store.Load().Status, Is.EqualTo(SaveLoadStatus.UnsupportedVersion));
            Assert.Throws<InvalidDataException>(() => store.Save(SaveData.AtRestPoint("world", "entry")));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
        }

        [Test] public void LegacyVersionCannotSmuggleRegionalProgress()
        {
            var facts = new CanonicalVeldrathState { version = 1, sliceSanctuaryAccess = true, regionalStates = new[] {new VeldrathRegionalState()} };
            Assert.Throws<InvalidDataException>(facts.MigrateLegacySlice);
        }

        [Test] public void AtlasHonorsLegacyBossOnlyAfterRealLocalPrerequisitesAndIsIdempotent()
        {
            var facts = LoadActualLegacy().canonicalVeldrath; var atlas = new ExplorationSession();
            Assert.That(VeldrathAtlasProgress.Apply(facts, atlas), Is.False);
            facts.EnableRegionalCampaign();
            for (int i = 0; i < 3; i++)
            {
                facts.Regional.mechanismProgress[i] = 3; facts.Regional.clearedEncounters[i] = 3;
                if(i==2){facts.Regional.airflowMask=5;facts.Regional.airflowTouchedMask=7;}
                Assert.That(VeldrathAtlasProgress.Apply(facts, atlas), Is.True);
                Assert.That(atlas.Completed("veldrath.dungeon." + (i + 1)), Is.True);
                Assert.That(atlas.Completed("veldrath.dungeon.4"), Is.EqualTo(i == 2));
                Assert.That(atlas.Available("nivoria"), Is.EqualTo(i == 2));
            }
            var before = JsonUtility.ToJson(atlas.Capture());
            Assert.That(VeldrathAtlasProgress.Apply(facts, atlas), Is.False);
            Assert.That(JsonUtility.ToJson(atlas.Capture()), Is.EqualTo(before));
        }
    }
}
