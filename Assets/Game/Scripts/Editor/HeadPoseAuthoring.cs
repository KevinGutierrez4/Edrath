using System;
using System.IO;
using Edrath.Character;
using UnityEditor;
using UnityEngine;

namespace Edrath.Editor
{
    [Serializable]internal sealed class HeadPosePoint { public int x,y; }
    [Serializable]internal sealed class HeadPoseMetadata
    {
        public bool enabled;public int cosMicros,sinMicros,referenceCut;
        public string reference;public int[] pivot,referencePivot;public float[] referenceHead;
        public HeadPosePoint[] foreground;
    }
    internal static class HeadPoseAuthoring
    {
        internal static AppearanceHeadPose Build(HeadPoseMetadata data,Sprite source)
        {
            if(data==null||!data.enabled)return default;
            if(source==null||data.pivot?.Length!=2||data.referencePivot?.Length!=2||data.referenceHead?.Length!=2)throw new InvalidDataException("Incomplete head pose.");
            var reference=AssetDatabase.LoadAssetAtPath<Sprite>(data.reference);
            bool anatomical=data.reference.StartsWith("Assets/Game/Art/VisualRefinement_v002/HeadAnchors_v002/HeadAnchor_")&&reference!=null&&reference.name.EndsWith("_0");
            if(reference==null||!anatomical&&(!reference.name.StartsWith("Idle_")||!reference.name.EndsWith("_0")))throw new InvalidDataException("Head pose must reference an unposed approved neutral frame or its anatomical cutout.");
            double length=((double)data.cosMicros*data.cosMicros+(double)data.sinMicros*data.sinMicros)/1e12;
            if(Math.Abs(length-1)>0.000003)throw new InvalidDataException("Invalid head rotation coefficients.");
            var foreground=Array.ConvertAll(data.foreground??Array.Empty<HeadPosePoint>(),p=>new Vector2Int(p.x,p.y));
            foreach(var p in foreground)if(p.x<0||p.x>=source.rect.width||p.y<0||p.y>=source.rect.height)throw new InvalidDataException("Head foreground lies outside the source frame.");
            return new AppearanceHeadPose{Enabled=true,CosMicros=data.cosMicros,SinMicros=data.sinMicros,ReferenceCut=data.referenceCut,
                Pivot=new Vector2Int(data.pivot[0],data.pivot[1]),ReferencePivot=new Vector2Int(data.referencePivot[0],data.referencePivot[1]),
                ReferenceHead=new Vector2(data.referenceHead[0],data.referenceHead[1]),Reference=reference,Foreground=foreground};
        }
        internal static void ImportAnatomicalReferences()
        {
            const string folder="Assets/Game/Art/VisualRefinement_v002/HeadAnchors_v002";
            var paths=Directory.GetFiles(folder,"HeadAnchor_*.png");
            if(paths.Length!=8)throw new InvalidDataException("Eight anatomical head references required.");
            foreach(var path in paths){
                string p=path.Replace('\\','/');AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(p);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=64;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.isReadable=true;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(.5f,.125f);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(p);if(sprite==null||sprite.rect.width!=160||sprite.rect.height!=160||sprite.pivot!=new Vector2(80,20))throw new InvalidDataException("Anatomical sprite import did not persist: "+p);
            }
        }
    }
}
