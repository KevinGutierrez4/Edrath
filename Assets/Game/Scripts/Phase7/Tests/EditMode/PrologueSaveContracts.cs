using System;
using System.IO;
using Edrath.Persistence;
using Edrath.Prologue;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Tests
{
    public sealed class PrologueSaveContracts
    {
        [Test]public void PrologueCheckpointRoundTripsWithoutChangingLegacyFormat()
        {
            var path=Path.Combine(Path.GetTempPath(),"Edrath-Prologue-"+Guid.NewGuid()+"/save.json");var store=new SaveStore(path);
            var data=SaveData.AtRestPoint("prologue-ruins","prologue-exploration");data.prologue=new PrologueSaveState{stage=0,examinedMask=127,mechanismActivated=true,hasPosition=true,position=new Vector3(1,-3,-100)};store.Save(data);var loaded=store.Load();Assert.True(loaded.Success);Assert.AreEqual(127,loaded.Data.prologue.examinedMask);Assert.True(loaded.Data.prologue.mechanismActivated);Assert.AreEqual(data.prologue.position,loaded.Data.prologue.position);
            byte[] bytes=File.ReadAllBytes(path);Assert.True(store.Load().Success);Assert.That(File.ReadAllBytes(path),Is.EqualTo(bytes));
            data.prologue.version=2;Assert.Throws<ArgumentException>(()=>store.Save(data));Assert.That(File.ReadAllBytes(path),Is.EqualTo(bytes));
        }
        [Test]public void CompletedPrologueCannotBeSavedWithoutTheFragment()
        {
            var store=new SaveStore(Path.Combine(Path.GetTempPath(),"Edrath-Prologue-"+Guid.NewGuid()+"/save.json"));var data=SaveData.AtRestPoint("reference","entry");data.prologue=new PrologueSaveState{stage=2};Assert.Throws<InvalidDataException>(()=>store.Save(data));
        }
        [Test]public void ExistingSavesRemainCompatibleAndDoNotGainPrologueFacts()
        {
            var store=new SaveStore(Path.Combine(Path.GetTempPath(),"Edrath-Prologue-"+Guid.NewGuid()+"/save.json"));var data=SaveData.AtRestPoint("reference","entry");store.Save(data);var loaded=store.Load();Assert.True(loaded.Success);Assert.IsNull(loaded.Data.prologue);Assert.IsNull(loaded.Data.mandate);
        }
    }
}
