using System;using System.IO;using System.Linq;using Edrath.Character;using Edrath.Weapons;using UnityEditor;using UnityEngine;
namespace Edrath.Editor {
public static class WardrobeArtStudy {
 static uint Hex(Color32 c)=>(uint)(c.r<<16|c.g<<8|c.b);
 static readonly uint[] Blue={0x273743,0x3C5362,0x607A85,0x93AAAC},Green={0x172A25,0x284235,0x3F5B42,0x64805A},Earth={0x2A2324,0x45352D,0x674B38,0x916C49},Ink={0x11151D,0x1E242B,0x303940,0x4B555B};
 static Color32 C(uint n)=>new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
 static Color32 Leather(Color32 p){var rgb=Hex(p);int n=Array.IndexOf(Blue,rgb);if(n<0)n=Array.IndexOf(Green,rgb);if(n>=0)return C(Earth[n]);n=Array.IndexOf(Ink,rgb);return n>=0?C(Earth[Mathf.Min(2,n)]):p;}
 public static void Dump(){try{
  string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);var lib=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var sources=lib.Sources.Concat(WeaponPresentationLibrary.Load().Sources).GroupBy(s=>s.Sprite.name).Select(g=>g.First()).ToArray();
  string[] keys={"Idle_Front_0","Walk_Front_2","Run_Front_2","Run_BackLeft_2","Axe_Front_3","Standing_FrontRight_08","Contact_FrontLeft_08","Bow_Left_3","Dodge_Front_3","Death_Right_6"};const int cw=170,ch=180,cols=4;int sw=cw*cols,sh=ch*keys.Length;var sheet=new Color32[sw*sh];for(int i=0;i<sheet.Length;i++)sheet[i]=new Color32(34,44,43,255);
  for(int row=0;row<keys.Length;row++){
   var s=sources.Single(x=>x.Sprite.name==keys[row]);int w=(int)s.Sprite.rect.width,h=(int)s.Sprite.rect.height;var original=s.Sprite.texture.GetPixels32();using var baseCache=new CosmeticSpriteCache();baseCache.SetIdentity(new CharacterIdentity{Wardrobe=new[]{WardrobeState.FromLegacy(new CharacterIdentity())}});var parts=baseCache.ResolveParts(s.Sprite,s.Direction);var mask=parts.Layers[2].texture.GetPixels32();
   var state=WardrobeState.FromLegacy(new CharacterIdentity());state.Put(new GarmentSelection{slot=GarmentSlot.Upper,id="upper.3"});using var current=new CosmeticSpriteCache();current.SetIdentity(new CharacterIdentity{Wardrobe=new[]{state}});var rejected=current.Resolve(s.Sprite,s.Direction).texture.GetPixels32();
   var native=(Color32[])original.Clone();var material=(Color32[])original.Clone();var neck=s.HeadPose.Enabled?(Vector2)s.HeadPose.Pivot:new Vector2(s.Neck.x,s.Head.y-(s.Direction==4?26:25));var up=(neck-s.Waist).normalized;var across=new Vector2(up.y,-up.x);float length=Vector2.Distance(neck,s.Waist);var piece=lib.Piece("Upper",3,s.Direction);var donor=piece.Sprite.texture.GetPixels32();int dw=piece.Sprite.texture.width,dh=piece.Sprite.texture.height;
   for(int y=0;y<h;y++)for(int x=0;x<w;x++){int i=y*w+x;if(mask[i].a==0)continue;var p=new Vector2(x+.5f,y+.5f)-s.Waist;float side=Vector2.Dot(p,across),along=Vector2.Dot(p,up);if(along< -8||along>length||Mathf.Abs(side)>s.Torso.width*.5f)continue;material[i]=Leather(original[i]);native[i]=material[i];
    int tx=Mathf.FloorToInt(piece.Bounds.center.x+side),ty=Mathf.FloorToInt(piece.Bounds.yMax-1-(length-along));if(Mathf.Abs(side)>piece.Bounds.width*.28f||tx<0||tx>=dw||ty<piece.Bounds.y||ty>=dh)continue;var c=donor[ty*dw+tx];uint rgb=Hex(c);bool leather=Array.IndexOf(Earth,rgb)>=0,ink=Array.IndexOf(Ink,rgb)>=0,metal=(rgb==0x66716F||rgb==0x8A958A||rgb==0xB1BBA4||rgb==0xD9DFC4)&&Mathf.Abs(side)<6;if(c.a>0&&(leather||ink||metal))native[i]=c;
   }
   using var fresh=new CosmeticSpriteCache();fresh.SetIdentity(new CharacterIdentity{Upper=3});native=fresh.Resolve(s.Sprite,s.Direction).texture.GetPixels32();
   var images=new[]{original,rejected,native,material};for(int col=0;col<cols;col++){var pixels=images[col];var t=new Texture2D(w,h,TextureFormat.RGBA32,false);t.SetPixels32(pixels);t.Apply();File.WriteAllBytes(root+"/"+row+"-"+col+".png",t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);int ox=col*cw+85-(int)s.Sprite.pivot.x,oy=(keys.Length-1-row)*ch+20-(int)s.Sprite.pivot.y;for(int y=0;y<h;y++)for(int x=0;x<w;x++){int xx=x+ox,yy=y+oy;if(pixels[y*w+x].a>0&&xx>=0&&xx<sw&&yy>=0&&yy<sh)sheet[yy*sw+xx]=pixels[y*w+x];}}
  }
  var image=new Texture2D(sw,sh,TextureFormat.RGBA32,false);image.SetPixels32(sheet);image.Apply();File.WriteAllBytes(root+"/Sheet.png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);File.WriteAllText(root+"/Prepared.json","{\"success\":true,\"columns\":\"original,previously rejected,native torso artwork,source folds in leather\",\"artApproval\":false}");EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}}
}}
