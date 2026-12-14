using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Persistence;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Tests
{
    public sealed class ModularAppearanceConfigurationTests
    {
        [Test]public void EveryExistingFrameAndDirectionalPartIsRegisteredAndPixelCrisp()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");Assert.That(library,Is.Not.Null);Assert.That(library.Sources.Length,Is.EqualTo(752));Assert.That(library.Pieces.Length,Is.EqualTo(288));
            Assert.That(library.Sources.Select(s=>s.Sprite.name).Distinct().Count(),Is.EqualTo(752));
            foreach(var s in library.Sources){Assert.That(s.Head.x,Is.InRange(0,s.Sprite.rect.width-1),s.Sprite.name);Assert.That(s.Head.y,Is.InRange(s.Cut,s.Sprite.rect.height-1),s.Sprite.name);Assert.That(s.Torso.width,Is.GreaterThan(0));Assert.That(s.Torso.height,Is.GreaterThan(0));}
            foreach(var piece in library.Pieces){Assert.That(piece.Sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));Assert.That(piece.Sprite.texture.mipmapCount,Is.EqualTo(1));Assert.That(piece.Sprite.texture.GetPixels32().All(p=>p.a==0||p.a==255),Is.True,piece.Sprite.name);}
            using(var cache=new CosmeticSpriteCache()){cache.SetIdentity(new CharacterIdentity());foreach(var source in library.Sources)Assert.That(cache.Resolve(source.Sprite,source.Direction),Is.SameAs(source.Sprite));}
        }
        [Test]public void EveryNewChoiceChangesItsRegisteredIdleAndRunningAppearance()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            foreach(var field in new[]{"HairStyle","HairColor","Upper","Lower","Footwear","Cape","Scarf","Belt","Gloves","Shoulders","HeadShape"}){
                int max=field=="HairStyle"?8:field=="HairColor"||field=="Upper"?5:field=="Lower"?4:field=="HeadShape"?1:3;
                for(int value=field=="HairStyle"?3:1;value<=max;value++)foreach(string name in new[]{"Idle_Front_0","Run_Right_2"}){
                    var source=library.Sources.Single(s=>s.Sprite.name==name);var id=new CharacterIdentity();typeof(CharacterIdentity).GetField(field).SetValue(id,value);
                    if(field=="HairColor")id.HairStyle=3;
                    using(var cache=new CosmeticSpriteCache()){cache.SetIdentity(id);var sprite=cache.Resolve(source.Sprite,source.Direction);Assert.That(sprite.texture.GetPixels32().SequenceEqual(source.Sprite.texture.GetPixels32()),Is.False,field+" "+value+" "+name);Assert.That(sprite.pivot,Is.EqualTo(source.Sprite.pivot));Assert.That(sprite.rect.size,Is.EqualTo(source.Sprite.rect.size));}
                }
            }
        }
        [Test]public void ModularFieldsRoundTripInV1AndCopiesCancelIndependently()
        {
            var identity=new CharacterIdentity{HairStyle=8,HairColor=5,Upper=5,Lower=4,Footwear=3,Cape=3,Scarf=3,Belt=3,Gloves=3,Shoulders=3,HeadShape=1};identity.Validate();
            var draft=identity.Copy();draft.Upper=0;Assert.That(identity.Upper,Is.EqualTo(5));
            string root=Path.GetFullPath("Temp/ModularIdentity/"+Guid.NewGuid().ToString("N"));var store=new SaveStore(Path.Combine(root,"save.json"));var saved=SaveData.AtRestPoint("prototype-room","prototype-rest");saved.character=identity;store.Save(saved);
            var loaded=store.Load();Assert.That(loaded.Success,Is.True);Assert.That(JsonUtility.ToJson(loaded.Data.character),Is.EqualTo(JsonUtility.ToJson(identity)));
            var legacy=JsonUtility.FromJson<CharacterIdentity>("{\"HairStyle\":2,\"Outfit\":1}");legacy.Validate();Assert.That(legacy.Upper,Is.Zero);Assert.That(legacy.Cape,Is.Zero);Assert.That(legacy.HairStyle,Is.EqualTo(2));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new CharacterIdentity{Upper=6}.Validate());Assert.Throws<ArgumentOutOfRangeException>(()=>new CharacterIdentity{HairColor=6}.Validate());
        }
        [Test]public void FullWardrobeComposesAll704FramesWithoutChangingSourcePixelsOrPivots()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            using(var cache=new CosmeticSpriteCache()){
                cache.SetIdentity(new CharacterIdentity{HairStyle=8,HairColor=5,Upper=4,Lower=4,Footwear=2,Cape=2,Scarf=1,Belt=2,Gloves=3,Shoulders=3,HeadShape=1});
                foreach(var source in library.Sources){var before=source.Sprite.texture.GetPixels32();var sprite=cache.Resolve(source.Sprite,source.Direction);Assert.That(sprite.rect.size,Is.EqualTo(source.Sprite.rect.size));Assert.That(sprite.pivot,Is.EqualTo(source.Sprite.pivot));Assert.That(sprite.texture.GetPixels32().All(p=>p.a==0||p.a==255),Is.True,source.Sprite.name);Assert.That(source.Sprite.texture.GetPixels32().SequenceEqual(before),Is.True,source.Sprite.name+" source mutation");}
            }
        }
    }
}
