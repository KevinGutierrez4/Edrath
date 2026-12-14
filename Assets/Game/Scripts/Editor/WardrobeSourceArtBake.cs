using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Weapons;
using UnityEditor;
using UnityEngine;
namespace Edrath.Editor
{
    public static class WardrobeSourceArtBake
    {
        const string Root="Assets/Game/Resources/Wardrobe/PostureGarments_20261210"; static string Stage=>Environment.GetEnvironmentVariable("EDRATH_ART_STAGE")=="foundation"?"foundation":"remaining"; static string Backup=>".phase-backups/WardrobeArtFinish_20261210/"+Stage; static string Evidence=>Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");
        [Serializable] sealed class Receipt {public bool success;public string utc,error;public int garments,poses,frames,atlases;}
        public static void Bake()
        {
            var receipt=new Receipt{utc=DateTime.UtcNow.ToString("O")};Directory.CreateDirectory(Evidence);
            try{
                if(Directory.Exists(Backup+"/Compiled"))throw new InvalidOperationException("Preserve previous hand bake");
                foreach(var asset in Directory.GetFiles(Root,"*.png",SearchOption.AllDirectories)){string preserved=Backup+"/Atlases/"+asset;Directory.CreateDirectory(Path.GetDirectoryName(preserved));File.Copy(asset,preserved);File.Copy(asset+".meta",preserved+".meta");}
                var catalogue=WardrobeCatalogue.Load();var definitions=catalogue.garments.Where(g=>Stage=="foundation"?g.id=="upper.3"||g.id=="lower.2"||g.id=="feet.2"||g.id=="hands.1":g.id!="upper.3"&&g.id!="lower.2"&&g.id!="feet.2"&&g.id!="hands.1").ToList();
                foreach(var p in definitions.Select(g=>AssetDatabase.GetAssetPath(Resources.Load<GarmentPoseLibrary>(g.poses))).Append(AssetDatabase.GetAssetPath(catalogue))){string outFile=Backup+"/Compiled/"+p;Directory.CreateDirectory(Path.GetDirectoryName(outFile));if(File.Exists(outFile))throw new IOException("Backup exists "+p);File.Copy(p,outFile);}
                Directory.CreateDirectory(Root+"/Atlases");AssetDatabase.Refresh();
                var sources=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Concat(WeaponPresentationLibrary.Load().Sources).GroupBy(v=>v.Sprite.name).Select(g=>g.First()).ToArray();
                foreach(var definition in definitions){
                    var identity=new CharacterIdentity();SetLegacy(identity,definition.slot,definition.legacyVariant);
                    // Explicit foundation mode gives the original shirt its complete torso mask.
                    if(definition.slot==GarmentSlot.Upper&&definition.legacyVariant==0)identity.Wardrobe=new[]{new WardrobeState()};
                    using var cache=new CosmeticSpriteCache();cache.SetIdentity(identity);
                    var records=new List<GarmentPoseFrame>();var page=new Color32[2048*2048];int px=1,py=1,row=0,pageIndex=0;var onPage=new List<GarmentPoseFrame>();
                    void Flush(){
                        if(onPage.Count==0)return;
                        string asset=Root+"/Atlases/"+definition.id+"-"+pageIndex+++".png";
                        int height=Mathf.NextPowerOfTwo(Mathf.Min(2048,py+row+1));var tex=new Texture2D(2048,height,TextureFormat.RGBA32,false);var croppedPage=new Color32[2048*height];Array.Copy(page,croppedPage,croppedPage.Length);tex.SetPixels32(croppedPage);tex.Apply();File.WriteAllBytes(asset,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
                        AssetDatabase.ImportAsset(asset,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(asset);importer.textureType=TextureImporterType.Default;importer.isReadable=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.alphaIsTransparency=true;importer.SaveAndReimport();
                        var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(asset);foreach(var r in onPage)r.atlas=atlas;
                        receipt.atlases++;onPage.Clear();page=new Color32[2048*2048];px=py=1;row=0;
                    }
                    foreach(var source in sources){
                        var frame=cache.ResolveParts(source.Sprite,source.Direction);int w=(int)source.Sprite.rect.width,h=(int)source.Sprite.rect.height;
                        var part=frame.Layers[CosmeticSpriteCache.LayerFor(definition.slot)];var pixels=part!=null?part.texture.GetPixels32():new Color32[w*h];
                        if(definition.slot==GarmentSlot.Outerwear)OpenJacket(pixels,source,w,h);
                        int x0=w,y0=h,x1=0,y1=0;for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(pixels[y*w+x].a!=0){x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x+1);y1=Math.Max(y1,y+1);}
                        if(x0==w){x0=y0=0;x1=y1=1;}
                        int cw=x1-x0,ch=y1-y0;if(px+cw+1>2048){px=1;py+=row+2;row=0;}if(py+ch+1>2048)Flush();
                        var regions=new byte[cw*ch];var coverage=new byte[cw*ch];for(int y=0;y<ch;y++)for(int x=0;x<cw;x++){var p=pixels[(y+y0)*w+x+x0];page[(py+y)*2048+px+x]=p;regions[y*cw+x]=WardrobePalette.Region(p);coverage[y*cw+x]=(byte)(p.a>0?1:0);}
                        var record=new GarmentPoseFrame{key=source.Sprite.name,canvas=new Vector2Int(w,h),offset=new Vector2Int(x0,y0),rect=new RectInt(px,py,cw,ch),regions=WardrobePalette.Pack(regions),coverage=WardrobePalette.Pack(coverage)};records.Add(record);onPage.Add(record);px+=cw+2;row=Math.Max(row,ch);receipt.frames++;
                    }
                    Flush();var poses=Resources.Load<GarmentPoseLibrary>(definition.poses);poses.frames=records.ToArray();EditorUtility.SetDirty(poses);receipt.garments++;Debug.Log("[HybridWardrobe] Baked "+definition.id+" "+records.Count+" poses");
                }
                EditorUtility.SetDirty(catalogue);AssetDatabase.SaveAssets();receipt.poses=sources.Length;receipt.success=true;
            }catch(Exception e){receipt.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(Evidence+"/Prepared.json",JsonUtility.ToJson(receipt,true));if(Application.isBatchMode)EditorApplication.Exit(receipt.success?0:2);
        }
        static void SetLegacy(CharacterIdentity c,GarmentSlot slot,int value){switch(slot){case GarmentSlot.Upper:case GarmentSlot.Outerwear:c.Upper=value;break;case GarmentSlot.Lower:c.Lower=value;break;case GarmentSlot.Feet:c.Footwear=value;break;case GarmentSlot.Cape:c.Cape=value;break;case GarmentSlot.Scarf:c.Scarf=value;break;case GarmentSlot.Belt:c.Belt=value;break;case GarmentSlot.Hands:c.Gloves=value;break;case GarmentSlot.Shoulders:c.Shoulders=value;break;}}
        static void OpenJacket(Color32[] pixels,AppearanceSource source,int w,int h)
        {
            // The opening follows the registered torso axis; the rear remains solid.
            var up=(source.Neck-source.Waist).normalized;var across=new Vector2(up.y,-up.x);float length=Vector2.Distance(source.Neck,source.Waist);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int i=y*w+x;var p=new Vector2(x+.5f,y+.5f)-source.Waist;float along=Vector2.Dot(p,up),side=Vector2.Dot(p,across);
                bool front=source.Direction<=2||source.Direction>=6;
                if(front&&along<length-5&&Mathf.Abs(side)<(source.Direction==2||source.Direction==6?2:4))pixels[i]=default;
                // Never repaint exposed palms or the approved head/weapon.
                if(Vector2.Distance(new Vector2(x,y),source.LeftHand)<4||Vector2.Distance(new Vector2(x,y),source.RightHand)<4)pixels[i]=default;
            }
        }
    }
}
