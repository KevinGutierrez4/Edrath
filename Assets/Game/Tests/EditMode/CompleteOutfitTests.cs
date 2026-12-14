using System;using System.Linq;using Edrath.Character;using Edrath.Weapons;using NUnit.Framework;using UnityEngine;
namespace Edrath.Tests {
 public sealed class CompleteOutfitTests {
  static AppearanceSource[] Sources()=>Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Concat(WeaponPresentationLibrary.Load().Sources).GroupBy(s=>s.Sprite.name).Select(g=>g.First()).ToArray();
  // Inspect non-readable atlases in the editor without keeping a second CPU copy in game.
  static Color32[] Pixels(Sprite sprite)
  {
   var texture=sprite.texture;
   Texture2D inspection=null;
   try
   {
    if(!texture.isReadable)
    {
     var path=UnityEditor.AssetDatabase.GetAssetPath(texture);
     inspection=new Texture2D(2,2,TextureFormat.RGBA32,false);
     Assert.True(inspection.LoadImage(System.IO.File.ReadAllBytes(path)),path);
     Assert.AreEqual(texture.width,inspection.width);
     Assert.AreEqual(texture.height,inspection.height);
     texture=inspection;
    }
    var r=sprite.rect;
    return Array.ConvertAll(texture.GetPixels((int)r.x,(int)r.y,(int)r.width,(int)r.height),p=>(Color32)p);
   }
   finally{if(inspection!=null)UnityEngine.Object.DestroyImmediate(inspection);}
  }
  [Test]public void EveryOutfitCoversEveryExistingAnimationWithoutChangingRegistration(){var lib=CompleteOutfitLibrary.Load();Assert.NotNull(lib);CollectionAssert.AreEquivalent(CompleteOutfitLibrary.Ids.Where(id=>id!="original"),lib.sets.Select(set=>set.id));var sources=Sources();Assert.AreEqual(944,sources.Length);foreach(var set in lib.sets){Assert.AreEqual(sources.Length,set.frames.Length);Assert.AreEqual(sources.Length,set.frames.Select(f=>f.key).Distinct().Count());foreach(var sheetGroup in sources.GroupBy(item=>{
                    Assert.True(set.TryFrame(item.Sprite.name,out var entry));
                    return entry.page;
                })){
                Texture2D deferred=null;
                try{
                foreach(var s in sheetGroup){Assert.True(set.TryFrame(s.Sprite.name,out var f),s.Sprite.name);Assert.AreEqual(s.Sprite.rect.size,new Vector2(f.rect.width,f.rect.height));Assert.AreEqual(s.Sprite.pivot,f.pivot);Assert.AreEqual(s.Sprite.pixelsPerUnit,f.ppu);var texture=f.LoadPage();if(!string.IsNullOrEmpty(f.page))deferred=texture;Assert.NotNull(texture,s.Sprite.name);Assert.AreEqual(set.id=="forest"||set.id=="slate",texture.isReadable,set.id);Assert.AreEqual(FilterMode.Point,texture.filterMode);Assert.AreEqual(1,texture.mipmapCount);Assert.LessOrEqual(f.rect.xMax,texture.width);Assert.LessOrEqual(f.rect.yMax,texture.height);}
                }finally{if(deferred!=null)Resources.UnloadAsset(deferred);}
                }}}
  [TestCase("slate")][TestCase("forest")]public void CompleteFramesPreserveHeadHandsSilhouetteAndWeaponMetal(string id){var lib=CompleteOutfitLibrary.Load();lib.TrySet(id,out var set);using var cache=new CompleteOutfitSpriteCache();cache.SetIdentity(new CharacterIdentity{CompleteOutfit=id});int changed=0,protectedPixels=0;foreach(var row in Sources()){set.TryFrame(row.Sprite.name,out var f);var a=Pixels(row.Sprite);var sprite=cache.Resolve(row.Sprite,row.Direction);var b=Pixels(sprite);var head=WardrobePalette.Unpack(f.headMask,a.Length);var skin=WardrobePalette.Unpack(f.skinMask,a.Length);var material=WardrobePalette.Unpack(f.materials,a.Length);Assert.AreEqual(row.Sprite.name,sprite.name);for(int i=0;i<a.Length;i++){if(a[i].a!=b[i].a)Assert.Fail(row.Sprite.name+" silhouette "+i);if(head[i]!=0||skin[i]!=0){if(!a[i].Equals(b[i]))Assert.Fail(row.Sprite.name+" head/palm "+i);if(material[i]!=0)Assert.Fail(row.Sprite.name+" protected dye "+i);protectedPixels++;}int rgb=a[i].r<<16|a[i].g<<8|a[i].b;if(a[i].a>0&&(rgb==0x66716F||rgb==0x8A958A||rgb==0xB1BBA4||rgb==0xD9DFC4||rgb==0x283F4C||rgb==0x417886||rgb==0x71B5AE||rgb==0xBCE0C5))if(!a[i].Equals(b[i]))Assert.Fail(row.Sprite.name+" metal/energy "+i);if(!a[i].Equals(b[i]))changed++;}Assert.LessOrEqual(cache.CachedCount,48);}Assert.Greater(changed,200000);Assert.Greater(protectedPixels,100000);}
  [Test]public void OriginalUsesTheOriginalArtAndLegacySelectionDoesNotRewriteSavedData(){using var cache=new CompleteOutfitSpriteCache();cache.SetIdentity(new CharacterIdentity{CompleteOutfit="original"});foreach(var s in Sources())Assert.AreSame(s.Sprite,cache.Resolve(s.Sprite,s.Direction));var old=new CharacterIdentity{Upper=4,HairStyle=5};string json=JsonUtility.ToJson(old);Assert.AreEqual("forest",CompleteOutfitLibrary.OutfitFor(old));Assert.AreEqual(json,JsonUtility.ToJson(old));var equipment=WardrobeEquipment.Resolve(new CharacterIdentity{CompleteOutfit="forest"},"armor.travel");Assert.AreEqual("slate",equipment.CompleteOutfit);Assert.AreEqual("forest",WardrobeEquipment.Resolve(new CharacterIdentity{CompleteOutfit="forest"},"").CompleteOutfit);}
  [Test]public void OutfitIdentityRoundTripsAndTintHairSkinStayOnOneFullSprite(){var id=new CharacterIdentity{CompleteOutfit="forest",HairStyle=5,HairColor=3,Skin=2};var state=WardrobeState.FromLegacy(id);state.Put(new GarmentSelection{slot=GarmentSlot.Upper,id="upper.0",cloth="slate"});id.Wardrobe=new[]{state};var copy=JsonUtility.FromJson<CharacterIdentity>(JsonUtility.ToJson(id));copy.Validate();Assert.AreEqual("forest",copy.CompleteOutfit);using var cache=new CompleteOutfitSpriteCache();cache.SetIdentity(copy);foreach(var s in Sources().Where(s=>s.Sprite.name.StartsWith("Idle_")||s.Sprite.name.StartsWith("Standing_"))){var p=cache.Resolve(s.Sprite,s.Direction);Assert.AreEqual(s.Sprite.rect.size,p.rect.size);Assert.AreEqual(s.Sprite.pivot,p.pivot);Assert.Greater(Pixels(p).Count(c=>c.a>0),200);}}
  [Test]public void OriginalSkinToneDoesNotRepaintOriginalLinenSleeves(){
   var s=Sources().Single(r=>r.Sprite.name=="Idle_Front_0");var original=Pixels(s.Sprite);int w=(int)s.Sprite.rect.width;using var cache=new CompleteOutfitSpriteCache();cache.SetIdentity(new CharacterIdentity{CompleteOutfit="original",Skin=1});var final=Pixels(cache.Resolve(s.Sprite,0));Assert.AreEqual(original[75*w+61],final[75*w+61],"Rolled linen above the right palm must retain its approved colour");Assert.AreEqual(LegacyCosmeticSpriteCache.ResolveSkinColor(original[65*w+61],1),final[65*w+61],"The actual palm follows the chosen skin tone");Assert.AreNotEqual(original[65*w+61],final[65*w+61]);
  }

 }
}
