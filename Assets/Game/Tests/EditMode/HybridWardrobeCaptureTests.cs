using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Tests
{
    public sealed class HybridWardrobeCaptureTests
    {
        [Test] public void CaptureCompleteCollectionOnRegisteredActionAndLocomotionPoses()
        {
            string folder="ArtDirection/candidates/HybridWardrobe_v001/Evidence/Collection-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            var cat=WardrobeCatalogue.Load();var sources=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources;
            foreach(string motion in new[]{"Idle","Walk","Run","Attack"}){
                var tex=new Texture2D(1280,cat.garments.Length*160,TextureFormat.RGBA32,false);var pixels=new Color32[tex.width*tex.height];
                for(int n=0;n<cat.garments.Length;n++){
                    var g=cat.garments[n];var state=WardrobeState.FromLegacy(new CharacterIdentity());state.Put(new GarmentSelection{slot=g.slot,id=g.id});
                    using var cache=new CosmeticSpriteCache();cache.SetIdentity(new CharacterIdentity{Wardrobe=new[]{state}});
                    for(int d=0;d<8;d++){var source=sources.Single(s=>s.Sprite.name==motion+"_"+Edrath.ArtTests.PixelMotionSet.Views[d]+"_2");var sprite=cache.Resolve(source.Sprite,d);var p=sprite.texture.GetPixels32();for(int y=0;y<160;y++)Array.Copy(p,y*160,pixels,((cat.garments.Length-1-n)*160+y)*1280+d*160,160);}
                }
                tex.SetPixels32(pixels);tex.Apply();File.WriteAllBytes(folder+"/"+motion+".png",tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
            }
            File.WriteAllText(folder+"/Rows.json",JsonUtility.ToJson(new Rows{garments=cat.garments.Select(g=>g.id+": "+g.name).ToArray()},true));Assert.That(Directory.GetFiles(folder,"*.png").Length,Is.EqualTo(4));
        }
        [Serializable]sealed class Rows{public string[] garments;}
    }
}
