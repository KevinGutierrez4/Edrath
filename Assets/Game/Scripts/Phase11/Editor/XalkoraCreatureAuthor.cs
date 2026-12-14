using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Edrath.Xalkora.Editor
{
    public static class XalkoraCreatureAuthor
    {
        public static void Prepare()
        {
            foreach(string path in Directory.GetFiles("Assets/Game/Resources/Phase11/Creatures","*.png")){
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);if(importer==null)throw new InvalidOperationException("Missing atlas importer "+path);
                importer.textureType=TextureImporterType.Default;importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;importer.isReadable=false;importer.SaveAndReimport();
                // Read the source for sprite metadata only. Never rewrite image pixels or importer slice data.
                var source=new Texture2D(2,2);if(!ImageConversion.LoadImage(source,File.ReadAllBytes(path)))throw new InvalidDataException(path);var pixels=source.GetPixels32();var metrics=new XalkoraAtlasMetrics{cells=new XalkoraAtlasMetrics.Cell[64]};var heights=new float[8];
                for(int row=0;row<8;row++)for(int column=0;column<8;column++){
                    int x=Mathf.RoundToInt(column*source.width/8f),right=Mathf.RoundToInt((column+1)*source.width/8f),y=Mathf.RoundToInt(source.height-(row+1)*source.height/8f),top=Mathf.RoundToInt(source.height-row*source.height/8f);int low=top,high=y,edges=0;
                    for(int yy=y;yy<top;yy++){int count=0;for(int xx=x;xx<right;xx++)if(pixels[yy*source.width+xx].a>=128){count++;if(xx==x||xx==right-1)edges++;}if(count>=4){low=Math.Min(low,yy);high=Math.Max(high,yy);}}
                    if(high<low)throw new InvalidDataException("Empty creature frame "+path+" "+row+"/"+column);metrics.cells[row*8+column]=new XalkoraAtlasMetrics.Cell{x=x,y=y,w=right-x,h=top-y,foot=(low-y+.5f)/(top-y),edgePixels=edges};if(row==0)heights[column]=high-low+1;
                }
                Array.Sort(heights);metrics.referencePixels=(heights[3]+heights[4])*.5f;File.WriteAllText(Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-metrics.json"),JsonUtility.ToJson(metrics,true));UnityEngine.Object.DestroyImmediate(source);
            }
            AssetDatabase.Refresh();
            const string coreIcon="Assets/Game/Resources/InventoryIconsR2/quest.nucleus_germination.png";var icon=(TextureImporter)AssetImporter.GetAtPath(coreIcon);if(icon==null)throw new InvalidOperationException("Germination inventory icon missing");icon.textureType=TextureImporterType.Sprite;icon.spriteImportMode=SpriteImportMode.Single;icon.spritePixelsPerUnit=64;icon.filterMode=FilterMode.Point;icon.mipmapEnabled=false;icon.alphaIsTransparency=true;icon.textureCompression=TextureImporterCompression.Uncompressed;icon.maxTextureSize=128;icon.SaveAndReimport();
            var shader=Resources.Load<Shader>("Phase11/JungleCreature");if(shader==null||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Creature shader compilation failed");
            foreach(var id in new[]{"Phase11/ReadableDressingLit","Phase11/InteriorSurface","Phase11/JungleSurface"}){var surface=Resources.Load<Shader>(id);if(surface==null||ShaderUtil.ShaderHasError(surface))throw new InvalidOperationException("Regional visibility shader compilation failed: "+id);}
            AssetDatabase.SaveAssets();File.WriteAllText("Docs/Phase11/Verification/Prepared.json","{\"success\":true,\"scope\":\"Ten creature atlases and own sprite shader imported; visual approval pending\"}");EditorApplication.Exit(0);
        }
    }
}
