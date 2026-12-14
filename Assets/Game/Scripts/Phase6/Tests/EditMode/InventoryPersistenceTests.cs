using System;
using System.IO;
using System.Linq;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Phase6.Tests
{
    public sealed class InventoryPersistenceTests
    {
        SaveStore store;
        [SetUp]public void Setup(){store=new SaveStore(Path.GetFullPath(Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence","EditSaves",Guid.NewGuid().ToString("N"),"inventory.json")));}
        [Test]public void LegacyTypedV1WithoutInventoryLoadsWithNullEnvelope()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(store.FilePath));File.WriteAllText(store.FilePath,"{\"schemaVersion\":1,\"sceneId\":\"prototype-room\",\"restPointId\":\"rest-01\"}");var read=store.Load();Assert.That(read.Success,Is.True);Assert.That(read.Data.inventory,Is.Null);
            read.Data.inventory=new InventorySaveState();store.Save(read.Data);Assert.That(store.Load().Data.inventory.level,Is.EqualTo(1));Assert.That(File.Exists(store.BackupPath),Is.True);
        }
        [Test]public void RealStoreRoundTripKeepsWalletItemsArmorRecipesXpAndClaimedRewards()
        {
            var weapon=new WeaponSaveState();var bank=new WeaponProgression(weapon);var bag=new InventorySession(bank.Material,bank.TryExchangeMaterials);
            bag.Acquire("material.coins",1000);bag.Acquire("material.plant",12);bag.Acquire("armor.travel",1);bag.EquipArmor("armor.travel");bag.Craft("potion.health");bag.Claim("enemy:stable:1",600,new[]{new ItemStack("scroll.fire",2)});bag.Allocate(0);
            var save=SaveData.AtRestPoint("prototype-room","rest-01");bank.WriteTo(weapon);save.weapons=weapon;save.inventory=bag.Capture();store.Save(save);var read=store.Load();Assert.That(read.Success,Is.True);var restoredBank=new WeaponProgression(read.Data.weapons);var restored=new InventorySession(restoredBank.Material,restoredBank.TryExchangeMaterials,read.Data.inventory);
            Assert.That(restored.Count("material.coins"),Is.EqualTo(995));Assert.That(restored.Count("potion.health"),Is.EqualTo(1));Assert.That(restored.EquippedArmor,Is.EqualTo("armor.travel"));Assert.That(restored.Capture().completedRecipes,Does.Contain("potion.health"));Assert.That(restored.HasClaimed("enemy:stable:1"),Is.True);Assert.That(restored.Attribute(0),Is.EqualTo(1));Assert.That(restored.Claim("enemy:stable:1",600,Array.Empty<ItemStack>()),Is.False);
        }
        [Test]public void InvalidEnvelopeNeverReplacesGoodSave()
        {
            var save=SaveData.AtRestPoint("prototype-room","rest-01");store.Save(save);string before=File.ReadAllText(store.FilePath);save.inventoryStates=new[]{new InventorySaveState(),new InventorySaveState()};Assert.Throws<InvalidDataException>(()=>store.Save(save));Assert.That(File.ReadAllText(store.FilePath),Is.EqualTo(before));
        }
        [Test]public void NewerInventoryVersionIsProtectedFromOverwriteAndBackupFallback()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(store.FilePath));File.WriteAllText(store.FilePath,"{\"schemaVersion\":1,\"sceneId\":\"prototype-room\",\"restPointId\":\"rest-01\",\"inventoryStates\":[{\"version\":99}]}");Assert.That(store.Load().Status,Is.EqualTo(SaveLoadStatus.UnsupportedVersion));Assert.Throws<InvalidDataException>(()=>store.Save(SaveData.AtRestPoint("prototype-room","rest-01")));
        }
        [Test]public void BankExchangeIsAtomicAtBothBoundsAndSharesExistingUpgradeCosts()
        {var bank=new WeaponProgression(new WeaponSaveState());Assert.That(bank.TryExchangeMaterials(new[]{50,3,0,0,0,0,0}),Is.True);Assert.That(bank.TryExchangeMaterials(new[]{-51,0,0,0,0,0,0}),Is.False);Assert.That(bank.Material(UpgradeMaterial.Coins),Is.EqualTo(50));Assert.That(bank.TryUpgrade(WeaponKind.Staff,UpgradeBranch.Offensive,out _),Is.True);Assert.That(bank.Material(UpgradeMaterial.Coins),Is.Zero);Assert.That(bank.Material(UpgradeMaterial.Basic),Is.Zero);}
        [Test]public void EquipmentCapacityChangesPreserveResourceFractionAndRecoveryClock()
        {var pool=new Edrath.Character.ResourcePool(100);pool.Drain(37,10);for(int i=0;i<1000;i++)pool.SetMaximum(100);Assert.That(pool.Value,Is.EqualTo(63));pool.SetMaximum(200);Assert.That(pool.Value,Is.EqualTo(126));Assert.That(pool.LastSpentTime,Is.EqualTo(10));Assert.Throws<ArgumentOutOfRangeException>(()=>pool.SetMaximum(float.NaN));}
        [Test]public void AllFiveRaritiesAndFifteenOwnIconsAreAuthoredWithoutChangingApprovedLibrary()
        {Assert.That(ItemCatalogue.All.Select(x=>x.Rarity).Distinct().Count(),Is.EqualTo(5));foreach(var item in ItemCatalogue.All)Assert.That(Resources.Load<Sprite>("InventoryIconsR2/"+item.Id)??Resources.Load<Sprite>("InventoryIcons/"+item.Id),Is.Not.Null,item.Id);var library=Resources.Load<Edrath.Enemies.CombatFxLibrary>("CombatFxApproved");library.Validate();Assert.That(library.Entries.Length,Is.EqualTo(20));}
    }
}
