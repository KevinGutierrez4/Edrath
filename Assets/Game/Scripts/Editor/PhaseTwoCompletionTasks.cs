using System;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;

namespace Edrath.Editor
{
    [InitializeOnLoad]
    public static class PhaseTwoCompletionTasks
    {
        private const string Inbox = "Temp/EdrathCompletionRequest.json";
        private const string Folder = "Assets/Game/Art/Phase2Actions_v003";
        [Serializable] private sealed class Request { public string command, runId; }
        [Serializable] private sealed class Result { public string command, runId, utc, message; public bool success; }
        static PhaseTwoCompletionTasks() { if (!AssetDatabase.IsAssetImportWorkerProcess()) EditorApplication.update += Poll; }
        private static void Poll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Inbox)) return;
            var r = JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));
            if (r == null || string.IsNullOrEmpty(r.runId) || r.runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            string evidence = "Docs/Verification/Phase2Completion/" + r.runId + ".json";
            if (File.Exists(evidence)) return;
            File.Move(Inbox, "Temp/EdrathCompletionRequest_" + r.runId + ".json");
            var result = new Result { command = r.command, runId = r.runId, utc = DateTime.UtcNow.ToString("O") };
            try
            {
                switch (r.command) { case "setup-actions": SetupActions(); break; default: throw new ArgumentException("Unknown completion task."); }
                result.success = true; result.message = "Read back action assets and protagonist composition.";
            }
            catch (Exception e) { result.message = e.ToString(); Debug.LogException(e); }
            Directory.CreateDirectory(Path.GetDirectoryName(evidence)); File.WriteAllText(evidence, JsonUtility.ToJson(result, true));
        }
        private static void SetupActions()
        {
            Directory.CreateDirectory(Folder + "/Clips"); Directory.CreateDirectory("Assets/Game/Data/Character"); AssetDatabase.Refresh();
            foreach (var action in PixelActionSet.Actions) for (int d = 0; d < 8; d++) for (int f = 0; f < 8; f++)
            {
                string path = Folder + "/Frames/" + PixelActionSet.State(action, d) + "_" + f + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new FileNotFoundException(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spritePixelsPerUnit = 64;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = new Vector2(.5f, .125f); importer.SetTextureSettings(settings);
                importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.isReadable = true;
                importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None; importer.SaveAndReimport();
            }
            var motion = AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");
            if (motion == null || motion.Controller == null || motion.Frames.Any(x => x == null)) throw new InvalidDataException("Original motion set incomplete.");
            var set = AssetDatabase.LoadAssetAtPath<PixelActionSet>(Folder + "/PixelActions.asset");
            if (set == null) { set = ScriptableObject.CreateInstance<PixelActionSet>(); AssetDatabase.CreateAsset(set, Folder + "/PixelActions.asset"); }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "/PixelPresentation.controller");
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(Folder + "/PixelPresentation.controller");
            var machine = controller.layers[0].stateMachine;
            foreach (var clip in motion.Controller.animationClips.Distinct())
            {
                var state = machine.states.FirstOrDefault(s => s.state.name == clip.name).state ?? machine.AddState(clip.name);
                state.motion = clip;
            }
            for (int a = 0; a < 4; a++) for (int d = 0; d < 8; d++)
            {
                string name = PixelActionSet.State(PixelActionSet.Actions[a], d), path = Folder + "/Clips/" + name + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null) { clip = new AnimationClip { name = name, frameRate = 16 }; AssetDatabase.CreateAsset(clip, path); }
                var keys = new ObjectReferenceKeyframe[8];
                for (int f = 0; f < 8; f++)
                {
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "/Frames/" + name + "_" + f + ".png");
                    if (sprite == null) throw new InvalidDataException("Imported sprite missing: " + name);
                    set.Frames[(a * 8 + d) * 8 + f] = sprite; keys[f] = new ObjectReferenceKeyframe { time = f / 16f, value = sprite };
                }
                AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
                var cs = AnimationUtility.GetAnimationClipSettings(clip); cs.loopTime = false; cs.startTime = 0; cs.stopTime = .5f; AnimationUtility.SetAnimationClipSettings(clip, cs);
                var state = machine.states.FirstOrDefault(s => s.state.name == name).state ?? machine.AddState(name); state.motion = clip;
                EditorUtility.SetDirty(clip);
            }
            set.Controller = controller; EditorUtility.SetDirty(set); EditorUtility.SetDirty(controller);
            const string profilePath = "Assets/Game/Data/Character/CharacterP0.asset";
            var profile = AssetDatabase.LoadAssetAtPath<CharacterGameplayProfile>(profilePath);
            if (profile == null) { profile = ScriptableObject.CreateInstance<CharacterGameplayProfile>(); AssetDatabase.CreateAsset(profile, profilePath); }
            profile.Validate();
            Directory.CreateDirectory("Assets/Game/Resources"); AssetDatabase.Refresh();
            const string libraryPath = "Assets/Game/Resources/CharacterVisualLibrary.asset";
            var library = AssetDatabase.LoadAssetAtPath<CharacterVisualLibrary>(libraryPath);
            if (library == null) { library = ScriptableObject.CreateInstance<CharacterVisualLibrary>(); AssetDatabase.CreateAsset(library, libraryPath); }
            library.Motion = motion; library.Actions = set; EditorUtility.SetDirty(library);
            const string prefab = "Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefab);
            try
            {
                var vitals = root.GetComponent<CharacterVitals>() ?? root.AddComponent<CharacterVitals>();
                var serialized = new SerializedObject(vitals); serialized.FindProperty("profile").objectReferenceValue = profile; serialized.ApplyModifiedPropertiesWithoutUndo();
                if (root.GetComponent<CharacterActions>() == null) root.AddComponent<CharacterActions>();
                if (root.GetComponent<CharacterAppearance>() == null) root.AddComponent<CharacterAppearance>();
                if (root.GetComponent<CharacterVoice>() == null) root.AddComponent<CharacterVoice>();
                root.GetComponent<PixelMotionAvatar>().ConfigureActions(set); PrefabUtility.SaveAsPrefabAsset(root, prefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            const string scenePath = "Assets/Scenes/PrototypeRoom.unity";
            var scene = SceneManager.GetSceneByPath(scenePath); bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                if (scene.isDirty) throw new InvalidOperationException("Prototype scene has pending edits; preserving them.");
                var binding = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Edrath.Player.ProtagonistSceneBinding>(true)).Single();
                if (binding.GetComponent<Edrath.UI.CharacterPrototypeHud>() == null) binding.gameObject.AddComponent<Edrath.UI.CharacterPrototypeHud>();
                EditorSceneManager.SaveScene(scene);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            AssetDatabase.SaveAssets();
            if (set.Frames.Length != 256 || set.Frames.Any(x => x == null) || controller.animationClips.Distinct().Count() != 56)
                throw new InvalidDataException("Presentation readback failed: expected 256 frames and 56 clips.");
        }
    }
}
