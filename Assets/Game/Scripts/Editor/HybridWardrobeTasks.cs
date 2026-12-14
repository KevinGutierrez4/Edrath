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
    public static class HybridWardrobeTasks
    {
        const string Root="Assets/Game/Resources/Wardrobe", Evidence="ArtDirection/candidates/HybridWardrobe_v001";
        [Serializable] sealed class Receipt {public bool success;public string utc,error;public int garments,poses,frames,atlases;}
        public static void Bake()
        {
            var receipt=new Receipt{utc=DateTime.UtcNow.ToString("O")};Directory.CreateDirectory(Evidence);
            try{
                if(File.Exists("Assets/Game/Resources/WardrobeCatalogue.asset"))throw new InvalidOperationException("Catalogue exists; preserve and back it up before rebaking.");
                Directory.CreateDirectory(Root+"/Poses");Directory.CreateDirectory(Root+"/Atlases");AssetDatabase.Refresh();
                var sources=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Concat(WeaponPresentationLibrary.Load().Sources).GroupBy(s=>s.Sprite.name).Select(g=>g.First()).ToArray();
                var catalogue=ScriptableObject.CreateInstance<WardrobeCatalogue>();catalogue.poseCount=sources.Length;
                var definitions=new List<GarmentDefinition>();
                string[][] names={new[]{"Original","Camisa de viaje","Chaqueta cerrada","Cuero ligero","Túnica de mago","Jubón oscuro"},new[]{"Chaqueta abierta","Abrigo partido"},new[]{"Original","Pantalón holgado","Cuero cosido","Explorador","Faldones oscuros"},new[]{"Original","Botas de viaje","Botas altas","Botas de mago"},new[]{"Corta raída","Larga partida","Manto de mago"},new[]{"Viajero","Explorador","Mago"},new[]{"Viajero","Explorador","Mago"},new[]{"Viajero","Explorador","Mago"},new[]{"Viajero","Explorador","Mago"}};
                foreach(GarmentSlot slot in Enum.GetValues(typeof(GarmentSlot)))for(int n=0;n<names[(int)slot].Length;n++){
                    int variant=(int)slot>3?n+1:slot==GarmentSlot.Outerwear?(n==0?2:4):n;
                    string id=slot==GarmentSlot.Outerwear?"outerwear."+(n+1):WardrobeCatalogue.LegacyId(slot,variant);
                    definitions.Add(new GarmentDefinition{id=id,name=names[(int)slot][n],slot=slot,legacyVariant=variant,poses="Wardrobe/Poses/"+id,occupiedSlots=slot==GarmentSlot.Upper&&variant==4?(1<<(int)GarmentSlot.Upper)|(1<<(int)GarmentSlot.Outerwear):0});
                }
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
                        var regions=new byte[cw*ch];for(int y=0;y<ch;y++)for(int x=0;x<cw;x++){var p=pixels[(y+y0)*w+x+x0];page[(py+y)*2048+px+x]=p;regions[y*cw+x]=WardrobePalette.Region(p);}
                        var record=new GarmentPoseFrame{key=source.Sprite.name,canvas=new Vector2Int(w,h),offset=new Vector2Int(x0,y0),rect=new RectInt(px,py,cw,ch),regions=WardrobePalette.Pack(regions),coverage=""};records.Add(record);onPage.Add(record);px+=cw+2;row=Math.Max(row,ch);receipt.frames++;
                    }
                    Flush();var poses=ScriptableObject.CreateInstance<GarmentPoseLibrary>();poses.garmentId=definition.id;poses.frames=records.ToArray();AssetDatabase.CreateAsset(poses,Root+"/Poses/"+definition.id+".asset");receipt.garments++;Debug.Log("[HybridWardrobe] Baked "+definition.id+" "+records.Count+" poses");
                }
                catalogue.garments=definitions.ToArray();AssetDatabase.CreateAsset(catalogue,"Assets/Game/Resources/WardrobeCatalogue.asset");AssetDatabase.SaveAssets();receipt.poses=sources.Length;receipt.success=true;
            }catch(Exception e){receipt.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(Evidence+"/BakeResult.json",JsonUtility.ToJson(receipt,true));if(Application.isBatchMode)EditorApplication.Exit(receipt.success?0:2);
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
