using Edrath.Core;
using Edrath.Exploration;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalMechanismContracts
    {
        [Test] public void RootsRequireClearedRoomAndReadableOrderWrongInputResetsWithoutSoftlock()
        {
            var facts=new VeldrathRegionalState();
            Assert.That(VeldrathDungeonRules.ActivateRootTotem(facts,0),Is.False);
            facts.clearedEncounters[0]=1;
            Assert.That(VeldrathDungeonRules.ActivateRootTotem(facts,0),Is.True);
            Assert.That(VeldrathDungeonRules.ActivateRootTotem(facts,1),Is.False);
            Assert.That(facts.mechanismProgress[0],Is.Zero);
            for(int i=0;i<3;i++)Assert.That(VeldrathDungeonRules.ActivateRootTotem(facts,VeldrathDungeonRules.MuralTotem(i)),Is.True);
            Assert.That(facts.mechanismProgress[0],Is.EqualTo(3));
            Assert.That(VeldrathDungeonRules.ActivateRootTotem(facts,0),Is.False);
            Assert.That(facts.mechanismProgress[0],Is.EqualTo(3));
            Assert.That(facts.DungeonCompleted(0),Is.False,"Puzzle resolution is not guardian victory");
        }

        [Test] public void WhispersRejectDecoysAndOutOfOrderCrossingsAndResumeFromSavedCrossing()
        {
            var facts=new VeldrathRegionalState();facts.clearedEncounters[1]=1;
            Assert.That(VeldrathDungeonRules.FollowWhisper(facts,1,0),Is.False);
            Assert.That(VeldrathDungeonRules.FollowWhisper(facts,0,0),Is.False);
            Assert.That(facts.mechanismProgress[1],Is.Zero);
            Assert.That(VeldrathDungeonRules.FollowWhisper(facts,0,1),Is.True);
            var restored=JsonUtility.FromJson<VeldrathRegionalState>(JsonUtility.ToJson(facts));restored.Validate();
            Assert.That(VeldrathDungeonRules.FollowWhisper(restored,0,1),Is.False);
            for(int i=1;i<3;i++)Assert.That(VeldrathDungeonRules.FollowWhisper(restored,i,VeldrathDungeonRules.TrueWhisper(i)),Is.True);
            Assert.That(restored.mechanismProgress[1],Is.EqualTo(3));
            Assert.That(restored.DungeonCompleted(1),Is.False);
        }

        [Test] public void PollenNeedsEachValveInCorrectDirectionAndKeepsEntranceSafe()
        {
            var facts=new VeldrathRegionalState();
            Assert.That(VeldrathDungeonRules.PollenSectorToxic(facts,0),Is.False);
            Assert.That(VeldrathDungeonRules.RedirectAir(facts,0,true),Is.False);
            facts.clearedEncounters[2]=1;
            Assert.That(VeldrathDungeonRules.RedirectAir(facts,0,true),Is.True);
            Assert.That(VeldrathDungeonRules.PollenSectorToxic(facts,1),Is.False);
            Assert.That(VeldrathDungeonRules.PollenSectorToxic(facts,2),Is.True);
            VeldrathDungeonRules.RedirectAir(facts,1,true);
            VeldrathDungeonRules.RedirectAir(facts,2,true);
            Assert.That(facts.mechanismProgress[2],Is.EqualTo(2));
            Assert.That(VeldrathDungeonRules.PollenSectorToxic(facts,2),Is.True);
            VeldrathDungeonRules.RedirectAir(facts,1,false);facts.Validate();
            Assert.That(facts.mechanismProgress[2],Is.EqualTo(3));
            for(int i=0;i<4;i++)Assert.That(VeldrathDungeonRules.PollenSectorToxic(facts,i),Is.False);
            Assert.That(VeldrathDungeonRules.RedirectAir(facts,0,false),Is.False,"Solved ducts cannot silently invalidate a persisted victory");
        }

        [Test] public void DungeonCheckpointCannotResumeUnderAnotherDungeonOrUnknownRestId()
        {
            var data=SaveData.AtRestPoint(PhaseSevenScenes.LocalDungeonId(0),PhaseSevenScenes.LocalRestId(0));
            data.canonicalVeldrath=new CanonicalVeldrathState();data.canonicalVeldrath.EnableRegionalCampaign();
            data.canonicalVeldrath.Regional.clearedEncounters[0]=1;
            data.referenceWorld=new ReferenceWorldState{sceneId=data.sceneId,completedEncounters=1};
            Assert.That(Bootstrap.IsWorldSnapshot(data),Is.True);
            data.restPointId=PhaseSevenScenes.LocalRestId(1);Assert.That(Bootstrap.IsWorldSnapshot(data),Is.False);
            data.restPointId=PhaseSevenScenes.LocalRestId(0);data.referenceWorld.completedEncounters=2;
            Assert.That(Bootstrap.IsWorldSnapshot(data),Is.False);
            for(int i=0;i<3;i++)
            {
                Assert.That(PhaseSevenScenes.CampaignPath(PhaseSevenScenes.LocalDungeonId(i)),Is.EqualTo(PhaseSevenScenes.LocalDungeonPath(i)));
                Assert.That(PhaseSevenScenes.IsCampaignPath(PhaseSevenScenes.LocalDungeonId(i)),Is.False);
            }
            Assert.That(PhaseSevenScenes.CampaignPath("../arbitrary"),Is.Null);
        }
    }
}
