using System;
using System.IO;
using Edrath.Nivoria;
using Edrath.Exploration;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaFinishRulesTests
    {
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)]public void CacheChoiceIsExclusiveAndIndependent(int id){int a=NivoriaFinishRules.Choose(0,id,1);Assert.AreEqual(1,NivoriaFinishRules.Choice(a,id));Assert.Throws<InvalidOperationException>(()=>NivoriaFinishRules.Choose(a,id,2));for(int j=0;j<4;j++)if(j!=id)Assert.Zero(NivoriaFinishRules.Choice(a,j));}
        [Test]public void EveryChoiceEncodingRoundTrips(){for(int n=0;n<=80;n++){int restored=0;for(int id=0;id<4;id++){int value=NivoriaFinishRules.Choice(n,id);if(value>0)restored=NivoriaFinishRules.Choose(restored,id,value);}Assert.AreEqual(n,restored);}}
        [Test]public void DelayedLootRetainsLevelAcrossSaveAndCopy()
        {
            var state=JsonUtility.FromJson<NivoriaState>("{\"version\":1}");
            for(int i=0;i<10;i++)
            {
                int basis=i<6?NivoriaFinishRules.FamilyExperience(i):NivoriaFinishRules.BossExperience(i-6);
                Assert.AreEqual(basis,NivoriaFinishRules.EarnedExperience(state,i));
                state.RecordRewardOffset(i,i%2==0?2:-1);
            }
            var restored=JsonUtility.FromJson<NivoriaState>(JsonUtility.ToJson(state));
            restored.Validate(null);
            var copy=restored.Copy();copy.RecordRewardOffset(0,0);
            Assert.AreEqual(160,NivoriaFinishRules.EarnedExperience(copy,0));
            Assert.AreEqual(175,NivoriaFinishRules.EarnedExperience(restored,0));
            Assert.AreEqual(3062,NivoriaFinishRules.EarnedExperience(restored,9));
            restored.rewardLevelOffsets=new int[1];
            Assert.Throws<InvalidDataException>(()=>restored.Validate(null));
        }
        [Test]public void LegacyStateGrantsNoNewRewards(){var state=JsonUtility.FromJson<NivoriaState>("{\"version\":1}");state.Validate(null);Assert.Zero(state.familyDefeatedMask);Assert.Zero(state.cacheChoices);Assert.Zero(state.balanceRevision);}
        [TestCase("{\"familyDefeatedMask\":32}")][TestCase("{\"cacheChoices\":81}")][TestCase("{\"balanceRevision\":2}")][TestCase("{\"checkpoint\":4}")]public void InvalidFinishStateRejected(string json)=>Assert.Throws<InvalidDataException>(()=>JsonUtility.FromJson<NivoriaState>(json).Validate(null));
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)]public void CanonicalFamiliesHaveEightViewsAndReadableAttacks(int kind){var profile=NivoriaFamilies.Profile(kind);try{Assert.False(profile.PrototypeOnly);Assert.AreEqual(NivoriaFamilies.Names[kind],profile.DisplayName);var frames=profile.DirectionalArt.Frames;Assert.AreEqual(64,frames.Length);for(int d=0;d<8;d++){Assert.NotNull(frames[d]);Assert.AreNotSame(frames[d],frames[16+d]);Assert.AreNotSame(frames[16+d],frames[24+d]);Assert.AreNotSame(frames[d],frames[(d+1)%8]);}foreach(var attack in profile.Attacks){Assert.GreaterOrEqual(attack.Windup,.8f);Assert.GreaterOrEqual(attack.Recovery,1.1f);Assert.Greater(attack.Cooldown,0);}}finally{UnityEngine.Object.DestroyImmediate(profile.DirectionalArt);UnityEngine.Object.DestroyImmediate(profile.Vitals);UnityEngine.Object.DestroyImmediate(profile);}}
        [TestCase(1)][TestCase(2)][TestCase(3)]public void BossesHaveAuthoredPreparationAndReleasePoses(int kind){var art=NivoriaFamilies.BossArt(kind);try{for(int d=0;d<8;d++){Assert.AreNotSame(art.Frames[d],art.Frames[32+d]);Assert.AreNotSame(art.Frames[32+d],art.Frames[40+d]);}}finally{UnityEngine.Object.DestroyImmediate(art);}}
    }
}
