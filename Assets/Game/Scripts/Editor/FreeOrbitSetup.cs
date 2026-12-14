using System;
using System.IO;
using System.Linq;
using Edrath.CameraSystem;
using Edrath.Player;
using Edrath.Weapons;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.Editor
{
    internal static class FreeOrbitSetup
    {
        internal const string ProfilePath="Assets/Game/Data/Camera/ThirdPersonOrbitSettings.asset";
        internal static void Configure(string evidence)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Clean stopped compiled Editor required.");
            const string path="Assets/Scenes/PrototypeRoom.unity",backup=".phase-backups/VisualAuditOrbitActivation_20261107_01/";
            var current=EditorSceneManager.GetActiveScene();if(current.isDirty)throw new InvalidOperationException("Unsaved scene must be preserved.");
            string before=File.ReadAllText(path);if(before!=File.ReadAllText(backup+path))throw new InvalidOperationException("Scene changed after activation backup.");
            if(AssetDatabase.LoadAssetAtPath<ThirdPersonOrbitSettings>(ProfilePath)!=null)throw new InvalidOperationException("Orbit profile already exists; inspect it instead of configuring twice.");
            var scene=current.path==path?current:EditorSceneManager.OpenScene(path);
            var binding=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ProtagonistSceneBinding>(true)).Single();
            var settings=ScriptableObject.CreateInstance<ThirdPersonOrbitSettings>();settings.Distance=binding.CameraRig.Settings.Distance;settings.Height=binding.CameraRig.Settings.Height;settings.InitialPitch=binding.CameraRig.Settings.Inclination;settings.Validate();
            AssetDatabase.CreateAsset(settings,ProfilePath);AssetDatabase.SaveAssetIfDirty(settings);
            var serialized=new SerializedObject(binding);var field=serialized.FindProperty("orbitProfile");if(field==null||field.objectReferenceValue!=null)throw new InvalidOperationException("Unexpected binding state.");
            field.objectReferenceValue=settings;serialized.ApplyModifiedPropertiesWithoutUndo();
            // These two editor-normalized values are known residues from the unchanged
            // baseline. Preserve them through APIs before saving the one intended field.
            var world=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WeaponWorld>(true)).Single();
            if(world.CollisionMask.value!=307&&world.CollisionMask.value!=Physics.DefaultRaycastLayers)throw new InvalidOperationException("Unexpected collision mask.");
            var mask=new SerializedObject(world).FindProperty("CollisionMask");if(mask.prefabOverride)PrefabUtility.RevertPropertyOverride(mask,InteractionMode.AutomatedAction);
            var camera=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CinemachineCamera>(true)).Single();
            var cm=new SerializedObject(camera);cm.FindProperty("m_StreamingVersion").intValue=0;cm.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Orbit scene did not save.");
            string after=File.ReadAllText(path),guid=AssetDatabase.AssetPathToGUID(ProfilePath);
            string inserted="  orbitProfile: {fileID: 11400000, guid: "+guid+", type: 2}";
            string reconstructed=after.Replace(inserted+"\r\n","").Replace(inserted+"\n","");
            File.WriteAllText(evidence+"/scene-before.txt",before);File.WriteAllText(evidence+"/scene-after.txt",after);
            File.WriteAllText(evidence+"/profile.json",EditorJsonUtility.ToJson(settings,true));
            bool exact=reconstructed==before;File.WriteAllText(evidence+"/preservation.json","{\"onlyOrbitProfileAdded\":"+exact.ToString().ToLowerInvariant()+",\"profileGuid\":\""+guid+"\"}");
            if(!exact)throw new InvalidOperationException("Scene contains other serialization differences; inspect saved before/after and restore only incidental fields through APIs.");
        }
    }
}
