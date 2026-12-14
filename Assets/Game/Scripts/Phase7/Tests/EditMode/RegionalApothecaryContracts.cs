using System;
using System.Linq;
using Edrath.Character;
using Edrath.Inventory;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalApothecaryContracts
    {
        InventorySession session;int walletCalls,notifications;
        VeldrathApothecaryDefinition Definition=>Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary");
        ItemStack[] Costs=>Definition.IngredientItems.Select(id=>new ItemStack(id,1)).ToArray();
        [SetUp]public void Setup(){walletCalls=0;notifications=0;session=new InventorySession(_=>0,delta=>{walletCalls++;return Array.TrueForAll(delta,v=>v==0);},new InventorySaveState{capacity=3});session.Changed+=()=>notifications++;}
        void Ingredients(){foreach(var cost in Costs)Assert.That(session.Acquire(cost.id,1),Is.True);}
        bool Deliver(ItemStack[] rewards=null)=>session.CompleteItemDeliveryQuest(CanonicalVeldrathDirector.ApothecaryQuest,CanonicalVeldrathDirector.ApothecaryReward,Costs,Definition.Experience,rewards??Definition.Reward);
        [Test]public void MissingQuestOrIngredientNeverConsumesItemsOrAwardsProgress()
        {
            Ingredients();string before=JsonUtility.ToJson(session.Capture());Assert.That(Deliver(),Is.False);Assert.That(JsonUtility.ToJson(session.Capture()),Is.EqualTo(before));
            session.AcceptQuest(CanonicalVeldrathDirector.ApothecaryQuest);session.Consume(Costs[2].id);before=JsonUtility.ToJson(session.Capture());Assert.That(Deliver(),Is.False);Assert.That(JsonUtility.ToJson(session.Capture()),Is.EqualTo(before));
        }
        [Test]public void ConfigurableRewardCapacityFailureIsAtomicAndCanBeRetried()
        {
            Ingredients();session.AcceptQuest(CanonicalVeldrathDirector.ApothecaryQuest);string before=JsonUtility.ToJson(session.Capture());walletCalls=notifications=0;
            var overCapacity=Definition.Reward.Concat(new[]{new ItemStack("potion.stamina",1)}).ToArray();Assert.That(Deliver(overCapacity),Is.False);Assert.That(JsonUtility.ToJson(session.Capture()),Is.EqualTo(before));Assert.That(walletCalls,Is.Zero);Assert.That(notifications,Is.Zero);
            Assert.That(Deliver(),Is.True,"Three consumed ingredient slots permit the configured three potion types even with a full bag");
        }
        [Test]public void SuccessfulDeliveryCommitsOnceWithoutLiveWalletCallbacksAndSurvivesReload()
        {
            Ingredients();session.AcceptQuest(CanonicalVeldrathDirector.ApothecaryQuest);walletCalls=notifications=0;Assert.That(Deliver(),Is.True);Assert.That(walletCalls,Is.Zero);Assert.That(notifications,Is.EqualTo(1));
            foreach(var c in Costs)Assert.That(session.Count(c.id),Is.Zero);foreach(var r in Definition.Reward)Assert.That(session.Count(r.id),Is.EqualTo(r.count));Assert.That(session.Experience,Is.EqualTo(Definition.Experience));Assert.That(session.QuestComplete(CanonicalVeldrathDirector.ApothecaryQuest),Is.True);
            var saved=JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(session.Capture()));session.Restore(saved);string before=JsonUtility.ToJson(session.Capture());Assert.That(Deliver(),Is.False);Assert.That(JsonUtility.ToJson(session.Capture()),Is.EqualTo(before));
        }
        [Test]public void QuestIngredientsStayProtectedAndProfileUsesOnlyApprovedItemRewardCategories()
        {
            Definition.Validate();Assert.That(Definition.IngredientItems.Distinct().Count(),Is.EqualTo(3));foreach(string id in Definition.IngredientItems){Assert.That(ItemCatalogue.Get(id).Protected,Is.True);Assert.That(ItemCatalogue.Get(id).Continent,Is.EqualTo(1));}
            Assert.That(Definition.IngredientItems,Does.Not.Contain("quest.nucleus_sap"));foreach(var r in Definition.Reward)Assert.That(ItemCatalogue.Get(r.id).Category,Is.EqualTo(ItemCategory.Consumable));
        }
        [Test]public void SixteenNamedFootAnchoredSpritesPersistAsReferencesWithoutRescalingSource()
        {
            const string path="Assets/Game/Art/Phase9Veldrath_v001/Apothecary_v001.asset";var bank=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>(path);Assert.That(bank.Complete,Is.True);Assert.That(bank.Frames.Distinct().Count(),Is.EqualTo(16));Assert.That(AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count(),Is.EqualTo(16));
            var texture=bank.Frames[0].texture;Assert.That(texture.width,Is.EqualTo(2172));Assert.That(texture.height,Is.EqualTo(724));Assert.That(texture.filterMode,Is.EqualTo(FilterMode.Point));Assert.That(texture.mipmapCount,Is.EqualTo(1));Assert.That(texture.GetPixels32()[0].a,Is.Zero);
            foreach(var sprite in bank.Frames.Distinct()){Assert.That(sprite.name,Does.StartWith("Apothecary_pose"));Assert.That(sprite.pixelsPerUnit,Is.EqualTo(176));Assert.That(sprite.pivot.y,Is.GreaterThan(0));}
            for(int d=0;d<8;d++)Assert.That(bank.Frame(0,d),Is.Not.SameAs(bank.Frame(5,d)),"Distinct speaking pose for every view");
        }
    }
}
