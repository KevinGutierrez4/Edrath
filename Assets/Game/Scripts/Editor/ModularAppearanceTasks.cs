using System;
using System.IO;
using Edrath.Character;
using UnityEditor;
using UnityEngine;
namespace Edrath.Editor
{
    public static partial class PhaseThreeWeaponsTasks
    {
        [Serializable]private sealed class PartBox {public float x,y,w,h;}
        [Serializable]private sealed class PartMeta {public string kind,path;public int variant,direction;public PartBox bounds;}
        [Serializable]private sealed class SourceMeta {public string path;public int direction,cut;public float[] head,left,right,neck,waist,shoulderLeft,shoulderRight;public PartBox torso;public bool embedded;public HeadPoseMetadata headPose;}
        [Serializable]private sealed class ModularMeta {public PartMeta[] pieces;public SourceMeta[] sources;}
        private static void SetupModularAppearance()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var data=JsonUtility.FromJson<ModularMeta>(File.ReadAllText("Assets/Game/Art/ModularAppearance_v001/parts.json"));
            if(data.pieces.Length!=288||data.sources.Length!=704)throw new InvalidDataException("Incomplete modular art registration.");
            AssetDatabase.StartAssetEditing();
            try{foreach(var p in data.pieces){
                var importer=(TextureImporter)AssetImporter.GetAtPath(p.path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=64;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(.5f,0);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.isReadable=true;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
            }}finally{AssetDatabase.StopAssetEditing();}
            const string file="Assets/Game/Resources/ModularAppearanceLibrary.asset";
            var library=AssetDatabase.LoadAssetAtPath<ModularAppearanceLibrary>(file);if(library==null){library=ScriptableObject.CreateInstance<ModularAppearanceLibrary>();AssetDatabase.CreateAsset(library,file);}
            library.Sources=Array.ConvertAll(data.sources,s=>{var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(s.path);return new AppearanceSource{Sprite=sprite,Direction=s.direction,Head=new Vector2(s.head[0],s.head[1]),Cut=s.cut,LeftHand=new Vector2(s.left[0],s.left[1]),RightHand=new Vector2(s.right[0],s.right[1]),EmbeddedWeapon=s.embedded,Neck=new Vector2(s.neck[0],s.neck[1]),Waist=new Vector2(s.waist[0],s.waist[1]),ShoulderLeft=new Vector2(s.shoulderLeft[0],s.shoulderLeft[1]),ShoulderRight=new Vector2(s.shoulderRight[0],s.shoulderRight[1]),Torso=new Rect(s.torso.x,s.torso.y,s.torso.w,s.torso.h),HeadPose=HeadPoseAuthoring.Build(s.headPose,sprite)};});
            library.Pieces=Array.ConvertAll(data.pieces,p=>new AppearancePiece{Kind=p.kind,Variant=p.variant,Direction=p.direction,Sprite=AssetDatabase.LoadAssetAtPath<Sprite>(p.path),Bounds=new Rect(p.bounds.x,p.bounds.y,p.bounds.w,p.bounds.h)});
            foreach(var s in library.Sources)if(s.Sprite==null)throw new InvalidDataException("Source sprite missing");foreach(var p in library.Pieces)if(p.Sprite==null)throw new InvalidDataException("Part sprite missing");
            library.InvalidateLookup();EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
        }
    }
}
