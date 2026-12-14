using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class VisualRefinementConfigurationTests
    {
        [System.Serializable]private sealed class RestoredPalmPixel{public int x,y;public string rgba;}
        [System.Serializable]private sealed class RaisedPalmReport{public string path,original;public RestoredPalmPixel[] restored;}
        [Test]public void RaisedLeftProfileFingertipsRetainTheir51OriginalPixelsWithoutAnyOtherSourceMutation()
        {
            var report=JsonUtility.FromJson<RaisedPalmReport>(File.ReadAllText("Docs/VisualAuditAndCamera/Evidence/creator-raised-palm-restoration-candidate-01/registration.json"));Assert.That(report.restored.Length,Is.EqualTo(51));
            var original=new Texture2D(2,2);var before=new Texture2D(2,2);var actual=new Texture2D(2,2);
            try{
                Assert.That(original.LoadImage(File.ReadAllBytes(report.original)),Is.True);Assert.That(before.LoadImage(File.ReadAllBytes(".phase-backups/VisualAuditRaisedPalmBefore_20261106_01/"+report.path)),Is.True);Assert.That(actual.LoadImage(File.ReadAllBytes(report.path)),Is.True);
                var donor=original.GetPixels32();var old=before.GetPixels32();var current=actual.GetPixels32();var restored=new HashSet<int>(report.restored.Select(p=>p.y*160+p.x));
                foreach(var point in report.restored){int i=point.y*160+point.x;Assert.That(old[i].a,Is.Zero,"Negative control must expose the missing finger pixel.");Assert.That(donor[i].a,Is.EqualTo(255));Assert.That(current[i],Is.EqualTo(donor[i]),"Original fist pixel "+point.x+","+point.y);}
                for(int i=0;i<current.Length;i++)if(!restored.Contains(i))Assert.That(current[i],Is.EqualTo(old[i]),"Unrelated source pixel changed: "+i);
            }finally{Object.DestroyImmediate(original);Object.DestroyImmediate(before);Object.DestroyImmediate(actual);}
        }
        [Test]public void GlovesCannotRepaintTheApprovedHeadWhenAnOldFarHandLandmarkTouchesTheFace()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");int checkedPixels=0;
            using(var cache=new CosmeticSpriteCache()){
                cache.SetIdentity(new CharacterIdentity{Gloves=3});
                foreach(var source in library.Sources.Where(s=>s.Sprite.name.StartsWith("Attack_")&&s.HeadPose.Enabled)){
                    var pose=source.HeadPose;var reference=pose.Reference.texture.GetPixels32();int rw=(int)pose.Reference.rect.width,rh=(int)pose.Reference.rect.height,w=(int)source.Sprite.rect.width;var foreground=new HashSet<int>(pose.Foreground.Select(p=>p.y*w+p.x));
                    var original=source.Sprite.texture.GetPixels32();var result=cache.Resolve(source.Sprite,source.Direction).texture.GetPixels32();
                    for(int y=0;y<source.Sprite.rect.height;y++)for(int x=0;x<w;x++){int i=y*w+x;var p=pose.ReferencePixel(x,y);if(p.x<0||p.x>=rw||p.y<pose.ReferenceCut||p.y>=rh||foreground.Contains(i)||reference[p.y*rw+p.x].a==0)continue;Assert.That(result[i],Is.EqualTo(original[i]),source.Sprite.name+" glove repaints canonical head at "+x+","+y);checkedPixels++;}
                }
            }
            Assert.That(checkedPixels,Is.GreaterThan(20000));
        }
        [System.Serializable]private sealed class PalmPair{public float[] left,right;}
        [System.Serializable]private sealed class PalmEntry{public string name,path,sha256;public int direction,frame;public PalmPair old,next;}
        [System.Serializable]private sealed class PalmReport{public PalmEntry[] entries;}
        [Test]public void ActionInspectionPalmsIncludeTheRaisedRightFistInsteadOfCollapsingBothOntoTheLowArm()
        {
            var appearance=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var grips=Resources.Load<Edrath.Weapons.WeaponGripLibrary>("WeaponGripLibrary");
            var witness=appearance.Sources.Single(s=>s.Sprite.name=="Attack_Front_3");Assert.That(witness.RightHand,Is.EqualTo(new Vector2(56.5f,88.5f)),"Measured extended right fist; old cut wrongly selected the other low hand for both sockets.");
            var report=JsonUtility.FromJson<PalmReport>(File.ReadAllText("Docs/VisualAuditAndCamera/Evidence/creator-action-palms-candidate-03/registration.json"));Assert.That(report.entries.Length,Is.EqualTo(64));int changed=0;
            foreach(var row in report.entries){
                var source=appearance.Sources.Single(s=>s.Sprite.name==row.name);Assert.That(grips.TryFrame(source.Sprite,out var frame),Is.True);
                var left=new Vector2(row.next.left[0],row.next.left[1]);var right=new Vector2(row.next.right[0],row.next.right[1]);
                Assert.That(source.LeftHand,Is.EqualTo(left),row.name);Assert.That(source.RightHand,Is.EqualTo(right),row.name);Assert.That(frame.Left,Is.EqualTo(left),row.name);Assert.That(frame.Right,Is.EqualTo(right),row.name);
                if(row.frame==0||row.frame==7){Assert.That(row.next.left,Is.EqualTo(row.old.left));Assert.That(row.next.right,Is.EqualTo(row.old.right));}
                else{Assert.That(Vector2.Distance(left,right),Is.GreaterThan(8),row.name+" visible palms must be distinct");changed++;}
            }
            Assert.That(changed,Is.EqualTo(48));
        }
        [Test]public void TailoredSleevesStayOnTheBodyAndAccessoriesCannotFloatBeyondItsContour()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");int checkedPixels=0;
            using(var cache=new CosmeticSpriteCache()){
                cache.SetIdentity(new CharacterIdentity{Upper=4,Scarf=3,Belt=3,Gloves=3,Shoulders=3});
                foreach(var source in library.Sources.Where(s=>(s.Sprite.name.StartsWith("Idle_")||s.Sprite.name.StartsWith("Walk_")||s.Sprite.name.StartsWith("Run_"))&&s.Sprite.name.EndsWith("_2"))){
                    int w=(int)source.Sprite.rect.width,h=(int)source.Sprite.rect.height;var original=source.Sprite.texture.GetPixels32();var frame=cache.ResolveParts(source.Sprite,source.Direction);
                    var neutral=library.Sources.Single(s=>s.Sprite.name=="Idle_"+Edrath.ArtTests.PixelMotionSet.Views[source.Direction]+"_0");float cut=source.Head.y-neutral.Head.y+(source.Direction==4?109:110);var up=(new Vector2(source.Neck.x,cut)-source.Waist).normalized;
                    var upper=frame.Layers[(int)AppearanceLayer.Upper].texture.GetPixels32();
                    for(int y=0;y<h;y++)for(int x=0;x<w;x++){int i=y*w+x;if(upper[i].a!=0&&Vector2.Dot(new Vector2(x+.5f,y+.5f)-source.Waist,up)>1)Assert.That(original[i].a,Is.Not.Zero,source.Sprite.name+" floating sleeve "+x+","+y);}
                    for(int layer=7;layer<=10;layer++){
                        if(frame.Layers[layer]==null)continue;var pixels=frame.Layers[layer].texture.GetPixels32();
                        for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(pixels[y*w+x].a!=0){bool supported=false;for(int yy=Mathf.Max(0,y-1);yy<=Mathf.Min(h-1,y+1);yy++)for(int xx=Mathf.Max(0,x-1);xx<=Mathf.Min(w-1,x+1);xx++)supported|=original[yy*w+xx].a!=0;Assert.That(supported,Is.True,source.Sprite.name+" layer="+layer+" detached "+x+","+y);checkedPixels++;}
                    }
                }
            }
            Assert.That(checkedPixels,Is.GreaterThan(1000));
            // Actual pre-fix UI capture: isolated Upper had opaque sleeve pixels in empty space.
            var witness=new Texture2D(2,2);try{
                Assert.That(witness.LoadImage(File.ReadAllBytes("Docs/VisualAuditAndCamera/Evidence/creator-attachments-20261106T143856910/Upper-1.png")),Is.True);
                var source=library.Sources.Single(s=>s.Sprite.name=="Idle_FrontLeft_0");var old=witness.GetPixels32();var original=source.Sprite.texture.GetPixels32();int outside=0;
                for(int y=Mathf.CeilToInt(source.Waist.y+5);y<160;y++)for(int x=0;x<160;x++)if(old[y*160+x].a!=0&&original[y*160+x].a==0)outside++;
                Assert.That(outside,Is.EqualTo(11),"Negative control must still expose the original unsupported overlay.");
            }finally{Object.DestroyImmediate(witness);}
        }
        [Test]public void ClothingNecklineIsNotMisclassifiedAsTheHeadInTheEightNeutralViews()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");int controls=0;
            using(var cache=new CosmeticSpriteCache()){
                cache.SetIdentity(new CharacterIdentity{Upper=4});
                foreach(var source in library.Sources.Where(s=>s.Sprite.name.StartsWith("Idle_")&&s.Sprite.name.EndsWith("_0"))){
                    var head=cache.ResolveParts(source.Sprite,source.Direction).Layers[(int)AppearanceLayer.Head].texture.GetPixels32();int w=(int)source.Sprite.rect.width;
                    int cut=source.Direction==4?109:110;
                    for(int y=source.Cut;y<cut;y++)for(int x=0;x<w;x++){Assert.That(head[y*w+x].a,Is.Zero,source.Sprite.name+" shirt retained in Head at "+x+","+y);controls++;}
                }
            }
            Assert.That(controls,Is.GreaterThan(10000));
        }
        [System.Serializable]private sealed class ResiduePoint{public int x,y;public string rgba;}
        [System.Serializable]private sealed class ResidueAlignment{public int dx,dy,matches;}
        [System.Serializable]private sealed class ResidueEntry{public string path,reference;public int approvedPixels;public ResidueAlignment registration;public ResiduePoint[] removed;}
        [System.Serializable]private sealed class ResidueReport{public ResidueEntry[] entries;}
        [Test]public void WeaponHeadRepairRemovesOnly185ProvenResidualPixelsAndPreservesApprovedHeadHandsAndAllOtherPixels()
        {
            const string backup=".phase-backups/VisualAuditWeaponHeadResidues_20261106_01/";
            var report=JsonUtility.FromJson<ResidueReport>(File.ReadAllText("Docs/VisualAuditAndCamera/Evidence/weapon-head-residue-candidate-01/registration.json"));
            Assert.That(report.entries.Length,Is.EqualTo(65));int changes=0,approved=0;
            var before=new Texture2D(2,2);var after=new Texture2D(2,2);var reference=new Texture2D(2,2);
            try{foreach(var e in report.entries){
                // These two later anatomical repairs move the approved head. Keep
                // the original185-pixel operation independently verified on its
                // preserved output; ChargedSpecialPoseRegistrationTests verifies
                // their complete current bytes and new anatomical registration.
                bool laterRaisedStaff=e.path.EndsWith("/Staff_Front_3.png")||e.path.EndsWith("/Staff_Back_3.png");
                bool neckUpgrade=WeaponNeckIntegrityTests.Upgraded(e.path);if(neckUpgrade)WeaponNeckIntegrityTests.AssertControlledUpgrade(e.path);
                bool r1=R1AnatomyTests.IsR1(e.path);if(r1)R1AnatomyTests.AssertControlledR1();
                bool cervical=AnatomyCervicalTests.Controlled(e.path);if(cervical)AnatomyCervicalTests.AssertControlled(e.path);
                bool jaw=AnatomyWeaponJawTests.Controlled(e.path);if(jaw)AnatomyWeaponJawTests.AssertControlled(e.path);
                string historicalPath=jaw&&!laterRaisedStaff&&!neckUpgrade?AnatomyWeaponJawTests.Before+e.path:cervical?AnatomyCervicalTests.Before+e.path:r1?R1AnatomyTests.Before+e.path:laterRaisedStaff?".phase-backups/ChargedSpecialBefore_20261107_01/"+e.path:neckUpgrade?WeaponNeckIntegrityTests.Before+e.path:e.path;
                Assert.That(before.LoadImage(File.ReadAllBytes(backup+e.path)),Is.True);Assert.That(after.LoadImage(File.ReadAllBytes(historicalPath)),Is.True);Assert.That(reference.LoadImage(File.ReadAllBytes(e.reference)),Is.True);
                Assert.That(after.width,Is.EqualTo(256));Assert.That(after.height,Is.EqualTo(192));var old=before.GetPixels32();var actual=after.GetPixels32();var donor=reference.GetPixels32();var removed=new HashSet<int>(e.removed.Select(p=>p.y*256+p.x));
                for(int i=0;i<old.Length;i++)if(removed.Contains(i)){
                    Assert.That(old[i].a,Is.EqualTo(255),e.path+" negative source control");Assert.That(actual[i],Is.EqualTo(new Color32(0,0,0,0)));int rx=i%256-e.registration.dx,ry=i/256-e.registration.dy;
                    Assert.That(donor[ry*reference.width+rx].a,Is.Zero,"Residue must lie outside the approved donor");changes++;
                }else Assert.That(actual[i],Is.EqualTo(old[i]),e.path+" unrelated pixel "+i);
                int count=0;for(int y=110;y<reference.height;y++)for(int x=0;x<reference.width;x++){var p=donor[y*reference.width+x];if(p.a==0)continue;Assert.That(actual[(y+e.registration.dy)*256+x+e.registration.dx],Is.EqualTo(p),e.path+" approved head");count++;approved++;}
                Assert.That(count,Is.EqualTo(e.approvedPixels));Assert.That(File.ReadAllBytes(e.path+".meta"),Is.EqualTo(File.ReadAllBytes(backup+e.path+".meta")),"GUID/import/pivot metadata must not change");
            }}finally{Object.DestroyImmediate(before);Object.DestroyImmediate(after);Object.DestroyImmediate(reference);}
            Assert.That(changes,Is.EqualTo(185));Assert.That(approved,Is.GreaterThan(20000));
        }
        [Test]public void ShirtCannotRepaintTheVisibleAxeBladeOutsideTheCharactersChest()
        {
            var source=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Single(s=>s.Sprite.name=="Axe_Front_0");
            var original=source.Sprite.texture.GetPixels32();int w=source.Sprite.texture.width,checkedPixels=0;
            using(var cache=new CosmeticSpriteCache()){
                cache.SetIdentity(new CharacterIdentity{Upper=1});var actual=cache.Resolve(source.Sprite,source.Direction).texture.GetPixels32();
                // Source-art witness: blade to the right of the visible fist/chest.
                for(int y=73;y<=96;y++)for(int x=156;x<=179;x++){int i=y*w+x;if(original[i].a==0)continue;Assert.That(actual[i],Is.EqualTo(original[i]),"Axe blade repainted at "+x+","+y);checkedPixels++;}
            }
            Assert.That(checkedPixels,Is.GreaterThan(60));
        }
        [Test]public void ShirtReplacementPreservesEverySourceSkinPixelAndDefaultSourceAcrossAllFrames()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var skin=new HashSet<uint>{0x704b43,0xa8755f,0xcea184,0xedc8a0};int checkedPixels=0;
            using(var cache=new CosmeticSpriteCache()){
                cache.SetIdentity(new CharacterIdentity());foreach(var source in library.Sources)Assert.That(cache.Resolve(source.Sprite,source.Direction),Is.SameAs(source.Sprite));
                cache.SetIdentity(new CharacterIdentity{Upper=1});foreach(var source in library.Sources){
                    var original=source.Sprite.texture.GetPixels32();var result=cache.Resolve(source.Sprite,source.Direction).texture.GetPixels32();
                    for(int i=0;i<original.Length;i++){var p=original[i];if(p.a==0||!skin.Contains((uint)(p.r<<16|p.g<<8|p.b)))continue;Assert.That(result[i],Is.EqualTo(p),source.Sprite.name+" skin "+i);checkedPixels++;}
                }
            }
            Assert.That(checkedPixels,Is.GreaterThan(100000));
        }
        [Test]public void BrownShirtChestPixelsBelongToTheUpperGarmentInsteadOfTheBody()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");int checkedPixels=0;
            var earth=new HashSet<uint>{0x2a2324,0x45352d,0x674b38,0x916c49};
            using(var cache=new CosmeticSpriteCache()){
                cache.SetIdentity(new CharacterIdentity{Upper=1});
                foreach(var source in library.Sources.Where(s=>s.Sprite.name.StartsWith("Idle_")&&s.Sprite.name.EndsWith("_2"))){
                    int w=(int)source.Sprite.rect.width;var original=source.Sprite.texture.GetPixels32();var frame=cache.ResolveParts(source.Sprite,source.Direction);var upper=frame.Layers[(int)AppearanceLayer.Upper].texture.GetPixels32();
                    for(int y=Mathf.CeilToInt(source.Waist.y+3);y<Mathf.Min(source.Cut-4,source.Torso.yMax-2);y++)for(int x=Mathf.CeilToInt(source.Torso.x+2);x<source.Torso.xMax-2;x++){
                        var p=original[y*w+x];if(p.a==0||!earth.Contains((uint)(p.r<<16|p.g<<8|p.b)))continue;
                        Assert.That(upper[y*w+x].a,Is.EqualTo(255),source.Sprite.name+" brown shirt wrongly retained in Body at "+x+","+y);checkedPixels++;
                    }
                }
            }
            Assert.That(checkedPixels,Is.GreaterThan(300));
        }
        [Test]public void BowSideViewsUseTheSameVisiblePalmAsTheOtherCarriedWeaponsWithoutChangingOtherCalibration()
        {
            var library=Resources.Load<Edrath.Weapons.WeaponGripLibrary>("WeaponGripLibrary");
            var previous=ScriptableObject.CreateInstance<Edrath.Weapons.WeaponGripLibrary>();
            try{
                EditorJsonUtility.FromJsonOverwrite(File.ReadAllText("Docs/VisualAuditAndCamera/Evidence/bow-profile-palm-adoption-20261106-01/library-before.json"),previous);
                Assert.That(library.Bindings.Length,Is.EqualTo(32));int changed=0;
                for(int i=0;i<32;i++){
                    var a=library.Bindings[i];var b=previous.Bindings[i];
                    Assert.That(a.Kind,Is.EqualTo(b.Kind));Assert.That(a.Direction,Is.EqualTo(b.Direction));Assert.That(a.Grip,Is.EqualTo(b.Grip));Assert.That(a.Angle,Is.EqualTo(b.Angle));Assert.That(a.Scale,Is.EqualTo(b.Scale));Assert.That(a.Mirror,Is.EqualTo(b.Mirror));
                    bool side=a.Kind==Edrath.Weapons.WeaponKind.Bow&&(a.Direction==2||a.Direction==6);
                    Assert.That(a.LeftHand,Is.EqualTo(side?!b.LeftHand:b.LeftHand));if(side)changed++;
                }
                Assert.That(changed,Is.EqualTo(2));
                Assert.That(library.Binding(Edrath.Weapons.WeaponKind.Bow,2).LeftHand,Is.True);Assert.That(library.Binding(Edrath.Weapons.WeaponKind.Bow,6).LeftHand,Is.False);
            }finally{Object.DestroyImmediate(previous);}
        }
        [Test]public void LongAndTiedHairRetainTheirRoundedCrownsInsteadOfTheOldStraightRowCut()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");int controls=0;var before=new Texture2D(2,2);
            try{foreach(var piece in library.Pieces.Where(p=>p.Kind=="Hair"&&p.Variant>=4)){
                string path=AssetDatabase.GetAssetPath(piece.Sprite);Assert.That(before.LoadImage(File.ReadAllBytes(".phase-backups/VisualAuditHair_20261106_02/"+path)),Is.True);
                float CrownWidth(Color32[] pixels,int w){int top=-1,count=0;for(int i=0;i<pixels.Length;i++)if(pixels[i].a!=0)top=Mathf.Max(top,i/w);for(int x=0;x<w;x++)if(pixels[top*w+x].a!=0)count++;return count/piece.Bounds.width;}
                float previous=CrownWidth(before.GetPixels32(),before.width),current=CrownWidth(piece.Sprite.texture.GetPixels32(),piece.Sprite.texture.width);
                Assert.That(previous,Is.GreaterThan(.55f),piece.Sprite.name+" negative control must expose the clipped crown");Assert.That(current,Is.LessThan(.55f),piece.Sprite.name+" round source silhouette must taper at the crown");controls++;
            }}finally{Object.DestroyImmediate(before);}
            Assert.That(controls,Is.EqualTo(24));
        }
        [Test]public void HairPiecesHaveOneSilhouetteAndPreserveTheirRegisteredSpriteGeometry()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var pieces=library.Pieces.Where(p=>p.Kind=="Hair").ToArray();Assert.That(pieces.Length,Is.EqualTo(48));
            var palette=new HashSet<uint>{0x11151d,0x2a2324,0x45352d,0x674b38,0x916c49};
            foreach(var piece in pieces){
                var sprite=piece.Sprite;Assert.That(sprite.pixelsPerUnit,Is.EqualTo(64));Assert.That(sprite.pivot,Is.EqualTo(new Vector2(32,0)));Assert.That(sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));
                var pixels=sprite.texture.GetPixels32();int w=sprite.texture.width,h=sprite.texture.height,components=0;var seen=new bool[pixels.Length];
                for(int i=0;i<pixels.Length;i++)if(pixels[i].a!=0){var p=pixels[i];Assert.That(p.a,Is.EqualTo(255));Assert.That(palette.Contains((uint)(p.r<<16|p.g<<8|p.b)),Is.True,sprite.name+" hair palette");Assert.That(piece.Bounds.Contains(new Vector2(i%w,i/w)),Is.True,sprite.name+" registered bounds");
                    if(seen[i])continue;components++;var queue=new List<int>{i};seen[i]=true;
                    for(int n=0;n<queue.Count;n++){int x=queue[n]%w,y=queue[n]/w;for(int yy=Mathf.Max(0,y-1);yy<=Mathf.Min(h-1,y+1);yy++)for(int xx=Mathf.Max(0,x-1);xx<=Mathf.Min(w-1,x+1);xx++){int k=yy*w+xx;if(!seen[k]&&pixels[k].a!=0){seen[k]=true;queue.Add(k);}}}
                }
                Assert.That(components,Is.EqualTo(1),sprite.name+" detached hair fragments");
            }
        }
        [Test]public void EveryModularHairOptionLeavesTheOriginalPalmPixelsVisibleDuringMovement()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var skin=new HashSet<uint>{0x704b43,0xa8755f,0xcea184,0xedc8a0};int controls=0;
            using(var cache=new CosmeticSpriteCache())for(int style=3;style<=8;style++){
                cache.SetIdentity(new CharacterIdentity{HairStyle=style});
                foreach(var source in library.Sources.Where(s=>(s.Sprite.name.StartsWith("Idle_")||s.Sprite.name.StartsWith("Walk_")||s.Sprite.name.StartsWith("Run_"))&&s.Sprite.name.EndsWith("_2"))){
                    var original=source.Sprite.texture.GetPixels32();var actual=cache.Resolve(source.Sprite,source.Direction).texture.GetPixels32();int w=(int)source.Sprite.rect.width;
                    foreach(var hand in new[]{source.LeftHand,source.RightHand})for(int y=Mathf.FloorToInt(hand.y)-3;y<=Mathf.FloorToInt(hand.y)+3;y++)for(int x=Mathf.FloorToInt(hand.x)-3;x<=Mathf.FloorToInt(hand.x)+3;x++){
                        int i=y*w+x;var p=original[i];if(p.a!=0&&skin.Contains((uint)(p.r<<16|p.g<<8|p.b))){Assert.That(actual[i],Is.EqualTo(p),"hair="+style+" source="+source.Sprite.name+" palm="+x+","+y);controls++;}
                    }
                }
            }
            Assert.That(controls,Is.GreaterThan(1000));
        }
    }
}
