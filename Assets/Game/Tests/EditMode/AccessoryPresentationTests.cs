using System.Linq;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class AccessoryPresentationTests
    {
        [TestCase(1), TestCase(2)]
        public void ClassicFrontDetailHasAnActualReadableSilhouette(int choice)
        {
            var source=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Single(s=>s.Sprite.name=="Idle_Front_0");
            using(var cache=new CosmeticSpriteCache()){
                cache.SetIdentity(new CharacterIdentity{Accessory=choice});
                var before=source.Sprite.texture.GetPixels32();var after=cache.Resolve(source.Sprite,0).texture.GetPixels32();
                var points=Enumerable.Range(0,before.Length).Where(i=>before[i].a!=after[i].a||before[i].a!=0&&!before[i].Equals(after[i])).ToArray();
                Debug.Log("[ACCESSORY-READABILITY] choice="+choice+" changed="+points.Length+" width="+(points.Max(i=>i%160)-points.Min(i=>i%160)+1)+" height="+(points.Max(i=>i/160)-points.Min(i=>i/160)+1));
                Assert.That(points.Length,Is.GreaterThanOrEqualTo(24),"A brooch or ribbon must retain actual artwork, not the old9-pixel block or19-pixel line.");
                Assert.That(points.Length,Is.LessThan(180),"Only the small chest ornament should change, never the whole outfit.");
                Assert.That(points.All(i=>i/160>=source.Waist.y-3&&i/160<=source.Head.y-25&&Mathf.Abs(i%160-source.Neck.x)<=20),Is.True,"Visible changes stay on the registered chest.");
                Assert.That(points.Max(i=>i/160)-points.Min(i=>i/160)+1,Is.GreaterThanOrEqualTo(6));
                Assert.That(points.Max(i=>i%160)-points.Min(i=>i%160)+1,Is.GreaterThanOrEqualTo(5));
            }
        }
        [TestCase(1), TestCase(2)]
        public void ChestDetailIsOccludedByTheBodyInRearViews(int choice)
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            using(var cache=new CosmeticSpriteCache()){
                cache.SetIdentity(new CharacterIdentity{Accessory=choice});
                foreach(int direction in new[]{3,4,5}){
                    var source=library.Sources.Single(s=>s.Sprite.name=="Idle_"+Edrath.ArtTests.PixelMotionSet.Views[direction]+"_0");
                    var actual=cache.Resolve(source.Sprite,direction).texture.GetPixels32();var expected=source.Sprite.texture.GetPixels32();
                    for(int i=0;i<actual.Length;i++){
                        Assert.That(actual[i].a,Is.EqualTo(expected[i].a),"Rear alpha "+direction+" pixel"+i);
                        if(expected[i].a!=0)Assert.That(actual[i],Is.EqualTo(expected[i]),"Chest ornament must not be painted onto the back: "+direction+" pixel"+i);
                    }
                }
            }
        }
    }
}
