using System;
using Edrath.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class PlayerExperienceProgressionTests
    {
        static InventorySession Bag(InventorySaveState state=null)=>new InventorySession(_=>0,_=>true,state);
        [TestCase(0,100)][TestCase(1,96)][TestCase(2,104)][TestCase(3,108)]
        public void CampaignEconomy(int mode,int cost)
        {
            var b=Bag(); b.BindCampaignCurve((Edrath.Progression.CampaignDifficulty)mode);
            int step=0;
            for(int n=2;n<=40;n++){
                var delta=b.State.Threshold(n)-b.State.Threshold(n-1);
                Assert.AreEqual(InventorySaveState.CampaignXP(n)*cost/100,b.State.Threshold(n));Assert.Greater(delta,step);step=delta;
            }
            for(int i=0;i<100;i++) Assert.True(b.Claim("drop"+i,1,Array.Empty<ItemStack>()));
            Assert.AreEqual(200-cost,b.Experience);Assert.False(b.Claim("drop1",100,Array.Empty<ItemStack>()));
            var again=Bag(b.Capture());Assert.AreEqual(b.Experience,again.Experience);
            var old=Bag(new InventorySaveState{experience=1499,level=5,attributes=new[]{1,1,1,1}});
            old.BindCampaignCurve((Edrath.Progression.CampaignDifficulty)mode);
            Assert.AreEqual(1499,old.Experience);Assert.AreEqual(5,old.Level);old.Capture().Validate();
            Assert.True(old.Claim("large",100000,Array.Empty<ItemStack>()));Assert.AreEqual(40,old.Level);
            Assert.AreEqual(39,System.Linq.Enumerable.Sum(old.State.attributes));old.Capture().Validate();
        }
        [Test] public void AllLegacyLevelEdgesResumeWithoutRepricingEarnedPoints()
        {
            foreach(int mode in new[]{0,1,2,3})for(int n=1;n<=40;n++){
                var old=new InventorySaveState{level=n,skillPoints=n-1,xpMode=(Edrath.Progression.CampaignDifficulty)mode};
                old.experience=n==40?old.Threshold(40):old.Threshold(n+1)-1;
                var bag=Bag(old);bag.BindCampaignCurve(old.xpMode);
                var snap=bag.Capture();snap.Validate();Assert.AreEqual(n,snap.level);Assert.AreEqual(old.experience,snap.experience);
                var resumed=Bag(snap);resumed.BindCampaignCurve(old.xpMode);
                Assert.AreEqual(snap.xpOrigin,resumed.State.xpOrigin);
            }
            Assert.AreEqual(7500,InventorySaveState.CampaignXP(10));
            Assert.AreEqual(22000,InventorySaveState.CampaignXP(20));
            Assert.AreEqual(81000,InventorySaveState.CampaignXP(40));
        }
        [Test] public void GearRejectsMissingDuplicateOrWrongSlots()
        {
            var bag=Bag();bag.Acquire("gear.echo",1);
            Assert.False(bag.Wear(GearSlot.Head,"gear.echo"));
            Assert.False(bag.Wear(GearSlot.Head,"gear.helm"));
            Assert.True(bag.Wear(GearSlot.RightRing,"gear.echo"));
            Assert.False(bag.Wear(GearSlot.LeftRing,"gear.echo"));
            Assert.False(bag.Discard("gear.echo",1,true));
            Assert.False(bag.Sell("gear.echo",1));
            var snap=bag.Capture();snap.Validate();snap.worn[4]="gear.echo";
            Assert.Throws<ArgumentException>(()=>snap.Validate());
            Assert.True(bag.ToggleGear("gear.echo"));
            Assert.True(bag.Discard("gear.echo",1,true));
        }
        [Test] public void LegacyUnspentMigratesOnDetachedCopyAndIsIdempotent()
        {
            var old=new InventorySaveState{experience=1000,level=5,skillPoints=3,attributes=new[]{1,0,0,0}};
            string before=JsonUtility.ToJson(old);var bag=Bag(old);
            Assert.AreEqual(before,JsonUtility.ToJson(old));Assert.AreEqual(0,bag.SkillPoints);
            CollectionAssert.AreEqual(new[]{1,1,1,1},bag.State.attributes);bag.Capture().Validate();
            var again=Bag(bag.Capture());Assert.AreEqual(JsonUtility.ToJson(bag.Capture()),JsonUtility.ToJson(again.Capture()));
        }
        [Test] public void MultipleLevelsHaveOneBudgetAndOneGrowthNotification()
        {
            var bag=Bag();int events=0;bag.LevelIncreased+=(a,b,g)=>{events++;Assert.AreEqual(1,a);Assert.AreEqual(5,b);CollectionAssert.AreEqual(new[]{1,1,1,1},g);};
            Assert.IsTrue(bag.Claim("test.multilevel",1000,Array.Empty<ItemStack>()));Assert.AreEqual(1,events);Assert.AreEqual(5,bag.Level);Assert.AreEqual(0,bag.SkillPoints);
            Assert.IsFalse(bag.Claim("test.multilevel",1000,Array.Empty<ItemStack>()));Assert.AreEqual(1,events);
            Assert.IsFalse(bag.Allocate(0));bag.Capture().Validate();
        }
        [Test] public void ExistingInvestmentAndEveryProgressLedgerArePreserved()
        {
            var old=new InventorySaveState{experience=4500,level=10,attributes=new[]{9,0,0,0},equippedArmor="armor.travel",items=new[]{new ItemStack("armor.travel",1)},claimedRewards=new[]{"old.reward"},questFlags=new[]{"old.quest"}};
            var bag=Bag(old);Assert.AreEqual(9,bag.Attribute(0));Assert.IsTrue(bag.Claim("new.reward",1000,Array.Empty<ItemStack>()));
            Assert.AreEqual(9,bag.Attribute(0));Assert.AreEqual(1,bag.Attribute(1));Assert.AreEqual("armor.travel",bag.EquippedArmor);Assert.IsTrue(bag.HasClaimed("old.reward"));Assert.IsTrue(bag.QuestComplete("old.quest"));bag.Capture().Validate();
        }
        [Test] public void LevelCapAndCurveRemainFortyAndExistingThresholds()
        {
            var bag=Bag();Assert.IsTrue(bag.Claim("cap",100000,Array.Empty<ItemStack>()));Assert.AreEqual(40,bag.Level);
            CollectionAssert.AreEqual(new[]{10,10,10,9},bag.State.attributes);Assert.AreEqual(78000,InventorySaveState.RequiredExperience(40));bag.Capture().Validate();
        }
        [Test] public void CorruptLegacyBudgetsAreRejectedBeforeMigration()
        {Assert.Throws<ArgumentException>(()=>Bag(new InventorySaveState{experience=1000,level=5,skillPoints=5}));}
        [TestCase("gather")][TestCase("delivery")][TestCase("quest")]
        public void EveryRewardRouteAutomaticallyAppliesTheSameGrowth(string route)
        {
            var bag=Bag();int events=0;bag.LevelIncreased+=(a,b,g)=>events++;
            if(route=="gather")Assert.True(bag.Gather("xp.plant",1000,new[]{new ItemStack("material.plant",1)},30));
            if(route=="delivery"){bag.AcceptQuest("delivery");bag.Acquire("material.plant",1);Assert.True(bag.CompleteItemDeliveryQuest("delivery","delivery.reward",new[]{new ItemStack("material.plant",1)},1000,Array.Empty<ItemStack>()));}
            if(route=="quest"){var q=new VeldrathQuestDefinition{id="test.quest",type="Principal",experience=1000};bag.AcceptQuest(q.id);Assert.True(bag.RewardVeldrathQuest(q));}
            Assert.AreEqual(5,bag.Level);Assert.AreEqual(0,bag.SkillPoints);CollectionAssert.AreEqual(new[]{1,1,1,1},bag.State.attributes);Assert.AreEqual(1,events);bag.Capture().Validate();
        }
        [Test]public void AutoAcceptedSecretsRequireAnActualDiscoveryBeforeTracking()
        {
            var bag=Bag();var q=new VeldrathQuestDefinition{id="secret",type="Secreto",objectives=new[]{new VeldrathQuestObjective{events=new[]{"secret.witness"}}}};
            Assert.True(bag.AcceptQuest(q.id));Assert.False(bag.TrackVeldrathQuest(q));bag.RecordVeldrathFact("secret.witness");Assert.True(bag.TrackVeldrathQuest(q));
        }
    }
}
