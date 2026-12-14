using System.IO;
using Edrath.Exploration;
using Edrath.Inventory;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraRulesTests
    {
        [Test]public void LegacyInventoryDoesNotInventJungleProgress(){var bag=JsonUtility.FromJson<InventorySaveState>("{\"version\":1}");Assert.IsNull(bag.xalkora);new XalkoraState().Validate(false);}
        [Test]public void EntryAndRewardCannotBeForged(){Assert.Throws<InvalidDataException>(()=>new XalkoraState{visited=true}.Validate(false));Assert.Throws<InvalidDataException>(()=>new XalkoraState{visited=true,coreClaimed=true}.Validate(true));Assert.IsFalse(XalkoraRules.DefeatGuardian(new XalkoraState(),0));}
        [Test]public void ActualMechanismEvidenceUnlocksGuardiansAndUniqueCore()
        {
            var s=new XalkoraState{visited=true};Assert.IsFalse(XalkoraRules.CanEnter(s,3));Assert.IsFalse(XalkoraRules.OfferBait(s,0,true,false));Assert.IsFalse(XalkoraRules.RedirectAcid(s,0,0));Assert.IsFalse(XalkoraRules.CompareDream(s,0,1,2));
            for(int i=0;i<3;i++){Assert.IsTrue(XalkoraRules.OfferBait(s,i,true,true));Assert.IsFalse(XalkoraRules.OfferBait(s,i,true,true));Assert.IsTrue(XalkoraRules.RedirectAcid(s,i,(i+1)%3));Assert.IsTrue(XalkoraRules.CompareDream(s,i,i,i));}
            for(int i=0;i<3;i++)Assert.IsTrue(XalkoraRules.DefeatGuardian(s,i));Assert.IsTrue(XalkoraRules.CanEnter(s,3));for(int i=0;i<3;i++)Assert.IsTrue(XalkoraRules.BindTemple(s,i,true));Assert.IsTrue(XalkoraRules.DefeatGuardian(s,3));Assert.IsTrue(XalkoraRules.CanClaimCore(s));s.coreClaimed=true;Assert.IsFalse(XalkoraRules.CanClaimCore(s));s.Validate(true);
            var bag=new InventorySaveState{xalkora=s};var restored=JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(bag));restored.xalkora.Validate(true);Assert.IsTrue(restored.xalkora.coreClaimed);Assert.AreEqual(15,restored.xalkora.bossMask);
        }
        [Test]public void PausedExposureAndSafeZonesNeverAddPoison(){Assert.AreEqual(20,XalkoraRules.Exposure(20,10,true,false,false));Assert.AreEqual(0,XalkoraRules.Exposure(20,10,false,true,false));Assert.Less(XalkoraRules.Exposure(0,1,true,true,true),XalkoraRules.Exposure(0,1,true,true,false));}
    }
}
