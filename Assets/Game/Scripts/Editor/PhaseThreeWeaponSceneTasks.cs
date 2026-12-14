using System;
using System.Linq;
using Edrath.ArtTests;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    public static partial class PhaseThreeWeaponsTasks
    {
        private static void Reference(UnityEngine.Object subject, string field, UnityEngine.Object value)
        { var serialized = new SerializedObject(subject); var property = serialized.FindProperty(field); if (property == null) throw new ArgumentException(field); property.objectReferenceValue = value; serialized.ApplyModifiedPropertiesWithoutUndo(); }
        private static void SetupPrototype()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save the open scene before composition.");
            const string path = "Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var combat = root.GetComponent<WeaponCombat>() ?? root.AddComponent<WeaponCombat>();
                var bridge = root.GetComponent<WeaponAnimationBridge>() ?? root.AddComponent<WeaponAnimationBridge>();
                var origin = root.transform.Find("WeaponAimOrigin"); if (origin == null) { origin = new GameObject("WeaponAimOrigin").transform; origin.SetParent(root.transform, false); }
                var catalogue = AssetDatabase.LoadAssetAtPath<WeaponCatalogue>(CataloguePath); var visuals = AssetDatabase.LoadAssetAtPath<WeaponVisualSet>(VisualPath); var fx = AssetDatabase.LoadAssetAtPath<WeaponFxLibrary>(FxPath);
                if (catalogue == null || visuals == null || fx == null) throw new InvalidOperationException("Weapon assets must be imported first.");
                origin.localPosition = Vector3.up * (root.GetComponent<ProtagonistController>().Settings.Height * catalogue.MuzzleHeightFraction);
                Reference(combat, "catalogue", catalogue); Reference(combat, "effects", fx); Reference(combat, "aimOrigin", origin); Reference(bridge, "visuals", visuals);
                var avatar = root.GetComponent<PixelMotionAvatar>(); Reference(avatar, "additionalController", visuals.Controller);
                avatar.Animator.runtimeAnimatorController = visuals.Controller;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/PrototypeRoom.unity", OpenSceneMode.Single);
            var binding = UnityEngine.Object.FindAnyObjectByType<ProtagonistSceneBinding>(); var input = UnityEngine.Object.FindAnyObjectByType<GameplayInputReader>();
            if (binding == null || input == null || binding.Player.GetComponent<WeaponCombat>() == null) throw new InvalidOperationException("Prototype binding readback failed.");
            Reference(input, "aimOrigin", binding.Player.transform.Find("WeaponAimOrigin"));
            var title = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<UnityEngine.UI.Text>(true)).Single(t => t.name == "ProtagonistTitle");
            title.fontSize = 18; title.text = "ARMAS · P0 | WASD / stick\nClic: básico · derecho: carga · Q: especial\nEspacio: esquiva · Mayús: bloqueo · R: trampa";
            title.enabled = false; // Replaced by the same responsive HUD canvas as the weapon controls.
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            if (new SerializedObject(input).FindProperty("aimOrigin").objectReferenceValue == binding.Player.transform) throw new InvalidOperationException("Aim origin still uses feet.");
        }
    }
}
