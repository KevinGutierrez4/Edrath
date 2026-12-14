using System;using System.Linq;using Edrath.Character;using NUnit.Framework;using UnityEngine;
namespace Edrath.Tests {
public sealed class WardrobeInteriorSeamTests {
 [Test] public void ReplacementShirtErasesInteriorSeamsInsteadOfKeepingTheOriginalVest(){
  var lib=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var originals=lib.Pieces.Where(p=>p.Kind=="Upper"&&p.Variant==1).Select(p=>(piece:p,sprite:p.Sprite,bounds:p.Bounds)).ToArray();var texture=new Texture2D(64,96,TextureFormat.RGBA32,false);var marker=new Color32(231,12,211,255);texture.SetPixels32(Enumerable.Repeat(marker,64*96).ToArray());texture.Apply();var sprite=Sprite.Create(texture,new Rect(0,0,64,96),Vector2.zero,64);int checkedPixels=0;
  try{foreach(var p in originals){p.piece.Sprite=sprite;p.piece.Bounds=new Rect(0,0,64,96);}lib.InvalidateLookup();
   foreach(string key in new[]{"Idle_Front_0","Walk_Front_2","Run_Front_2","Standing_FrontRight_08","Contact_FrontLeft_08"}){
    var s=lib.Sources.Single(x=>x.Sprite.name==key);using var cache=new CosmeticSpriteCache();cache.SetIdentity(new CharacterIdentity{Upper=1});var actual=cache.Resolve(s.Sprite,s.Direction).texture.GetPixels32();var source=s.Sprite.texture.GetPixels32();int w=(int)s.Sprite.rect.width,h=(int)s.Sprite.rect.height;var neck=s.HeadPose.Enabled?(Vector2)s.HeadPose.Pivot:new Vector2(s.Neck.x,110);var up=(neck-s.Waist).normalized;var across=new Vector2(up.y,-up.x);float length=Vector2.Distance(neck,s.Waist);
    for(int i=0;i<source.Length;i++){uint rgb=(uint)(source[i].r<<16|source[i].g<<8|source[i].b);if(source[i].a==0||rgb!=0x11151D&&rgb!=0x1E242B)continue;int x=i%w,y=i/w;if(x<1||x>=w-1||y<1||y>=h-1||source[i-1].a==0||source[i+1].a==0||source[i-w].a==0||source[i+w].a==0)continue;var at=new Vector2(x+.5f,y+.5f);var q=at-s.Waist;float along=Vector2.Dot(q,up);if(along<6||along>length-6||Mathf.Abs(Vector2.Dot(q,across))>6||Vector2.Distance(at,s.LeftHand)<10||Vector2.Distance(at,s.RightHand)<10)continue;Assert.AreEqual(marker,actual[i],key+" retained the old vest seam at "+at);checkedPixels++;}
   }Assert.Greater(checkedPixels,15,"Real original internal seams must be exercised");
  }finally{foreach(var p in originals){p.piece.Sprite=p.sprite;p.piece.Bounds=p.bounds;}lib.InvalidateLookup();UnityEngine.Object.DestroyImmediate(sprite);UnityEngine.Object.DestroyImmediate(texture);}
 }
 [Test]public void CinematicPalmMeasurementsFollowExtendedHands(){
  var lib=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var s=lib.Sources.Single(x=>x.Sprite.name=="Standing_FrontRight_08");Assert.That(s.RightHand.x,Is.GreaterThan(74));Assert.That(s.RightHand.y,Is.GreaterThan(76));Assert.That(s.LeftHand.x,Is.LessThan(38));
  foreach(var pose in lib.Sources.Where(x=>x.Sprite.name.StartsWith("Standing_")||x.Sprite.name.StartsWith("Contact_"))){var raw=pose.Sprite.texture.GetPixels32();int w=(int)pose.Sprite.rect.width,h=(int)pose.Sprite.rect.height;foreach(var hand in new[]{pose.LeftHand,pose.RightHand}){int pixels=0;for(int y=Math.Max(0,(int)hand.y-3);y<Math.Min(h,(int)hand.y+4);y++)for(int x=Math.Max(0,(int)hand.x-3);x<Math.Min(w,(int)hand.x+4);x++){var p=raw[y*w+x];uint c=(uint)(p.r<<16|p.g<<8|p.b);if(p.a!=0&&(c==0x704B43||c==0xA8755F||c==0xCEA184||c==0xEDC8A0))pixels++;}Assert.Greater(pixels,4,pose.Sprite.name+" hand must sit on the visible original skin");}}
 }
}}
