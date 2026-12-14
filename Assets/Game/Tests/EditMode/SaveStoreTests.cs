using System;
using System.IO;
using Edrath.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class SaveStoreTests
    {
        private SaveStore store;
        [SetUp] public void SetUp()
        {
            string root=Path.GetFullPath(Path.Combine("Temp","EdrathPhase1Tests",Guid.NewGuid().ToString("N")));
            store=new SaveStore(Path.Combine(root,"rest-point.json"));
        }
        [Test] public void MissingSaveDoesNotWriteAnything()
        {
            Assert.That(store.Load().Status,Is.EqualTo(SaveLoadStatus.NotFound));
            Assert.That(Directory.Exists(Path.GetDirectoryName(store.FilePath)),Is.False);
        }
        [Test] public void SaveRoundTripPreservesStableIds()
        {
            store.Save(SaveData.AtRestPoint("fixture-room","fixture-rest"));
            var result=store.Load();
            Assert.That(result.Status,Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(result.Data.sceneId,Is.EqualTo("fixture-room"));
            Assert.That(result.Data.restPointId,Is.EqualTo("fixture-rest"));
            Assert.That(File.Exists(store.FilePath+".tmp"),Is.False);
        }
        [Test] public void SecondSaveRetainsPreviousValidSnapshot()
        {
            store.Save(SaveData.AtRestPoint("fixture-room","first"));
            store.Save(SaveData.AtRestPoint("fixture-room","second"));
            Assert.That(store.Load().Data.restPointId,Is.EqualTo("second"));
            Assert.That(JsonUtility.FromJson<SaveData>(File.ReadAllText(store.BackupPath)).restPointId,Is.EqualTo("first"));
        }
        [Test] public void CorruptPrimaryRecoversBackupAndCannotOverwriteEitherFile()
        {
            store.Save(SaveData.AtRestPoint("fixture-room","first"));
            store.Save(SaveData.AtRestPoint("fixture-room","second"));
            string backup=File.ReadAllText(store.BackupPath);
            File.WriteAllText(store.FilePath,"{truncated");
            Assert.That(store.Load().Status,Is.EqualTo(SaveLoadStatus.BackupRecovered));
            Assert.Throws<InvalidDataException>(()=>store.Save(SaveData.AtRestPoint("fixture-room","third")));
            Assert.That(File.ReadAllText(store.FilePath),Is.EqualTo("{truncated"));
            Assert.That(File.ReadAllText(store.BackupPath),Is.EqualTo(backup));
        }
        [Test] public void FutureVersionIsNotDowngradedToAnOlderBackup()
        {
            store.Save(SaveData.AtRestPoint("fixture-room","first"));
            store.Save(SaveData.AtRestPoint("fixture-room","second"));
            const string future="{\"schemaVersion\":99,\"sceneId\":\"fixture-room\",\"restPointId\":\"future\"}";
            File.WriteAllText(store.FilePath,future);
            Assert.That(store.Load().Status,Is.EqualTo(SaveLoadStatus.UnsupportedVersion));
            Assert.Throws<InvalidDataException>(()=>store.Save(SaveData.AtRestPoint("fixture-room","third")));
            Assert.That(File.ReadAllText(store.FilePath),Is.EqualTo(future));
        }
        [Test] public void InvalidPayloadDoesNotCreateSave()
        {
            Assert.Throws<InvalidDataException>(()=>store.Save(new SaveData()));
            Assert.That(File.Exists(store.FilePath),Is.False);
        }
        [Test] public void IncompleteTemporaryFileDoesNotHideValidPrimary()
        {
            store.Save(SaveData.AtRestPoint("fixture-room","first"));
            File.WriteAllText(store.FilePath+".tmp","{truncated");
            Assert.That(store.Load().Status,Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(store.Load().Data.restPointId,Is.EqualTo("first"));
        }
    }
}
