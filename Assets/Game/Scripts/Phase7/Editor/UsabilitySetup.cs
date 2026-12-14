using System;
using System.IO;
using System.Linq;
using Edrath.CameraSystem;
using Edrath.Phase6;
using Edrath.Prologue;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.Editor
{
    public static class UsabilitySetup
    {
        [Serializable] sealed class Result{public bool success;public int removedLegacyWorkbenches;public string orbitProfile;}
        public static void Prepare()
        {
            string output=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");
            try
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stopped compiled Editor required");
                if(EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve unsaved scene");
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/Prologue_ForbiddenRuins.unity");
                // Opening a scene can unload a profile not yet referenced by it.
                var profile=AssetDatabase.LoadAssetAtPath<ThirdPersonOrbitSettings>("Assets/Game/Data/Camera/ThirdPersonOrbitSettings.asset");
                if(profile==null)throw new InvalidOperationException("Existing orbit profile required");profile.Validate();
                var binding=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PrologueExplorationBinding>(true)).Single();
                var serialized=new SerializedObject(binding);var field=serialized.FindProperty("orbitProfile");if(field!=null){field.objectReferenceValue=profile;serialized.ApplyModifiedPropertiesWithoutUndo();}
                EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save orbit connection");
                var settlements=Resources.Load<VeldrathSettlementContent>("F9Settlements");settlements.Validate();
                foreach(var kind in new[]{ResourceSourceKind.Workbench,ResourceSourceKind.Merchant,ResourceSourceKind.Blacksmith})if(!settlements.Services.Any(s=>s.Kind==kind))throw new InvalidOperationException("Preserve working settlement services");
                var scenario=AssetDatabase.LoadAssetAtPath<InventoryScenario>("Assets/Game/Data/Phase7Veldrath/InventoryScenario.asset");
                int count=scenario.Sources.Count(s=>s.Id=="veldrath-ref:workbench");
                if(count>1)throw new InvalidOperationException("Inspect duplicate legacy workbench state before modifying");
                scenario.Sources=scenario.Sources.Where(s=>s.Id!="veldrath-ref:workbench").ToArray();EditorUtility.SetDirty(scenario);AssetDatabase.SaveAssetIfDirty(scenario);
                Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"Prepared.json"),JsonUtility.ToJson(new Result{success=true,removedLegacyWorkbenches=count,orbitProfile=AssetDatabase.GetAssetPath(profile)},true));EditorApplication.Exit(0);
            }
            catch(Exception e){Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"Error.txt"),e.ToString());Debug.LogException(e);EditorApplication.Exit(2);}
        }
    }
}
