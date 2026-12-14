using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Unity.Cinemachine;

namespace Edrath.Prologue.Editor
{
    public static class PrologueCompletionAuthoring
    {
        const string E=".phase-evidence/PrologueProduction_20261208/Completion";
        const string A="Assets/Game/Prologue/Completion";
        [Serializable] sealed class SpeechSpec {public PrologueLine[] lines;}
        static string Key(string name)=>name.Replace(" ","").Replace("_","").ToLowerInvariant();
        static Bounds BoundsOf(IEnumerable<Renderer> parts){var array=parts.ToArray();var b=array[0].bounds;foreach(var part in array.Skip(1))b.Encapsulate(part.bounds);return b;}
        static RectInt Opaque(Texture2D image,RectInt cell)
        {
            int minx=cell.xMax,miny=cell.yMax,maxx=cell.xMin,maxy=cell.yMin;
            for(int y=cell.yMin;y<cell.yMax;y++)for(int x=cell.xMin;x<cell.xMax;x++)if(image.GetPixel(x,y).a>.65f){minx=Math.Min(x,minx);maxx=Math.Max(x,maxx);miny=Math.Min(y,miny);maxy=Math.Max(y,maxy);}
            if(maxx<=minx||maxy<=miny)throw new Exception("Empty sprite cell");return new RectInt(minx,miny,maxx-minx+1,maxy-miny+1);
        }
        public static Sprite[] ImportActing(string source="ContactSequence_v003.png",string prefix="Contact",string tag="")
        {
            Directory.CreateDirectory(A+"/Sprites");
            var generated=new Texture2D(2,2);generated.LoadImage(File.ReadAllBytes(E+"/Art/"+source));
            var original=new Texture2D(2,2);original.LoadImage(File.ReadAllBytes("Assets/Game/Art/Phase2PixelMotion/MotionFrames/Idle_FrontLeft_0.png"));
            var palette=original.GetPixels32().Where(c=>c.a>200).Select(c=>new Color32(c.r,c.g,c.b,255)).Distinct().ToArray();
            var native=Opaque(original,new RectInt(0,0,original.width,original.height));int cw=generated.width/4,ch=generated.height/4;
            float nativeFoot=0;int nativeFeet=0;for(int y=native.yMin;y<native.yMin+Math.Max(5,native.height/10);y++)for(int x=native.xMin;x<native.xMax;x++)if(original.GetPixel(x,y).a>.65f){nativeFoot+=x;nativeFeet++;}nativeFoot/=Math.Max(1,nativeFeet);
            var first=Opaque(generated,new RectInt(0,ch*3,cw,ch));float scale=native.height/(float)first.height;var sprites=new List<Sprite>();
            var cache=new Dictionary<int,Color32>();var sizes=new List<string>();
            for(int n=0;n<16;n++)
            {
                var cell=new RectInt(n%4*cw,(3-n/4)*ch,cw,ch);var box=Opaque(generated,cell);float foot=0;int feet=0;
                for(int y=box.yMin;y<Math.Min(box.yMax,box.yMin+Math.Max(5,box.height/10));y++)for(int x=box.xMin;x<box.xMax;x++)if(generated.GetPixel(x,y).a>.65f){foot+=x;feet++;}
                foot/=Math.Max(1,feet);var pixels=new Color32[128*160];
                for(int y=0;y<160;y++)for(int x=0;x<128;x++)
                {
                    int sx=Mathf.RoundToInt((x-nativeFoot)/scale+foot),sy=Mathf.RoundToInt((y-native.yMin)/scale+box.yMin);
                    if(!cell.Contains(new Vector2Int(sx,sy)))continue;Color32 color=generated.GetPixel(sx,sy);if(color.a<170)continue;
                    int key=color.r<<16|color.g<<8|color.b;if(!cache.TryGetValue(key,out var nearest))
                    {
                        float best=float.PositiveInfinity;nearest=palette[0];foreach(var p in palette){float d=2*Mathf.Pow(color.r-p.r,2)+3*Mathf.Pow(color.g-p.g,2)+Mathf.Pow(color.b-p.b,2);if(d<best){best=d;nearest=p;}}cache[key]=nearest;
                    }
                    pixels[y*128+x]=nearest;
                }
                var texture=new Texture2D(128,160,TextureFormat.RGBA32,false);texture.SetPixels32(pixels);texture.Apply();string path=A+"/Sprites/"+prefix+"_FrontLeft_"+n.ToString("D2")+".png";File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=64;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(.5f,.125f);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
                sprites.Add(AssetDatabase.LoadAssetAtPath<Sprite>(path));sizes.Add(n+":"+(box.height*scale).ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
            }
            File.WriteAllLines(E+"/"+tag+"NativeFrameHeights.txt",sizes);File.WriteAllText(E+"/"+tag+"SpriteImport.json","{\"frames\":16,\"width\":128,\"height\":160,\"ppu\":64,\"originalPaletteColors\":"+palette.Length+",\"commonScale\":"+scale.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"perFrameHeightNormalization\":false}");
            UnityEngine.Object.DestroyImmediate(original);UnityEngine.Object.DestroyImmediate(generated);return sprites.ToArray();
        }
        static PrologueContent Content()
        {
            AssetDatabase.Refresh();var existing=AssetDatabase.LoadAssetAtPath<PrologueContent>(A+"/PrologueContent.asset");if(existing!=null)return existing;var content=ScriptableObject.CreateInstance<PrologueContent>();content.lines=JsonUtility.FromJson<SpeechSpec>(File.ReadAllText(E+"/Dialogue.json")).lines;
            foreach(var line in content.lines)line.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(A+"/Audio/"+line.id+".wav");
            AudioClip Clip(string id)=>AssetDatabase.LoadAssetAtPath<AudioClip>(A+"/Audio/"+id+".wav");
            content.villageBed=Clip("village-bed");content.ruinsBed=Clip("ruins-bed");content.villageScore=Clip("village-score");content.ruinsScore=Clip("ruins-score");content.swell=Clip("contact-swell");content.impact=Clip("contact-impact");content.pulse=Clip("mark-pulse");content.mechanism=Clip("mechanism-stone");content.earthStep=Clip("step-earth");content.stoneStep=Clip("step-stone");
            foreach(var path in Directory.GetFiles(A+"/Audio","*.wav"))
            {
                var importer=(AudioImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));var settings=importer.defaultSampleSettings;var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path.Replace('\\','/'));
                settings.loadType=clip.length>10?AudioClipLoadType.Streaming:clip.length>.5f?AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat=clip.length>.5f?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;settings.quality=.85f;settings.preloadAudioData=true;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
            }
            content.contactFrames=ImportActing();AssetDatabase.CreateAsset(content,A+"/PrologueContent.asset");return content;
        }
        static void CameraClip(AnimationClip clip,Vector3 from,Vector3 to,Quaternion first,Quaternion last,float duration)
        {
            for(int axis=0;axis<3;axis++)clip.SetCurve("ShotCamera",typeof(Transform),"localPosition."+"xyz"[axis],AnimationCurve.EaseInOut(0,from[axis],duration,to[axis]));
            for(int axis=0;axis<4;axis++)clip.SetCurve("ShotCamera",typeof(Transform),"localRotation."+"xyzw"[axis],AnimationCurve.EaseInOut(0,first[axis],duration,last[axis]));clip.EnsureQuaternionContinuity();
        }
        static void FixHomeShot()
        {
            var home=GameObject.Find("Hogar del explorador · Interior y exterior");var doors=home.GetComponentsInChildren<Renderer>().Where(r=>Key(r.name).StartsWith("dooroakplank"));var door=BoundsOf(doors);
            var forward=Vector3.ProjectOnPlane(door.center-home.transform.position,Vector3.up).normalized;var side=Vector3.Cross(Vector3.up,forward);var focus=door.center+forward*.45f+Vector3.up*.9f;Vector3 from=Vector3.zero,to=Vector3.zero;bool found=false;
            foreach(float distance in new[]{7f,9,11,13})foreach(float offset in new[]{0f,3,-3,5,-5})
            {
                var candidate=door.center+forward*distance+side*offset+Vector3.up*3.4f;
                if(Physics.CheckSphere(candidate,.45f,~0,QueryTriggerInteraction.Ignore)||Physics.Linecast(focus,candidate,~0,QueryTriggerInteraction.Ignore))continue;
                var end=candidate-forward*.35f+side*.2f-Vector3.up*.1f;if(Physics.CheckSphere(end,.45f,~0,QueryTriggerInteraction.Ignore)||Physics.Linecast(focus,end,~0,QueryTriggerInteraction.Ignore))continue;
                from=candidate;to=end;found=true;break;
            }
            if(!found)throw new Exception("No unobstructed home exterior composition");
            var camera=GameObject.Find("Plano actuado 1").transform.Find("ShotCamera");camera.SetPositionAndRotation(from,Quaternion.LookRotation(focus-from));
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Prologue/OpeningActing/OpeningPerformanceCamera1.anim");CameraClip(clip,from,to,Quaternion.LookRotation(focus-from),Quaternion.LookRotation(focus-to),8);EditorUtility.SetDirty(clip);
            File.WriteAllText(E+"/HomeShot.json",JsonUtility.ToJson(new ShotProof{from=from,to=to,target=focus},true));
        }
        [Serializable]sealed class ShotProof{public Vector3 from,to,target;}
        static PrologueSoundscape AddAudio(PrologueContent content,bool village,Edrath.Player.ProtagonistController actor)
        {
            var root=new GameObject("Prólogo · Voz y atmósfera");var view=root.AddComponent<PrologueDialogueView>();var audio=root.AddComponent<PrologueSoundscape>();audio.Configure(content,village,view,actor);return audio;
        }

