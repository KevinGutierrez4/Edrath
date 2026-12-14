using System;using System.IO;using System.Linq;using Edrath.Character;using Edrath.ArtTests;using Edrath.Weapons;using UnityEditor;using UnityEngine;
namespace Edrath.Editor
{
 public static class FrameWardrobeReview
 {
  public static void Cinematics()
  {
   try{
    string folder=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(folder);var all=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources;
    foreach(string family in new[]{"Standing_FrontLeft_","Standing_FrontRight_","Contact_FrontLeft_"}){
     var sources=all.Where(s=>s.Sprite.name.StartsWith(family)).OrderBy(s=>s.Sprite.name).ToArray();if(sources.Length!=16)throw new Exception("48 existing cinematic frames required");const int w=2048,h=480;var sheet=new Color32[w*h];
     for(int look=0;look<3;look++){using var cache=new CosmeticSpriteCache();var state=WardrobeState.FromLegacy(new CharacterIdentity());if(look==2){state.Put(new GarmentSelection{slot=GarmentSlot.Upper,id="upper.3"});state.Put(new GarmentSelection{slot=GarmentSlot.Hands,id="hands.2"});}cache.SetIdentity(new CharacterIdentity{HairStyle=look==2?5:0,Wardrobe=new[]{state}});for(int f=0;f<16;f++){var image=look==0?sources[f].Sprite:cache.Resolve(sources[f].Sprite,sources[f].Direction);var p=image.texture.GetPixels32();for(int y=0;y<160;y++)Array.Copy(p,y*128,sheet,((2-look)*160+y)*w+f*128,128);}}
     var texture=new Texture2D(w,h,TextureFormat.RGBA32,false);texture.SetPixels32(sheet);texture.Apply();File.WriteAllBytes(folder+"/"+family+".png",texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
    }File.WriteAllText(folder+"/Prepared.json","{\"success\":true,\"existingCinematicFrames\":48,\"rows\":\"original, default wardrobe, armor with existing hairstyle\"}");EditorApplication.Exit(0);
   }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
  }
  public static CharacterIdentity Armor()
  {
   var state=WardrobeState.FromLegacy(new CharacterIdentity());foreach(var pair in new[]{(GarmentSlot.Upper,"upper.3"),(GarmentSlot.Lower,"lower.2"),(GarmentSlot.Feet,"feet.1"),(GarmentSlot.Hands,"hands.1"),(GarmentSlot.Belt,"belt.1"),(GarmentSlot.Shoulders,"shoulders.1")})state.Put(new GarmentSelection{slot=pair.Item1,id=pair.Item2});return new CharacterIdentity{Wardrobe=new[]{state}};
  }
  public static void Run()
  {
   try
   {
    string folder=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(folder);var cat=WardrobeCatalogue.Load();var lib=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var sources=lib.Sources.Concat(WeaponPresentationLibrary.Load().Sources).GroupBy(s=>s.Sprite.name).Select(g=>g.First()).ToArray();
    int missing=0,invalid=0;foreach(var g in cat.garments){var poses=Resources.Load<GarmentPoseLibrary>(g.poses);foreach(var s in sources){if(poses==null||!poses.TryFrame(s.Sprite.name,out var f)){missing++;continue;}if(f.canvas!=new Vector2Int((int)s.Sprite.rect.width,(int)s.Sprite.rect.height)||f.atlas==null)invalid++;}}
    using var armor=new CosmeticSpriteCache();armor.SetIdentity(Armor());int rendered=0;
    foreach(string action in new[]{"Idle","Walk","Run","Attack","Staff","Axe","Rapier","Bow","Dodge","Hurt","Death"})
    {
     const int cw=288,ch=224,w=8*cw,h=8*ch;var pixels=new Color32[w*h];for(int f=0;f<8;f++)for(int d=0;d<8;d++){
      var source=sources.Single(s=>s.Sprite.name==action+"_"+PixelMotionSet.Views[d]+"_"+f);var sprite=armor.Resolve(source.Sprite,d);var image=sprite.texture.GetPixels32();int sw=(int)sprite.rect.width,sh=(int)sprite.rect.height,ox=d*cw+144-(int)sprite.pivot.x,oy=(7-f)*ch+20-(int)sprite.pivot.y;
      for(int y=0;y<sh;y++)for(int x=0;x<sw;x++){int xx=ox+x,yy=oy+y;if(xx>=0&&xx<w&&yy>=0&&yy<h)pixels[yy*w+xx]=image[y*sw+x];}rendered++;
     }var texture=new Texture2D(w,h,TextureFormat.RGBA32,false);texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(folder+"/Armor-"+action+".png",texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
    }
    File.WriteAllText(folder+"/Prepared.json","{\"success\":"+(missing==0&&invalid==0?"true":"false")+",\"garments\":"+cat.garments.Length+",\"registeredPoses\":"+sources.Length+",\"missing\":"+missing+",\"invalid\":"+invalid+",\"firstArmorSoftwareSamples\":"+rendered+",\"skeletons\":0}");EditorApplication.Exit(missing==0&&invalid==0?0:2);
   }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
  }
 }
}
