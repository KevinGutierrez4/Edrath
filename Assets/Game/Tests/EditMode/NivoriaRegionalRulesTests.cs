using System;
using System.IO;
using Edrath.Exploration;
using Edrath.Inventory;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Tests
{
    public sealed class NivoriaRegionalRulesTests
    {
        [TestCase(0)][TestCase(1)][TestCase(2)]public void MirrorRotationsAreIndependentAndWrap(int index){int n=0;for(int i=0;i<3;i++)n=NivoriaRegionalRules.RotateMirror(n,index);Assert.Zero(n);n=NivoriaRegionalRules.RotateMirror(0,index);for(int j=0;j<3;j++)Assert.AreEqual(j==index?1:0,NivoriaRegionalRules.MirrorOrientation(n,j));}
        [Test]public void ClueAlignsOneContinuousBeam(){int n=0;foreach(int i in new[]{0,1,1,2})n=NivoriaRegionalRules.RotateMirror(n,i);Assert.AreEqual(16,n);Assert.True(NivoriaRegionalRules.MirrorsAligned(n));Assert.False(NivoriaRegionalRules.MirrorsAligned(0));Assert.Throws<ArgumentException>(()=>NivoriaRegionalRules.RotateMirror(n,3));}
        [Test]public void CryptAndCoreRequireAllEarlierBosses(){var s=new NivoriaState();Assert.False(NivoriaRegionalRules.CanEnterCrypt(s));s.regionalBossMask=3;Assert.False(NivoriaRegionalRules.CanEnterCrypt(s));s.captainDefeated=true;Assert.True(NivoriaRegionalRules.CanEnterCrypt(s));Assert.False(NivoriaRegionalRules.CanClaimCore(s));s.regionalBossMask=7;Assert.True(NivoriaRegionalRules.CanClaimCore(s));s.frostCoreClaimed=true;Assert.False(NivoriaRegionalRules.CanClaimCore(s));}
        [Test]public void OldDtoKeepsNewContentUnclaimed(){var s=JsonUtility.FromJson<NivoriaState>("{\"version\":1}");s.Validate(null);Assert.Zero(s.dungeon);Assert.Zero(s.regionalBossMask);Assert.False(s.frostCoreClaimed);Assert.False(s.explorerAccepted);}
        [TestCase("{\"freezeRemaining\":41}")][TestCase("{\"mirrors\":27}")][TestCase("{\"regionalBossMask\":1}")][TestCase("{\"frostCoreClaimed\":true}")][TestCase("{\"explorerCompleted\":true}")][TestCase("{\"dungeon\":3}")]
        public void ForgedProgressIsRejected(string json)=>Assert.Throws<InvalidDataException>(()=>JsonUtility.FromJson<NivoriaState>(json).Validate(null));
        [Test]public void FrostCoreUsesProtectedQuestCategory(){var item=ItemCatalogue.Get("quest.nucleus_frost");Assert.AreEqual(ItemCategory.Quest,item.Category);}
    }
}
