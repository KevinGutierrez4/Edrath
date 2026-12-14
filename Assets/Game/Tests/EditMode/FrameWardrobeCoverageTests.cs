using System;using System.Linq;using System.Reflection;using Edrath.Character;using Edrath.Weapons;using NUnit.Framework;using UnityEngine;
namespace Edrath.Tests
{
 public sealed class FrameWardrobeCoverageTests
 {
  [Test]public void AllCompiledCoverageMatchesTheActualOpaquePixels()
  {
   int count=0;foreach(var garment in WardrobeCatalogue.Load().garments){var poses=Resources.Load<GarmentPoseLibrary>(garment.poses);foreach(var f in poses.frames){Assert.False(string.IsNullOrEmpty(f.coverage),garment.id+" / "+f.key);var alpha=WardrobePalette.Unpack(f.coverage,f.rect.width*f.rect.height);var colors=f.atlas.GetPixels(f.rect.x,f.rect.y,f.rect.width,f.rect.height);for(int i=0;i<alpha.Length;i++)Assert.AreEqual(colors[i].a>0?1:0,alpha[i],garment.id+" / "+f.key);count++;}}Assert.AreEqual(30208,count);
  }
  [Test]public void ExistingCinematicFramesAreRegisteredWithoutChangingTheirPixelsPerUnitOrOrigin()
  {
   var rows=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Where(s=>s.Sprite.name.StartsWith("Standing_")||s.Sprite.name.StartsWith("Contact_")).ToArray();Assert.AreEqual(48,rows.Length);foreach(var row in rows){Assert.AreEqual(new Vector2(128,160),row.Sprite.rect.size);Assert.AreEqual(new Vector2(64,20),row.Sprite.pivot);Assert.AreEqual(64,row.Sprite.pixelsPerUnit);Assert.AreEqual(FilterMode.Point,row.Sprite.texture.filterMode);Assert.True(row.Sprite.texture.isReadable);}
  }
  [Test]public void EveryGarmentCanFollowEveryExistingCinematicFrame()
  {
   var cat=WardrobeCatalogue.Load();var sources=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Where(s=>s.Sprite.name.StartsWith("Standing_")||s.Sprite.name.StartsWith("Contact_")).ToArray();int count=0;
   foreach(var g in cat.garments){Assert.True(cat.TrySelect(WardrobeState.FromLegacy(new CharacterIdentity()),g.slot,g.id,out var chosen,out _));using var cache=new CosmeticSpriteCache();cache.SetIdentity(new CharacterIdentity{Wardrobe=new[]{chosen}});foreach(var source in sources){var sprite=cache.Resolve(source.Sprite,source.Direction);Assert.AreEqual(source.Sprite.name,sprite.name);Assert.AreEqual(source.Sprite.pivot,sprite.pivot);Assert.AreEqual(source.Sprite.rect.size,sprite.rect.size);Assert.Greater(sprite.texture.GetPixels32().Count(p=>p.a>0),100,g.id+" / "+source.Sprite.name);count++;}}Assert.AreEqual(1536,count);
  }
  [Test]public void MissingKnownGarmentFrameCannotSilentlyShowThePreviousShirt()
  {
   var cat=WardrobeCatalogue.Load();Assert.True(cat.TryGet("upper.1",out var garment));var poses=Resources.Load<GarmentPoseLibrary>(garment.poses);var original=poses.frames;var lookup=typeof(GarmentPoseLibrary).GetField("lookup",BindingFlags.Instance|BindingFlags.NonPublic);var source=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.First(s=>s.Sprite.name=="Idle_Front_0");
   try{poses.frames=original.Where(f=>f.key!=source.Sprite.name).ToArray();lookup.SetValue(poses,null);var state=WardrobeState.FromLegacy(new CharacterIdentity());state.Put(new GarmentSelection{slot=GarmentSlot.Upper,id="upper.1"});using var cache=new CosmeticSpriteCache();cache.SetIdentity(new CharacterIdentity{Wardrobe=new[]{state}});Assert.Throws<InvalidOperationException>(()=>cache.Resolve(source.Sprite,0));}
   finally{poses.frames=original;lookup.SetValue(poses,null);}
  }
 }
}
