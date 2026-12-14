using System.Linq;using Edrath.Character;using NUnit.Framework;using UnityEngine;
namespace Edrath.Tests{
public sealed class WardrobeClosedSurfaceTests{
 [TestCase("Lower",AppearanceLayer.Lower)]
 [TestCase("Boots",AppearanceLayer.Boots)]
 public void ClosedGarmentCutoutsCannotRetainThePreviousMaterial(string kind,AppearanceLayer layer){
  var lib=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var piece=lib.Piece(kind,1,0);var old=piece.Sprite;var bounds=piece.Bounds;var tex=new Texture2D(16,16,TextureFormat.RGBA32,false);var pixels=new Color32[256];var marker=new Color32(231,12,211,255);pixels[8*16+8]=marker;tex.SetPixels32(pixels);tex.Apply();var sprite=Sprite.Create(tex,new Rect(0,0,16,16),Vector2.zero,64);
  try{piece.Sprite=sprite;piece.Bounds=new Rect(0,0,16,16);using var cache=new CosmeticSpriteCache();cache.SetIdentity(new CharacterIdentity{Lower=kind=="Lower"?1:0,Footwear=kind=="Boots"?1:0});var source=lib.Sources.First(s=>s.Sprite.name=="Idle_Front_0");var output=cache.ResolveParts(source.Sprite,0).Layers[(int)layer].texture.GetPixels32();int w=(int)source.Sprite.rect.width,h=(int)source.Sprite.rect.height,count=0;for(int i=0;i<output.Length;i++){var c=output[i];if(c.a==0)continue;if(c.Equals(marker)){count++;continue;}int rgb=c.r<<16|c.g<<8|c.b;Assert.True(rgb==0x11151D||rgb==0x1E242B,"Only the original silhouette ink can survive");int x=i%w,y=i/w;Assert.True(x==0||y==0||x==w-1||y==h-1||output[i-1].a==0||output[i+1].a==0||output[i-w].a==0||output[i+w].a==0,"An internal seam cannot survive garment replacement");}Assert.Greater(count,50);}
  finally{piece.Sprite=old;piece.Bounds=bounds;Object.DestroyImmediate(sprite);Object.DestroyImmediate(tex);}
 }
}}
