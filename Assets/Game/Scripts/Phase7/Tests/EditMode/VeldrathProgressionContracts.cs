using System;
using System.Linq;
using Edrath.Inventory;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathProgressionContracts
    {
        static VeldrathQuestCatalogue Data=>VeldrathQuestCatalogue.Load();
        static InventorySession Session(){var wallet=new int[7];return new InventorySession(m=>wallet[(int)m],d=>{for(int i=0;i<7;i++)wallet[i]+=d[i];return true;},new InventorySaveState());}
        static string Id(int c,int n)=>"veldrath:q:"+(c+1)+":main:"+n;
        static void Complete(InventorySession s,string id)
        {if(s.QuestComplete(id))return;var q=Data.Find(id);foreach(var pre in q.requires)Complete(s,pre);if(!s.QuestAccepted(id))Assert.True(s.AcceptVeldrathQuest(q));foreach(var o in q.objectives)foreach(var fact in o.events)s.RecordVeldrathFact(fact);Assert.True(s.RewardVeldrathQuest(q),id);}
        [Test]public void NewCampaignStartsOneChapterAndFourAccessesRemainLocked()
        {
            var s=Session();s.ResolveVeldrathQuests(Data);
            Assert.AreEqual(1,Data.quests.Count(q=>q.type=="Principal"&&s.VeldrathQuestStatus(q)==CampaignQuestStatus.Active));
            for(int c=0;c<4;c++)Assert.False(s.VeldrathDungeonAccess(c),"Premature dungeon "+c);
        }
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)]public void PreparationOpensMainInvestigationThenDungeonThenNextChapter(int c)
        {
            var s=Session();if(c>0)Complete(s,Id(c-1,8));s.ResolveVeldrathQuests(Data);Complete(s,Id(c,1));s.ResolveVeldrathQuests(Data);
            var prep=Data.Find("veldrath:q:"+(c+1)+":preparation");Assert.AreEqual(CampaignQuestStatus.Active,s.VeldrathQuestStatus(prep));
            Assert.AreEqual(CampaignQuestStatus.Locked,s.VeldrathQuestStatus(Data.Find(Id(c,2))));
            Assert.AreEqual(prep.id,s.PendingVeldrathRequirement(Data.Find(Id(c,2)),Data).id);
            Complete(s,prep.id);s.ResolveVeldrathQuests(Data);Assert.False(s.VeldrathDungeonAccess(c));Assert.AreEqual(CampaignQuestStatus.Active,s.VeldrathQuestStatus(Data.Find(Id(c,2))));
            Complete(s,Id(c,2));Assert.True(s.VeldrathDungeonAccess(c));
            Complete(s,Id(c,8));s.ResolveVeldrathQuests(Data);if(c<3)Assert.AreEqual(CampaignQuestStatus.Active,s.VeldrathQuestStatus(Data.Find(Id(c+1,1))));
        }
        [Test]public void MandatoryPreparationHasNoMoralBranchAndNoObjectiveBehindItsDoor()
        {
            foreach(var q in Data.quests.Where(q=>q.id.EndsWith(":preparation")||q.id.EndsWith(":main:2")))
            {
                foreach(var o in q.objectives)foreach(var fact in o.events)
                {
                    if(fact.StartsWith("prep")||new[]{"r.tablet","g.last","p.evidence"}.Contains(fact))continue;
                    var producers=Data.nodes.Where(n=>n.eventId==fact).ToArray();Assert.IsNotEmpty(producers,q.name+" "+fact);
                    Assert.True(producers.Any(n=>n.scene=="outside"),q.name+" requires its own interior");
                }
                Assert.IsEmpty(q.failEvents);
            }
        }
        [Test]public void HistoricalVisitsAndCompletionsStayAccessibleWithoutNewReward()
        {
            var s=Session();var save=s.Capture();save.questFlags=new[]{Id(0,2)};s.Restore(save);
            Assert.AreEqual(CampaignQuestStatus.Completed,s.VeldrathQuestStatus(Data.Find(Id(0,2))));Assert.True(s.VeldrathDungeonAccess(0));Assert.False(s.RewardVeldrathQuest(Data.Find(Id(0,2))));
            for(int c=0;c<4;c++){Assert.True(s.VeldrathDungeonAccess(c,true));s.RecordVeldrathFact("enter"+c);Assert.True(s.VeldrathDungeonAccess(c));}
            Assert.AreEqual(1,s.CreditHistoricalVeldrathPreparations(Data));Assert.True(s.QuestComplete("veldrath:q:1:preparation"));Assert.AreEqual(0,s.CreditHistoricalVeldrathPreparations(Data));Assert.AreEqual(0,s.Experience);
            var restored=Session();restored.Restore(s.Capture());Assert.True(restored.QuestComplete("veldrath:q:1:preparation"));Assert.False(restored.RewardVeldrathQuest(Data.Find("veldrath:q:1:preparation")));
        }
        [Test]public void MeleeHitsVisibleBodyAtSectorEdgeAndKeepsReachAndRearRejection()
        {
            var go=new GameObject("LargeEnemyBody");try
            {
                var c=go.AddComponent<CapsuleCollider>();c.radius=.7f;c.height=2;c.center=Vector3.up;
                go.transform.position=new Vector3(.9f,0,1.2f);Physics.SyncTransforms();
                Assert.Greater(Vector3.Angle(Vector3.forward,Vector3.ProjectOnPlane(c.bounds.center-Vector3.up,Vector3.up)),15,"Historical centre-only cone rejects this visible body");
                Assert.True(WeaponWorld.TryMeleeContact(c,Vector3.up,Vector3.forward,1.6f,30,out _));
                go.transform.position=Vector3.back*1.8f;Physics.SyncTransforms();Assert.False(WeaponWorld.TryMeleeContact(c,Vector3.up,Vector3.forward,1.6f,30,out _));
                go.transform.position=Vector3.forward*2.6f;Physics.SyncTransforms();Assert.False(WeaponWorld.TryMeleeContact(c,Vector3.up,Vector3.forward,1.6f,30,out _));
                go.transform.position=new Vector3(0,4,1);Physics.SyncTransforms();Assert.False(WeaponWorld.TryMeleeContact(c,Vector3.up,Vector3.forward,1.6f,30,out _));
            }finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test]public void AudioIsImportedStereoMusicWithNoMissingBeds()
        {var b=Resources.Load<VeldrathSoundscapeBank>("VeldrathSoundscape");Assert.NotNull(b);foreach(var c in new[]{b.Score,b.Combat,b.ForestBed,b.DungeonBed,b.EarthStep,b.StoneStep,b.Detail})Assert.NotNull(c);Assert.AreEqual(64,b.Score.length,.01f);Assert.AreEqual(2,b.Score.channels);Assert.AreEqual(b.Score.samples,b.Combat.samples);}
        [Test]public void DungeonAudioDetailsResolveFourDifferentImportedRecordings()
        {
            var bank=Resources.Load<VeldrathSoundscapeBank>("VeldrathSoundscape");Assert.NotNull(bank);
            var details=new[]{bank.RootCreak,bank.StoneDrips,bank.BrazierCrackle,bank.AirBed};
            foreach(var clip in details){Assert.NotNull(clip,"Missing dungeon sound reference");Assert.Greater(clip.length,.1f);Assert.Greater(clip.samples,0);}
            Assert.AreEqual(4,details.Distinct().Count(),"Each environmental layer must retain its own recording");
        }
        [Test]public void TownRestIsARegisteredCanonicalContinuePointAndKeepsLegacyRules()
        {
            var save=Edrath.Persistence.SaveData.AtRestPoint(Edrath.Core.PhaseSevenScenes.ReferenceId,"veldrath-town-plaza");
            save.referenceWorld=new Edrath.Persistence.ReferenceWorldState{sceneId=save.sceneId,completedEncounters=0};
            save.canonicalVeldrath=new Edrath.Persistence.CanonicalVeldrathState();
            Assert.True(Edrath.SceneFlow.Bootstrap.IsWorldSnapshot(save));
            save.canonicalVeldrath=null;Assert.False(Edrath.SceneFlow.Bootstrap.IsWorldSnapshot(save),"Town rest requires the canonical campaign");
            save.canonicalVeldrath=new Edrath.Persistence.CanonicalVeldrathState();save.restPointId="unregistered-town";Assert.False(Edrath.SceneFlow.Bootstrap.IsWorldSnapshot(save));
            save.restPointId="reference-entry";save.canonicalVeldrath=null;Assert.True(Edrath.SceneFlow.Bootstrap.IsWorldSnapshot(save),"Legacy entry saves remain supported");
        }
    }
}
