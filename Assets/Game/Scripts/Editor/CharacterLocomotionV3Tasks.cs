using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Character;
using Edrath.Weapons;
using UnityEditor;
using UnityEngine;

namespace Edrath.Editor
{
    // Explicit authoring entrypoint only: no automatic imports or runtime writer.
    public static class CharacterLocomotionV3Tasks
    {
        private const string Root="ArtDirection/candidates/CharacterLocomotion_v003";
        private const string Backup=".phase-backups/CharacterLocomotionBefore_20261202_01/";
        [Serializable] public sealed class Row
        {
            public string name,path,target,sha256; public int direction,frame,cut;
            public float[] head,neck,waist,shoulderLeft,shoulderRight,torso,left,right;
            public HeadRow headPose;
        }
        [Serializable]public sealed class Point{public int x,y;}
        [Serializable]public sealed class HeadRow{public bool enabled;public int cosMicros,sinMicros,referenceCut;public string reference;public int[] pivot,referencePivot;public float[] referenceHead;public Point[] foreground;}
        [Serializable] public sealed class Registration { public Row[] entries; }
        [Serializable] private sealed class Receipt { public bool success;public string utc,error;public int frames,appearanceRows,gripRows; }
        private static Vector2 V(float[] a)=>new Vector2(a[0],a[1]);
        private static string Hash(string p){using var s=SHA256.Create();return BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(p))).Replace("-","").ToLowerInvariant();}
        public static void Import()=>Apply(false,false);
        public static void Rebind()=>Apply(true,false);
        public static void Correct()=>Apply(false,true);
        private static void Apply(bool rebind,bool correction)
        {
            var receipt=new Receipt{utc=DateTime.UtcNow.ToString("O")};
            try
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stopped Editor required.");
                var data=JsonUtility.FromJson<Registration>(File.ReadAllText(Root+"/Registration.json"));
                if(data.entries.Length!=128||data.entries.Select(e=>e.name).Distinct().Count()!=128)throw new InvalidDataException("Exactly 128 walk/run frames required.");
                var appearance=AssetDatabase.LoadAssetAtPath<ModularAppearanceLibrary>("Assets/Game/Resources/ModularAppearanceLibrary.asset");
                var grips=AssetDatabase.LoadAssetAtPath<WeaponGripLibrary>("Assets/Game/Resources/WeaponGripLibrary.asset");
                foreach(var e in data.entries)
                {
                    if(!e.target.StartsWith("Assets/Game/Art/Phase2PixelMotion/MotionFrames/")||!(e.name.StartsWith("Walk_")||e.name.StartsWith("Run_"))||Path.GetFileNameWithoutExtension(e.target)!=e.name)throw new InvalidDataException("Out of scope frame.");
                    if(Hash(e.path)!=e.sha256||!File.Exists(Backup+e.target))throw new InvalidDataException("Candidate or backup missing: "+e.name);
                    string expected=rebind?e.sha256:Hash((correction?".phase-backups/CharacterLocomotionFirstImport_20261203_01/":Backup)+e.target);
                    if(Hash(e.target)!=expected)throw new InvalidOperationException("Live source changed after backup/import: "+e.name);
                    if(appearance.Sources.Count(s=>s.Sprite.name==e.name)!=1||grips.Frames.Count(s=>s.Sprite.name==e.name)!=1)throw new InvalidDataException("Ambiguous registration: "+e.name);
                }
                foreach(var e in data.entries)
                {
                    if(!rebind){File.Copy(e.path,e.target,true);AssetDatabase.ImportAsset(e.target,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);}
                    var importer=(TextureImporter)AssetImporter.GetAtPath(e.target);
                    // Preserve native Single sprite IDs, pivots and GUIDs used by all existing clips.
                    if(importer.spriteImportMode!=SpriteImportMode.Single||importer.spritePixelsPerUnit!=64||importer.filterMode!=FilterMode.Point||importer.mipmapEnabled||importer.textureCompression!=TextureImporterCompression.Uncompressed)throw new InvalidDataException("Unexpected original importer: "+e.name);
                    var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(e.target);
                    if(sprite.rect.size!=new Vector2(160,160)||sprite.pivot!=new Vector2(80,20))throw new InvalidDataException("Canvas/pivot mismatch: "+e.name);
                    var a=appearance.Sources.Single(s=>s.Sprite.name==e.name);
                    a.Head=V(e.head);a.Cut=e.cut;a.Neck=V(e.neck);a.Waist=V(e.waist);a.ShoulderLeft=V(e.shoulderLeft);a.ShoulderRight=V(e.shoulderRight);
                    a.Torso=new Rect(e.torso[0],e.torso[1],e.torso[2],e.torso[3]);a.LeftHand=V(e.left);a.RightHand=V(e.right);a.HeadPose=HeadPoseAuthoring.Build(JsonUtility.FromJson<HeadPoseMetadata>(JsonUtility.ToJson(e.headPose)),a.Sprite);a.EmbeddedWeapon=false;
                    var h=grips.Frames.Single(s=>s.Sprite.name==e.name);h.Left=V(e.left);h.Right=V(e.right);h.Embedded=false;
                }
                appearance.InvalidateLookup();EditorUtility.SetDirty(appearance);EditorUtility.SetDirty(grips);AssetDatabase.SaveAssetIfDirty(appearance);AssetDatabase.SaveAssetIfDirty(grips);
                receipt.success=true;receipt.frames=128;receipt.appearanceRows=128;receipt.gripRows=128;
            }
            catch(Exception ex)
            {
                receipt.error=ex.ToString();Debug.LogException(ex);
                // The verified exact originals remain available; no deletion on failure.
            }
            File.WriteAllText(Root+"/ImportResult.json",JsonUtility.ToJson(receipt,true));
            if(Application.isBatchMode)EditorApplication.Exit(receipt.success?0:2);
        }
    }
}
