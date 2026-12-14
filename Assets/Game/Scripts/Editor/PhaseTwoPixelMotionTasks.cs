using System;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Edrath.Editor
{
    public static partial class PhaseOneEditorTasks
    {
        public const string PixelMotionScene = "Assets/Scenes/ArtTests/Phase2PixelMotionProbe.unity";
        private const string MotionAssets = "Assets/Game/Art/Phase2PixelMotion";
        private const string MotionEvidence = "Docs/Verification/Phase2PixelMotion";

        [InitializeOnLoadMethod] private static void RegisterMotionInbox()
        {
            if (!AssetDatabase.IsAssetImportWorkerProcess()) EditorApplication.update += MotionPoll;
        }
        private static void MotionPoll()
        {
            const string path = "Temp/EdrathMotionRequest.json";
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || !File.Exists(path) || !string.IsNullOrEmpty(SessionState.GetString("Edrath.Camera.Tests", ""))) return;
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(path));
            if (request == null || string.IsNullOrEmpty(request.runId) || request.runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            File.Move(path, "Temp/EdrathMotionRequest_" + request.runId + ".json");
            bool success = true; string message = "Completed";
            try
            {
                switch (request.command)
                {
                    case "setup": SetupPixelMotion(); break;
                    case "edit-tests": StartCameraTests(false, request.runId, MotionEvidence); break;
                    case "play-tests": StartCameraTests(true, request.runId, MotionEvidence); break;
                    case "status": break;
                    case "repair-new-clips": RepairMotionClipTiming(); break;
                    case "cleanup-test-view-sizes":
                        var editorAssembly = typeof(UnityEditor.Editor).Assembly;
                        var sizesType = editorAssembly.GetType("UnityEditor.GameViewSizes");
                        var sizes = sizesType.BaseType.GetProperty("instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static).GetValue(null);
                        var group = sizesType.GetProperty("currentGroup").GetValue(sizes);
                        var gt = group.GetType();
                        int first = (int)gt.GetMethod("GetBuiltinCount").Invoke(group, null);
                        int count = (int)gt.GetMethod("GetTotalCount").Invoke(group, null);
                        for (int i = count - 1; i >= first; i--)
                        {
                            var entry = gt.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                            if ((string)entry.GetType().GetProperty("baseText").GetValue(entry) == "Edrath temporary pixel verification")
                                gt.GetMethod("RemoveCustomSize").Invoke(group, new object[] { i });
                        }
                        break;
                    case "view-info":
                        Directory.CreateDirectory(MotionEvidence);
                        var assembly = typeof(UnityEditor.Editor).Assembly;
                        File.WriteAllText(MotionEvidence + "/GameViewApi.txt", string.Join("\n", new[] { "UnityEditor.GameViewSizes", "UnityEditor.GameViewSize", "UnityEditor.GameViewSizeGroup", "UnityEditor.GameView" }.Select(name => {
                            var type = assembly.GetType(name);
                            return name + "\n" + string.Join("\n", type.GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static).Select(m => m.ToString()).ToArray());
                        }).ToArray()));
                        break;
                    default: throw new InvalidOperationException("Unknown motion command.");
                }
            }
            catch (Exception ex) { success = false; message = ex.ToString(); Debug.LogException(ex); }
            Directory.CreateDirectory(MotionEvidence);
            File.WriteAllText(MotionEvidence + "/" + request.runId + ".json", JsonUtility.ToJson(new Result {
                command = request.command, runId = request.runId, success = success, message = message,
                utc = DateTime.UtcNow.ToString("O"), unityVersion = Application.unityVersion,
                isPlaying = EditorApplication.isPlaying, isCompiling = EditorApplication.isCompiling,
                playModeStartScene = EditorSceneManager.playModeStartScene == null ? "" : AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
                logPath = Application.consoleLogPath, buildTarget = EditorUserBuildSettings.activeBuildTarget.ToString() }, true));
        }

        [MenuItem("Tools/El Ultimo Mandato/Pixel Art/Crear ensayo animado v002 (una vez)")]
        private static void SetupPixelMotion()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
            if (File.Exists(PixelMotionScene)) throw new IOException("Refusing to replace the existing motion scene.");
            PixelFolder(MotionAssets + "/Clips");
            var frames = new Sprite[192];
            foreach (PixelGait gait in Enum.GetValues(typeof(PixelGait))) for (int d = 0; d < 8; d++) for (int f = 0; f < 8; f++)
            {
                string path = MotionAssets + "/MotionFrames/" + PixelMotionSet.State(gait, d) + "_" + f + ".png";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spritePixelsPerUnit = 64;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = new Vector2(.5f, .125f); importer.SetTextureSettings(settings);
                importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.isReadable = true;
                importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
                frames[(int)gait * 64 + d * 8 + f] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (frames[(int)gait * 64 + d * 8 + f] == null) throw new InvalidDataException("Native single sprite import failed: " + path);
            }
            var controller = AnimatorController.CreateAnimatorControllerAtPath(MotionAssets + "/PixelMotion.controller");
            foreach (PixelGait gait in Enum.GetValues(typeof(PixelGait))) for (int d = 0; d < 8; d++)
            {
                string name = PixelMotionSet.State(gait, d); float fps = gait == PixelGait.Idle ? 5 : gait == PixelGait.Walk ? 10 : 14;
                var clip = new AnimationClip { name = name, frameRate = fps };
                // Unity includes the final sprite key for one sample interval. Eight keys are one eight-frame cycle.
                var keys = new ObjectReferenceKeyframe[8];
                for (int f = 0; f < 8; f++) keys[f] = new ObjectReferenceKeyframe { time = f / fps, value = frames[(int)gait * 64 + d * 8 + f] };
                AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
                var clipSettings = AnimationUtility.GetAnimationClipSettings(clip); clipSettings.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
                AssetDatabase.CreateAsset(clip, MotionAssets + "/Clips/" + name + ".anim");
                controller.layers[0].stateMachine.AddState(name).motion = clip;
            }
            var motion = ScriptableObject.CreateInstance<PixelMotionSet>(); motion.Frames = frames; motion.Controller = controller;
            AssetDatabase.CreateAsset(motion, MotionAssets + "/PixelMotion.asset");
            var shadowShader = Shader.Find("Edrath/Diagnostic/PixelContactShadow");
            if (shadowShader == null) throw new InvalidOperationException("Shadow shader unavailable.");
            var material = new Material(shadowShader) { name = "PixelContactShadow" };
            AssetDatabase.CreateAsset(material, MotionAssets + "/PixelContactShadow.mat");
            if (!AssetDatabase.CopyAsset(PixelProbeScene, PixelMotionScene)) throw new IOException("Could not copy v001 diagnostic scene.");
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(PixelMotionScene, OpenSceneMode.Additive);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)).ToArray();
                var old = all.OfType<PixelArtProbeAvatar>().Single(); var rig = all.OfType<ThirdPersonCameraRig>().Single();
                old.enabled = false;
                var animator = old.gameObject.AddComponent<Animator>();
                var avatar = old.gameObject.AddComponent<PixelMotionAvatar>(); avatar.Configure(old.Actor, rig.Output, old.Portrait, animator, motion);
                rig.Output.gameObject.AddComponent<IntegerPixelPresentation>();
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); quad.name = "ContactShadow_PresentationOnly";
                UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.transform.SetParent(old.Actor.transform, false); var renderer = quad.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
                var shadow = quad.AddComponent<PixelContactShadow>(); shadow.Configure(old.Actor, renderer);
                FindNamed(scene, "ProtagonistTitle").GetComponent<Text>().text = "PIXEL ART v002 - PROTOTIPO\nReposo / caminar / correr - ocho vistas\nWASD: entrada completa | stick: analogico";
                Physics.SyncTransforms(); rig.SnapToTarget(); avatar.Present(0); shadow.Refresh();
                EditorSceneManager.SaveScene(scene);
            }
            finally { EditorSceneManager.CloseScene(scene, true); if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous); }
            AssetDatabase.SaveAssets();
        }

        private static void RepairMotionClipTiming()
        {
            var set = AssetDatabase.LoadAssetAtPath<PixelMotionSet>(MotionAssets + "/PixelMotion.asset");
            foreach (PixelGait gait in Enum.GetValues(typeof(PixelGait))) for (int d = 0; d < 8; d++)
            {
                string p = MotionAssets + "/Clips/" + PixelMotionSet.State(gait, d) + ".anim";
                string archived = MotionEvidence + "/PreviousClips/" + Path.GetFileName(p);
                Directory.CreateDirectory(Path.GetDirectoryName(archived)); if (!File.Exists(archived)) File.Copy(p, archived);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(p);
                float fps = gait == PixelGait.Idle ? 5 : gait == PixelGait.Walk ? 10 : 14;
                var keys = new ObjectReferenceKeyframe[8];
                for (int f = 0; f < 8; f++) keys[f] = new ObjectReferenceKeyframe { time = f / fps, value = set.Frame(gait, d, f) };
                AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
                var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = true;
                settings.startTime = 0; settings.stopTime = 8 / fps; AnimationUtility.SetAnimationClipSettings(clip, settings);
                EditorUtility.SetDirty(clip);
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/El Ultimo Mandato/Pixel Art/Probar v002 en Play")]
        private static void PreviewPixelMotion()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            // Keep the user's start-scene policy recoverable; do not edit build settings or Boot.
            string old = EditorSceneManager.playModeStartScene == null ? "" : AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene);
            SessionState.SetString("Edrath.MotionPreview.PreviousStart", old);
            SessionState.SetBool("Edrath.MotionPreview.Active", true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(PixelMotionScene);
            EditorApplication.playModeStateChanged -= RestoreMotionPreview;
            EditorApplication.playModeStateChanged += RestoreMotionPreview;
            EditorApplication.isPlaying = true;
        }
        [InitializeOnLoadMethod] private static void RegisterPreviewRestore() => EditorApplication.playModeStateChanged += RestoreMotionPreview;
        private static void RestoreMotionPreview(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool("Edrath.MotionPreview.Active", false)) return;
            string path = SessionState.GetString("Edrath.MotionPreview.PreviousStart", "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            SessionState.EraseBool("Edrath.MotionPreview.Active");
        }
    }
}
