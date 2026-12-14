using System;
using System.Collections.Generic;
using Edrath.Mandate;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace Edrath.Phase5.Tests
{
    public sealed class CurseTransitionTests
    {
        MandateRules rules;MandateSession session;List<CurseTransition> signals;
        [SetUp]public void Setup(){rules=ScriptableObject.CreateInstance<MandateRules>();session=new MandateSession(rules);signals=new List<CurseTransition>();session.TransitionCommitted+=signals.Add;session.ReceiveFragment("fragment");}
        [TearDown]public void Cleanup()=>UnityEngine.Object.DestroyImmediate(rules);
        [TestCase(CurseEffect.ObediencePain)][TestCase(CurseEffect.NumbHands)][TestCase(CurseEffect.ArcaneSilence)]
        [TestCase(CurseEffect.ForcedExhaustion)][TestCase(CurseEffect.BrokenVision)][TestCase(CurseEffect.ExposedMark)]
        public void EachCanonicalActivationIsOneCommittedTransition(CurseEffect kind)
        {Assert.True(session.Apply("activate",0,kind,kind));Assert.AreEqual(1,signals.Count);Assert.AreEqual(CurseTransitionKind.Activated,signals[0].Kind);Assert.True(signals[0].Includes(kind));Assert.AreEqual("activate",signals[0].CauseId);}
        [Test]public void DuplicateIdsRefreshesHudAndMessagesDoNotReactivate()
        {session.Apply("a",0,CurseEffect.NumbHands);Assert.False(session.Apply("a",0,CurseEffect.NumbHands));session.Apply("refresh",0,CurseEffect.NumbHands);session.Notify("message","ENSAYO",8);session.Tick(.1f);Assert.AreEqual(1,signals.Count);}
        [Test]public void NaturalExpiryOccursOnceAndReactivationIsNew()
        {session.Apply("a",0,CurseEffect.NumbHands);session.Tick(20);session.Tick(20);Assert.AreEqual(2,signals.Count);Assert.AreEqual(CurseTransitionKind.Expired,signals[1].Kind);session.Apply("b",0,CurseEffect.NumbHands);Assert.AreEqual(3,signals.Count);Assert.Greater(signals[2].Sequence,signals[1].Sequence);}
        [Test]public void RefreshExtendsWithoutPrematureExpiry()
        {session.Apply("a",0,CurseEffect.NumbHands);session.Tick(10);session.Apply("refresh",0,CurseEffect.NumbHands);session.Tick(3);Assert.True(session.Has(CurseEffect.NumbHands));Assert.AreEqual(1,signals.Count);}
        [Test]public void SixSimultaneousStatesExpireAsSixRealTransitions()
        {session.Apply("all",0,(CurseEffect[])Enum.GetValues(typeof(CurseEffect)));Assert.AreEqual(6,signals.Count);session.Tick(20);Assert.AreEqual(12,signals.Count);Assert.AreEqual(6,signals.FindAll(s=>s.Kind==CurseTransitionKind.Expired).Count);}
        [Test]public void AccumulationPurificationAndNoActiveMitigationNeverPretendToExpire()
        {session.Apply("level",10);session.Purify("purify");session.SetMitigation("future",.3f);Assert.IsEmpty(signals);}
        [Test]public void OneMitigationCoversOnlyActuallyReducedActivePenalties()
        {
            session.Apply("all",0,(CurseEffect[])Enum.GetValues(typeof(CurseEffect)));signals.Clear();session.SetMitigation("mitigate",.3f);
            Assert.AreEqual(1,signals.Count);var s=signals[0];Assert.AreEqual(CurseTransitionKind.Mitigated,s.Kind);
            Assert.True(s.Includes(CurseEffect.NumbHands));Assert.True(s.Includes(CurseEffect.ForcedExhaustion));Assert.True(s.Includes(CurseEffect.ExposedMark));Assert.True(s.Includes(CurseEffect.BrokenVision));Assert.False(s.Includes(CurseEffect.ArcaneSilence));Assert.False(s.Includes(CurseEffect.ObediencePain));
            session.SetMitigation("same",.3f);session.SetMitigation("lower",.1f);Assert.AreEqual(1,signals.Count);
        }
        [TestCase(CurseEffect.ObediencePain)][TestCase(CurseEffect.ArcaneSilence)]
        public void MitigationDoesNotPretendToReduceAnAlreadyAppliedPainOrBooleanSilence(CurseEffect kind)
        {session.Apply("a",0,kind);signals.Clear();float remaining=session.Remaining(kind);session.SetMitigation("b",.3f);Assert.IsEmpty(signals);Assert.AreEqual(remaining,session.Remaining(kind));}
        [Test]public void ZeroPenaltyConfigurationHasNoFalseMitigation()
        {rules.Get(CurseEffect.NumbHands).Intensity=1;session.Apply("a",0,CurseEffect.NumbHands);signals.Clear();session.SetMitigation("b",.3f);Assert.IsEmpty(signals);}
        [Test]public void RestoreIsCleanupOnlyAndNeverReplaysVisualOrPainEvents()
        {session.Apply("a",0,CurseEffect.ObediencePain);var saved=session.Capture();signals.Clear();int resets=0,pain=0;session.PresentationReset+=()=>resets++;session.Pain+=n=>pain++;session.Restore(saved);Assert.AreEqual(1,resets);Assert.IsEmpty(signals);Assert.AreEqual(0,pain);Assert.True(session.Has(CurseEffect.ObediencePain));}
        [Test]public void PauseAndUnavailableActorDoNotProduceExpiry()
        {session.Apply("a",0,CurseEffect.NumbHands);session.SetAvailable(false);session.Tick(20);Assert.AreEqual(1,signals.Count);Assert.False(session.Apply("b",0,CurseEffect.BrokenVision));session.SetAvailable(true);session.Tick(20);Assert.AreEqual(2,signals.Count);}
        [Test]public void MandatoryResistanceUsesTheSameCommittedActivationPath()
        {session.Issue(new MandateOrder{Id="required",Prompt="ENSAYO",Mandatory=true,ResistEffects=new[]{CurseEffect.ObediencePain}});session.Decide(MandateChoice.Resist);Assert.AreEqual(1,signals.Count);Assert.NotNull(session.PendingOrder);Assert.False(session.Decide(MandateChoice.Resist));session.Decide(MandateChoice.Obey);Assert.AreEqual(1,signals.Count);}
        [Test]public void PresentationSubscriberFailureDoesNotPreventPainOrLaterObservers()
        {int pain=0,second=0;session.Pain+=n=>pain++;session.TransitionCommitted+=s=>throw new InvalidOperationException("Synthetic presentation failure");session.TransitionCommitted+=s=>second++;LogAssert.Expect(LogType.Exception,"InvalidOperationException: Synthetic presentation failure");Assert.True(session.Apply("a",0,CurseEffect.ObediencePain));Assert.AreEqual(1,pain);Assert.AreEqual(1,second);}
        [Test]public void PresentationCannotReenterTheCommittedMutation()
        {session.TransitionCommitted+=s=>Assert.False(session.Apply("nested",50));session.Apply("a",0,CurseEffect.NumbHands);session.Tick(20);Assert.AreEqual(0,session.Accumulation);}
        [Test]public void SaveFactsAreIdenticalWithAndWithoutPresentationObservers()
        {
            var plain=new MandateSession(rules);plain.ReceiveFragment("fragment");
            plain.Apply("all",30,CurseEffect.NumbHands,CurseEffect.ForcedExhaustion);session.Apply("all",30,CurseEffect.NumbHands,CurseEffect.ForcedExhaustion);
            plain.SetMitigation("m",.3f);session.SetMitigation("m",.3f);plain.Purify("p");session.Purify("p");plain.Tick(2);session.Tick(2);
            Assert.AreEqual(JsonUtility.ToJson(plain.Capture()),JsonUtility.ToJson(session.Capture()));
        }
    }
}
