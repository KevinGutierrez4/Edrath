using System;
using Edrath.Inventory;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Phase6.Tests
{
    public sealed class ContextualInventoryStateTests
    {
        int[] wallet;InventorySession bag;
        InventorySession New(InventorySaveState state=null)=>new InventorySession(k=>wallet[(int)k],d=>{for(int i=0;i<7;i++)if((long)wallet[i]+d[i]<0||(long)wallet[i]+d[i]>1000000)return false;for(int i=0;i<7;i++)wallet[i]+=d[i];return true;},state);
        [SetUp]public void Setup(){wallet=new int[7];bag=New();}
        [Test]public void TransferBothDirectionsConservesItemsAndSharedWallet()
        {Assert.That(bag.EnsureContainer("trial:chest:01",new[]{new ItemStack("material.coins",80),new ItemStack("potion.health",3)}));Assert.That(bag.Transfer("trial:chest:01","material.coins",40,false));Assert.That(wallet[0],Is.EqualTo(40));Assert.That(bag.Transfer("trial:chest:01","potion.health",2,false));Assert.That(bag.Transfer("trial:chest:01","potion.health",1,true));Assert.That(bag.Count("potion.health"),Is.EqualTo(1));Assert.That(Array.Find(bag.Stored("trial:chest:01"),p=>p.id=="potion.health").count,Is.EqualTo(2));}
        [TestCase(0)][TestCase(-1)][TestCase(1000001)]public void InvalidAmountsNeverMutateEitherSide(int n)
        {bag.EnsureContainer("chest",new[]{new ItemStack("potion.health",2)});string before=JsonUtility.ToJson(bag.Capture());Assert.That(bag.Transfer("chest","potion.health",n,false),Is.False);Assert.That(JsonUtility.ToJson(bag.Capture()),Is.EqualTo(before));}
        [Test]public void FullBagCannotLoseChestContents()
        {bag=New(new InventorySaveState{capacity=1});Assert.That(bag.Acquire("potion.stamina",20));bag.EnsureContainer("chest",new[]{new ItemStack("potion.health",2)});string before=JsonUtility.ToJson(bag.Capture());Assert.That(bag.Transfer("chest","potion.health",1,false),Is.False);Assert.That(JsonUtility.ToJson(bag.Capture()),Is.EqualTo(before));}
        [Test]public void EmptyChestCannotWithdrawTwiceAndInitializationCannotRestockIt()
        {bag.EnsureContainer("chest",new[]{new ItemStack("material.coins",1)});Assert.That(bag.Transfer("chest","material.coins",1,false));Assert.That(bag.Transfer("chest","material.coins",1,false),Is.False);bag.EnsureContainer("chest",new[]{new ItemStack("material.coins",100)});Assert.That(bag.Stored("chest"),Is.Empty);Assert.That(wallet[0],Is.EqualTo(1));}
        [Test]public void LegacyClaimDoesNotRecreateChestLoot()
        {bag.Claim("chest",0,new[]{new ItemStack("material.coins",80)});bag=New(JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(bag.Capture())));bag.EnsureContainer("chest",new[]{new ItemStack("material.coins",80)});Assert.That(bag.Stored("chest"),Is.Empty);Assert.That(wallet[0],Is.EqualTo(80));}
        [Test]public void StorageSnapshotIsDetachedAndSurvivesRoundTrip()
        {bag.EnsureContainer("chest",new[]{new ItemStack("potion.health",3)});var copy=bag.Stored("chest");copy[0].count=99;bag=New(JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(bag.Capture())));Assert.That(bag.Stored("chest")[0].count,Is.EqualTo(3));}
        [Test]public void EquippedAndProtectedItemsCannotBeDeposited()
        {bag.EnsureContainer("chest",Array.Empty<ItemStack>());bag.Acquire("armor.travel",1);bag.EquipArmor("armor.travel");bag.Acquire("quest.proof",1);Assert.That(bag.Transfer("chest","armor.travel",1,true),Is.False);Assert.That(bag.Transfer("chest","quest.proof",1,true),Is.False);}
        [Test]public void GatheringRequiresRegenerationAndOnlyDiscoveryGrantsExperience()
        {var grants=new[]{new ItemStack("material.plant",2)};Assert.That(bag.Gather("plant",25,grants,30));Assert.That(bag.Gather("plant",25,grants,30),Is.False);bag.Tick(29);Assert.That(bag.GatherRemaining("plant"),Is.EqualTo(1));bag=New(JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(bag.Capture())));bag.Tick(1);Assert.That(bag.Gather("plant",25,grants,30));Assert.That(bag.Count("material.plant"),Is.EqualTo(4));Assert.That(bag.Experience,Is.EqualTo(25));}
        [Test]public void OldGatherClaimRemainsExhaustedAndNegativeClockRejected()
        {bag.Claim("ore",0,new[]{new ItemStack("material.ore",1)});Assert.That(bag.Gather("ore",25,new[]{new ItemStack("material.ore",2)},30),Is.False);Assert.Throws<ArgumentOutOfRangeException>(()=>bag.TickGathering(-1));}
        [Test]public void AcceptedQuestPersistsAndCannotBeAcceptedOrDeliveredTwice()
        {Assert.That(bag.AcceptQuest("trial"));Assert.That(bag.AcceptQuest("trial"),Is.False);bag=New(JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(bag.Capture())));Assert.That(bag.QuestAccepted("trial"));bag.Acquire("quest.proof",1);Assert.That(bag.DeliverQuest("trial","quest.proof",1));Assert.That(bag.DeliverQuest("trial","quest.proof",1),Is.False);Assert.That(bag.AcceptQuest("trial"),Is.False);}
        [Test]public void InvalidContainerAndClockFailValidation()
        {Assert.Throws<ArgumentException>(()=>new InventorySaveState{containers=new[]{new ContainerState{id="x",items=new[]{new ItemStack("potion.health",-1)}}}}.Validate());Assert.Throws<ArgumentException>(()=>new InventorySaveState{gathering=new[]{new GatherState{id="x",remaining=float.NaN}}}.Validate());}
    }
}
