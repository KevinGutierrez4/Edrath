using System;
using System.Linq;
using Edrath.Inventory;
using Edrath.Weapons;
using NUnit.Framework;

namespace Edrath.Phase6.Tests
{
    public sealed class InventoryTransactionTests
    {
        int[] wallet;InventorySession session;
        [SetUp] public void Setup(){wallet=new int[7];session=New();}
        InventorySession New(InventorySaveState state=null)=>new InventorySession(k=>wallet[(int)k],delta=>{for(int i=0;i<7;i++)if((long)wallet[i]+delta[i]<0||(long)wallet[i]+delta[i]>1000000)return false;for(int i=0;i<7;i++)wallet[i]+=delta[i];return true;},state);
        [Test] public void CatalogueContainsCanonicalEightConsumablesSevenScrollsFourWeapons()
        {Assert.That(ItemCatalogue.All.Count(x=>x.Effect>ItemEffect.None&&x.Effect<=ItemEffect.Ration),Is.EqualTo(8));Assert.That(ItemCatalogue.All.Count(x=>x.Effect>=ItemEffect.FireLance),Is.EqualTo(7));Assert.That(ItemCatalogue.All.Count(x=>x.Category==ItemCategory.Weapon),Is.EqualTo(4));Assert.That(ItemCatalogue.All.Select(x=>x.Id).Distinct().Count(),Is.EqualTo(ItemCatalogue.All.Count));}
        [Test] public void CapacityCountsStacksRatherThanKindsAndRefusesWithoutMutation()
        {var s=new InventorySaveState{capacity=1};session=New(s);Assert.That(session.Acquire("potion.health",20),Is.True);Assert.That(session.Acquire("potion.health",1),Is.False);Assert.That(session.Count("potion.health"),Is.EqualTo(20));Assert.That(session.Acquire("potion.mana",1),Is.False);}
        [Test] public void WalletIsSharedAndDoesNotConsumeBagSlots(){Assert.That(session.Acquire("material.coins",900),Is.True);Assert.That(wallet[0],Is.EqualTo(900));Assert.That(session.UsedSlots,Is.Zero);}
        [Test] public void BuySellHaveRealCostsAndNoArbitrage(){wallet[0]=100;Assert.That(session.Buy("potion.health",2),Is.True);Assert.That(wallet[0],Is.EqualTo(50));Assert.That(session.Count("potion.health"),Is.EqualTo(2));Assert.That(session.Sell("potion.health",2),Is.True);Assert.That(wallet[0],Is.EqualTo(66));Assert.That(session.Sell("potion.health",1),Is.False);}
        [Test] public void FullInventoryDoesNotChargeMerchant(){session=New(new InventorySaveState{capacity=1});session.Acquire("potion.health",20);wallet[0]=100;Assert.That(session.Buy("potion.mana",1),Is.False);Assert.That(wallet[0],Is.EqualTo(100));}
        [Test] public void CraftingCannotPartiallySpendIngredients(){wallet[0]=100;session.Acquire("material.plant",1);Assert.That(session.Craft("potion.health"),Is.False);Assert.That(wallet[0],Is.EqualTo(100));Assert.That(session.Count("material.plant"),Is.EqualTo(1));}
        [Test] public void AllCanonicalRecipesProduceAndConsumeExactlyOnce(){wallet[0]=10000;session.Acquire("material.plant",50);foreach(var item in ItemCatalogue.All.Where(x=>x.Effect!=ItemEffect.None)){int before=session.Count(item.Id);Assert.That(session.Craft(item.Id),Is.True,item.Id);Assert.That(session.Count(item.Id),Is.EqualTo(before+1));}Assert.That(session.Capture().completedRecipes.Length,Is.EqualTo(15));}
        [Test] public void ClaimedRewardSurvivesSerializationAndCannotBeFarmed(){Assert.That(session.Claim("chest:test",300,new[]{new ItemStack("potion.health",2)}),Is.True);string json=UnityEngine.JsonUtility.ToJson(session.Capture());session=New(UnityEngine.JsonUtility.FromJson<InventorySaveState>(json));Assert.That(session.Claim("chest:test",300,new[]{new ItemStack("potion.health",2)}),Is.False);Assert.That(session.Count("potion.health"),Is.EqualTo(2));Assert.That(session.Experience,Is.EqualTo(300));}
        [Test] public void FullBagKeepsRewardAvailableForLater(){session=New(new InventorySaveState{capacity=1});session.Acquire("potion.health",20);Assert.That(session.Claim("enemy:1",50,new[]{new ItemStack("potion.mana",1)}),Is.False);Assert.That(session.HasClaimed("enemy:1"),Is.False);Assert.That(session.Experience,Is.Zero);session.Consume("potion.health",20);Assert.That(session.Claim("enemy:1",50,new[]{new ItemStack("potion.mana",1)}),Is.True);}
        [Test] public void RewardObserverCannotClaimSameRewardReentrantly(){int calls=0;session.Changed+=()=>{if(calls++==0)Assert.That(session.Claim("enemy:1",50,new[]{new ItemStack("potion.health",1)}),Is.False);};Assert.That(session.Claim("enemy:1",50,new[]{new ItemStack("potion.health",1)}),Is.True);Assert.That(session.Count("potion.health"),Is.EqualTo(1));}
        [Test] public void LevelCapFortyAndExactlyThirtyNineAttributePoints(){session.Claim("xp:cap",1000000,Array.Empty<ItemStack>());Assert.That(session.Level,Is.EqualTo(40));Assert.That(session.SkillPoints,Is.Zero);CollectionAssert.AreEqual(new[]{10,10,10,9},session.State.attributes);Assert.That(session.Allocate(0),Is.False);session.Capture().Validate();}
        [TestCase(1,1)] [TestCase(10,1)] [TestCase(11,2)] [TestCase(20,2)] [TestCase(21,3)] [TestCase(30,3)] [TestCase(31,4)] [TestCase(40,4)]
        public void TenRecommendedLevelsPerContinent(int level,int continent)=>Assert.That(InventorySaveState.RecommendedContinent(level),Is.EqualTo(continent));
        [Test] public void DiscardRequiresConfirmationAndProtectsQuestRelicEquipment(){session.Acquire("quest.proof",1);session.Acquire("relic.ancient",1);session.Acquire("potion.health",2);session.Acquire("armor.travel",1);session.EquipArmor("armor.travel");Assert.That(session.Discard("quest.proof",1,true),Is.False);Assert.That(session.Discard("relic.ancient",1,true),Is.False);Assert.That(session.Discard("armor.travel",1,true),Is.False);Assert.That(session.Discard("potion.health",1,false),Is.False);Assert.That(session.Discard("potion.health",1,true),Is.True);}
        [Test] public void QuestDeliveryCannotRepeatAfterLoad(){session.Acquire("quest.proof",1);Assert.That(session.DeliverQuest("quest:test","quest.proof",1),Is.True);session=New(session.Capture());Assert.That(session.DeliverQuest("quest:test","quest.proof",1),Is.False);}
        [Test] public void UnknownNegativeOverflowAndCorruptDataAreRejected(){Assert.That(session.Acquire("invalid",1),Is.False);Assert.That(session.Acquire("potion.health",-1),Is.False);Assert.That(session.Acquire("material.coins",1000001),Is.False);Assert.Throws<ArgumentException>(()=>New(new InventorySaveState{level=40}));Assert.Throws<ArgumentException>(()=>New(new InventorySaveState{items=new[]{new ItemStack("potion.health",1),new ItemStack("potion.health",1)}}));}
        [Test] public void ItemEffectsClocksCanFreezeAndRoundTrip(){session.CommitUse(ItemEffect.Concentration);session.Tick(0);Assert.That(session.Focused,Is.True);Assert.That(session.UseCooldown,Is.EqualTo(1.2f));session=New(session.Capture());session.Tick(1.2f);Assert.That(session.UseCooldown,Is.Zero);session.Tick(20);Assert.That(session.Focused,Is.False);}
        [Test] public void CaptureCannotMutateLiveInventory(){session.Acquire("potion.health",2);var copy=session.Capture();copy.items[0].count=900;copy.attributes[0]=30;Assert.That(session.Count("potion.health"),Is.EqualTo(2));Assert.That(session.Attribute(0),Is.Zero);}
    }
}
