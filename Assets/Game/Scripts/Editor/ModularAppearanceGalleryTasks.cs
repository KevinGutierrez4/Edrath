using System;
using System.Collections.Generic;
using System.IO;
using Edrath.ArtTests;
using Edrath.Character;
using UnityEditor;
using UnityEngine;
namespace Edrath.Editor
{
    public static partial class PhaseThreeWeaponsTasks
    {
        [Serializable]private sealed class ModularShot {public string category,label,gait,file;public int direction;}
        [Serializable]private sealed class ModularGallery {public string utc,folder;public List<ModularShot> shots=new List<ModularShot>();}
        private static void CaptureModularAppearance()
        {
            var gallery=new ModularGallery{utc=DateTime.UtcNow.ToString("O"),folder="Docs/Verification/ModularAppearance/parts-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff")};Directory.CreateDirectory(gallery.folder);
            var visuals=Resources.Load<CharacterVisualLibrary>("CharacterVisualLibrary");
            void Record(string category,string label,CharacterIdentity identity,bool moving){
                using(var cache=new CosmeticSpriteCache()){cache.SetIdentity(identity);for(int g=0;g<(moving?2:1);g++)for(int d=0;d<8;d++){
                    var gait=g==0?PixelGait.Idle:PixelGait.Run;var source=visuals.Motion.Frame(gait,d,g==0?0:2);var sprite=cache.Resolve(source,d);string file=category+"-"+label+"-"+gait+"-"+d+".png";
                    File.WriteAllBytes(gallery.folder+"/"+file,sprite.texture.EncodeToPNG());gallery.shots.Add(new ModularShot{category=category,label=label,gait=gait.ToString(),file=file,direction=d});
                }}
            }
            for(int i=0;i<6;i++)Record("Hair","style"+(i+1),new CharacterIdentity{HairStyle=i+3},true);
            for(int i=0;i<6;i++)Record("Color","color"+i,new CharacterIdentity{HairStyle=3,HairColor=i},false);
            for(int i=1;i<=5;i++)Record("Upper","style"+i,new CharacterIdentity{Upper=i},false);
            for(int i=1;i<=4;i++)Record("Lower","style"+i,new CharacterIdentity{Lower=i},false);
            for(int i=1;i<=3;i++)Record("Cape","style"+i,new CharacterIdentity{Cape=i},false);
            for(int i=1;i<=3;i++)Record("Accessories","set"+i,new CharacterIdentity{Scarf=i,Belt=i,Gloves=i,Shoulders=i,Footwear=i},false);
            for(int i=0;i<6;i++)Record("Combination","set"+i,new CharacterIdentity{HairStyle=i+3,HairColor=i,Upper=1+i%5,Lower=1+i%4,Cape=i%4,Footwear=1+i%3,Scarf=i%4,Belt=1+i%3,Gloves=1+i%3,Shoulders=1+i%3,HeadShape=i%2},true);
            File.WriteAllText(gallery.folder+"/gallery.json",JsonUtility.ToJson(gallery,true));
            File.WriteAllText("Docs/Verification/ModularAppearance/latest-gallery.json",JsonUtility.ToJson(gallery,true));
        }
    }
}
