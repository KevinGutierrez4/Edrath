using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.Player;
using Edrath.Weapons;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace Edrath.Editor
{
    // Mission-specific audits and narrowly guarded repairs through the open Editor. No arbitrary eval.
    [InitializeOnLoad]
    public static class VisualAuditTasks
    {
        private const string Inbox="Temp/EdrathVisualAuditRequest.json", Root="Docs/VisualAuditAndCamera/Evidence";
        private static double nextPoll, captureDeadline;
        private static Request captureRequest;
        private static string capturePath;
        [Serializable] private sealed class Request { public string command,runId; }
        [Serializable] private sealed class Result { public string utc,command,runId,unityVersion,scene,message; public int processId; public bool success,playing,compiling; }
        [Serializable] private sealed class TextureRow { public string path,guid,mode,filter,wrap,compression; public int width,height; public float ppu; public bool readable,mipmaps; }
        [Serializable] private sealed class ClipRow { public string path,name; public float fps,length; public bool loop; public int bindings,keys; public string[] spriteNames; }
        [Serializable] private sealed class ControllerRow { public string path,name; public int layers,states; public string[] parameters; }
        [Serializable] private sealed class SceneRow { public string path; public int objects,actors,cameras,audioListeners,missingScripts; public bool dirtyBefore,dirtyAfter; }
        [Serializable] private sealed class MaterialRow { public string path,shader; public bool supported; public float alphaClip,cutoff; }
        [Serializable] private sealed class ProjectReport
        {
            public string utc,unityVersion,activeScene; public int assets;
            public string[] issues,buildScenes; public TextureRow[] textures; public ClipRow[] clips;
            public ControllerRow[] controllers; public SceneRow[] scenes; public MaterialRow[] materials;
        }
        [Serializable] private sealed class CameraRow
        {
            public string name,target; public bool enabled,orthographic; public int width,height,cullingMask;
            public Vector3 position,euler; public float fieldOfView,nearClip;
        }
        [Serializable] private sealed class LiveReport
        {
            public string utc,scene,identity,sprite,gait,action,weapon,settings;
            public int actors,controllers,brains,heldWeapons,direction,frame,cachedHandSources;
            public Vector3 actorPosition,actorForward; public bool inputSuspended,heldVisible,embedded;
            public CameraRow[] cameras;
        }
        [Serializable] private sealed class VolumeRow { public string name,type,json; public long localId; }
        [Serializable] private sealed class RenderDetail { public string utc,profile,renderer; public int missingScriptSubassets,validComponents; public string[] obsoleteMissingReferences,profileReferences; public VolumeRow[] components; }
        static VisualAuditTasks(){if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.update+=Poll;}
        private static void Poll()
        {
            if(captureRequest!=null){
                if(File.Exists(capturePath)){Write(captureRequest,true,capturePath);captureRequest=null;}
                else if(EditorApplication.timeSinceStartup>captureDeadline){Write(captureRequest,false,"Screenshot was not produced; not counted as evidence.");captureRequest=null;}
                return;
            }
            if(EditorApplication.timeSinceStartup<nextPoll||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Inbox)||!string.IsNullOrEmpty(SessionState.GetString("Edrath.Billboard.Run","")))return;
            nextPoll=EditorApplication.timeSinceStartup+.5;
            var r=JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));
            if(r==null||string.IsNullOrEmpty(r.runId)||r.runId.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return;
            string folder=Root+"/"+r.runId;if(Directory.Exists(folder))throw new IOException("Fresh audit id required.");
            File.Move(Inbox,"Temp/EdrathVisualAuditRequest_"+r.runId+".json");Directory.CreateDirectory(folder);
            try{
                switch(r.command){
                    case "project":if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop PlayMode before asset audit.");AuditProject(folder);break;
                    case "render-detail":if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop PlayMode before render audit.");RenderAudit(folder);break;
                    case "repair-render-residue":RepairRenderResidue(folder);break;
                    case "configure-free-orbit":FreeOrbitSetup.Configure(folder);Write(r,true,"Separate orbit profile assigned to the existing binding; exact scene preservation checked.");return;
                    case "sync-action-heads":SyncActionHeads(folder);break;
                    case "sync-running-heads":SyncRunningHeads(folder);Write(r,true,"Only64 running source head poses synchronized; all other source rows, pieces and hand sockets preserved.");return;
                    case "lighting-detail":if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop PlayMode before lighting audit.");VisualLightingAudit.Write(folder);break;
                    case "apply-readable-ambient":VisualLightingAudit.ApplyReadableAmbient(folder);break;
                    case "calibrate-bow-profile-palms":CalibrateBowProfilePalms(folder);Write(r,true,"Two Bow side-view palm bindings saved through Editor APIs; unrelated calibration preserved. See library-before/after.json.");return;
                    case "sync-embedded-body-regions":SyncEmbeddedBodyRegions(folder);Write(r,true,"256 embedded-pose body regions synchronized through Editor APIs. Source sprites, head/hand registration and other 448 sources preserved.");return;
                    case "sync-action-palms":SyncActionPalms(folder);Write(r,true,"48 action palm pairs synchronized in both existing libraries; 656 other frames and all bindings/pixels preserved.");return;
                    case "sync-profile-grounding":SyncProfileGrounding(folder);Write(r,true,"16 lateral walking registrations synchronized in both libraries; reversing only their body/hand vectors restores complete serialized libraries exactly.");return;
                    case "live":if(!EditorApplication.isPlaying)throw new InvalidOperationException("Live audit requires PlayMode.");AuditLive(folder);break;
                    case "capture":
                        if(!EditorApplication.isPlaying)throw new InvalidOperationException("Live capture requires PlayMode.");
                        if(ShaderUtil.anythingCompiling)throw new InvalidOperationException("Shader variants are still compiling; wait before capturing.");
                        AuditLive(folder);EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
                        capturePath=Path.GetFullPath(folder+"/game-view.png");captureRequest=r;captureDeadline=EditorApplication.timeSinceStartup+20;
                        ScreenCapture.CaptureScreenshot(capturePath);return;
                    default:throw new InvalidOperationException("Unknown visual audit command.");
                }
                Write(r,true,r.command=="repair-render-residue"?"Invalid render residues repaired through Editor APIs; preservation checks recorded in repair.json.":r.command=="sync-action-heads"?"Action head anchors synchronized through Editor API; counts and data in library-before/after.json. Unrelated sources and pieces preserved.":r.command=="apply-readable-ambient"?"Measured prototype ambient applied through Editor API; exact scene diff is restricted to ambient color. See ambient-change.json.":"Read-only audit completed; no assets or scenes saved.");
            }catch(Exception e){Write(r,false,e.ToString());Debug.LogException(e);}
        }
        [Serializable]private sealed class GroundSource{public string name,path;public int direction,cut;public float[] head,left,right,neck,waist,shoulderLeft,shoulderRight;public BodyRect torso;}
        [Serializable]private sealed class GroundEntry{public string path,after;public GroundSource old,next;}
        [Serializable]private sealed class GroundRows{public GroundEntry[] entries;}
        private static void SyncProfileGrounding(string folder)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Grounding sync needs clean, stopped, compiled Editor.");
            const string ap="Assets/Game/Resources/ModularAppearanceLibrary.asset",gp="Assets/Game/Resources/WeaponGripLibrary.asset",backup=".phase-backups/VisualAuditProfileGrounding_20261107_01/";
            foreach(var p in new[]{ap,gp})if(!File.ReadAllBytes(p).SequenceEqual(File.ReadAllBytes(backup+p)))throw new InvalidOperationException("Library changed since grounding backup: "+p);
            var a=AssetDatabase.LoadAssetAtPath<ModularAppearanceLibrary>(ap);var g=AssetDatabase.LoadAssetAtPath<WeaponGripLibrary>(gp);
            var rows=JsonUtility.FromJson<GroundRows>(File.ReadAllText(Root+"/profile-grounding-registration-02/registration.json")).entries;if(rows.Length!=16)throw new InvalidDataException("16 sources required.");
            Vector2 V(float[] p)=>new Vector2(p[0],p[1]);
            void Assign(AppearanceSource s,GroundSource r){s.Head=V(r.head);s.Cut=r.cut;s.LeftHand=V(r.left);s.RightHand=V(r.right);s.Neck=V(r.neck);s.Waist=V(r.waist);s.ShoulderLeft=V(r.shoulderLeft);s.ShoulderRight=V(r.shoulderRight);s.Torso=new Rect(r.torso.x,r.torso.y,r.torso.w,r.torso.h);}
            string beforeA=EditorJsonUtility.ToJson(a,true),beforeG=EditorJsonUtility.ToJson(g,true);File.WriteAllText(folder+"/appearance-before.json",beforeA);File.WriteAllText(folder+"/grips-before.json",beforeG);
            foreach(var row in rows){
                var s=a.Sources.Single(x=>AssetDatabase.GetAssetPath(x.Sprite)==row.path);var f=g.Frames.Single(x=>x.Sprite==s.Sprite);
                if(s.Direction!=row.old.direction||s.Head!=V(row.old.head)||s.Cut!=row.old.cut||s.LeftHand!=V(row.old.left)||s.RightHand!=V(row.old.right)||s.HeadPose.Enabled||f.Left!=V(row.old.left)||f.Right!=V(row.old.right))throw new InvalidOperationException("Unexpected original registration "+row.path);
                using(var sha=System.Security.Cryptography.SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(row.path))).Replace("-","").ToLowerInvariant()!=row.after)throw new InvalidOperationException("Promoted pixels do not match candidate "+row.path);
                if(!File.ReadAllBytes(row.path+".meta").SequenceEqual(File.ReadAllBytes(backup+row.path+".meta")))throw new InvalidOperationException("Sprite metadata changed "+row.path);
                Assign(s,row.next);f.Left=V(row.next.left);f.Right=V(row.next.right);
            }
            string afterA=EditorJsonUtility.ToJson(a,true),afterG=EditorJsonUtility.ToJson(g,true);
            foreach(var row in rows){var s=a.Sources.Single(x=>AssetDatabase.GetAssetPath(x.Sprite)==row.path);var f=g.Frames.Single(x=>x.Sprite==s.Sprite);Assign(s,row.old);f.Left=V(row.old.left);f.Right=V(row.old.right);}
            if(EditorJsonUtility.ToJson(a,true)!=beforeA||EditorJsonUtility.ToJson(g,true)!=beforeG)throw new InvalidOperationException("Grounding sync touched unrelated library data.");
            foreach(var row in rows){var s=a.Sources.Single(x=>AssetDatabase.GetAssetPath(x.Sprite)==row.path);var f=g.Frames.Single(x=>x.Sprite==s.Sprite);Assign(s,row.next);f.Left=V(row.next.left);f.Right=V(row.next.right);}
            EditorUtility.SetDirty(a);EditorUtility.SetDirty(g);AssetDatabase.SaveAssetIfDirty(a);AssetDatabase.SaveAssetIfDirty(g);
            File.WriteAllText(folder+"/appearance-after.json",afterA);File.WriteAllText(folder+"/grips-after.json",afterG);File.WriteAllText(folder+"/preservation.txt","16 lateral walking frames only. Complete libraries reconstruct exactly when only those registrations are reversed; 688 other sources, all pieces, 32 weapon bindings, HeadPose, sprite references and metadata preserved.");
        }
        [Serializable]private sealed class PalmPoints{public float[] left,right;}
        [Serializable]private sealed class PalmRow{public string name,path,sha256;public int frame;public PalmPoints old,next;}
        [Serializable]private sealed class PalmRows{public PalmRow[] entries;}
        private static void SyncActionPalms(string folder)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Palm sync requires stopped Editor and clean scene.");
            const string backup=".phase-backups/VisualAuditActionPalms_20261106_01/",appearancePath="Assets/Game/Resources/ModularAppearanceLibrary.asset",gripPath="Assets/Game/Resources/WeaponGripLibrary.asset";
            foreach(string file in new[]{appearancePath,gripPath})if(!File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(backup+file)))throw new InvalidOperationException("Library changed since verified palm backup: "+file);
            var appearance=AssetDatabase.LoadAssetAtPath<ModularAppearanceLibrary>(appearancePath);var grips=AssetDatabase.LoadAssetAtPath<WeaponGripLibrary>(gripPath);
            var data=JsonUtility.FromJson<PalmRows>(File.ReadAllText(Root+"/creator-action-palms-candidate-03/registration.json"));if(data.entries.Length!=64)throw new InvalidDataException("Expected 64 reviewed Attack poses.");
            string beforeA=EditorJsonUtility.ToJson(appearance,true),beforeG=EditorJsonUtility.ToJson(grips,true);File.WriteAllText(folder+"/appearance-before.json",beforeA);File.WriteAllText(folder+"/grips-before.json",beforeG);
            int changed=0;
            foreach(var row in data.entries){
                var source=appearance.Sources.Single(s=>s.Sprite.name==row.name);var frame=grips.Frames.Single(f=>f.Sprite.name==row.name);
                var oldLeft=new Vector2(row.old.left[0],row.old.left[1]);var oldRight=new Vector2(row.old.right[0],row.old.right[1]);
                if(source.LeftHand!=oldLeft||source.RightHand!=oldRight||frame.Left!=oldLeft||frame.Right!=oldRight||AssetDatabase.GetAssetPath(source.Sprite)!=row.path)throw new InvalidDataException("Unexpected old palm: "+row.name);
                using(var sha=System.Security.Cryptography.SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(row.path))).Replace("-","").ToLowerInvariant()!=row.sha256)throw new InvalidDataException("Source PNG changed: "+row.name);
                var left=new Vector2(row.next.left[0],row.next.left[1]);var right=new Vector2(row.next.right[0],row.next.right[1]);if(left!=oldLeft||right!=oldRight)changed++;
                source.LeftHand=frame.Left=left;source.RightHand=frame.Right=right;
            }
            string afterA=EditorJsonUtility.ToJson(appearance,true),afterG=EditorJsonUtility.ToJson(grips,true);
            // Reversing only the intended vectors must recreate both entire serialized libraries.
            foreach(var row in data.entries){var source=appearance.Sources.Single(s=>s.Sprite.name==row.name);var frame=grips.Frames.Single(f=>f.Sprite.name==row.name);source.LeftHand=frame.Left=new Vector2(row.old.left[0],row.old.left[1]);source.RightHand=frame.Right=new Vector2(row.old.right[0],row.old.right[1]);}
            if(changed!=48||EditorJsonUtility.ToJson(appearance,true)!=beforeA||EditorJsonUtility.ToJson(grips,true)!=beforeG)throw new InvalidOperationException("Palm sync affected unrelated data.");
            foreach(var row in data.entries){var source=appearance.Sources.Single(s=>s.Sprite.name==row.name);var frame=grips.Frames.Single(f=>f.Sprite.name==row.name);source.LeftHand=frame.Left=new Vector2(row.next.left[0],row.next.left[1]);source.RightHand=frame.Right=new Vector2(row.next.right[0],row.next.right[1]);}
            EditorUtility.SetDirty(appearance);EditorUtility.SetDirty(grips);AssetDatabase.SaveAssetIfDirty(appearance);AssetDatabase.SaveAssetIfDirty(grips);
            File.WriteAllText(folder+"/appearance-after.json",afterA);File.WriteAllText(folder+"/grips-after.json",afterG);File.WriteAllText(folder+"/preservation.txt","48 Attack palm pairs only. All neutral/return poses and 656 other sources unchanged. Both complete serialized libraries reconstruct exactly by reversing the 48 vector pairs. No PNG, binding, pivot, clip, material, scene or mechanical changes.");
        }
        [Serializable]private sealed class BodyRect{public float x,y,w,h;}
        [Serializable]private sealed class BodySource{public string path;public bool embedded;public float[] waist,neck,shoulderLeft,shoulderRight;public BodyRect torso;}
        [Serializable]private sealed class BodySources{public BodySource[] sources;}
        private static void SyncEmbeddedBodyRegions(string folder)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Body sync requires stopped Editor and clean scene.");
            const string file="Assets/Game/Resources/ModularAppearanceLibrary.asset",backup=".phase-backups/VisualAuditEmbeddedBodyRegions_20261106_01/";
            if(!File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(backup+file)))throw new InvalidOperationException("Runtime library changed since backup.");
            var library=AssetDatabase.LoadAssetAtPath<ModularAppearanceLibrary>(file);var data=JsonUtility.FromJson<BodySources>(File.ReadAllText("Assets/Game/Art/ModularAppearance_v001/parts.json"));
            string before=EditorJsonUtility.ToJson(library,true);File.WriteAllText(folder+"/library-before.json",before);
            var intact=library.Sources.Where(s=>!s.EmbeddedWeapon).Select(s=>JsonUtility.ToJson(s)).ToArray();string pieces=JsonUtility.ToJson(new PiecePreservation{pieces=library.Pieces});int changed=0;
            foreach(var row in data.sources.Where(s=>s.embedded)){
                var source=library.Sources.Single(s=>AssetDatabase.GetAssetPath(s.Sprite)==row.path);if(!source.EmbeddedWeapon)throw new InvalidOperationException("Unexpected embedded source.");
                source.Torso=new Rect(row.torso.x,row.torso.y,row.torso.w,row.torso.h);source.Waist=new Vector2(row.waist[0],row.waist[1]);source.Neck=new Vector2(row.neck[0],row.neck[1]);source.ShoulderLeft=new Vector2(row.shoulderLeft[0],row.shoulderLeft[1]);source.ShoulderRight=new Vector2(row.shoulderRight[0],row.shoulderRight[1]);changed++;
            }
            if(changed!=256||library.Sources.Length!=704||!intact.SequenceEqual(library.Sources.Where(s=>!s.EmbeddedWeapon).Select(s=>JsonUtility.ToJson(s)))||pieces!=JsonUtility.ToJson(new PiecePreservation{pieces=library.Pieces}))throw new InvalidOperationException("Unexpected body sync scope.");
            library.InvalidateLookup();EditorUtility.SetDirty(library);AssetDatabase.SaveAssetIfDirty(library);File.WriteAllText(folder+"/library-after.json",EditorJsonUtility.ToJson(library,true));
        }
        [Serializable]private sealed class PiecePreservation{public AppearancePiece[] pieces;}
        private static void CalibrateBowProfilePalms(string folder)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Calibration requires stopped Editor and clean scene.");
            const string path="Assets/Game/Resources/WeaponGripLibrary.asset",backup=".phase-backups/VisualAuditBowCalibration_20261106_01/";
            if(!File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(backup+path)))throw new InvalidOperationException("Grip library changed since verified backup.");
            var library=AssetDatabase.LoadAssetAtPath<WeaponGripLibrary>(path);string before=EditorJsonUtility.ToJson(library,true);
            if(library.Bindings.Length!=32||library.Binding(WeaponKind.Bow,2).LeftHand||!library.Binding(WeaponKind.Bow,6).LeftHand)throw new InvalidOperationException("Unexpected starting calibration.");
            File.WriteAllText(folder+"/library-before.json",before);
            library.Binding(WeaponKind.Bow,2).LeftHand=true;library.Binding(WeaponKind.Bow,6).LeftHand=false;
            string after=EditorJsonUtility.ToJson(library,true);
            // Reversing just the two intended fields must recreate the entire serialized object.
            library.Binding(WeaponKind.Bow,2).LeftHand=false;library.Binding(WeaponKind.Bow,6).LeftHand=true;
            if(EditorJsonUtility.ToJson(library,true)!=before)throw new InvalidOperationException("Unrelated calibration changed.");
            library.Binding(WeaponKind.Bow,2).LeftHand=true;library.Binding(WeaponKind.Bow,6).LeftHand=false;
            EditorUtility.SetDirty(library);AssetDatabase.SaveAssetIfDirty(library);File.WriteAllText(folder+"/library-after.json",after);
            File.WriteAllText(folder+"/calibration.txt","Only Bow direction 2 LeftHand false -> true; direction 6 true -> false. Other 30 bindings, all frames, grip pixels, angles and scale unchanged. Evidence: bow-palm-review-01, 48 paired production frames. Combat poses and rules unchanged.");
        }
        private static void Write(Request r,bool success,string message)
        {
            var result=new Result{utc=DateTime.UtcNow.ToString("O"),command=r.command,runId=r.runId,unityVersion=Application.unityVersion,scene=SceneManager.GetActiveScene().path,processId=System.Diagnostics.Process.GetCurrentProcess().Id,success=success,playing=EditorApplication.isPlaying,compiling=EditorApplication.isCompiling,message=message};
            File.WriteAllText(Root+"/"+r.runId+"/result.json",JsonUtility.ToJson(result,true));
        }
        private static void MissingReferences(UnityEngine.Object obj,string path,List<string> issues)
        {
            if(obj==null)return;var iterator=new SerializedObject(obj).GetIterator();
            while(iterator.Next(true))if(iterator.propertyType==SerializedPropertyType.ObjectReference&&iterator.objectReferenceValue==null&&!iterator.objectReferenceEntityIdValue.Equals(default(EntityId)))issues.Add(path+" "+obj.name+"."+iterator.propertyPath+" missing reference");
        }
        private static void RenderAudit(string folder)
        {
            const string profilePath="Assets/Settings/DefaultVolumeProfile.asset", rendererPath="Assets/Settings/PC_Renderer.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);var renderer=AssetDatabase.LoadMainAssetAtPath(rendererPath);
            var missing=new List<string>();MissingReferences(renderer,rendererPath,missing);
            string guid=AssetDatabase.AssetPathToGUID(profilePath);
            var references=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/")&&!AssetDatabase.IsValidFolder(p)&&p!=profilePath&&AssetDatabase.GetDependencies(p,false).Contains(profilePath)).ToArray();
            var rows=AssetDatabase.LoadAllAssetsAtPath(profilePath).OfType<VolumeComponent>().Select(c=>{AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c,out string g,out long id);return new VolumeRow{name=c.name,type=c.GetType().FullName,json=EditorJsonUtility.ToJson(c),localId=id};}).OrderBy(c=>c.localId).ToArray();
            File.WriteAllText(folder+"/render-detail.json",JsonUtility.ToJson(new RenderDetail{utc=DateTime.UtcNow.ToString("O"),profile=profilePath,renderer=rendererPath,missingScriptSubassets=AssetDatabase.GetScriptableObjectsWithMissingScriptCount(profilePath),validComponents=profile.components.Count(c=>c!=null),obsoleteMissingReferences=missing.ToArray(),profileReferences=references,components=rows},true));
        }
        private static void RepairRenderResidue(string folder)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Repair requires stopped Editor and clean scene.");
            const string profilePath="Assets/Settings/DefaultVolumeProfile.asset",rendererPath="Assets/Settings/PC_Renderer.asset",backup=".phase-backups/VisualAuditRendering_20261105_01/";
            foreach(string path in new[]{profilePath,rendererPath})if(!File.Exists(backup+path)||!File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(backup+path)))throw new InvalidOperationException("Asset changed since the verified repair backup: "+path);
            Directory.CreateDirectory(folder+"/before");RenderAudit(folder+"/before");
            var before=JsonUtility.FromJson<RenderDetail>(File.ReadAllText(folder+"/before/render-detail.json"));
            if(before.missingScriptSubassets!=9||before.validComponents!=19||before.obsoleteMissingReferences.Length!=7)throw new InvalidOperationException("Unexpected residue; inspect before changing assets.");
            int removed=AssetDatabase.RemoveScriptableObjectsWithMissingScript(profilePath);
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssetIfDirty(profile);
            var renderer=AssetDatabase.LoadMainAssetAtPath(rendererPath);var serialized=new SerializedObject(renderer);
            foreach(string field in new[]{"probeVolumeDebugShader","probeVolumeFragmentationDebugShader","probeVolumeOffsetDebugShader","probeVolumeSamplingDebugShader","probeSamplingDebugMesh","probeSamplingDebugTexture","probeVolumeBlendStatesCS"}){
                var property=serialized.FindProperty("probeVolumeResources."+field);
                if(property==null||property.propertyType!=SerializedPropertyType.ObjectReference||property.objectReferenceValue!=null||property.objectReferenceEntityIdValue.Equals(default(EntityId)))throw new InvalidOperationException("Expected missing obsolete reference: "+field);
                property.objectReferenceValue=null;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssetIfDirty(renderer);
            Directory.CreateDirectory(folder+"/after");RenderAudit(folder+"/after");
            var after=JsonUtility.FromJson<RenderDetail>(File.ReadAllText(folder+"/after/render-detail.json"));
            bool intact=before.components.Length==after.components.Length&&before.components.Zip(after.components,(a,b)=>a.localId==b.localId&&a.type==b.type&&a.json==b.json).All(v=>v);
            File.WriteAllText(folder+"/repair.json",JsonUtility.ToJson(new RenderRepair{removed=removed,validComponentsUnchanged=intact,missingScriptsAfter=after.missingScriptSubassets,missingRendererReferencesAfter=after.obsoleteMissingReferences.Length},true));
            if(removed!=9||!intact||after.missingScriptSubassets!=0||after.obsoleteMissingReferences.Length!=0)throw new InvalidOperationException("Repair did not satisfy preservation checks; inspect before/after and backup.");
        }
        [Serializable]private sealed class RenderRepair{public int removed,missingScriptsAfter,missingRendererReferencesAfter;public bool validComponentsUnchanged;}
        [Serializable]private sealed class HeadSource{public string path,name;public int cut;public float[] head,neck;public HeadPoseMetadata headPose;}
        [Serializable]private sealed class HeadSources{public HeadSource[] sources;}
        private static void SyncRunningHeads(string folder)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Running head sync requires stopped Editor and clean scene.");
            const string file="Assets/Game/Resources/ModularAppearanceLibrary.asset",backup=".phase-backups/VisualAuditRunPostureRegistration_20261107_01/";
            if(!File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(backup+file)))throw new InvalidOperationException("Library changed since the running registration backup; refusing broad sync.");
            var library=AssetDatabase.LoadAssetAtPath<ModularAppearanceLibrary>(file);if(library.Sources.Length!=704||library.Pieces.Length!=288)throw new InvalidOperationException("Unexpected library shape.");
            string before=EditorJsonUtility.ToJson(library,true);File.WriteAllText(folder+"/library-before.json",before);
            var rows=JsonUtility.FromJson<HeadSources>(File.ReadAllText("Assets/Game/Art/ModularAppearance_v001/parts.json")).sources.Where(r=>r.name.StartsWith("Run_")).ToArray();
            if(rows.Length!=64)throw new InvalidOperationException("Exactly64 running rows required.");
            var originals=library.Sources.Where(s=>s.Sprite.name.StartsWith("Run_")).Select(s=>new{Source=s,Head=s.Head,Cut=s.Cut,Neck=s.Neck,Pose=s.HeadPose}).ToArray();
            void Apply(){foreach(var row in rows){var source=library.Sources.Single(s=>AssetDatabase.GetAssetPath(s.Sprite)==row.path);source.Head=new Vector2(row.head[0],row.head[1]);source.Cut=row.cut;source.Neck=new Vector2(row.neck[0],row.neck[1]);source.HeadPose=HeadPoseAuthoring.Build(row.headPose,source.Sprite);}}
            Apply();string after=EditorJsonUtility.ToJson(library,true);
            foreach(var old in originals){old.Source.Head=old.Head;old.Source.Cut=old.Cut;old.Source.Neck=old.Neck;old.Source.HeadPose=old.Pose;}
            if(EditorJsonUtility.ToJson(library,true)!=before)throw new InvalidOperationException("Unrelated source/piece properties changed.");
            Apply();if(EditorJsonUtility.ToJson(library,true)!=after)throw new InvalidOperationException("Nondeterministic running source sync.");
            library.InvalidateLookup();EditorUtility.SetDirty(library);AssetDatabase.SaveAssetIfDirty(library);File.WriteAllText(folder+"/library-after.json",EditorJsonUtility.ToJson(library,true));
            File.WriteAllText(folder+"/preservation.json","{\"changedRunningRows\":64,\"otherRows\":640,\"unchangedPieces\":288,\"exactReversion\":true}");
        }
        private static void SyncActionHeads(string folder)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Head sync requires stopped Editor and clean scene.");
            const string file="Assets/Game/Resources/ModularAppearanceLibrary.asset";
            bool anatomical=Directory.Exists(".phase-backups/VisualAuditActionHeads_20261105_04");
            string backup=anatomical?".phase-backups/VisualAuditActionHeads_20261105_04/":Directory.Exists(".phase-backups/VisualAuditActionHeads_20261105_03")?".phase-backups/VisualAuditActionHeads_20261105_03/":Directory.Exists(".phase-backups/VisualAuditActionHeads_20261105_02")?".phase-backups/VisualAuditActionHeads_20261105_02/":".phase-backups/VisualAuditActionHeads_20261105_01/";
            if(!File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(backup+file)))throw new InvalidOperationException("Runtime library changed since the action-head backup.");
            var library=AssetDatabase.LoadAssetAtPath<ModularAppearanceLibrary>(file);if(library.Sources.Length!=704||library.Pieces.Length!=288)throw new InvalidOperationException("Unexpected library shape.");
            File.WriteAllText(folder+"/library-before.json",EditorJsonUtility.ToJson(library,true));
            if(anatomical)HeadPoseAuthoring.ImportAnatomicalReferences();
            var data=JsonUtility.FromJson<HeadSources>(File.ReadAllText("Assets/Game/Art/ModularAppearance_v001/parts.json"));int changed=0;
            foreach(var row in data.sources){
                bool death=row.name.StartsWith("Death_");
                if(!(row.name.StartsWith("Attack_")||row.name.StartsWith("Dodge_")||row.name.StartsWith("Hurt_")||anatomical&&death))continue;
                int frame=int.Parse(row.name.Substring(row.name.LastIndexOf('_')+1));if(frame==0||frame==7&&!(anatomical&&death))continue;
                var source=library.Sources.Single(s=>AssetDatabase.GetAssetPath(s.Sprite)==row.path);
                source.Head=new Vector2(row.head[0],row.head[1]);source.Cut=row.cut;source.Neck=new Vector2(row.neck[0],row.neck[1]);source.HeadPose=HeadPoseAuthoring.Build(row.headPose,source.Sprite);changed++;
            }
            if(changed!=(anatomical?200:144))throw new InvalidOperationException("Unexpected action head anchor count.");
            library.InvalidateLookup();EditorUtility.SetDirty(library);AssetDatabase.SaveAssetIfDirty(library);
            File.WriteAllText(folder+"/library-after.json",EditorJsonUtility.ToJson(library,true));
        }
        private static SceneRow SceneAudit(Scene scene,List<string> issues)
        {
            var transforms=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            var row=new SceneRow{path=scene.path,dirtyBefore=scene.isDirty,objects=transforms.Length};
            foreach(var t in transforms){
                row.missingScripts+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                foreach(var component in t.GetComponents<Component>())MissingReferences(component,scene.path,issues);
                row.actors+=t.GetComponents<ProtagonistController>().Length;row.cameras+=t.GetComponents<Camera>().Length;row.audioListeners+=t.GetComponents<AudioListener>().Length;
            }
            if(row.missingScripts!=0)issues.Add(scene.path+" missing scripts="+row.missingScripts);
            row.dirtyAfter=scene.isDirty;return row;
        }
        private static void AuditProject(string folder)
        {
            var issues=new List<string>();var textures=new List<TextureRow>();var clips=new List<ClipRow>();var materials=new List<MaterialRow>();var controllers=new List<ControllerRow>();var scenes=new List<SceneRow>();
            var paths=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/")&&!AssetDatabase.IsValidFolder(p)).ToArray();
            foreach(string p in paths){
                var main=AssetDatabase.LoadMainAssetAtPath(p);if(main==null){issues.Add(p+" has no loadable main asset");continue;}
                if(p.StartsWith("Assets/Game/Art/")&&main is Texture2D texture){
                    var importer=AssetImporter.GetAtPath(p) as TextureImporter;if(importer!=null)textures.Add(new TextureRow{path=p,guid=AssetDatabase.AssetPathToGUID(p),mode=importer.spriteImportMode.ToString(),filter=importer.filterMode.ToString(),wrap=importer.wrapMode.ToString(),compression=importer.textureCompression.ToString(),width=texture.width,height=texture.height,ppu=importer.spritePixelsPerUnit,readable=importer.isReadable,mipmaps=importer.mipmapEnabled});
                }
                if(main is AnimationClip clip){
                    var bindings=AnimationUtility.GetObjectReferenceCurveBindings(clip);var keys=bindings.SelectMany(b=>AnimationUtility.GetObjectReferenceCurve(clip,b)).ToArray();
                    if(keys.Any(k=>k.value==null))issues.Add(p+" null object key");
                    clips.Add(new ClipRow{path=p,name=clip.name,fps=clip.frameRate,length=clip.length,loop=AnimationUtility.GetAnimationClipSettings(clip).loopTime,bindings=bindings.Length,keys=keys.Length,spriteNames=keys.Select(k=>k.value!=null?k.value.name:"NULL").ToArray()});
                }
                if(main is AnimatorController controller){
                    int StateCount(AnimatorStateMachine sm)=>sm.states.Length+sm.stateMachines.Sum(s=>StateCount(s.stateMachine));
                    controllers.Add(new ControllerRow{path=p,name=controller.name,layers=controller.layers.Length,states=controller.layers.Sum(l=>StateCount(l.stateMachine)),parameters=controller.parameters.Select(v=>v.name+":"+v.type).ToArray()});
                }
                if(main is Material material)materials.Add(new MaterialRow{path=p,shader=material.shader!=null?material.shader.name:"NULL",supported=material.shader!=null&&material.shader.isSupported,alphaClip=material.HasProperty("_AlphaClip")?material.GetFloat("_AlphaClip"):-1,cutoff=material.HasProperty("_Cutoff")?material.GetFloat("_Cutoff"):-1});
                if(main is ScriptableObject)MissingReferences(main,p,issues);
                if(p.EndsWith(".prefab")){
                    var prefab=PrefabUtility.LoadPrefabContents(p);try{foreach(var t in prefab.GetComponentsInChildren<Transform>(true)){if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)issues.Add(p+" "+t.name+" missing script");foreach(var c in t.GetComponents<Component>())MissingReferences(c,p,issues);}}finally{PrefabUtility.UnloadPrefabContents(prefab);}
                }
            }
            var original=SceneManager.GetActiveScene();
            foreach(string p in paths.Where(p=>p.EndsWith(".unity"))){
                var scene=SceneManager.GetSceneByPath(p);bool opened=!scene.IsValid()||!scene.isLoaded;
                if(opened)scene=EditorSceneManager.OpenScene(p,OpenSceneMode.Additive);
                try{scenes.Add(SceneAudit(scene,issues));}finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
            }
            if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
            var report=new ProjectReport{utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,activeScene=original.path,assets=paths.Length,issues=issues.ToArray(),textures=textures.ToArray(),clips=clips.ToArray(),controllers=controllers.ToArray(),scenes=scenes.ToArray(),materials=materials.ToArray(),buildScenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray()};
            File.WriteAllText(folder+"/project.json",JsonUtility.ToJson(report,true));
        }
        private static void AuditLive(string folder)
        {
            var actor=UnityEngine.Object.FindAnyObjectByType<ProtagonistController>();if(actor==null)throw new InvalidOperationException("No active protagonist.");
            var avatar=actor.GetComponent<PixelMotionAvatar>();var hands=actor.GetComponent<WeaponHandSockets>();var appearance=actor.GetComponent<CharacterAppearance>();var rig=UnityEngine.Object.FindAnyObjectByType<ThirdPersonCameraRig>();
            var cacheField=typeof(WeaponHandSockets).GetField("patches",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);var cache=cacheField?.GetValue(hands) as System.Collections.IDictionary;
            var report=new LiveReport{utc=DateTime.UtcNow.ToString("O"),scene=actor.gameObject.scene.path,actors=UnityEngine.Object.FindObjectsByType<ProtagonistController>().Length,controllers=UnityEngine.Object.FindObjectsByType<CharacterController>().Length,brains=UnityEngine.Object.FindObjectsByType<Unity.Cinemachine.CinemachineBrain>().Length,heldWeapons=actor.GetComponentsInChildren<SpriteRenderer>(true).Count(s=>s.name=="HeldWeapon"),cachedHandSources=cache?.Count??-1,actorPosition=actor.transform.position,actorForward=actor.transform.forward,inputSuspended=actor.InputSuspended,identity=JsonUtility.ToJson(appearance.Identity),sprite=avatar.Portrait.sprite.name,gait=avatar.Gait.ToString(),direction=avatar.DirectionIndex,frame=avatar.FrameIndex,action=actor.GetComponent<CharacterActions>().Action.ToString(),weapon=actor.GetComponent<WeaponCombat>().Equipped.ToString(),heldVisible=hands.WeaponRenderer!=null&&hands.WeaponRenderer.enabled,embedded=hands.Embedded,settings=rig!=null?JsonUtility.ToJson(rig.Settings):"NULL",cameras=UnityEngine.Object.FindObjectsByType<Camera>().Select(c=>new CameraRow{name=c.name,target=c.targetTexture!=null?c.targetTexture.name:"SCREEN",enabled=c.isActiveAndEnabled,orthographic=c.orthographic,width=c.pixelWidth,height=c.pixelHeight,cullingMask=c.cullingMask,position=c.transform.position,euler=c.transform.eulerAngles,fieldOfView=c.fieldOfView,nearClip=c.nearClipPlane}).ToArray()};
            File.WriteAllText(folder+"/live.json",JsonUtility.ToJson(report,true));
        }
    }
}
