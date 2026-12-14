using System.Collections.Generic;
using System.Linq;
using System.IO;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace Edrath.Tests
{
    public sealed class ActionHeadRegistrationPoseTests
    {
        [Test]public void QuarterTurnMapsTheNeckAndBothPixelAxesExactly()
        {
            var pose=new AppearanceHeadPose{Enabled=true,CosMicros=0,SinMicros=1000000,Pivot=new Vector2Int(40,30),ReferencePivot=new Vector2Int(80,100)};
            Assert.That(pose.ReferencePixel(40,30),Is.EqualTo(new Vector2Int(80,100)));
            Assert.That(pose.ReferencePixel(40,31),Is.EqualTo(new Vector2Int(81,100)));
            Assert.That(pose.ReferencePixel(39,30),Is.EqualTo(new Vector2Int(80,101)));
        }
        [Test]public void PosedSourcesReferenceUnposedNeutralFramesAndKeepNeckPivotsWithinTheirCanvas()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");int count=0;
            foreach(var source in library.Sources.Where(s=>s.HeadPose.Enabled)){
                var pose=source.HeadPose;Assert.That(pose.Reference,Is.Not.Null);
                if(library.TrySource(pose.Reference,out var reference))Assert.That(reference.HeadPose.Enabled,Is.False,"Classic cosmetics must not recurse into another posed head.");
                else Assert.That(AssetDatabase.GetAssetPath(pose.Reference),Does.StartWith("Assets/Game/Art/VisualRefinement_v002/HeadAnchors_v002/HeadAnchor_"),"Only registered anatomical cutouts may be external head references.");
                Assert.That(pose.Pivot.x,Is.InRange(0,(int)source.Sprite.rect.width-1));Assert.That(pose.Pivot.y,Is.InRange(0,(int)source.Sprite.rect.height-1));
                Assert.That(source.Neck,Is.EqualTo((Vector2)pose.Pivot));count++;
            }
            Assert.That(count,Is.EqualTo(319));
            Assert.That(library.Sources.Count(s=>s.HeadPose.Enabled&&s.Sprite.name.StartsWith("Run_")),Is.EqualTo(64));
            Assert.That(library.Sources.Count(s=>s.HeadPose.Enabled&&!s.EmbeddedWeapon&&!s.Sprite.name.StartsWith("Run_")),Is.EqualTo(200),"The previous action poses remain independently preserved.");
            Assert.That(library.Sources.Count(s=>s.HeadPose.Enabled&&s.EmbeddedWeapon),Is.EqualTo(55));
        }
        [Test]public void AnatomicalReferencesContainOnlyOriginalApprovedPixelsAndExcludeTheOpenShirt()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var refs=library.Sources.Where(s=>s.HeadPose.Enabled&&!s.EmbeddedWeapon).Select(s=>s.HeadPose.Reference).Distinct().ToArray();Assert.That(refs.Length,Is.EqualTo(8));
            foreach(var head in refs){
                string neutral="Assets/Game/Art/Phase2PixelMotion/MotionFrames/"+head.name.Replace("HeadAnchor_","Idle_")+".png";
                var original=new Texture2D(2,2);var cutout=new Texture2D(2,2);
                try{Assert.That(original.LoadImage(File.ReadAllBytes(neutral)),Is.True);Assert.That(cutout.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(head))),Is.True);var before=original.GetPixels32();var after=cutout.GetPixels32();int kept=0;
                    for(int i=0;i<after.Length;i++)if(after[i].a!=0){Assert.That(after[i].a,Is.EqualTo(255));Assert.That(i/160,Is.GreaterThanOrEqualTo(109),"Open shirt must not turn with head");Assert.That(after[i],Is.EqualTo(before[i]),head.name+" new head pixel");kept++;}
                    Assert.That(kept,Is.InRange(400,800));Assert.That(head.pivot,Is.EqualTo(new Vector2(80,20)));Assert.That(head.texture.filterMode,Is.EqualTo(FilterMode.Point));
                }finally{Object.DestroyImmediate(original);Object.DestroyImmediate(cutout);}
            }
        }
        [Test]public void ClassicHairEyesAndFaceFollowPosedHeadsWithoutRepaintingForegroundHands()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");int comparisons=0;
            using(var cache=new LegacyCosmeticSpriteCache()){
                cache.SetIdentity(new CharacterIdentity{HairStyle=1,HairColor=2,Eyes=1,Face=2});
                foreach(var source in library.Sources.Where(s=>s.Sprite.name.StartsWith("Dodge_")&&s.Sprite.name.EndsWith("_2"))){
                    Assert.That(source.HeadPose.Enabled,Is.True,source.Sprite.name);var pose=source.HeadPose;
                    var result=cache.Resolve(source.Sprite,source.Direction).texture.GetPixels32();var original=source.Sprite.texture.GetPixels32();
                    var beforeReference=pose.Reference.texture.GetPixels32();var afterReference=cache.Resolve(pose.Reference,source.Direction).texture.GetPixels32();int rw=(int)pose.Reference.rect.width,w=(int)source.Sprite.rect.width,h=(int)source.Sprite.rect.height,changed=0;
                    var foreground=new HashSet<int>();foreach(var p in pose.Foreground)foreground.Add(p.y*w+p.x);
                    for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                        int i=y*w+x;if(!result[i].Equals(original[i]))changed++;
                        if(foreground.Contains(i)){Assert.That(result[i],Is.EqualTo(original[i]),source.Sprite.name+" foreground");continue;}
                        var p=pose.ReferencePixel(x,y);if(p.x<0||p.x>=rw||p.y<pose.ReferenceCut||p.y>=pose.Reference.rect.height)continue;int k=p.y*rw+p.x;
                        if(beforeReference[k].a!=0||afterReference[k].a!=0){Assert.That(result[i],Is.EqualTo(afterReference[k]),source.Sprite.name+" reference cosmetics");comparisons++;}
                    }
                    Assert.That(changed,Is.GreaterThan(20),source.Sprite.name+" positive customization control");
                }
            }
            Assert.That(comparisons,Is.GreaterThan(4000));
        }
    }
}
