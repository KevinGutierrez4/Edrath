using System;
using System.IO;
using System.Linq;
using Edrath.Weapons;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Edrath.Editor
{
    public static partial class PhaseThreeWeaponsTasks
    {
        internal static void RestoreMotionScene()
        {
            const string path="Assets/Scenes/PrototypeRoom.unity";
            string before=File.ReadAllText(".phase-backups/MotionArtifactsBefore_20261104_01/"+path);
            if(before.Contains("propertyPath: CollisionMask.m_Bits")||!before.Contains("m_StreamingVersion: 0"))throw new InvalidOperationException("Original scene differs from the known cleanup baseline.");
            if(!File.Exists(".phase-backups/MotionArtifactsSavedEditorScene_20261104_01/PrototypeRoom.unity"))throw new InvalidOperationException("Saved Editor snapshot missing.");
            Selection.activeObject=null;
            var scene=EditorSceneManager.GetActiveScene();if(scene.path!=path)scene=EditorSceneManager.OpenScene(path);
            var world=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WeaponWorld>(true)).Single();
            if(world.CollisionMask.value!=307&&world.CollisionMask.value!=UnityEngine.Physics.DefaultRaycastLayers)throw new InvalidOperationException("Unrecognized mask change; preserving current state.");
            var property=new SerializedObject(world).FindProperty("CollisionMask");
            if(property.prefabOverride)PrefabUtility.RevertPropertyOverride(property,InteractionMode.AutomatedAction);
            var camera=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CinemachineCamera>(true)).Single();
            var serialized=new SerializedObject(camera);var version=serialized.FindProperty("m_StreamingVersion");if(version==null)throw new InvalidOperationException("Camera serialization field missing.");
            version.intValue=0;serialized.ApplyModifiedPropertiesWithoutUndo();
            if(world.CollisionMask.value!=UnityEngine.Physics.DefaultRaycastLayers)throw new InvalidOperationException("Original collision mask not restored.");
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene restore did not save.");AssetDatabase.SaveAssets();
        }
    }
}
