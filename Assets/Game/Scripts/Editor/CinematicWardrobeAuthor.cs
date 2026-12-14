using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Reflection;using Edrath.Character;using UnityEditor;using UnityEngine;
namespace Edrath.Editor
{
 public static class CinematicWardrobeAuthor
 {
  const string Out="Assets/Game/Resources/Wardrobe/CinematicFrames_20261210",Backup=".phase-backups/FrameWardrobe_20261210/CinematicCoverage";
  static readonly HashSet<int> Skin=new HashSet<int>{0x704B43,0xA8755F,0xCEA184,0xEDC8A0};
  static void Preserve(string path){if(string.IsNullOrEmpty(path)||!File.Exists(path))throw new IOException("Missing source "+path);string target=Backup+"/"+path;Directory.CreateDirectory(Path.GetDirectoryName(target));if(!File.Exists(target))File.Copy(path,target,false);}
  static AppearanceSource Register(Sprite sprite)
  {
   int w=(int)sprite.rect.width,h=(int)sprite.rect.height;var pixels=sprite.texture.GetPixels32();var solid=new List<Vector2Int>();for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(pixels[y*w+x].a>0)solid.Add(new Vector2Int(x,y));if(solid.Count<100)throw new Exception("Empty cinematic pose");
   int bottom=solid.Min(p=>p.y),top=solid.Max(p=>p.y),cut=top-25;float headX=(float)solid.Where(p=>p.y>=top-15).Average(p=>p.x),waistY=bottom+(top-bottom)*.47f;
   var trunk=solid.Where(p=>p.y>=waistY&&p.y<cut&&Mathf.Abs(p.x-headX)<22&&!Skin.Contains(pixels[p.y*w+p.x].r<<16|pixels[p.y*w+p.x].g<<8|pixels[p.y*w+p.x].b)).ToArray();float bodyX=trunk.Length>0?(float)trunk.Average(p=>p.x):headX;
   int direction=sprite.name.Contains("FrontRight")?7:1;Vector2 neck=new Vector2(headX,cut),waist=new Vector2(bodyX,waistY);
   Vector2 Hand(bool left)
   {
    var points=solid.Where(p=>p.y<cut&&p.y>waistY-17&&((p.x>=bodyX)==left)&&Skin.Contains(pixels[p.y*w+p.x].r<<16|pixels[p.y*w+p.x].g<<8|pixels[p.y*w+p.x].b)).ToArray();
    if(points.Length==0)return waist+new Vector2(left?14:-14,-9);int low=points.Min(p=>p.y);var end=points.Where(p=>p.y<=low+5).ToArray();return new Vector2((float)end.Average(p=>p.x),(float)end.Average(p=>p.y));
   }
   var result=new AppearanceSource{Sprite=sprite,Direction=direction,Cut=cut,Head=new Vector2(headX,top),Neck=neck,Waist=waist,LeftHand=Hand(direction==1),RightHand=Hand(direction!=1),ShoulderLeft=neck+new Vector2(direction==1?8:-8,-5),ShoulderRight=neck+new Vector2(direction==1?-8:8,-5),Torso=new Rect(bodyX-16,waistY-7,32,Mathf.Max(8,cut-waistY+7)),EmbeddedWeapon=false};
   result.HeadPose=new AppearanceHeadPose{Enabled=true,CosMicros=1000000,SinMicros=0,Reference=sprite,ReferenceCut=cut,Pivot=Vector2Int.RoundToInt(neck),ReferencePivot=Vector2Int.RoundToInt(neck),ReferenceHead=result.Head,Foreground=Array.Empty<Vector2Int>()};return result;
  }
  public static void Run()
  {
   string evidence=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(evidence);
   try
   {
    if(Directory.Exists(Out)||Directory.Exists(Backup))throw new IOException("Preserve previous cinematic coverage");
    var sprites=AssetDatabase.FindAssets("t:Sprite",new[]{"Assets/Game/Prologue/Completion/Sprites"}).Select(AssetDatabase.GUIDToAssetPath).Distinct().Select(AssetDatabase.LoadAssetAtPath<Sprite>).Where(s=>s!=null&&(s.name.StartsWith("Standing_FrontLeft_")||s.name.StartsWith("Standing_FrontRight_")||s.name.StartsWith("Contact_FrontLeft_"))).OrderBy(s=>s.name).ToArray();
    if(sprites.Length!=48)throw new Exception("Expected existing 48 introduction frames, got "+sprites.Length);
    var lib=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var catalogue=WardrobeCatalogue.Load();Preserve(AssetDatabase.GetAssetPath(lib));Preserve(AssetDatabase.GetAssetPath(catalogue));
    foreach(var g in catalogue.garments)Preserve(AssetDatabase.GetAssetPath(Resources.Load<GarmentPoseLibrary>(g.poses)));
    foreach(var s in sprites){string path=AssetDatabase.GetAssetPath(s);Preserve(path+".meta");var importer=(TextureImporter)AssetImporter.GetAtPath(path);if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}}
    var fresh=sprites.Where(s=>!lib.TrySource(s,out _)).Select(Register).ToArray();if(fresh.Length!=48)throw new Exception("Expected 48 previously unregistered frames, got "+fresh.Length);lib.Sources=lib.Sources.Concat(fresh).ToArray();lib.InvalidateLookup();EditorUtility.SetDirty(lib);
    Directory.CreateDirectory(Out);AssetDatabase.Refresh();int count=0,coverage=0;
    var legacy=typeof(HybridWardrobeTasks).GetMethod("SetLegacy",BindingFlags.Static|BindingFlags.NonPublic);var open=typeof(HybridWardrobeTasks).GetMethod("OpenJacket",BindingFlags.Static|BindingFlags.NonPublic);if(legacy==null||open==null)throw new Exception("Reuse existing garment compiler");
    foreach(var g in catalogue.garments)
    {
     var identity=new CharacterIdentity();legacy.Invoke(null,new object[]{identity,g.slot,g.legacyVariant});if(g.slot==GarmentSlot.Upper&&g.legacyVariant==0)identity.Wardrobe=new[]{new WardrobeState()};using var cache=new CosmeticSpriteCache();cache.SetIdentity(identity);
     var rows=new List<GarmentPoseFrame>();const int width=1024;var page=new Color32[width*1024];int px=1,py=1,rowHeight=0;
     foreach(var s in fresh)
     {
      var frame=cache.ResolveParts(s.Sprite,s.Direction);int w=(int)s.Sprite.rect.width,h=(int)s.Sprite.rect.height;var layer=frame.Layers[CosmeticSpriteCache.LayerFor(g.slot)];var p=layer!=null?layer.texture.GetPixels32():new Color32[w*h];if(g.slot==GarmentSlot.Outerwear)open.Invoke(null,new object[]{p,s,w,h});
      int x0=w,y0=h,x1=0,y1=0;for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(p[y*w+x].a>0){x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x+1);y1=Math.Max(y1,y+1);}if(x0==w){x0=y0=0;x1=y1=1;}int cw=x1-x0,ch=y1-y0;if(px+cw+1>width){px=1;py+=rowHeight+2;rowHeight=0;}if(py+ch+1>1024)throw new Exception("Cinematic atlas overflow; preserve without saving metadata");
      var regions=new byte[cw*ch];var owned=new byte[cw*ch];for(int y=0;y<ch;y++)for(int x=0;x<cw;x++){var color=p[(y+y0)*w+x+x0];page[(py+y)*width+px+x]=color;regions[y*cw+x]=WardrobePalette.Region(color);owned[y*cw+x]=(byte)(color.a>0?1:0);}
      rows.Add(new GarmentPoseFrame{key=s.Sprite.name,canvas=new Vector2Int(w,h),offset=new Vector2Int(x0,y0),rect=new RectInt(px,py,cw,ch),regions=WardrobePalette.Pack(regions),coverage=WardrobePalette.Pack(owned)});px+=cw+2;rowHeight=Math.Max(rowHeight,ch);count++;
     }
     int height=Mathf.NextPowerOfTwo(py+rowHeight+1);var pixels=new Color32[width*height];Array.Copy(page,pixels,pixels.Length);var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);texture.SetPixels32(pixels);texture.Apply();string asset=Out+"/"+g.id+".png";File.WriteAllBytes(asset,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(asset,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(asset);importer.isReadable=true;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=1024;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(asset);foreach(var r in rows)r.atlas=atlas;
     var poses=Resources.Load<GarmentPoseLibrary>(g.poses);foreach(var f in poses.frames)if(string.IsNullOrEmpty(f.coverage)){var alpha=f.atlas.GetPixels(f.rect.x,f.rect.y,f.rect.width,f.rect.height).Select(c=>(byte)(c.a>0?1:0)).ToArray();f.coverage=WardrobePalette.Pack(alpha);coverage++;}poses.frames=poses.frames.Concat(rows).ToArray();EditorUtility.SetDirty(poses);
    }
    catalogue.poseCount+=fresh.Length;EditorUtility.SetDirty(catalogue);AssetDatabase.SaveAssets();File.WriteAllText(evidence+"/Prepared.json","{\"success\":true,\"existingCinematicFrames\":48,\"garments\":32,\"additionalGarmentFrames\":"+count+",\"existingCoverageRecordsCompleted\":"+coverage+",\"newOriginalArt\":0,\"skeletons\":0}");EditorApplication.Exit(0);
   }catch(Exception e){Debug.LogException(e);File.WriteAllText(evidence+"/Failure.txt",e.ToString());EditorApplication.Exit(2);}
  }
 }
}
