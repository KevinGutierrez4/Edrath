using System;using System.IO;using Edrath.Character;using Edrath.Enemies;using Edrath.Progression;using Edrath.Persistence;using NUnit.Framework;using UnityEngine;
namespace Edrath.Veldrath.Tests {
 public sealed class PlayerMasterContracts {
  [Test]public void SharedDefendersScaleOnceFromSeparateSpeciesAnchors()
  {
   var a=Profile();var b=Profile();
   try{
    a.Id="xalkora:cazador-lianas";b.Id="xalkora:quimera-jungla";
    a.ExperienceIsEncounterBudget=b.ExperienceIsEncounterBudget=true;
    Assert.AreEqual(650,EnemyProgression.PairExperience(650,a,b));
    a.Level=23;b.Level=27;
    EnemyProgression.Apply(a,CampaignDifficulty.Hard);
    EnemyProgression.Apply(b,CampaignDifficulty.Hard);
    Assert.AreEqual(0,a.Experience+b.Experience);
    Assert.AreEqual(680,EnemyProgression.PairExperience(650,a,b));
    Assert.AreEqual(680,EnemyProgression.PairExperience(650,b,a));
    Assert.AreEqual(0,EnemyProgression.PairExperience(0,a,b));
    b.Level=24;a.Level=21;
    Assert.Less(EnemyProgression.PairExperience(650,a,b),650);
    b.ExperienceIsEncounterBudget=false;
    Assert.Throws<ArgumentException>(()=>EnemyProgression.PairExperience(650,a,b));
   }finally{Release(a);Release(b);}
  }
  EnemyDefinition Profile(){var p=ScriptableObject.CreateInstance<EnemyDefinition>();p.Id="veldrath:lobo-corrupto";p.DisplayName="Lobo";p.Vitals=ScriptableObject.CreateInstance<CharacterGameplayProfile>();p.Vitals.MaximumHealth=55;p.Coins=5;p.Attacks=new[]{new EnemyAttackDefinition{Damage=12,Windup=1,Recovery=1.5f,Cooldown=2}};return p;}
  void Release(EnemyDefinition p){UnityEngine.Object.DestroyImmediate(p.Vitals);UnityEngine.Object.DestroyImmediate(p);}
  [Test]public void IntermediatePreservesAnchoredStatisticsAndRewards(){var p=Profile();try{EnemyProgression.Apply(p,CampaignDifficulty.Intermediate);Assert.That(p.Vitals.MaximumHealth,Is.EqualTo(55));Assert.That(p.Attacks[0].Damage,Is.EqualTo(12));Assert.That(p.Attacks[0].Windup,Is.EqualTo(1));Assert.That(p.Coins,Is.EqualTo(5));Assert.That(p.Level,Is.EqualTo(1));Assert.That(p.Experience,Is.EqualTo(30));}finally{Release(p);}}
  [Test]public void LevelChangesRealHealthDamageDefenseExperienceWithoutPlayerLevel(){var p=Profile();p.Level=4;p.MaximumDefense=20;try{EnemyProgression.Apply(p,CampaignDifficulty.Intermediate);Assert.Greater(p.Vitals.MaximumHealth,55);Assert.Greater(p.Attacks[0].Damage,12);Assert.Greater(p.MaximumDefense,20);Assert.Greater(p.Experience,30);Assert.That(p.Level,Is.EqualTo(4));}finally{Release(p);}}
  [Test]public void DifficultyChangesTempoDamageAndPressureButNotLevelXpOrContent(){float previousHealth=0,previousDamage=0,previousWindup=100;foreach(var d in new[]{CampaignDifficulty.Easy,CampaignDifficulty.Intermediate,CampaignDifficulty.Hard,CampaignDifficulty.Absolute}){var p=Profile();try{EnemyProgression.Apply(p,d);Assert.Greater(p.Vitals.MaximumHealth,previousHealth);Assert.Greater(p.Attacks[0].Damage,previousDamage);Assert.Less(p.Attacks[0].Windup,previousWindup);Assert.That(p.Level,Is.EqualTo(1));Assert.That(p.Experience,Is.EqualTo(30));Assert.That(p.Attacks.Length,Is.EqualTo(1));Assert.That(p.Attacks[0].ActiveSeconds,Is.EqualTo(.18f));previousHealth=p.Vitals.MaximumHealth;previousDamage=p.Attacks[0].Damage;previousWindup=p.Attacks[0].Windup;}finally{Release(p);}}}
  [Test]public void RankIsIndependentOfRoleAndRegionalLevel(){var p=Profile();try{p.Role=EnemyRole.Support;p.Category=EnemyCategory.Miniboss;Assert.That(EnemyProgression.Category(p),Is.EqualTo(EnemyCategory.Miniboss));Assert.That(p.Role,Is.EqualTo(EnemyRole.Support));Assert.That(EnemyProgression.ReferenceLevel("nivoria:reina-invierno-hueco"),Is.EqualTo(20));Assert.That(EnemyProgression.ReferenceLevel("xalkora:madre-esporas"),Is.EqualTo(30));}finally{Release(p);}}
  [Test]public void HistoricalV3MigratesInMemoryToIntermediateWithoutRewriting(){string dir=Path.Combine(Path.GetTempPath(),"EdrathMaster-"+Guid.NewGuid());Directory.CreateDirectory(dir);string path=dir+"/legacy.json";try{var data=SaveData.AtRestPoint("veldrath-reference","reference-entry");data.schemaVersion=3;data.character=new CharacterIdentity{HairStyle=8,Accessory=2};var original=JsonUtility.ToJson(data);File.WriteAllText(path,original);var loaded=new SaveStore(path).Load();Assert.True(loaded.Success,loaded.Detail);Assert.That(loaded.Data.difficulty,Is.EqualTo(CampaignDifficulty.Intermediate));Assert.That(loaded.Data.schemaVersion,Is.EqualTo(SaveData.CurrentVersion));Assert.That(loaded.Data.character.HairStyle,Is.EqualTo(8));Assert.That(File.ReadAllText(path),Is.EqualTo(original));loaded.Data.difficulty=CampaignDifficulty.Hard;new SaveStore(path).Save(loaded.Data);Assert.That(new SaveStore(path).Load().Data.difficulty,Is.EqualTo(CampaignDifficulty.Hard));Assert.That(File.ReadAllText(path+".bak"),Is.EqualTo(original));}finally{foreach(var f in Directory.GetFiles(dir))File.Delete(f);Directory.Delete(dir);}}
  [Test]public void FullLookIdCannotBeOverriddenByLegacyPaletteAndHistoryIsNotErased(){var i=new CharacterIdentity{CompleteOutfit="forest-ash",FullLookVersion=1,HairColor=4,Skin=0};Assert.That(CompleteOutfitLibrary.OutfitFor(i),Is.EqualTo("forest-ash"));i.CompleteOutfit="";i.HairStyle=8;var raw=JsonUtility.ToJson(i);var r=AppearanceCompatibility.Resolve(i);Assert.False(r.Exact);Assert.That(r.Missing,Does.Contain("peinado 8"));Assert.That(r.Notice,Does.Contain("Vista aproximada"));Assert.That(JsonUtility.ToJson(i),Is.EqualTo(raw));}
  sealed class CompletionContractFixture:ICampaignCompletionAuthority {public bool EntireCanonicalCampaignFinished{get;set;}public string CompletionReceipt{get;set;}}
  [Test]public void FullCompletionContractPersistsAcrossNewCampaignInIsolatedProfile(){
   string dir=Path.Combine(Path.GetTempPath(),"EdrathMasterUnlock-"+Guid.NewGuid());string prior=AppearanceProfileStore.TestRoot;Directory.CreateDirectory(dir);AppearanceProfileStore.TestRoot=dir;
   try{
    Assert.False(CampaignChallengeProfile.AbsoluteUnlocked);var authority=new CompletionContractFixture{EntireCanonicalCampaignFinished=false,CompletionReceipt="unit-fixture-only"};Assert.False(CampaignChallengeProfile.RecordCompletion(authority));authority.EntireCanonicalCampaignFinished=true;authority.CompletionReceipt="";Assert.False(CampaignChallengeProfile.RecordCompletion(authority));authority.CompletionReceipt="unit-fixture-only";
    Assert.True(CampaignChallengeProfile.RecordCompletion(authority));Assert.True(CampaignChallengeProfile.AbsoluteUnlocked);var reloaded=new SaveStore(Path.Combine(dir,"Challenge","profile.json")).Load();Assert.True(reloaded.Success,reloaded.Detail);Assert.That(reloaded.Data.campaignCompletionReceipt,Is.EqualTo("unit-fixture-only"));
    Directory.CreateDirectory(Path.Combine(dir,"Campaign"));new SaveStore(Path.Combine(dir,"Campaign","campaign.json")).Save(SaveData.AtRestPoint("veldrath-reference-v001","reference-entry"));Assert.True(CampaignChallengeProfile.AbsoluteUnlocked,"Starting another campaign cannot revoke the profile's completion contract");
   }finally{AppearanceProfileStore.TestRoot=prior;foreach(var folder in new[]{"Challenge","Campaign"}){string path=Path.Combine(dir,folder);if(Directory.Exists(path)){foreach(var f in Directory.GetFiles(path))File.Delete(f);Directory.Delete(path);}}Directory.Delete(dir);}
  }

  [Test]public void RegionalProgressIsNotAFullCampaignCompletionAuthority(){Assert.False(CampaignChallengeProfile.RecordCompletion(null));Assert.False(typeof(CanonicalVeldrathDirector).GetInterface(nameof(ICampaignCompletionAuthority))!=null);}
 }
}
