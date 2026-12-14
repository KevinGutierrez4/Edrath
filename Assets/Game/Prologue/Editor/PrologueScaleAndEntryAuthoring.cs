using System;
using System.IO;
using Edrath.ArtTests;
using Edrath.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.Prologue.Editor
{
    public static class PrologueScaleAndEntryAuthoring
    {
        public static void Install()
        {
            const string evidence = ".phase-evidence/PrologueProduction_20261208";
            try
            {
                if(File.Exists(evidence+"/ScaleAndEntryInstalled.json")) throw new Exception("Preserve installation receipt");
                foreach(var path in new[]{PrologueScenes.Village,PrologueScenes.Ruins})
                {
                    var scene = EditorSceneManager.OpenScene(path);
                    var actor = UnityEngine.Object.FindAnyObjectByType<ProtagonistController>();
                    if(actor == null) throw new Exception("Prologue actor missing: "+path);
                    var avatar = actor.GetComponent<PixelMotionAvatar>();
                    var serialized = new SerializedObject(avatar);
                    serialized.FindProperty("preserveWorldScale").boolValue = true;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    if(actor.GetComponent<PrologueOriginalAppearance>() == null) actor.gameObject.AddComponent<PrologueOriginalAppearance>();
                    if(path == PrologueScenes.Village)
                    {
                        var opening = UnityEngine.Object.FindAnyObjectByType<PrologueOpeningPerformance>();
                        if(opening == null || UnityEngine.Object.FindAnyObjectByType<PrologueEntryTransition>() != null) throw new Exception("Unexpected entry state");
                        new GameObject("Prólogo · Continuidad al interior").AddComponent<PrologueEntryTransition>().Configure(opening);
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene not saved");
                }
                AssetDatabase.SaveAssets();
                File.WriteAllText(evidence+"/ScaleAndEntryInstalled.json","{\"fixedWorldScaleScenes\":2,\"originalWardrobeScenes\":2,\"villageEntryConnected\":true,\"buildSettingsChanged\":false}");
                EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(evidence+"/ScaleAndEntry/InstallFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
    }
}
