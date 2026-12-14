using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Edrath.Xalkora.Editor
{
    public static class XalkoraCutAuthor
    {
        [Serializable]sealed class Audit {public bool success;public int frames,edgeFrames,rawEdgeFrames,fallbackFrames;public List<Entry> entries=new List<Entry>();}
        [Serializable]sealed class Entry {public string id;public int edgeFrames;public float referencePixels;}
        const string Base=".phase-evidence/XalkoraOriginalAttacks_20261208";
        public static void Prepare()
        {
            var audit=new Audit();XalkoraAtlasMetrics priest=null,safe=null;foreach(string id in new[]{"Priest","Priest-safe","Mimic","Chimera","Herald","Devorarramas","Matriarch","Oracle","Mother02"})
            {
                string prefix="Assets/Game/Resources/Phase11/CreatureCuts/"+id+"-isolated",file=prefix+".png";if(!File.Exists(file))throw new InvalidDataException("Missing selected cut repair "+id);
                var importer=(TextureImporter)AssetImporter.GetAtPath(file);importer.textureType=TextureImporterType.Default;importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;importer.isReadable=false;importer.SaveAndReimport();
                var source=new Texture2D(2,2);if(!ImageConversion.LoadImage(source,File.ReadAllBytes(file)))throw new InvalidDataException(file);var pixels=source.GetPixels32();int w=source.width,h=source.height;
                var metrics=new XalkoraAtlasMetrics{cells=new XalkoraAtlasMetrics.Cell[64]};var support=new XalkoraCreatureMotion.SupportData{frames=new XalkoraCreatureMotion.SupportFrame[64]};var entry=new Entry{id=id};var heights=new float[8];
                // Move a slicing boundary ONLY onto a completely transparent separator.
                // No shrinking to hide an opaque cutoff; unresolved edges fail preparation.
                int Separator(int expected,bool horizontal,int from,int to)
                {
                    int size=horizontal?h:w,reach=size/8/4,best=expected,dist=int.MaxValue;if(expected<=0||expected>=size)return expected;
                    for(int b=Math.Max(1,expected-reach);b<Math.Min(size-1,expected+reach);b++){bool clear=true;for(int a=from;a<to;a++)if(pixels[horizontal?b*w+a:a*w+b].a>=128||pixels[horizontal?(b-1)*w+a:a*w+b-1].a>=128){clear=false;break;}int d=Math.Abs(b-expected);if(clear&&d<dist){best=b;dist=d;}}return best;
                }
                for(int row=0;row<8;row++)for(int col=0;col<8;col++)
                {
                    int f=row*8+col,x=Mathf.RoundToInt(col*w/8f),right=Mathf.RoundToInt((col+1)*w/8f),y=Mathf.RoundToInt(h-(row+1)*h/8f),top=Mathf.RoundToInt(h-row*h/8f);
                    y=Separator(y,true,x,right);top=Separator(top,true,x,right);x=Separator(x,false,y,top);right=Separator(right,false,y,top);
                    int low=top,high=y,edges=0;for(int yy=y;yy<top;yy++){int count=0;for(int xx=x;xx<right;xx++)if(pixels[yy*w+xx].a>=128){count++;if(xx==x||xx==right-1||yy==y||yy==top-1)edges++;}if(count>=4){low=Math.Min(low,yy);high=Math.Max(high,yy);}}
                    if(high<low)throw new InvalidDataException("Empty isolated silhouette "+id+"/"+f);if(edges>0){entry.edgeFrames++;audit.edgeFrames++;}
                    var c=new XalkoraAtlasMetrics.Cell{x=x,y=y,w=right-x,h=top-y,foot=(low-y+.5f)/(top-y),edgePixels=edges};metrics.cells[f]=c;if(row==0)heights[col]=high-low+1;
                    var points=new List<float>();for(int yy=0;yy<c.h;yy++){int left=c.w,last=-1;for(int xx=0;xx<c.w;xx++)if(pixels[(c.y+yy)*w+c.x+xx].a>=128){left=Math.Min(left,xx);last=xx;}if(last<left)continue;points.Add((left+.5f)/c.w*40);points.Add((yy+.5f)/c.h*40);points.Add((last+.5f)/c.w*40);points.Add((yy+.5f)/c.h*40);}support.frames[f]=new XalkoraCreatureMotion.SupportFrame{points=points.ToArray()};audit.frames++;
                }
                Array.Sort(heights);metrics.referencePixels=(heights[3]+heights[4])*.5f;entry.referencePixels=metrics.referencePixels;audit.entries.Add(entry);
                File.WriteAllText(prefix+"-metrics.json",JsonUtility.ToJson(metrics,true));File.WriteAllText("Assets/Game/Resources/Phase11/CreatureSupport/"+id+"-isolated.json",JsonUtility.ToJson(support));UnityEngine.Object.DestroyImmediate(source);
                if(id=="Priest")priest=metrics;if(id=="Priest-safe")safe=metrics;
            }
            foreach(string id in new[]{"Phase11/HyphaeAbility","Phase11/JungleCreature"}){var shader=Resources.Load<Shader>(id);if(shader==null||ShaderUtil.ShaderHasError(shader))throw new InvalidDataException("Shader failed "+id);}
            audit.rawEdgeFrames=audit.edgeFrames;for(int f=0;f<64;f++)if(priest.cells[f].edgePixels>0&&safe.cells[f].edgePixels==0){audit.fallbackFrames++;audit.edgeFrames--;}
            audit.success=audit.edgeFrames==0;AssetDatabase.Refresh();AssetDatabase.SaveAssets();File.WriteAllText(Base+"/CutPreparation.json",JsonUtility.ToJson(audit,true));File.WriteAllText("Docs/Phase11/Verification/Prepared.json",JsonUtility.ToJson(audit,true));EditorApplication.Exit(audit.success?0:2);
        }
    }
}
