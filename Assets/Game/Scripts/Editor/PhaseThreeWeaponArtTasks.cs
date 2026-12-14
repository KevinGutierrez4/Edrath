using System;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Weapons;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Edrath.Editor
{
    public static partial class PhaseThreeWeaponsTasks
    {
        private const string Art = "Assets/Game/Art/Phase3Weapons_v001";
        public const string VisualPath = "Assets/Game/Resources/WeaponVisualSet.asset", FxPath = "Assets/Game/Resources/WeaponFxLibrary.asset";
        [Serializable] private sealed class ArtMeta { public FrameMeta[] frames; public ClipMeta[] clips; }
        [Serializable] private sealed class FrameMeta { public string weapon, path; public int direction, pose; public float[] head; }
        [Serializable] private sealed class ClipMeta { public string weapon, move, state; public int direction; public string[] frames; }
        private static void ImportSprites(FrameMeta[] frames, Vector2 pivot)
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var frame in frames)
                {
                    var importer = AssetImporter.GetAtPath(frame.path) as TextureImporter;
                    if (importer == null) throw new FileNotFoundException(frame.path);
                    importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spritePixelsPerUnit = 64;
                    var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = pivot; settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
                    importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed; importer.isReadable = true; importer.alphaIsTransparency = true;
                    importer.npotScale = TextureImporterNPOTScale.None; importer.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }
        private static void SetupArt()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var poses = JsonUtility.FromJson<ArtMeta>(File.ReadAllText(Art + "/poses.json")); var gear = JsonUtility.FromJson<ArtMeta>(File.ReadAllText(Art + "/equipment.json"));
            if (poses.frames.Length != 256 || poses.clips.Length != 96 || gear.frames.Length != 32) throw new InvalidDataException("Registered art set incomplete.");
            ImportSprites(poses.frames, new Vector2(.5f, 20f / 192)); ImportSprites(gear.frames, new Vector2(.5f, .5f));
            Directory.CreateDirectory(Art + "/Clips"); Directory.CreateDirectory(Art + "/Sounds"); Directory.CreateDirectory(Art + "/Materials"); AssetDatabase.Refresh();
            var visuals = AssetDatabase.LoadAssetAtPath<WeaponVisualSet>(VisualPath);
            if (visuals == null) { visuals = ScriptableObject.CreateInstance<WeaponVisualSet>(); AssetDatabase.CreateAsset(visuals, VisualPath); }
            foreach (var frame in poses.frames)
            {
                int kind = (int)Enum.Parse(typeof(WeaponKind), frame.weapon), index = (kind * 8 + frame.direction) * 8 + frame.pose;
                visuals.Poses[index] = AssetDatabase.LoadAssetAtPath<Sprite>(frame.path); visuals.HeadLandmarks[index] = new Vector2(frame.head[0], frame.head[1]);
            }
            foreach (var frame in gear.frames)
            {
                var carry = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Game/Art/CodexCarry/{frame.weapon}_{frame.direction}.png");
                visuals.Equipment[(int)Enum.Parse(typeof(WeaponKind), frame.weapon) * 8 + frame.direction] =
                    carry != null ? carry : AssetDatabase.LoadAssetAtPath<Sprite>(frame.path);
            }
            string controllerPath = Art + "/WeaponPresentation.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            var original = AssetDatabase.LoadAssetAtPath<PixelActionSet>("Assets/Game/Art/Phase2Actions_v003/PixelActions.asset");
            foreach (var clip in original.Controller.animationClips.Distinct()) AddState(machine, clip.name, clip);
            foreach (var entry in poses.clips)
            {
                var frames = entry.frames.Select(AssetDatabase.LoadAssetAtPath<Sprite>).ToArray(); var clip = CreatePoseClip(entry.state, frames);
                AddState(machine, entry.state, clip);
            }
            foreach (var kind in new[] { WeaponKind.Staff, WeaponKind.Bow }) for (int d = 0; d < 8; d++)
            {
                string state = WeaponVisualSet.ChargeState(kind, d); var clip = CreatePoseClip(state, new[] { visuals.Pose(kind, d, 3) }); AddState(machine, state, clip);
            }
            visuals.Controller = controller; EditorUtility.SetDirty(visuals); EditorUtility.SetDirty(controller);
            SetupEffects(); AssetDatabase.SaveAssets();
            if (visuals.Poses.Any(p => p == null) || visuals.Equipment.Any(p => p == null) || visuals.Controller.animationClips.Distinct().Count() != 168)
                throw new InvalidDataException("Weapon presentation readback expected 256 poses, 32 equipment and 168 total clips.");
        }
        private static void AddState(AnimatorStateMachine machine, string name, AnimationClip clip)
        { var state = machine.states.FirstOrDefault(s => s.state.name == name).state ?? machine.AddState(name); state.motion = clip; }
        private static AnimationClip CreatePoseClip(string name, Sprite[] frames)
        {
            if (frames.Any(p => p == null)) throw new InvalidDataException("Missing sprite for " + name);
            string path = Art + "/Clips/" + name + ".anim"; var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) { clip = new AnimationClip { name = name, frameRate = 16 }; AssetDatabase.CreateAsset(clip, path); }
            var keys = frames.Select((sprite, i) => new ObjectReferenceKeyframe { time = i / 16f, value = sprite }).ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = false; settings.startTime = 0; settings.stopTime = .5f;
            AnimationUtility.SetAnimationClipSettings(clip, settings); EditorUtility.SetDirty(clip); return clip;
        }
        private static void SetupEffects()
        {
            var fx = AssetDatabase.LoadAssetAtPath<WeaponFxLibrary>(FxPath);
            if (fx == null) { fx = ScriptableObject.CreateInstance<WeaponFxLibrary>(); AssetDatabase.CreateAsset(fx, FxPath); }
            var colours = new[] { "#417886", "#916C49", "#B1BBA4", "#674B38" };
            for (int kind = 0; kind < 4; kind++)
            {
                string materialPath = Art + "/Materials/" + (WeaponKind)kind + "_P0.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Unlit"); if (shader == null) throw new InvalidOperationException("URP Unlit shader missing.");
                    material = new Material(shader) { name = ((WeaponKind)kind) + "_P0" }; ColorUtility.TryParseHtmlString(colours[kind], out var colour); material.SetColor("_BaseColor", colour);
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                fx.Materials[kind] = material;
                foreach (var move in new[] { WeaponMove.Basic, WeaponMove.Strong, WeaponMove.Special }) fx.Sounds[kind * 3 + (int)move] = ImportSound((WeaponKind)kind, move);
            }
            fx.Sounds[12] = ImportSound(WeaponKind.Bow, WeaponMove.Trap); EditorUtility.SetDirty(fx);
        }
        private static AudioClip ImportSound(WeaponKind kind, WeaponMove move)
        {
            string path = Art + "/Sounds/" + kind + "_" + move + "_P0.wav";
            if (!File.Exists(path))
            {
                var generated = WeaponAudioSynth.Create(kind, move);
                try { WriteWave(path, generated); } finally { UnityEngine.Object.DestroyImmediate(generated); }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport); var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            importer.forceToMono = true; importer.loadInBackground = false;
            var settings = importer.defaultSampleSettings; settings.loadType = AudioClipLoadType.DecompressOnLoad; settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.preloadAudioData = true; settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; importer.defaultSampleSettings = settings; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        private static void WriteWave(string path, AudioClip clip)
        {
            var samples = new float[clip.samples * clip.channels]; clip.GetData(samples, 0);
            using (var stream = File.Create(path)) using (var writer = new BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + samples.Length * 2); writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16); writer.Write((short)1); writer.Write((short)clip.channels); writer.Write(clip.frequency); writer.Write(clip.frequency * clip.channels * 2);
                writer.Write((short)(clip.channels * 2)); writer.Write((short)16); writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(samples.Length * 2);
                foreach (float sample in samples) writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(sample, -1, 1) * 32767));
            }
        }
    }
}
