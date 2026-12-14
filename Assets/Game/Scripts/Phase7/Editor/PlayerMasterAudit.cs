using System;using System.IO;using System.Linq;using Edrath.Enemies;using Edrath.Character;using UnityEngine;using UnityEditor;
namespace Edrath.Editor {
 public static class PlayerMasterAudit {
  [Serializable]public class Profile {public string id,path,name,role,art;public bool prototype;public float radius,height,hover,hp,damage,visualWidth,visualHeight;public int attacks;}
  [Serializable]public class Dump {public Profile[] enemies;public string[] errors;public string[] completeLooks;public int sourceFrames;}
  public static void Export(){try{
   string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);var errors=new System.Collections.Generic.List<string>();
   var rows=AssetDatabase.FindAssets("t:EnemyDefinition").Select(g=>AssetDatabase.GUIDToAssetPath(g)).Select(p=>{var d=AssetDatabase.LoadAssetAtPath<EnemyDefinition>(p);try{d.Validate();}catch(Exception e){errors.Add(p+": "+e.Message);}float w=0,h=0;var ss=d.DirectionalArt!=null?d.DirectionalArt.Frames:d.Views;foreach(var s in ss??Array.Empty<Sprite>()){if(s==null)continue;var bounds=Opaque(s);w=Mathf.Max(w,bounds.x);h=Mathf.Max(h,bounds.y);}if(d.DirectionalArt==null){float scale=Resources.Load<EnemyVisualLibrary>("EnemyVisualLibrary")?.For(d.Role).Scale??1;w*=scale;h*=scale;}
    return new Profile{id=d.Id,path=p,name=d.DisplayName,role=d.Role.ToString(),art=d.DirectionalArt?.SourceId,prototype=d.PrototypeOnly,radius=d.Radius,height=d.Height,hover=d.HoverHeight,hp=d.Vitals!=null?d.Vitals.MaximumHealth:0,damage=d.Attacks?.FirstOrDefault()?.Damage??0,attacks=d.Attacks?.Length??0,visualWidth=w,visualHeight=h};}).ToArray();
   var lib=CompleteOutfitLibrary.Load();var dump=new Dump{enemies=rows,errors=errors.ToArray(),completeLooks=lib.sets.Select(s=>s.id).ToArray(),sourceFrames=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Concat(Edrath.Weapons.WeaponPresentationLibrary.Load().Sources).Select(s=>s.Sprite.name).Distinct().Count()};File.WriteAllText(root+"/Catalogue.json",JsonUtility.ToJson(dump,true));File.WriteAllText(root+"/Prepared.json","{\"success\":true,\"enemies\":"+rows.Length+"}");EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}}
  public static Vector2 Opaque(Sprite s){var t=s.texture;Color32[] pixels;Texture2D copy=null;var old=RenderTexture.active;
   if(t.isReadable)pixels=t.GetPixels32();else{var rt=RenderTexture.GetTemporary(t.width,t.height,0,RenderTextureFormat.ARGB32);Graphics.Blit(t,rt);RenderTexture.active=rt;copy=new Texture2D(t.width,t.height,TextureFormat.RGBA32,false);copy.ReadPixels(new Rect(0,0,t.width,t.height),0,0);copy.Apply();pixels=copy.GetPixels32();RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);}
   var r=s.rect;int minX=(int)r.width,minY=(int)r.height,maxX=-1,maxY=-1;for(int y=0;y<(int)r.height;y++)for(int x=0;x<(int)r.width;x++)if(pixels[((int)r.y+y)*t.width+(int)r.x+x].a>32){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}if(copy!=null)UnityEngine.Object.DestroyImmediate(copy);return new Vector2(Math.Max(0,maxX-minX+1)/s.pixelsPerUnit,Math.Max(0,maxY-minY+1)/s.pixelsPerUnit);
  }
 }
}
