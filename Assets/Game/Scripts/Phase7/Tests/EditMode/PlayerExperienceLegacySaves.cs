using System;using System.IO;using System.Linq;using Edrath.Inventory;using Edrath.Persistence;using Edrath.Weapons;using NUnit.Framework;using UnityEngine;
namespace Edrath.Veldrath.Tests
{
 public sealed class PlayerExperienceLegacySaves
 {
  [TestCase("VerifiedTown1Checkpoint.json")]
  [TestCase("Checkpoints/ContinuedRun-05/Town-2.json")]
  [TestCase("VerifiedTown3Checkpoint.json")]
  [TestCase("Checkpoints/ContinuedRun-19/Town-4.json")]
  public void HistoricalCampaignKeepsEveryLedgerAndInvestment(string relative)
  {
   string path=".phase-evidence/VeldrathAdventure_20261211/"+relative;string raw=File.ReadAllText(path);var migrated=new SaveStore(path).Load();Assert.True(migrated.Success,migrated.Detail);var old=migrated.Data;old.inventory.Validate();
   var bank=new WeaponProgression(old.weapons);var session=new InventorySession(bank.Material,bank.TryExchangeMaterials,old.inventory);var current=session.Capture();
   Assert.AreEqual(old.inventory.level,current.level);Assert.AreEqual(old.inventory.experience,current.experience);Assert.AreEqual(old.inventory.equippedArmor,current.equippedArmor);Assert.AreEqual(0,current.skillPoints);
   for(int i=0;i<4;i++)Assert.GreaterOrEqual(current.attributes[i],old.inventory.attributes[i]);
   CollectionAssert.AreEqual(old.inventory.claimedRewards,current.claimedRewards);CollectionAssert.AreEqual(old.inventory.questFlags,current.questFlags);CollectionAssert.AreEqual(old.inventory.items.Select(x=>x.id+":"+x.count),current.items.Select(x=>x.id+":"+x.count));
   string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);string dest=root+"/"+Path.GetFileNameWithoutExtension(relative)+"-migrated.json";old.inventory=current;var store=new SaveStore(dest);store.Save(old);var loaded=store.Load();Assert.True(loaded.Success);var again=new InventorySession(bank.Material,bank.TryExchangeMaterials,loaded.Data.inventory);Assert.AreEqual(JsonUtility.ToJson(current),JsonUtility.ToJson(again.Capture()));Assert.AreEqual(raw,File.ReadAllText(path),"Historical evidence remains immutable");
  }
 }
}
