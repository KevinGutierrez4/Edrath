using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class PlayerExperienceAppearanceContracts
    {
        [Test]public void AllCompleteLooksCoverEveryRegisteredActionWithoutChangingPivots()
        {
            var sources=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Concat(WeaponPresentationLibrary.Load().Sources).GroupBy(s=>s.Sprite.name).Select(g=>g.First()).ToArray();
            Assert.AreEqual(944,sources.Length);var library=CompleteOutfitLibrary.Load();
            foreach(string id in CompleteOutfitLibrary.Ids)
            {
                if(id=="original")continue;Assert.IsTrue(library.TrySet(id,out var set),id);Assert.AreEqual(sources.Length,set.frames.Length,id);
                foreach(var sheetGroup in sources.GroupBy(item=>{
                    Assert.True(set.TryFrame(item.Sprite.name,out var entry));
                    return entry.page;
                })){
                Texture2D deferred=null;
                try{
                foreach(var source in sheetGroup){Assert.IsTrue(set.TryFrame(source.Sprite.name,out var frame),id+" / "+source.Sprite.name);Assert.AreEqual(source.Sprite.rect.size,new Vector2(frame.rect.width,frame.rect.height));Assert.AreEqual(source.Sprite.pivot,frame.pivot);Assert.AreEqual(source.Sprite.pixelsPerUnit,frame.ppu);var page=frame.LoadPage();if(!string.IsNullOrEmpty(frame.page))deferred=page;Assert.NotNull(page,id+" / "+frame.key);Assert.LessOrEqual(frame.rect.xMax,page.width);Assert.LessOrEqual(frame.rect.yMax,page.height);Assert.AreEqual(FilterMode.Point,page.filterMode);}
                }finally{if(deferred!=null)Resources.UnloadAsset(deferred);}
                }
            }
        }
        [Test]public void AllCreatorOptionsKeepTheirExactIdOnRoundTrip()
        {
            Assert.AreEqual(CompleteOutfitLibrary.Ids.Length,CompleteOutfitLibrary.Names.Length);
            Assert.AreEqual(CompleteOutfitLibrary.BaseIds.Length,CompleteOutfitLibrary.BaseNames.Length);
            foreach(var basis in CompleteOutfitLibrary.BaseIds)
            for(int p=0;p<CompleteOutfitLibrary.Profiles.Length;p++)
            {
                string id=CompleteOutfitLibrary.LookId(basis,p);
                var saved=JsonUtility.ToJson(new CharacterIdentity{CompleteOutfit=id,FullLookVersion=1});
                var loaded=JsonUtility.FromJson<CharacterIdentity>(saved);
                loaded.Validate();
                Assert.AreEqual(id,CompleteOutfitLibrary.OutfitFor(loaded));
                Assert.AreEqual(p,CompleteOutfitLibrary.ProfileFor(loaded));
                Assert.AreEqual(basis,CompleteOutfitLibrary.BaseFor(id));
            }
        }
        [Test]public void EquippedArmorUsesACompleteMatchingProfileAndUnequipKeepsChosenLook()
        {
            var id=new CharacterIdentity{CompleteOutfit="original-copper",Skin=1,HairColor=4};string original=JsonUtility.ToJson(id);
            Assert.AreEqual("slate-copper",WardrobeEquipment.Resolve(id,"armor.travel").CompleteOutfit);Assert.AreEqual("forest-copper",WardrobeEquipment.Resolve(id,"armor.nivoria").CompleteOutfit);Assert.AreEqual("original-copper",WardrobeEquipment.Resolve(id,"").CompleteOutfit);Assert.AreEqual(original,JsonUtility.ToJson(id));
        }
        [Test]public void RuntimeAppearanceHasNoPixelCompositionOrIndependentHeadCache()
        {
            string source=File.ReadAllText("Assets/Game/Scripts/Runtime/Character/CompleteOutfitSpriteCache.cs");
            Assert.False(source.Contains("GetPixels"));Assert.False(source.Contains("SetPixels"));Assert.False(source.Contains("CosmeticSpriteCache"));Assert.False(source.Contains("ResolveParts"));
            using var cache=new CompleteOutfitSpriteCache();var frame=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.First(s=>s.Direction==0).Sprite;
            foreach(var id in CompleteOutfitLibrary.Ids){cache.SetIdentity(new CharacterIdentity{CompleteOutfit=id});var sprite=cache.Resolve(frame,0);Assert.AreEqual(frame.pivot,sprite.pivot);Assert.AreEqual(frame.rect.size,sprite.rect.size);Assert.AreEqual(frame.name,sprite.name);}
        }
    }
}
