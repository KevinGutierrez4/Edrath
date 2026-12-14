using System.Linq;
using Edrath.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalFamilyContracts
    {
        static readonly string[] NewIds={"veldrath:espora-saltarina","veldrath:acechador-raices","veldrath:druida-marchito","veldrath:bestia-savia"};
        [Test]public void SixGddFamiliesKeepOriginalWolfAndBarkProfilesAndExistingAiOwners()
        {
            var catalogue=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");Assert.That(catalogue,Is.Not.Null);catalogue.Validate();
            var original=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");
            Assert.That(catalogue.Find(original.Wolf.Id),Is.SameAs(original.Wolf));Assert.That(catalogue.Find(original.BarkGuardian.Id),Is.SameAs(original.BarkGuardian));
            Assert.That(catalogue.Find(NewIds[0]).Role,Is.EqualTo(EnemyRole.Afflicter));Assert.That(catalogue.Find(NewIds[1]).Role,Is.EqualTo(EnemyRole.Normal));
            var druid=catalogue.Find(NewIds[2]);Assert.That(druid.Attacks.Any(a=>a.Delivery==EnemyDelivery.HealAllies),Is.True);Assert.That(druid.Attacks.Any(a=>a.Delivery==EnemyDelivery.Projectile),Is.True);
            Assert.That(catalogue.Find(NewIds[3]).MaximumDefense,Is.GreaterThan(0));
        }
        [Test]public void EveryCandidateFrameHasRegisteredOpaqueFeetAndClearCutoutMargins()
        {
            var catalogue=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");
            foreach(string id in NewIds)
            {
                var profile=catalogue.Find(id);var bank=profile.DirectionalArt;Assert.That(bank.Complete,Is.True);
                Assert.That(bank.Frames.Distinct().Count(),Is.EqualTo(64));float ppu=bank.Frames[0].pixelsPerUnit;
                var pixelCache=new System.Collections.Generic.Dictionary<Texture2D,Color32[]>();
                foreach(var sprite in bank.Frames)
                {
                    Assert.That(sprite.pixelsPerUnit,Is.EqualTo(ppu));var texture=sprite.texture;
                    if(!pixelCache.TryGetValue(texture,out var pixels)){pixels=texture.GetPixels32();pixelCache.Add(texture,pixels);}
                    Assert.That(texture.filterMode,Is.EqualTo(FilterMode.Point));Assert.That(texture.mipmapCount,Is.EqualTo(1));
                    var rect=sprite.rect;int minx=(int)rect.width,miny=(int)rect.height,maxx=0,maxy=0,count=0;
                    for(int y=0;y<(int)rect.height;y++)for(int x=0;x<(int)rect.width;x++)if(pixels[((int)rect.y+y)*texture.width+(int)rect.x+x].a>=128)
                    {count++;minx=Mathf.Min(minx,x);miny=Mathf.Min(miny,y);maxx=Mathf.Max(maxx,x);maxy=Mathf.Max(maxy,y);}
                    Assert.That(count,Is.GreaterThan(400),sprite.name);Assert.That(Mathf.Min(minx,miny,(int)rect.width-1-maxx,(int)rect.height-1-maxy),Is.GreaterThanOrEqualTo(3),sprite.name);
                    Assert.That(sprite.pivot.y,Is.EqualTo(miny).Within(.001f),sprite.name+" foot registration");
                    if(sprite==bank.Frames[0])Assert.That((maxy-miny+1)/ppu,Is.EqualTo(profile.Height).Within(.02f),id+" registered physical height");
                }
            }
        }
        [Test]public void DruidDeathCorrectionPreservesAllOtherSpriteReferencesAndActuallyCollapsesEveryView()
        {
            var current=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies").Find("veldrath:druida-marchito").DirectionalArt;
            var old=UnityEditor.AssetDatabase.LoadAssetAtPath<Edrath.Character.ActorDirectionalArt>("Assets/Game/Art/Phase9Veldrath_v001/Druida.asset");
            Assert.That(current,Is.Not.SameAs(old));
            for(int i=0;i<56;i++)Assert.That(current.Frames[i],Is.SameAs(old.Frames[i]),"Preserve original non-death sprite "+i);
            for(int d=0;d<8;d++)
            {
                var sprite=current.Frame(7,d);Assert.That(sprite,Is.Not.SameAs(old.Frame(7,d)));
                var pixels=sprite.texture.GetPixels32();var rect=sprite.rect;int miny=(int)rect.height,maxy=0;
                for(int y=0;y<(int)rect.height;y++)for(int x=0;x<(int)rect.width;x++)if(pixels[((int)rect.y+y)*sprite.texture.width+(int)rect.x+x].a>=128){miny=Mathf.Min(miny,y);maxy=Mathf.Max(maxy,y);}
                Assert.That((maxy-miny+1)/sprite.pixelsPerUnit,Is.LessThan(.9f),"Prone silhouette height, not an upright shortened robe; view "+d);
            }
        }
    }
}
