using System;
using Edrath.Inventory;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Phase6.Tests
{
    public sealed class EquipmentUpgradeTests
    {
        [Test]public void ArmorSharesFourExistingCostTiersAndPersistsWithoutChangingWeaponBranches()
        {
            var state=new WeaponSaveState();var bank=new WeaponProgression(state);bank.TryExchangeMaterials(new[]{1000,10,10,10,10,10,1});var bag=new InventorySession(bank.Material,bank.TryExchangeMaterials);bag.Acquire("armor.travel",1);
            for(int i=0;i<3;i++)Assert.That(bag.UpgradeArmor("armor.travel",bank),Is.True);int coins=bank.Material(UpgradeMaterial.Coins);Assert.That(bag.UpgradeArmor("armor.travel",bank),Is.False);Assert.That(bank.Material(UpgradeMaterial.Coins),Is.EqualTo(coins));
            bag.Acquire("quest.proof",1);Assert.That(bag.DeliverQuest("quest:equipment","quest.proof",1),Is.True);Assert.That(bag.UpgradeArmor("armor.travel",bank,"quest:equipment"),Is.True);Assert.That(bank.Material(UpgradeMaterial.Core),Is.Zero);Assert.That(bag.ArmorLevel("armor.travel"),Is.EqualTo(4));Assert.That(bank.Level(WeaponKind.Staff,UpgradeBranch.Offensive),Is.Zero);
            var saved=JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(bag.Capture()));saved.Validate();var restored=new InventorySession(bank.Material,bank.TryExchangeMaterials,saved);Assert.That(restored.ArmorLevel("armor.travel"),Is.EqualTo(4));Assert.That(restored.UpgradeArmor("armor.travel",bank,"quest:equipment"),Is.False);Assert.That(restored.Sell("armor.travel",1),Is.False);
        }
        [Test]public void ArmorUpgradePreflightRefusesMissingResourcesAndInvalidOwnedGear()
        {
            var bank=new WeaponProgression(new WeaponSaveState());var bag=new InventorySession(bank.Material,bank.TryExchangeMaterials);bag.Acquire("armor.travel",1);Assert.That(bag.UpgradeArmor("armor.travel",bank),Is.False);Assert.That(bag.UpgradeArmor("potion.health",bank),Is.False);Assert.That(bag.ArmorLevel("armor.travel"),Is.Zero);
            var invalid=new InventorySaveState{equipmentUpgrades=new[]{new EquipmentUpgradeState{id="armor.travel",level=2}}};Assert.Throws<ArgumentException>(()=>invalid.Validate());
        }
    }
}
