using System;
using System.IO;
using Edrath.CameraSystem;
using Edrath.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    public static partial class PhaseOneEditorTasks
    {
        private static void ConfigureCamera()
        {
            var original = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(PhaseOneScenes.PrototypeRoom, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                if (GameObject.Find("CameraTarget") != null) throw new InvalidOperationException("Camera stage already exists.");
                var target = new GameObject("CameraTarget").transform;
                var cameraObject = new GameObject("Main Camera", typeof(UnityEngine.Camera), typeof(AudioListener), typeof(OrthographicFollowRig));
                cameraObject.tag = "MainCamera";
                var output = cameraObject.GetComponent<UnityEngine.Camera>();
                output.clearFlags = CameraClearFlags.SolidColor;
                output.backgroundColor = new Color(0.025f, 0.03f, 0.045f);
                cameraObject.GetComponent<OrthographicFollowRig>().Bind(target);
                var light = new GameObject("Directional Light", typeof(Light)).GetComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(50, -30, 0);
                light.intensity = 1.5f;
                light.shadows = LightShadows.Soft;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.28f, 0.3f, 0.38f);
                var floor = Material("Phase1_Floor", new Color(0.16f, 0.18f, 0.22f));
                var stone = Material("Phase1_Stone", new Color(0.29f, 0.31f, 0.36f));
                var rest = Material("Phase1_Rest", new Color(0.48f, 0.32f, 0.16f));
                Box("Floor", new Vector3(0, -0.2f, 0), new Vector3(24, 0.4f, 18), floor);
                Box("NorthWall", new Vector3(0, 0.6f, 8.5f), new Vector3(24, 1.2f, 0.5f), stone);
                Box("WestPillar", new Vector3(-8, 1.5f, 3), new Vector3(1.2f, 3, 1.2f), stone);
                Box("EastPillar", new Vector3(8, 1.5f, 3), new Vector3(1.2f, 3, 1.2f), stone);
                Box("RestPointMarker", new Vector3(0, 0.35f, 0), new Vector3(2, 0.7f, 2), rest);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            // A reference aspect, not a forced fullscreen resolution or a balance value.
            AssetDatabase.SaveAssets();
        }

        private static UnityEngine.Material Material(string name, Color color)
        {
            string path = "Assets/Game/Art/Environment/" + name + ".mat";
            if (File.Exists(path)) throw new IOException("Material already exists: " + path);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("Existing URP Lit shader unavailable.");
            var material = new UnityEngine.Material(shader) {name = name};
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject Box(string name, Vector3 position, Vector3 scale, UnityEngine.Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.position = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }
    }
}
