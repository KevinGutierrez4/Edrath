using System;
using System.IO;
using Edrath.Core;
using Edrath.InputSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    public static partial class PhaseOneEditorTasks
    {
        public const string InputAssetPath = "Assets/InputSystem_Actions.inputactions";
        private static void ConfigureInput()
        {
            var input = InputActionAsset.FromJson(File.ReadAllText(InputAssetPath));
            try
            {
                if (input.FindActionMap(GameplayInputReader.MapName) != null)
                    throw new InvalidOperationException("Gameplay input map already exists.");
                var map = input.AddActionMap(GameplayInputReader.MapName);
                var move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
                move.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/w", "Keyboard&Mouse").With("Down", "<Keyboard>/s", "Keyboard&Mouse")
                    .With("Left", "<Keyboard>/a", "Keyboard&Mouse").With("Right", "<Keyboard>/d", "Keyboard&Mouse");
                move.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/upArrow", "Keyboard&Mouse").With("Down", "<Keyboard>/downArrow", "Keyboard&Mouse")
                    .With("Left", "<Keyboard>/leftArrow", "Keyboard&Mouse").With("Right", "<Keyboard>/rightArrow", "Keyboard&Mouse");
                move.AddBinding("<Gamepad>/leftStick", groups: "Gamepad");
                map.AddAction("AimPointer", InputActionType.PassThrough, expectedControlLayout: "Vector2")
                    .AddBinding("<Mouse>/position", groups: "Keyboard&Mouse");
                map.AddAction("AimStick", InputActionType.Value, expectedControlLayout: "Vector2")
                    .AddBinding("<Gamepad>/rightStick", groups: "Gamepad");
                AddButton(map, "AttackBasic", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
                AddButton(map, "AttackStrong", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
                AddButton(map, "Dodge", "<Keyboard>/space", "<Gamepad>/buttonEast");
                AddButton(map, "Block", "<Keyboard>/leftShift", "<Gamepad>/leftShoulder");
                AddButton(map, "Special", "<Keyboard>/q", "<Gamepad>/rightShoulder");
                AddButton(map, "UseItem", "<Keyboard>/r", "<Gamepad>/buttonNorth");
                AddButton(map, "Interact", "<Keyboard>/e", "<Gamepad>/buttonSouth");
                AddButton(map, "Pause", "<Keyboard>/escape", "<Gamepad>/start");
                File.WriteAllText(InputAssetPath, input.ToJson());
            }
            finally { UnityEngine.Object.DestroyImmediate(input); }
            AssetDatabase.ImportAsset(InputAssetPath, ImportAssetOptions.ForceUpdate);
            var original = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(PhaseOneScenes.PrototypeRoom, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var root = new GameObject("InputRoot");
                var reader = root.AddComponent<GameplayInputReader>();
                var serialized = new SerializedObject(reader);
                serialized.FindProperty("sourceActions").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);
                serialized.FindProperty("aimOrigin").objectReferenceValue = FindNamed(scene, "CameraTarget").transform;
                serialized.FindProperty("view").objectReferenceValue = FindComponent<UnityEngine.Camera>(scene);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
        }

        private static void AddButton(InputActionMap map, string name, string keyboard, string gamepad)
        {
            var action = map.AddAction(name, InputActionType.Button, expectedControlLayout: "Button");
            action.AddBinding(keyboard, groups: "Keyboard&Mouse");
            action.AddBinding(gamepad, groups: "Gamepad");
        }

        private static T FindComponent<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var result = root.GetComponentInChildren<T>(true);
                if (result != null) return result;
            }
            return null;
        }

        private static GameObject FindNamed(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    if (transform.name == name) return transform.gameObject;
            throw new InvalidOperationException("Missing scene object: " + name);
        }
    }
}
