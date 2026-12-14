using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static class VeldrathVegetationBuilder
    {
        public const string Art="Assets/Game/Art/Phase7Vegetation_v001";
        const string Sources="ArtDirection/candidates/Phase7Vegetation_v001";
        [Serializable]sealed class Catalog{public Item[] items;}
        [Serializable]sealed class Item{public string name,prompt;public float height;public bool ground;}
        [Serializable]sealed class Import{public string id;public int sourceWidth,sourceHeight,width,height,opaque,transparent;public float ppu;public bool ground;}
        [Serializable]sealed class Imports{public string utc;public Import[] items;}
        static readonly string[] Hex={"11151D","1E242B","303940","4B555B","66716F","8A958A","B1BBA4","D9DFC4","172A25","284235","3F5B42","64805A","2A2324","45352D","674B38","916C49","273743","3C5362","607A85","93AAAC","2C203C","523252","8A5279","C78DAB"};
        public static VeldrathVegetationLibrary ImportAll()
        {
            string libraryPath="Assets/Game/Resources/VeldrathVegetationLibrary.asset";
            if(File.Exists(libraryPath))throw new IOException("Library exists; preserve and inspect instead of replacing");
            var catalog=JsonUtility.FromJson<Catalog>("{\"items\":"+File.ReadAllText(Sources+"/Catalog.json")+"}");
            if(catalog.items.Length!=25)throw new InvalidDataException("Expected 21 families and four variants");
            foreach(var item in catalog.items)if(!File.Exists(SourcePath(item.name)))throw new FileNotFoundException(item.name+" source missing");
            Directory.CreateDirectory(Art);Directory.CreateDirectory(Art+"/Prefabs");AssetDatabase.Refresh();
            var shader=Shader.Find("Edrath/VeldrathFoliageCutout");if(shader==null)throw new InvalidOperationException("Foliage shader absent");
            var palette=Hex.Select(h=>{ColorUtility.TryParseHtmlString("#"+h,out var c);return (Color32)c;}).ToArray();
            var library=ScriptableObject.CreateInstance<VeldrathVegetationLibrary>();var entries=new List<VeldrathVegetationLibrary.Entry>();var reports=new List<Import>();
            foreach(var item in catalog.items)
            {
                string path=Art+"/"+item.name+".png";if(File.Exists(path))throw new IOException("Keep existing "+path);
                var raw=new Texture2D(2,2,TextureFormat.RGBA32,false);raw.LoadImage(File.ReadAllBytes(SourcePath(item.name)));var src=raw.GetPixels32();
                int x0=raw.width,y0=raw.height,x1=-1,y1=-1;
                for(int y=0;y<raw.height;y++)for(int x=0;x<raw.width;x++)if(src[y*raw.width+x].a>=128){x0=Mathf.Min(x0,x);x1=Mathf.Max(x1,x);y0=Mathf.Min(y0,y);y1=Mathf.Max(y1,y);}
                if(x1<x0||y1<y0||!src.Any(p=>p.a==0))throw new InvalidDataException("Source has no true cutout: "+item.name);
                int opaqueHeight=Mathf.Max(12,Mathf.RoundToInt(item.height*64)),opaqueWidth=Mathf.Max(8,Mathf.RoundToInt((x1-x0+1)/(float)(y1-y0+1)*opaqueHeight));
                int w=opaqueWidth+4,h=opaqueHeight+4;var pixels=new Color32[w*h];int solid=0;
                for(int y=0;y<opaqueHeight;y++)for(int x=0;x<opaqueWidth;x++)
                {
                    int sx=Mathf.Clamp(x0+Mathf.FloorToInt((x+.5f)/opaqueWidth*(x1-x0+1)),x0,x1),sy=Mathf.Clamp(y0+Mathf.FloorToInt((y+.5f)/opaqueHeight*(y1-y0+1)),y0,y1);var c=src[sy*raw.width+sx];if(c.a<128)continue;
                    int best=0,score=int.MaxValue;for(int p=0;p<palette.Length;p++){int dr=c.r-palette[p].r,dg=c.g-palette[p].g,db=c.b-palette[p].b;int error=dr*dr+dg*dg+db*db;if(error<score){score=error;best=p;}}
                    pixels[(y+2)*w+x+2]=palette[best];solid++;
                }
                var image=new Texture2D(w,h,TextureFormat.RGBA32,false);image.SetPixels32(pixels);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());Object.DestroyImmediate(image);
                reports.Add(new Import{id=item.name,sourceWidth=raw.width,sourceHeight=raw.height,width=w,height=h,opaque=solid,transparent=w*h-solid,ppu=64,ground=item.ground});Object.DestroyImmediate(raw);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=64;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=1024;importer.isReadable=true;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=item.ground?new Vector2(.5f,.5f):new Vector2(.5f,2f/h);settings.spriteMeshType=SpriteMeshType.Tight;importer.SetTextureSettings(settings);importer.SaveAndReimport();
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite==null)throw new InvalidDataException("Sprite import "+item.name);
                bool tree=item.name.Contains("Tree");var material=new Material(shader){name=item.name+"Cutout",enableInstancing=true};material.SetFloat("_Cutoff",.5f);material.SetFloat("_WindStrength",item.ground||item.name=="FallenLog"?0:tree?.012f:.025f);material.SetFloat("_WindHeight",item.height);material.SetFloat("_WindRate",tree?.42f:item.name.Contains("Grass")?1.15f:.7f);AssetDatabase.CreateAsset(material,Art+"/"+item.name+".mat");
                var root=new GameObject(item.name);try{
                    var visual=new GameObject("Visual");visual.transform.SetParent(root.transform,false);if(item.ground)visual.transform.localRotation=Quaternion.Euler(90,0,0);
                    var renderer=visual.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sharedMaterial=material;renderer.shadowCastingMode=tree||item.name=="FallenLog"?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;renderer.receiveShadows=true;
                    var view=root.AddComponent<VeldrathPlantView>();view.Surface=renderer;view.GroundAligned=item.ground;view.CullDistance=tree?105:item.height>1?65:item.ground?40:38;
                    if(tree){var body=root.AddComponent<CapsuleCollider>();body.radius=.42f;body.height=2.8f;body.center=Vector3.up*1.4f;}
                    if(item.name=="FallenLog"){var body=root.AddComponent<BoxCollider>();body.size=new Vector3(Mathf.Max(.4f,sprite.bounds.size.x*.7f),.6f,.65f);body.center=Vector3.up*.3f;}
                    var prefab=PrefabUtility.SaveAsPrefabAsset(root,Art+"/Prefabs/"+item.name+".prefab");entries.Add(new VeldrathVegetationLibrary.Entry{Id=item.name,Sprite=sprite,Prefab=prefab,Ground=item.ground,Height=item.height});
                }finally{Object.DestroyImmediate(root);}
            }
            library.Entries=entries.ToArray();AssetDatabase.CreateAsset(library,libraryPath);AssetDatabase.SaveAssets();File.WriteAllText("Docs/Phase7/Evidence/20261116-01/VegetationImport.json",JsonUtility.ToJson(new Imports{utc=DateTime.UtcNow.ToString("O"),items=reports.ToArray()},true));return library;
        }
        static string SourcePath(string name)=>Sources+"/"+name+(name=="Vines"?".source-v002.png":".source.png");
    }
}
