using System;using System.Linq;using Edrath.Character;using Edrath.Weapons;using NUnit.Framework;using UnityEngine;
namespace Edrath.Tests{
public sealed class WardrobeMotionFollowTests{
 [Test]public void RolledLeatherSleevesPreserveTheDrawnForearmsAcrossPoses(){
  var state=WardrobeState.FromLegacy(new CharacterIdentity());state.Put(new GarmentSelection{slot=GarmentSlot.Upper,id="upper.3"});using var cache=new CosmeticSpriteCache();cache.SetIdentity(new CharacterIdentity{Wardrobe=new[]{state}});var sources=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources;int tested=0;
  foreach(var s in sources.Where(s=>s.Sprite.name.StartsWith("Idle_")||s.Sprite.name.StartsWith("Run_")||s.Sprite.name.StartsWith("Standing_"))){var original=s.Sprite.texture.GetPixels32();var result=cache.Resolve(s.Sprite,s.Direction).texture.GetPixels32();int w=(int)s.Sprite.rect.width;for(int i=0;i<original.Length;i++){var p=original[i];int rgb=p.r<<16|p.g<<8|p.b;if(p.a==0||!(rgb==0x704B43||rgb==0xA8755F||rgb==0xCEA184||rgb==0xEDC8A0))continue;var at=new Vector2(i%w+.5f,i/w+.5f);if(at.y>=s.Cut||!new[]{s.LeftHand,s.RightHand}.Any(h=>Vector2.Distance(h,at)>5&&Vector2.Distance(h,at)<12))continue;Assert.AreEqual(p,result[i],s.Sprite.name+" forearm "+at);tested++;}}
  Assert.Greater(tested,100);
 }
 [Test]public void EveryHairstyleFollowsTheRegisteredHeadInMovementAndActions(){
  var all=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Concat(WeaponPresentationLibrary.Load().Sources).GroupBy(s=>s.Sprite.name).Select(g=>g.First()).ToArray();int poses=0;
  for(int style=3;style<=8;style++){using var cache=new CosmeticSpriteCache();cache.SetIdentity(new CharacterIdentity{HairStyle=style});foreach(var s in all.Where(s=>s.Sprite.name.EndsWith("_2")||s.Sprite.name.EndsWith("_08"))){var piece=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Piece("Hair",style-2,s.Direction);var f=cache.ResolveParts(s.Sprite,s.Direction);var hair=f.Layers[(int)AppearanceLayer.Hair];Assert.NotNull(hair,s.Sprite.name);var p=hair.texture.GetPixels32();int w=(int)hair.rect.width,count=0;for(int i=0;i<p.Length;i++){if(p[i].a==0)continue;var point=s.HeadPose.Enabled?s.HeadPose.ReferencePixel(i%w,i/w):new Vector2Int(i%w,i/w);var head=s.HeadPose.Enabled?s.HeadPose.ReferenceHead:s.Head;Assert.Less(Mathf.Abs(point.x-head.x),Mathf.Max(25,piece.Bounds.width*.5f)+4,s.Sprite.name);Assert.Less(Mathf.Abs(point.y-head.y),Mathf.Max(head.y-(s.HeadPose.Enabled?s.HeadPose.ReferenceCut:s.Cut),piece.Bounds.height)+4,s.Sprite.name);count++;}Assert.Greater(count,20);Assert.AreEqual(s.Sprite.pivot,hair.pivot);poses++;}}
  Assert.Greater(poses,600);
 }
}}
