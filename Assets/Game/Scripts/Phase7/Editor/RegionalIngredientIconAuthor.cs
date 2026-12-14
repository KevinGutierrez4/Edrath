using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Edrath.Veldrath.Editor
{
    public static class RegionalIngredientIconAuthor
    {
        public static void Build()
        {
            try
            {
                string[] ids={"quest.veldrath_roots_ingredient","quest.veldrath_grove_ingredient","quest.veldrath_pollen_ingredient"};Directory.CreateDirectory("Assets/Game/Resources/InventoryIconsR2");
                for(int i=0;i<3;i++)
                {
                    string path="Assets/Game/Resources/InventoryIconsR2/"+ids[i]+".png";if(File.Exists(path))throw new IOException("Preserve existing icon: "+path);
                    var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);texture.SetPixels(new Color[1024]);
                    Color shadow=new Color32(25,34,32,255),mid=new Color32(94,110,70,255),light=new Color32(174,163,101,255);
                    void Pixel(int x,int y,Color c){if(x>=0&&x<32&&y>=0&&y<32)texture.SetPixel(x,y,c);}
                    void Stroke(int x,int y,Color c){Pixel(x,y,c);Pixel(x+1,y,c);Pixel(x,y+1,c);}
                    for(int y=5;y<27;y++){int x=15+(int)(Mathf.Sin(y*.3f)*2);Stroke(x,y,shadow);Pixel(x+1,y,mid);}
                    if(i==0)for(int branch=0;branch<6;branch++)for(int k=0;k<8;k++){int x=16+(branch%2==0?-1:1)*k,y=9+branch*2-k/2;Stroke(x,y,shadow);Pixel(x,y+1,light);}
                    if(i==1)for(int leaf=0;leaf<4;leaf++)for(int y=-3;y<=3;y++)for(int x=-5;x<=5;x++)if(x*x/25f+y*y/9f<=1){int px=16+(leaf%2==0?-5:5)+x,py=12+leaf*3+y;Pixel(px,py,Mathf.Abs(y)>1?mid:light);}
                    if(i==2)for(int orb=0;orb<7;orb++){int cx=16+Mathf.RoundToInt(Mathf.Cos(orb*2.4f)*6),cy=19+Mathf.RoundToInt(Mathf.Sin(orb*2.4f)*6);for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)if(x*x+y*y<7)Pixel(cx+x,cy+y,y>0?light:mid);}
                    texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=32;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.SaveAndReimport();
                }
                File.WriteAllText("Docs/Phase9/Evidence/FreeImplementation_20261121_01/IngredientIconsRepair.json","{\"created\":3,\"source\":\"original hand-coded pixel shapes, 32px\",\"previousIconsModified\":false}");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
