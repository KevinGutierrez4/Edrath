using System;
using System.IO;
using System.Linq;
using Edrath.Weapons;
using UnityEditor;
using UnityEngine;

namespace Edrath.Editor
{
    public static partial class PhaseThreeWeaponsTasks
    {
        // Input System's build processor temporarily preloads project-wide actions.
        // Restore only the exact known build residue, never remove user-added assets.
        private static void RestoreGripBuildPreload()
        {
            string original = File.ReadAllText(".phase-backups/WeaponGripsBefore_20261104_01/ProjectSettings/ProjectSettings.asset");
            if (!original.Contains("  preloadedAssets: []")) throw new InvalidOperationException("Original preload list was not empty.");
            var current = PlayerSettings.GetPreloadedAssets();
            if (current.Length > 1 || (current.Length == 1 && AssetDatabase.GetAssetPath(current[0]) != "Assets/InputSystem_Actions.inputactions"))
                throw new InvalidOperationException("Unexpected preloads: " + string.Join(",", current.Select(a => AssetDatabase.GetAssetPath(a))) + "; refusing cleanup.");
            // The package can restore memory while leaving the build-time disk snapshot.
            PlayerSettings.SetPreloadedAssets(Array.Empty<UnityEngine.Object>());
            foreach (var settings in Resources.FindObjectsOfTypeAll<PlayerSettings>()) EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            if (PlayerSettings.GetPreloadedAssets().Length != 0) throw new InvalidOperationException("Preload restoration failed.");
        }
        [Serializable] private sealed class GripAuthoring { public GripFrame[] frames; public GripBinding[] bindings; }
        [Serializable] private sealed class GripFrame { public string name, path, sha256; public int direction; public float[] left, right; public bool embedded; }
        [Serializable] private sealed class GripBinding { public string kind, path, hand; public int direction; public float[] grip; public float angle, scale; public bool mirror; }
        private static void SetupGrips()
        {
            string authoring=File.Exists("Docs/Verification/WeaponGrips/authoring-v7.json")?"Docs/Verification/WeaponGrips/authoring-v7.json":File.Exists("Docs/Verification/WeaponGrips/authoring-v6.json")?"Docs/Verification/WeaponGrips/authoring-v6.json":File.Exists("Docs/Verification/WeaponGrips/authoring-v5.json")?"Docs/Verification/WeaponGrips/authoring-v5.json":File.Exists("Docs/Verification/WeaponGrips/authoring-v4.json")?"Docs/Verification/WeaponGrips/authoring-v4.json":File.Exists("Docs/Verification/WeaponGrips/authoring-v3.json")?"Docs/Verification/WeaponGrips/authoring-v3.json":"Docs/Verification/WeaponGrips/authoring-v2.json";
            var data = JsonUtility.FromJson<GripAuthoring>(File.ReadAllText(authoring));
            if (data.frames.Length != 704 || data.bindings.Length != 32) throw new InvalidDataException("Incomplete socket authoring.");
            const string assetPath = "Assets/Game/Resources/WeaponGripLibrary.asset";
            var library = AssetDatabase.LoadAssetAtPath<WeaponGripLibrary>(assetPath);
            if (library == null) { library = ScriptableObject.CreateInstance<WeaponGripLibrary>(); AssetDatabase.CreateAsset(library, assetPath); }
            library.Frames = data.frames.Select(f => new HandSpriteFrame { Sprite = AssetDatabase.LoadAssetAtPath<Sprite>(f.path), Left = new Vector2(f.left[0], f.left[1]), Right = new Vector2(f.right[0], f.right[1]), Embedded = f.embedded }).ToArray();
            library.Bindings = data.bindings.Select(b => new WeaponHandBinding { Kind = (WeaponKind)Enum.Parse(typeof(WeaponKind), b.kind), Direction = b.direction, Grip = new Vector2(b.grip[0], b.grip[1]), Angle = b.angle, Scale = b.scale, Mirror = b.mirror, LeftHand = b.hand == "Left" }).ToArray();
            if (library.Frames.Any(f => f.Sprite == null)) throw new InvalidDataException("Missing source sprite."); EditorUtility.SetDirty(library); AssetDatabase.SaveAssets();
            const string prefab = "Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefab);
            try { var rig = root.GetComponent<WeaponHandSockets>() ?? root.AddComponent<WeaponHandSockets>(); Reference(rig, "grips", library); PrefabUtility.SaveAsPrefabAsset(root, prefab); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
