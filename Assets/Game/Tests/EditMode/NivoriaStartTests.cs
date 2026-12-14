using System;
using System.IO;
using Edrath.Exploration;
using Edrath.Persistence;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Tests
{
    public sealed class NivoriaStartTests
    {
        [Test]public void DevelopmentApprovalDoesNotUnlockAPlayersRegion(){var f=new CanonicalVeldrathState();Assert.IsFalse(f.NivoriaUnlocked);f.sanctuaryCleared=3;f.totemMask=7;f.coreClaimed=true;Assert.IsFalse(f.NivoriaUnlocked,"Legacy slice core alone is insufficient");}
        [Test]public void ColdAccumulatesRecoversAndStopsWithoutGameplayTime(){Assert.That(NivoriaCold.Step(0,10,true,true),Is.EqualTo(20));Assert.That(NivoriaCold.Step(95,10,true,true),Is.EqualTo(100));Assert.That(NivoriaCold.Step(45,8,false,true),Is.Zero);Assert.That(NivoriaCold.Step(45,10,true,false),Is.EqualTo(45));}
        [Test]public void ColdIsFramePartitionIndependent(){float a=0;for(int i=0;i<600;i++)a=NivoriaCold.Step(a,1f/60,true,true);Assert.That(a,Is.EqualTo(NivoriaCold.Step(0,10,true,true)).Within(.001f));}
        [Test]public void ColdRejectsInvalidTimeAndCheckpointRejectsNonFiniteExposure(){Assert.Throws<ArgumentException>(()=>NivoriaCold.Step(0,-1,true,true));Assert.Throws<ArgumentException>(()=>NivoriaCold.Step(0,float.NaN,true,true));Assert.Throws<InvalidDataException>(()=>new NivoriaState{cold=float.NaN}.Validate(null));}
        [Test]public void ForgedVisitOrInsideEnvelopeIsRejected(){Assert.Throws<InvalidDataException>(()=>new NivoriaState{visited=true,inside=true}.Validate(new CanonicalVeldrathState()));Assert.Throws<InvalidDataException>(()=>new NivoriaState{inside=true}.Validate(null));new NivoriaState().Validate(null);}
        [Test]public void OldSaveStillRoundTripsAndMissingFrontierHasNoInventedVisit()
        {string folder=Path.Combine("ArtDirection/candidates/Phase10Start_v001/Evidence/Save",Guid.NewGuid().ToString("N"));var store=new SaveStore(Path.Combine(folder,"campaign.json"));var old=SaveData.AtRestPoint("legacy-fixture","entry");store.Save(old);var read=store.Load();Assert.IsTrue(read.Success);Assert.IsNull(read.Data.nivoria);Assert.That(read.Data.schemaVersion,Is.EqualTo(SaveData.CurrentVersion));}
        [Test]public void FutureFrontierPayloadIsProtectedFromOverwrite()
        {string folder=Path.Combine("ArtDirection/candidates/Phase10Start_v001/Evidence/Save",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);var save=SaveData.AtRestPoint("fixture","entry");save.nivoria=new NivoriaState{version=2};string path=Path.Combine(folder,"campaign.json");File.WriteAllText(path,JsonUtility.ToJson(save));var store=new SaveStore(path);Assert.That(store.Load().Status,Is.EqualTo(SaveLoadStatus.UnsupportedVersion));Assert.Throws<InvalidDataException>(()=>store.Save(SaveData.AtRestPoint("fixture","entry")));}
        [Test]public void AtlasAlreadySuppliesTheCanonicalNivoriaNamesAndLevelBand(){var n=AtlasCatalogue.Load().Region("nivoria");Assert.That(n.minimumLevel,Is.EqualTo(11));Assert.That(n.maximumLevel,Is.EqualTo(20));Assert.That(Array.FindAll(n.sites,s=>s.kind==AtlasSiteKind.Dungeon).Length,Is.EqualTo(4));Assert.That(n.boss,Does.Contain("Reina"));}
    }
}
