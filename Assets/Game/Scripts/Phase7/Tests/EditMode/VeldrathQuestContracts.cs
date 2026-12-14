using System;
using System.Collections.Generic;
using System.Linq;
using Edrath.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathQuestContracts
    {
        static VeldrathQuestCatalogue Data=>VeldrathQuestCatalogue.Load();
        static InventorySession Session(int capacity=32)
        {
            var wallet=new int[7];return new InventorySession(m=>wallet[(int)m],delta=>{for(int i=0;i<7;i++)if(wallet[i]+delta[i]<0)return false;for(int i=0;i<7;i++)wallet[i]+=delta[i];return true;},new InventorySaveState{capacity=capacity});
        }
        public static IEnumerable<object[]> AllQuests()=>Data.quests.Select(q=>new object[]{q.id});
        public static IEnumerable<object[]> EveryChoice()=>Data.nodes.Where(n=>n.choices.Length>0).SelectMany(n=>Enumerable.Range(0,n.choices.Length).Select(i=>new object[]{n.id,i}));
        static void FinishPreconditions(InventorySession s,VeldrathQuestDefinition q)
        {
            foreach(string id in q.requires){var pre=Data.Find(id);FinishPreconditions(s,pre);if(s.QuestComplete(id))continue;s.AcceptVeldrathQuest(pre);foreach(var o in pre.objectives)foreach(string e in o.events)s.RecordVeldrathFact(e);Assert.That(s.RewardVeldrathQuest(pre),Is.True);}
        }
        [Test] public void CanonicalNamesAndProductionCountsAreExplicit()
        {
            Data.Validate();Assert.That(Data.quests.Count(q=>q.type=="Principal"),Is.EqualTo(32));Assert.That(Data.quests.Count(q=>q.type=="Secundaria"),Is.EqualTo(24));Assert.That(Data.quests.Count(q=>q.type=="Secreto"),Is.EqualTo(18));
            foreach(var q in Data.quests)Assert.That(q.narrativeProposal,Is.True);
            Assert.That(Data.npcs.Select(n=>n.id).Distinct().Count(),Is.EqualTo(9));
        }
        [TestCaseSource(nameof(AllQuests))] public void EveryQuestStartsProgressesRewardsOnceAndRestores(string id)
        {
            var s=Session();var q=Data.Find(id);FinishPreconditions(s,q);Assert.That(s.VeldrathQuestStatus(q),Is.EqualTo(CampaignQuestStatus.Available));
            Assert.That(s.AcceptVeldrathQuest(q),Is.True);Assert.That(s.VeldrathQuestStatus(q),Is.EqualTo(CampaignQuestStatus.Active));
            Assert.That(s.RewardVeldrathQuest(q),Is.False);
            foreach(var o in q.objectives)foreach(string e in o.events)s.RecordVeldrathFact(e);
            Assert.That(s.VeldrathQuestStatus(q),Is.EqualTo(CampaignQuestStatus.Ready));int before=s.Experience;
            Assert.That(s.RewardVeldrathQuest(q),Is.True);Assert.That(s.Experience,Is.EqualTo(before+q.experience));
            string saved=JsonUtility.ToJson(s.Capture());var restored=Session();restored.Restore(JsonUtility.FromJson<InventorySaveState>(saved));
            Assert.That(restored.VeldrathQuestStatus(q),Is.EqualTo(CampaignQuestStatus.Completed));Assert.That(restored.RewardVeldrathQuest(q),Is.False);Assert.That(restored.Experience,Is.EqualTo(s.Experience));
            CollectionAssert.AreEqual(s.Capture().questFlags,restored.Capture().questFlags);
        }
        [TestCaseSource(nameof(EveryChoice))] public void EveryBranchCommitsCostsFactsAndCannotBeRechosen(string id,int index)
        {
            var s=Session();var n=Array.Find(Data.nodes,x=>x.id==id);var c=n.choices[index];
            foreach(string e in n.requires)s.RecordVeldrathFact(e);foreach(string e in c.requires)s.RecordVeldrathFact(e);foreach(var cost in c.costs)s.Acquire(cost.id,cost.count);
            Assert.That(s.CommitVeldrathChoice(n,index),Is.True);Assert.That(s.VeldrathFact(n.eventId),Is.True);Assert.That(s.VeldrathFact(c.eventId),Is.True);
            foreach(string fact in c.facts)Assert.That(s.VeldrathFact(fact),Is.True);foreach(var cost in c.costs)Assert.That(s.Count(cost.id),Is.EqualTo(0));
            string saved=JsonUtility.ToJson(s.Capture());Assert.That(s.CommitVeldrathChoice(n,1-index),Is.False);Assert.That(JsonUtility.ToJson(s.Capture()),Is.EqualTo(saved));
            s.Restore(JsonUtility.FromJson<InventorySaveState>(saved));Assert.That(s.CommitVeldrathChoice(n,index),Is.False);
        }
        [Test]public void FullBagLeavesRewardPendingAndRetryIsAtomic()
        {
            var s=Session(1);Assert.That(s.Acquire("material.ore",50),Is.True);var q=Data.Find("veldrath:q:1:side:1");s.AcceptVeldrathQuest(q);foreach(var o in q.objectives)foreach(string e in o.events)s.RecordVeldrathFact(e);
            string before=JsonUtility.ToJson(s.Capture());Assert.That(s.RewardVeldrathQuest(q),Is.False);Assert.That(JsonUtility.ToJson(s.Capture()),Is.EqualTo(before));Assert.That(s.VeldrathQuestStatus(q),Is.EqualTo(CampaignQuestStatus.Ready));
            s.Consume("material.ore",50);Assert.That(s.RewardVeldrathQuest(q),Is.True);Assert.That(s.RewardVeldrathQuest(q),Is.False);
        }
        [Test]public void FullWalletPreflightCannotCommitHalfAMandateChoice()
        {
            var s=Session();Assert.That(s.Acquire("material.biome",1000000),Is.True);s.RecordVeldrathFact("d3.mechanism");var n=Data.nodes.First(x=>x.id=="s.will");string before=JsonUtility.ToJson(s.Capture());
            Assert.That(s.CanCommitVeldrathChoice(n,1),Is.False);Assert.That(s.CanCommitVeldrathChoice(n,0),Is.True);Assert.That(JsonUtility.ToJson(s.Capture()),Is.EqualTo(before));
        }
        [Test]public void MissingConsumableCannotSpendOrCommitAChoice()
        {
            var s=Session();var n=Array.Find(Data.nodes,x=>x.id=="p.patients");s.RecordVeldrathFact("d2.mechanism");string before=JsonUtility.ToJson(s.Capture());
            Assert.That(s.CommitVeldrathChoice(n,1),Is.False);Assert.That(JsonUtility.ToJson(s.Capture()),Is.EqualTo(before));
        }
        [Test]public void LegacyInventoryLoadsAndHistoricalFactsUnlockNewMainObjectives()
        {
            var s=Session();var legacy=s.Capture();Assert.That(legacy.questFlags,Is.Empty);s.Restore(legacy);s.RecordVeldrathFact("r.brief");s.RecordVeldrathFact("r.trail");s.RecordVeldrathFact("r.iria");
            s.ResolveVeldrathQuests(Data);Assert.That(s.QuestComplete("veldrath:q:1:main:1"),Is.False,"A saved investigation in progress still needs the new physical route mark");s.RecordVeldrathFact("r.routeMarked");s.ResolveVeldrathQuests(Data);Assert.That(s.QuestComplete("veldrath:q:1:main:1"),Is.True);Assert.That(s.QuestAccepted("veldrath:q:1:preparation"),Is.True);Assert.That(s.QuestAccepted("veldrath:q:1:main:2"),Is.False);
        }
        [Test]public void CompletedHistoricalChaptersKeepRewardsAndDoNotReopenForNewFieldObjectives()
        {
            var s=Session();var save=s.Capture();save.questFlags=Data.quests.Where(q=>q.type=="Principal").Select(q=>q.id).ToArray();save.claimedRewards=save.questFlags.Select(id=>id+":reward").ToArray();s.Restore(save);int xp=s.Experience;
            foreach(var q in Data.quests.Where(q=>q.type=="Principal")){Assert.That(s.VeldrathQuestStatus(q),Is.EqualTo(CampaignQuestStatus.Completed));Assert.That(s.RewardVeldrathQuest(q),Is.False);}s.ResolveVeldrathQuests(Data);Assert.That(s.Experience,Is.EqualTo(xp));
        }
        [Test]public void FalseVoiceFailureNeverBlocksTheMainChain()
        {
            var s=Session();s.RecordVeldrathFact("g.falseSuspected");s.ResolveVeldrathQuests(Data);
            Assert.That(s.VeldrathQuestStatus(Data.Find("veldrath:q:2:secret:2")),Is.EqualTo(CampaignQuestStatus.Failed));
            Assert.That(s.VeldrathQuestStatus(Data.Find("veldrath:q:2:main:1")),Is.EqualTo(CampaignQuestStatus.Locked));
        }
        [Test]public void AllObjectiveFactsHaveARealAuthoredOrLegacyEventProducer()
        {
            var produced=new HashSet<string>(new[]{"g.voiceRead","g.firstTruth","s.core","s.central","p.apothecary"});
            for(int i=0;i<4;i++){produced.Add("enter"+i);produced.Add("d"+i+".mechanism");produced.Add("d"+i+".boss");produced.Add("d"+i+".secret");for(int j=1;j<=3;j++)produced.Add("d"+i+".cleared"+j);}
            for(int c=0;c<4;c++){produced.Add("prep"+c+".resource");produced.Add("prep"+c+".clear");}
            foreach(var n in Data.nodes){produced.Add(n.eventId);foreach(var c in n.choices){produced.Add(c.eventId);foreach(string fact in c.facts)produced.Add(fact);}}
            foreach(var q in Data.quests)foreach(var o in q.objectives)foreach(string id in o.events)Assert.That(produced.Contains(id),Is.True,q.name+" references "+id);
        }
        [Test]public void QuestExperienceAndNoWeaponSpecificRewardsKeepEarlyProgressionBounded()
        {
            // Kills, exterior clears and discoveries already fund the original level curve.
            // Supplemental story XP must fit that same budget instead of paying it twice.
            var ext=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");int XP(Edrath.Enemies.EnemyDefinition p)=>p.Role==Edrath.Enemies.EnemyRole.Boss?200:30+(int)p.Role*8;
            int xp=Data.quests.Sum(q=>q.experience)+ext.Resources.Sum(r=>r.Experience)+Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary").Experience;
            foreach(var zone in ext.Zones){xp+=zone.CompletionExperience;foreach(var spawn in zone.Enemies)xp+=XP(Edrath.Enemies.EnemySpawnResolver.Resolve(ext.Profiles,spawn));}
            for(int i=0;i<3;i++){var d=VeldrathDungeonDefinition.Load(i);xp+=d.SecretExperience;foreach(var wave in d.Encounters)foreach(var spawn in wave.Enemies)xp+=XP(Edrath.Enemies.EnemySpawnResolver.Resolve(d.Profiles,spawn));}
            var c=CanonicalVeldrathContent.Active;xp+=4*XP(c.Wolf)+2*XP(c.BarkGuardian)+XP(c.Deer)+100;
            // LevelFor is the legacy save curve. Compare the active campaign and the actual inventory service.
            var campaign=Session();campaign.BindCampaignCurve(Edrath.Progression.CampaignDifficulty.Intermediate);
            Assert.True(campaign.Claim("test:quest-budget",xp,Array.Empty<ItemStack>()));
            TestContext.WriteLine($"XP {xp}, legacy {InventorySaveState.LevelFor(xp)}, campaign {campaign.Level}");
            Assert.That(campaign.Level,Is.EqualTo(InventorySaveState.CampaignLevel(xp)));
            Assert.That(campaign.Level,Is.EqualTo(10),"All one-time rewards plus 100 starter exploration XP stay on the GDD regional curve");
            foreach(var q in Data.quests)foreach(var item in q.rewards)Assert.That(ItemCatalogue.Get(item.id).Category,Is.Not.EqualTo(ItemCategory.Weapon));
        }
    }
}
