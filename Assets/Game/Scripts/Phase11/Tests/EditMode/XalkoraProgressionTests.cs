using System;
using System.IO;
using Edrath.Exploration;
using Edrath.Inventory;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraProgressionTests
    {
        [Test]public void MandatoryExperienceSpansTwentyToThirtyWithoutEntryGrant(){int total=XalkoraProgression.CoreExperience;for(int d=0;d<4;d++)total+=3*(XalkoraProgression.EncounterExperience(d)+XalkoraProgression.MechanismExperience(d))+XalkoraProgression.GuardianExperience(d);Assert.AreEqual(InventorySaveState.RequiredExperience(30)-InventorySaveState.RequiredExperience(20),total);}
        [Test]public void EncounterFactsNeverOverlap(){int mask=0;for(int d=0;d<4;d++)for(int g=0;g<3;g++){int bit=XalkoraProgression.EncounterBit(d,g);Assert.Zero(mask&bit);mask|=bit;}Assert.AreEqual(4095,mask);}
        [Test]public void ProgressCopyAndJsonAreDetached(){var source=new XalkoraState{visited=true,inside=true,encounterMask=3,physicalClues=1};XalkoraProgression.RotateOutlet(source,2);var copy=source.Copy();copy.encounterMask=4095;Assert.AreEqual(3,source.encounterMask);var restored=JsonUtility.FromJson<XalkoraState>(JsonUtility.ToJson(source));restored.Validate(true);Assert.AreEqual(1,XalkoraProgression.Outlet(restored,2));}
        [Test]public void InvalidOrUnvisitedNewFactsAreRejected(){Assert.Throws<InvalidDataException>(()=>new XalkoraState{encounterMask=1}.Validate(false));Assert.Throws<InvalidDataException>(()=>new XalkoraState{visited=true,acidOutlets=3}.Validate(true));Assert.Throws<InvalidDataException>(()=>new XalkoraState{visited=true,physicalClues=8}.Validate(true));}
        [Test]public void ReadingOnlyTheVisionDoesNotCertifyAComparison(){var s=new XalkoraState{dreamClues=7};for(int i=0;i<3;i++)Assert.False(XalkoraProgression.CluesRead(s,i));s.physicalClues=2;Assert.True(XalkoraProgression.CluesRead(s,1));Assert.False(XalkoraProgression.CluesRead(s,0));}
        [Test]public void OutletRotationsPersistIndependently(){var s=new XalkoraState();Assert.AreEqual(1,XalkoraProgression.RotateOutlet(s,0));Assert.AreEqual(1,XalkoraProgression.RotateOutlet(s,2));Assert.AreEqual(2,XalkoraProgression.RotateOutlet(s,0));Assert.Zero(XalkoraProgression.Outlet(s,1));Assert.Zero(XalkoraProgression.RotateOutlet(s,0));Assert.AreEqual(1,XalkoraProgression.Outlet(s,2));}
        [Test]public void FullBagDoesNotLoseCoreAndDuplicateClaimsDoNotAddExperience(){int[] wallet=new int[7];var session=new InventorySession(i=>wallet[(int)i],delta=>{for(int i=0;i<7;i++)wallet[i]+=delta[i];return true;},new InventorySaveState{capacity=1});Assert.True(session.Acquire("material.plant",1));Assert.False(session.Claim("campaign:f11:germination-core",1100,new[]{new ItemStack("quest.nucleus_germination",1)}));Assert.Zero(session.Experience);Assert.False(session.HasClaimed("campaign:f11:germination-core"));Assert.True(session.Consume("material.plant"));Assert.True(session.Claim("campaign:f11:germination-core",1100,new[]{new ItemStack("quest.nucleus_germination",1)}));Assert.False(session.Claim("campaign:f11:germination-core",1100,Array.Empty<ItemStack>()));Assert.AreEqual(1100,session.Experience);}
    }
}