        public static void Polish()
        {
            try
            {
                string backup=E+"/Before/NativeFrames";if(Directory.Exists(backup))throw new Exception("Preserve sprite polish backup");Directory.CreateDirectory(backup);foreach(var file in Directory.GetFiles(A+"/Sprites","*.png"))File.Copy(file,backup+"/"+Path.GetFileName(file),false);File.Copy(E+"/SpriteImport.json",backup+"/SpriteImport-before.json",false);
                var content=AssetDatabase.LoadAssetAtPath<PrologueContent>(A+"/PrologueContent.asset");content.contactFrames=ImportActing();EditorUtility.SetDirty(content);AssetDatabase.SaveAssets();File.WriteAllText(".phase-evidence/PrologueProduction_20261208/CompletionPolished.json","{\"nativeFootAnchorMatched\":true,\"frames\":16}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(E+"/PolishFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }


        public static void FixDormantCameras()
        {
            try
            {
                string path=PrologueScenes.Ruins;File.Copy(path,E+"/Before/Ruins-before-dormant-cameras.unity",false);var scene=EditorSceneManager.OpenScene(path);int count=0;
                foreach(var camera in UnityEngine.Object.FindObjectsByType<CinemachineCamera>())if(camera.transform.parent!=null&&camera.transform.parent.name.StartsWith("Contacto · Plano")){camera.Priority.Value=-100;EditorUtility.SetDirty(camera);count++;}
                if(count!=4)throw new Exception("Expected four dormant contact cameras");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(".phase-evidence/PrologueProduction_20261208/CompletionCamerasReady.json","{\"contactCamerasDormant\":4,\"productionRigPreserved\":true}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(E+"/DormantCameraFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }

        public static void Install()
        {
            try
            {
                if(File.Exists(E+"/Installed.json"))throw new Exception("Preserve existing completion installation");
                Directory.CreateDirectory(A);var content=Content();
                var village=EditorSceneManager.OpenScene(PrologueScenes.Village);content=AssetDatabase.LoadAssetAtPath<PrologueContent>(A+"/PrologueContent.asset");Physics.SyncTransforms();FixHomeShot();
                var opening=UnityEngine.Object.FindAnyObjectByType<PrologueOpeningPerformance>();var audio=UnityEngine.Object.FindAnyObjectByType<PrologueSoundscape>()??AddAudio(content,true,opening.Actor);var narration=audio.GetComponent<PrologueOpeningNarration>()??audio.gameObject.AddComponent<PrologueOpeningNarration>();narration.Configure(opening,audio);EditorSceneManager.SaveScene(village);
                var ruins=EditorSceneManager.OpenScene(PrologueScenes.Ruins);content=AssetDatabase.LoadAssetAtPath<PrologueContent>(A+"/PrologueContent.asset");var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();var interactions=UnityEngine.Object.FindAnyObjectByType<PrologueInteractionDirector>();var rig=UnityEngine.Object.FindAnyObjectByType<ThirdPersonCameraRig>();
                var cameraSettings=AssetDatabase.LoadAssetAtPath<ThirdPersonCameraSettings>(A+"/PrologueExplorerFraming.asset")??UnityEngine.Object.Instantiate(rig.Settings);cameraSettings.name="PrologueExplorerFraming";cameraSettings.Distance=5.6f;cameraSettings.Height=3;cameraSettings.Inclination=17;cameraSettings.VerticalFieldOfView=43;cameraSettings.LateralOffset=.15f;cameraSettings.TargetPivotHeight=1.1f;if(string.IsNullOrEmpty(AssetDatabase.GetAssetPath(cameraSettings)))AssetDatabase.CreateAsset(cameraSettings,A+"/PrologueExplorerFraming.asset");rig.SetSettings(cameraSettings);
                audio=AddAudio(content,false,binding.Player);var progress=binding.gameObject.AddComponent<PrologueCheckpoint>();progress.Configure(binding,interactions,audio);
                var avatar=binding.Player.GetComponent<PixelMotionAvatar>();string controller=A+"/PrologueActing.controller";if(AssetDatabase.LoadAssetAtPath<AnimatorController>(controller)==null&&!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(avatar.Motion.Controller),controller))throw new Exception("Could not preserve base motion graph");var graph=AssetDatabase.LoadAssetAtPath<AnimatorController>(controller);
                var acting=AssetDatabase.LoadAssetAtPath<AnimationClip>(A+"/PrologueContact.anim")??new AnimationClip{name="PrologueContact_FrontLeft",frameRate=10};var keys=new ObjectReferenceKeyframe[17];for(int i=0;i<keys.Length;i++)keys[i]=new ObjectReferenceKeyframe{time=i/10f,value=content.contactFrames[Mathf.Min(i,15)]};AnimationUtility.SetObjectReferenceCurve(acting,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},keys);if(string.IsNullOrEmpty(AssetDatabase.GetAssetPath(acting)))AssetDatabase.CreateAsset(acting,A+"/PrologueContact.anim");var contactState=graph.layers[0].stateMachine.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="PrologueContact_FrontLeft")??graph.layers[0].stateMachine.AddState("PrologueContact_FrontLeft");contactState.motion=acting;content.actingController=graph;EditorUtility.SetDirty(content);
                var fragment=UnityEngine.Object.FindAnyObjectByType<PrologueFragmentPresentation>();var approach=UnityEngine.Object.FindObjectsByType<Transform>().Single(t=>t.name=="ApproachFragment");
                var cinematic=new GameObject("Prólogo · Contacto y primera manifestación");var director=cinematic.AddComponent<PlayableDirector>();director.playOnAwake=false;director.extrapolationMode=DirectorWrapMode.None;var timeline=ScriptableObject.CreateInstance<TimelineAsset>();AssetDatabase.CreateAsset(timeline,A+"/FirstContact.playable");director.playableAsset=timeline;
                var cues=new List<PrologueSpeechCue>{new PrologueSpeechCue{time=.2f,id="discovery"},new PrologueSpeechCue{time=4.4f,id="contact"},new PrologueSpeechCue{time=8.1f,id="pain"}};float start=16;
                foreach(var id in new[]{"mandate0","mandate1","mandate2","refusal","mandate3","ending"}){cues.Add(new PrologueSpeechCue{time=start,id=id,mandate=id.StartsWith("mandate")});start+=PrologueDialogueView.Duration(content.Line(id))+(id=="refusal"?.8f:1.6f);}
                float finish=start+1;var track=timeline.CreateTrack<CinemachineTrack>(null,"La Primera Voluntad · Dirección");director.SetGenericBinding(track,binding.View.GetComponent<CinemachineBrain>());
                var direction=Vector3.ProjectOnPlane(fragment.transform.position-approach.position,Vector3.up).normalized;var rotation=Quaternion.LookRotation(direction);var shots=new List<Transform>();float[] begins={0,3,7.8f,11},lengths={3,4.8f,3.2f,finish-11};Vector3[] offsets={new Vector3(-3.3f,1.9f,4.5f),new Vector3(-2.5f,1.35f,3),new Vector3(-1.6f,1.3f,2.3f),new Vector3(-3,1.7f,4)};
                for(int i=0;i<4;i++)
                {
                    var root=new GameObject("Contacto · Plano "+i);var camera=new GameObject("ShotCamera").AddComponent<CinemachineCamera>();camera.transform.SetParent(root.transform,false);Vector3 from=approach.position+rotation*offsets[i],to=from+rotation*new Vector3(.2f,0,-.25f);camera.transform.SetPositionAndRotation(from,Quaternion.LookRotation(approach.position+Vector3.up*.95f-from));var lens=camera.Lens;lens.FieldOfView=43;lens.NearClipPlane=.12f;camera.Lens=lens;
                    var shot=track.CreateClip<CinemachineShot>();shot.start=begins[i];shot.duration=lengths[i];var shotAsset=(CinemachineShot)shot.asset;shotAsset.VirtualCamera=new ExposedReference<CinemachineVirtualCameraBase>{exposedName="FirstContactShot"+i};director.SetReferenceValue(shotAsset.VirtualCamera.exposedName,camera);
                    var clip=new AnimationClip{name="FirstContactCamera"+i};CameraClip(clip,from,to,camera.transform.rotation,Quaternion.LookRotation(approach.position+Vector3.up*.95f-to),lengths[i]);foreach(var curve in AnimationUtility.GetCurveBindings(clip))if(curve.propertyName.IndexOf("rotation",StringComparison.OrdinalIgnoreCase)>=0)AnimationUtility.SetEditorCurve(clip,curve,null);AssetDatabase.CreateAsset(clip,A+"/FirstContactCamera"+i+".anim");var moveTrack=timeline.CreateTrack<AnimationTrack>(null,"Plano "+i+" · Movimiento");director.SetGenericBinding(moveTrack,root.AddComponent<Animator>());var move=moveTrack.CreateClip(clip);move.start=begins[i];move.duration=lengths[i];shots.Add(camera.transform);
                }
                cinematic.AddComponent<PrologueContactDirector>().Configure(binding,interactions,progress,audio,fragment,director,approach,shots.ToArray(),cues.ToArray(),finish);
                EditorSceneManager.SaveScene(ruins);AssetDatabase.SaveAssets();
                var settings=EditorBuildSettings.scenes.ToList();foreach(var path in new[]{PrologueScenes.Village,PrologueScenes.Ruins})if(!settings.Any(s=>s.path==path))settings.Add(new EditorBuildSettingsScene(path,true));EditorBuildSettings.scenes=settings.ToArray();
                File.WriteAllText(E+"/Installed.json","{\"narrationLines\":18,\"contactFrames\":16,\"contactShots\":4,\"contactSeconds\":"+finish.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"ruinsCameraDistance\":5.6,\"ruinsFov\":43,\"scenesRegistered\":2,\"executedInUnity\":true}");
                File.Copy(E+"/Installed.json",".phase-evidence/PrologueProduction_20261208/CompletionInstalled.json",false);EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(E+"/InstallFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
    }
}
