#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class CharacterLocomotionV3Tests
    {
        const string Root="ArtDirection/candidates/CharacterLocomotion_v004_MouseReview";
        const string PreviousRoot="ArtDirection/candidates/CharacterLocomotion_v003";
        static Edrath.Editor.CharacterLocomotionV3Tasks.Row[] Rows=>JsonUtility.FromJson<Edrath.Editor.CharacterLocomotionV3Tasks.Registration>(File.ReadAllText(Root+"/Registration.json")).entries;
        static string Hash(byte[] b){using var sha=SHA256.Create();return BitConverter.ToString(sha.ComputeHash(b));}
        [Test] public void AllSixteenCyclesUseEightDifferentRegisteredFramesAndPreserveApprovedHeadPixels()
        {
            var rows=Rows;Assert.That(rows.Length,Is.EqualTo(128));
            foreach(var group in rows.GroupBy(r=>r.name.Substring(0,r.name.LastIndexOf('_'))))
            {
                Assert.That(group.Count(),Is.EqualTo(8));Assert.That(group.Select(r=>Hash(File.ReadAllBytes(r.target))).Distinct().Count(),Is.EqualTo(8),group.Key);
                foreach(var r in group)
                {
                    var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(r.target);Assert.That(sprite.rect.size,Is.EqualTo(new Vector2(160,160)));Assert.That(sprite.pivot,Is.EqualTo(new Vector2(80,20)));
                    Assert.That(File.ReadAllBytes(r.target),Is.EqualTo(File.ReadAllBytes(r.path)));
                    var p=sprite.texture.GetPixels32();Assert.That(p.Count(c=>c.a!=0),Is.InRange(1500,6500),r.name+" must contain a body, not an opaque cell background");
                    Assert.That(p.All(c=>c.a==0||c.a==255),Is.True);
                    for(int y=0;y<160;y++)for(int x=0;x<160;x++)if(p[y*160+x].a!=0)Assert.That(x>2&&x<157&&y>=20&&y<150,Is.True,r.name+" margin");
                    var donor=AssetDatabase.LoadAssetAtPath<Sprite>(r.headPose.reference);
                    var original=donor.texture.GetPixels32();int dx=r.headPose.pivot[0]-r.headPose.referencePivot[0],dy=r.headPose.pivot[1]-r.headPose.referencePivot[1];int matched=0;
                    for(int y=r.headPose.referenceCut;y<160;y++)for(int x=0;x<160;x++){
                        int xx=x+dx,yy=y+dy;if(xx<0||xx>=160||yy<0||yy>=160)continue;
                        if(r.headPose.foreground.Any(q=>q.x==xx&&q.y==yy))continue;
                        var expected=original[y*160+x];var actual=p[yy*160+xx];
                        if(expected.a!=0){Assert.That(actual,Is.EqualTo(expected),r.name+" approved anatomical head");matched++;}
                    }
                    Assert.Greater(matched,250,r.name+" original head pixels must remain visible");
                }
            }
        }
        static float HeadCentre(Color32[] p,int w,int h){int l=w,r=-1;for(int y=92;y<h;y++)for(int x=0;x<w;x++)if(p[y*w+x].a>=128){l=Math.Min(l,x);r=Math.Max(r,x);}return(l+r)/2f;}
        [Test] public void NewPosesHaveMatchingHandAndWardrobeRegistrations()
        {
            var appearance=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var grips=Resources.Load<WeaponGripLibrary>("WeaponGripLibrary");
            foreach(var r in Rows){var s=AssetDatabase.LoadAssetAtPath<Sprite>(r.target);Assert.That(appearance.TrySource(s,out var a),Is.True);Assert.That(grips.TryFrame(s,out var h),Is.True);
                Assert.That(a.HeadPose.Enabled,Is.True);Assert.That(a.LeftHand,Is.EqualTo(new Vector2(r.left[0],r.left[1])));Assert.That(a.RightHand,Is.EqualTo(h.Right));Assert.That(a.LeftHand,Is.EqualTo(h.Left));Assert.That(h.Embedded,Is.False);
                foreach(var hand in new[]{h.Left,h.Right}){var c=s.texture.GetPixel(Mathf.FloorToInt(hand.x),Mathf.FloorToInt(hand.y));Assert.That(c.a,Is.EqualTo(1));}
            }
        }
        [Test] public void LowRunPoseRejectsRetainedSecondFaceWithRealNegativeControl()
        {
            const string prior=".phase-backups/CharacterLocomotionFirstImport_20261203_01/";
            var old=JsonUtility.FromJson<Edrath.Editor.CharacterLocomotionV3Tasks.Registration>(File.ReadAllText(prior+PreviousRoot+"/Registration.json")).entries;
            // In this retained defect the duplicated face extends the central
            // skin band to 42px; the corrected jaw/neck occupies 36px.
            foreach(string name in new[]{"Run_FrontLeft_4"}){
                var row=Rows.Single(r=>r.name==name);var current=AssetDatabase.LoadAssetAtPath<Sprite>(row.target).texture;
                Assert.LessOrEqual(CentralSkinSpan(current,row),38,name+" must not have stacked faces");
                var oldRow=old.Single(r=>r.name==name);var bad=new Texture2D(2,2,TextureFormat.RGBA32,false);
                try{Assert.IsTrue(bad.LoadImage(File.ReadAllBytes(prior+oldRow.target)));Assert.Greater(CentralSkinSpan(bad,oldRow),38,name+" negative control must reject retained bad pixels");}
                finally{UnityEngine.Object.DestroyImmediate(bad);}
            }
        }
        static int CentralSkinSpan(Texture2D texture,Edrath.Editor.CharacterLocomotionV3Tasks.Row row)
        {
            var p=texture.GetPixels32();int bottom=160,top=-1;
            for(int y=Mathf.CeilToInt(row.waist[1]+3);y<160;y++)for(int x=Mathf.Max(0,Mathf.RoundToInt(row.head[0])-8);x<=Mathf.Min(159,Mathf.RoundToInt(row.head[0])+8);x++){
                var point=new Vector2(x+.5f,y+.5f);if(Vector2.Distance(point,new Vector2(row.left[0],row.left[1]))<10||Vector2.Distance(point,new Vector2(row.right[0],row.right[1]))<10)continue;
                var c=p[y*160+x];int hex=c.r<<16|c.g<<8|c.b;if(c.a!=0&&(hex==0x704b43||hex==0xa8755f||hex==0xcea184||hex==0xedc8a0)){bottom=Math.Min(bottom,y);top=Math.Max(top,y);}
            }
            return top<0?0:top-bottom+1;
        }
        [Test] public void ExistingClipsStillReferenceEveryNewFrameInOrder()
        {
            var motion=AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");
            foreach(var gait in new[]{PixelGait.Walk,PixelGait.Run})for(int d=0;d<8;d++){
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Art/Phase2PixelMotion/Clips/"+PixelMotionSet.State(gait,d)+".anim");
                var binding=AnimationUtility.GetObjectReferenceCurveBindings(clip).Single(b=>b.propertyName=="m_Sprite");var keys=AnimationUtility.GetObjectReferenceCurve(clip,binding);
                Assert.That(keys.Length,Is.EqualTo(8));for(int f=0;f<8;f++)Assert.That(keys[f].value,Is.SameAs(motion.Frame(gait,d,f)));
            }
        }
    }
}
#endif
