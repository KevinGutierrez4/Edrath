#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Edrath.Tests
{
    public sealed class CharacterMouseReviewTests
    {
        const string Root="ArtDirection/candidates/CharacterLocomotion_v004_MouseReview";
        static CharacterLocomotionV3Tasks.Row[] Rows(string root)=>JsonUtility.FromJson<CharacterLocomotionV3Tasks.Registration>(File.ReadAllText(root+"/Registration.json")).entries;
        static bool Skin(Color32 c){int h=c.r<<16|c.g<<8|c.b;return c.a!=0&&(h==0x704b43||h==0xa8755f||h==0xcea184||h==0xedc8a0);}
        static int FaceOverlayCount(Texture2D image,CharacterLocomotionV3Tasks.Row row)
        {
            var head=row.headPose;var reference=AssetDatabase.LoadAssetAtPath<Sprite>(head.reference).texture.GetPixels32();var p=image.GetPixels32();int count=0;
            foreach(var q in head.foreground){int x=q.x-head.pivot[0]+head.referencePivot[0],y=q.y-head.pivot[1]+head.referencePivot[1];
                if(x>=0&&x<160&&y>=head.referenceCut+3&&y<160&&reference[y*160+x].a!=0&&Skin(p[q.y*160+q.x]))count++;
            }return count;
        }
        [Test] public void NoLocomotionFrameRestoresGeneratedFaceSkinOverApprovedHeadAndOldVideoDefectsFail()
        {
            foreach(var row in Rows(Root))Assert.Zero(FaceOverlayCount(AssetDatabase.LoadAssetAtPath<Sprite>(row.target).texture,row),row.name);
            var previous=Rows("ArtDirection/candidates/CharacterLocomotion_v003");
            foreach(string name in new[]{"Walk_FrontRight_5","Walk_BackRight_2"}){
                var row=previous.Single(r=>r.name==name);var image=new Texture2D(2,2,TextureFormat.RGBA32,false);
                try{Assert.IsTrue(image.LoadImage(File.ReadAllBytes(row.path)));Assert.Greater(FaceOverlayCount(image,row),10,"Retained video defect must fail: "+name);}
                finally{UnityEngine.Object.DestroyImmediate(image);}
            }
        }
        [Test] public void GarmentWaistsFollowVisibleLeatherBandsInsteadOfFixedHistoricalHeight()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            foreach(var row in Rows(Root)){
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(row.target);Assert.IsTrue(library.TrySource(sprite,out var source));Assert.That(source.Waist,Is.EqualTo(new Vector2(row.waist[0],row.waist[1])));
                int y=Mathf.FloorToInt(source.Waist.y),brown=0;var pixels=sprite.texture.GetPixels32();
                for(int x=70;x<=90;x++){var c=pixels[y*160+x];int h=c.r<<16|c.g<<8|c.b;if(c.a!=0&&(h==0x2a2324||h==0x45352d||h==0x674b38||h==0x916c49))brown++;}
                Assert.GreaterOrEqual(brown,3,row.name+" belt support");Assert.Greater(source.Neck.y-source.Waist.y,7);Assert.Less(source.Neck.y-source.Waist.y,45);
            }
            var sample=Rows(Root).Single(r=>r.name=="Run_BackRight_0");Assert.That(sample.waist[1],Is.InRange(80,87),"Visible stripe in supplied video reference");Assert.Greater(Mathf.Abs(sample.waist[1]-72),8,"The old fixed waist must not pass the measured belt fixture.");
        }
    }
}
#endif
