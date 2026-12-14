using System;using System.IO;using System.Linq;using Edrath.Character;using Edrath.Weapons;using UnityEngine;using UnityEditor;
namespace Edrath.Editor {
public static class WardrobeVisualReview {
 public static void Dump(){try {
  string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);
  var lib=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var sources=lib.Sources.Concat(WeaponPresentationLibrary.Load().Sources).GroupBy(s=>s.Sprite.name).Select(g=>g.First()).ToArray();
  string[] keys={"Idle_Front_0","Walk_Front_2","Run_Front_2","Axe_Front_3","Standing_FrontRight_08","Contact_FrontLeft_08","Run_Right_4","Idle_Back_0","Bow_Front_3","Dodge_Front_3"};
  const int cw=160,ch=180,cols=7;int w=cw*cols,h=ch*keys.Length;var p=new Color32[w*h];for(int i=0;i<p.Length;i++)p[i]=new Color32(34,44,43,255);
  var descriptions=new System.Collections.Generic.List<string>();
  for(int row=0;row<keys.Length;row++){
   var s=sources.Single(v=>v.Sprite.name==keys[row]);descriptions.Add(JsonUtility.ToJson(s));
   for(int col=0;col<cols;col++){
    using var cache=new CosmeticSpriteCache();var state=WardrobeState.FromLegacy(new CharacterIdentity());if(col>0)state.Put(new GarmentSelection{slot=GarmentSlot.Upper,id="upper."+(col-1)});
    bool fresh=Environment.GetEnvironmentVariable("EDRATH_FRESH_TAILORING")=="1";
    cache.SetIdentity(fresh?new CharacterIdentity{Upper=Mathf.Max(0,col-1)}:new CharacterIdentity{Wardrobe=new[]{state}});var im=col==0?s.Sprite:cache.Resolve(s.Sprite,s.Direction);
    var a=im.texture.GetPixels32();int sw=(int)im.rect.width,sh=(int)im.rect.height,ox=col*cw+80-(int)im.pivot.x,oy=(keys.Length-1-row)*ch+20-(int)im.pivot.y;
    File.WriteAllBytes(root+"/"+row+"-"+col+".png",im.texture.EncodeToPNG());
    for(int y=0;y<sh;y++)for(int x=0;x<sw;x++){var c=a[y*sw+x];int xx=ox+x,yy=oy+y;if(c.a>0&&xx>=0&&xx<w&&yy>=0&&yy<h)p[yy*w+xx]=c;}
   }
  }
  var t=new Texture2D(w,h,TextureFormat.RGBA32,false);t.SetPixels32(p);t.Apply();File.WriteAllBytes(root+"/Sheet.png",t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);
  File.WriteAllText(root+"/Sources.json","["+string.Join(",",descriptions)+"]");File.WriteAllText(root+"/Pieces.json","["+string.Join(",",lib.Pieces.Where(x=>x.Kind=="Upper").Select(x=>JsonUtility.ToJson(x)))+"]");
  File.WriteAllText(root+"/Prepared.json","{\"success\":true,\"columns\":\"original,upper0,upper1,upper2,upper3,upper4,upper5\",\"rows\":\""+string.Join(",",keys)+"\"}");EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}}
}}
