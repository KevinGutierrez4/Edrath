using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.Character;
using Edrath.Weapons;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    // Fixed local candidate import. It does not save a scene, alter the base graph or enable art.
    [InitializeOnLoad] public static class AnimationRedesignTasks
    {
        private const string Inbox = "Temp/EdrathAnimationRedesignRequest.json";
        private const string Evidence = "Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign/Evidence";
        private const string LibraryPath = "Assets/Game/Resources/WeaponPresentationLibrary.asset";
        [Serializable] private sealed class Request { public string command, runId; }
        [Serializable] private sealed class Box { public float x,y,w,h; }
        [Serializable] private sealed class Row
        {
            public string name,path,sha256,gait; public int direction,frame,cut; public float[] head,neck,waist,left,right,shoulderLeft,shoulderRight;
            public Box torso; public HeadPoseMetadata headPose;
        }
        [Serializable] private sealed class Document { public Row[] frames; }
        [Serializable] private sealed class Result { public string utc,runId,command,message; public bool success,activated; public int sprites,clips,baseClipReferences; }
        static AnimationRedesignTasks() { if (!AssetDatabase.IsAssetImportWorkerProcess()) EditorApplication.update += Poll; }
        private static string Hash(string file) { using (var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(file))).Replace("-", "").ToLowerInvariant(); }
        private static Vector2 V(float[] v) => new Vector2(v[0],v[1]);
        private static void Poll()
        {
            if (!File.Exists(Inbox)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!string.IsNullOrEmpty(SessionState.GetString("Edrath.Billboard.Run",""))) return;
            var request=JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));
            if (request==null||string.IsNullOrEmpty(request.runId)||request.runId.IndexOfAny(Path.GetInvalidFileNameChars())>=0) return;
            Directory.CreateDirectory(Evidence); string resultPath=Evidence+"/"+request.runId+".json";
            if (File.Exists(resultPath)) throw new IOException("Fresh candidate import run id required.");
            File.Move(Inbox,"Temp/EdrathAnimationRedesignRequest_"+request.runId+".json");
            var result=new Result{utc=DateTime.UtcNow.ToString("O"),runId=request.runId,command=request.command};
            try
            {
                int version=request.command=="import-registered-axe-candidate"?4:request.command=="import-registered-axe05-candidate"?5:0;
                if (version==0||EditorUtility.scriptCompilationFailed||SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Explicit candidate import, compiled stopped Editor and clean scene required.");
                ImportCandidate(result,Evidence+"/"+request.runId+".progress.txt",version);
                result.success=true;result.message="192 registered compositions and24 gait clips imported; original168-state controller reused by override. Candidate remains disabled. Scene/prefab, camera, combat and all704 previous sources untouched.";
            }
            catch(Exception e) { result.message=e.ToString(); Debug.LogException(e); }
            File.WriteAllText(resultPath,JsonUtility.ToJson(result,true));
        }
        private static void ImportCandidate(Result result,string progress,int version)
        {
            string suffix=version.ToString("00"),Candidate="Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign/RegisteredArmedMotion"+suffix,Folder="Assets/Game/Art/AnimationRedesign_v001/RegisteredAxeCarry"+suffix;
            var rows=JsonUtility.FromJson<Document>(File.ReadAllText(Candidate+"/frames.json")).frames;
            if(rows.Length!=192||rows.Select(r=>r.name).Distinct().Count()!=192)throw new InvalidDataException("192 unique source names required.");
            foreach(var r in rows) if(!r.path.StartsWith(Candidate+"/Frames/",StringComparison.Ordinal)||Hash(r.path)!=r.sha256)throw new InvalidDataException("Candidate source drift: "+r.name);
            var previous=AssetDatabase.LoadAssetAtPath<WeaponPresentationLibrary>(LibraryPath);
            if(previous!=null)
            {
                const string backup=".phase-backups/AnimationRedesignAxeCarry04BeforeAmend_20261109_01/Assets/Game/Resources/WeaponPresentationLibrary.asset";
                if(version!=5||!File.Exists(backup)||Hash(LibraryPath)!=Hash(backup)||previous.Bundles.Length!=1||previous.Bundles[0].EnabledForPrototype||AssetDatabase.GetAssetPath(previous.Bundles[0].Controller)!="Assets/Game/Art/AnimationRedesign_v001/RegisteredAxeCarry04/AxeCarry04.overrideController")throw new InvalidOperationException("Only the backed-up disabled candidate04 may be amended to05.");
                const string archive="Assets/Game/Art/AnimationRedesign_v001/RegisteredAxeCarry04/Library04.asset";
                if(File.Exists(archive)||!AssetDatabase.CopyAsset(LibraryPath,archive))throw new InvalidOperationException("Preserve one exact recoverable candidate04 library before amendment.");
            }
            Directory.CreateDirectory(Folder+"/Frames");Directory.CreateDirectory(Folder+"/Clips");
            foreach(var r in rows)
            {
                string target=Folder+"/Frames/"+r.name+".png";
                if(File.Exists(target)){if(Hash(target)!=r.sha256)throw new InvalidDataException("Existing candidate differs: "+target);}else File.Copy(r.path,target);
            }
            File.Copy(Candidate+"/frames.json",Folder+"/Registration.json",false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var sources=new List<AppearanceSource>();var hands=new List<HandSpriteFrame>();
            foreach(var r in rows)
            {
                string target=Folder+"/Frames/"+r.name+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(target);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=64;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(.5f,20f/192);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.isReadable=true;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(target);if(sprite==null||sprite.rect.width!=256||sprite.rect.height!=192||Vector2.Distance(sprite.pivot,new Vector2(128,20))>.001f)throw new InvalidDataException("Sprite import differs: "+target);
                sources.Add(new AppearanceSource{Sprite=sprite,Direction=r.direction,Cut=r.cut,Head=V(r.head),Neck=V(r.neck),Waist=V(r.waist),LeftHand=V(r.left),RightHand=V(r.right),ShoulderLeft=V(r.shoulderLeft),ShoulderRight=V(r.shoulderRight),Torso=new Rect(r.torso.x,r.torso.y,r.torso.w,r.torso.h),EmbeddedWeapon=true,HeadPose=HeadPoseAuthoring.Build(r.headPose,sprite)});
                hands.Add(new HandSpriteFrame{Sprite=sprite,Left=V(r.left),Right=V(r.right),Embedded=true});
                result.sprites++;if(result.sprites%16==0)File.WriteAllText(progress,"Imported "+result.sprites+"/192 sprites; candidate remains inactive.");
            }
            var original=Resources.Load<WeaponVisualSet>("WeaponVisualSet").Controller;
            var controller=new AnimatorOverrideController(original){name="AxeRegisteredCarry"+suffix};
            var pairs=new List<KeyValuePair<AnimationClip,AnimationClip>>();controller.GetOverrides(pairs);result.baseClipReferences=pairs.Count;
            for(int i=0;i<pairs.Count;i++)
            {
                var old=pairs[i].Key;var group=rows.Where(r=>r.gait+"_"+Edrath.ArtTests.PixelMotionSet.Views[r.direction]==old.name).OrderBy(r=>r.frame).ToArray();if(group.Length==0)continue;
                if(group.Length!=8)throw new InvalidDataException("Eight actual gait frames required: "+old.name);
                string path=Folder+"/Clips/"+group[0].gait+"_Axe_"+Edrath.ArtTests.PixelMotionSet.Views[group[0].direction]+".anim";
                if(File.Exists(path))throw new InvalidOperationException("Do not overwrite a candidate clip: "+path);
                var clip=new AnimationClip{name=Path.GetFileNameWithoutExtension(path),frameRate=old.frameRate};
                var keys=group.Select((r,n)=>new ObjectReferenceKeyframe{time=n*old.length/8f,value=sources.Single(s=>s.Sprite.name==r.name).Sprite}).ToArray();
                AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
                var cs=AnimationUtility.GetAnimationClipSettings(old);AnimationUtility.SetAnimationClipSettings(clip,cs);AssetDatabase.CreateAsset(clip,path);
                if(Mathf.Abs(clip.length-old.length)>.0001f||AnimationUtility.GetAnimationEvents(clip).Length!=0)throw new InvalidDataException("Candidate timing/event contract changed: "+clip.name);
                pairs[i]=new KeyValuePair<AnimationClip,AnimationClip>(old,clip);result.clips++;
            }
            if(result.clips!=24||pairs.Count!=168)throw new InvalidDataException("Expected24 overrides on168 original clip bindings.");
            controller.ApplyOverrides(pairs);AssetDatabase.CreateAsset(controller,Folder+"/AxeCarry"+suffix+".overrideController");
            var library=previous!=null?previous:ScriptableObject.CreateInstance<WeaponPresentationLibrary>();library.Sources=sources.ToArray();library.HandFrames=hands.ToArray();
            library.Bundles=new[]{new WeaponPresentationBundle{Kind=WeaponKind.Axe,Controller=controller,EnabledForPrototype=false}};
            library.InvalidateLookup();if(previous==null)AssetDatabase.CreateAsset(library,LibraryPath);EditorUtility.SetDirty(library);AssetDatabase.SaveAssetIfDirty(library);result.activated=false;
            File.WriteAllText(progress,"192 sprites,24 replacement gait clips,168 base bindings. Import complete; bundle disabled. No scene save.");
        }
    }
}
