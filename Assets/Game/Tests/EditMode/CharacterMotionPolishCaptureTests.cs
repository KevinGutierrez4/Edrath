#if UNITY_EDITOR
using System;
using System.IO;
using Edrath.ArtTests;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class CharacterMotionPolishCaptureTests
    {
        [Test] public void CaptureActualClothingCyclesWithoutChangingAssets()
        {
            string stage=Environment.GetEnvironmentVariable("EDRATH_MOTION_STAGE")??"after";
            Assert.That(stage=="before"||stage=="after",Is.True);
            string folder="ArtDirection/review/CharacterMotionPolish_v005/"+stage+"-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            var motion=Resources.Load<PixelMotionSet>("PixelMotion");
            if(motion==null)motion=UnityEditor.AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");
            int samples=0;using(var cache=new CosmeticSpriteCache())
            foreach(int upper in new[]{1,2,4,5}){
                cache.SetIdentity(new CharacterIdentity{Upper=upper,Lower=2,Gloves=1,Shoulders=1,Belt=1});
                foreach(var gait in new[]{PixelGait.Walk,PixelGait.Run})for(int d=0;d<8;d++){
                    var contact=new Texture2D(1280,160,TextureFormat.RGBA32,false);var pixels=new Color32[1280*160];
                    try{for(int f=0;f<8;f++){
                        var sprite=cache.Resolve(motion.Frame(gait,d,f),d);var frame=sprite.texture.GetPixels32();Assert.That(frame.Length,Is.EqualTo(160*160));
                        for(int y=0;y<160;y++)for(int x=0;x<160;x++)pixels[y*1280+f*160+x]=frame[y*160+x];samples++;
                    }contact.SetPixels32(pixels);contact.Apply();File.WriteAllBytes(folder+"/Upper"+upper+"-"+gait+"-"+PixelMotionSet.Views[d]+".png",contact.EncodeToPNG());}
                    finally{UnityEngine.Object.DestroyImmediate(contact);}
                }
            }
            Assert.That(samples,Is.EqualTo(512));File.WriteAllText(folder+"/Summary.json","{\"stage\":\""+stage+"\",\"combinations\":512,\"contactSheets\":64,\"scope\":\"Actual cosmetic compositor, static source-pose review; not runtime campaign or human acceptance\"}");
            Debug.Log("[MOTION-POLISH-CAPTURE] "+folder);
        }
    }
}
#endif
