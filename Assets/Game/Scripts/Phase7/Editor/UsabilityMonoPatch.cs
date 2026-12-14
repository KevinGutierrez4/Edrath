using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.Editor
{
    // Explicit Windows/Mono maintenance compilation. Content is not repackaged.
    public static class UsabilityMonoPatch
    {
        [Serializable] sealed class Receipt{public bool success;public string unityVersion,target,mode;public string[] assemblies;}
        public static void Compile()
        {
            string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");
            try
            {
                if(Application.unityVersion!="6000.5.5f1"||EditorUtility.scriptCompilationFailed||EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Pinned compiled stopped Editor required");
                // Drop the now-unused field through Unity serialization, preserving
                // the original scene's complete serialized layout for this patch.
                if(EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve unsaved scene");
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/Prologue_ForbiddenRuins.unity");EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");
                byte[] original=File.ReadAllBytes(".phase-backups/Usability_20261211/Assets/Scenes/Prologue_ForbiddenRuins.unity");
                if(!File.ReadAllBytes(scene.path).SequenceEqual(original))throw new InvalidOperationException("Expected byte-identical original scene after dropping profile field");
                Directory.CreateDirectory(root);string output=Path.Combine(root,"PlayerScripts");Directory.CreateDirectory(output);
                var result=PlayerBuildInterface.CompilePlayerScripts(new ScriptCompilationSettings{group=BuildTargetGroup.Standalone,target=BuildTarget.StandaloneWindows64,options=ScriptCompilationOptions.None},output);
                File.WriteAllLines(Path.Combine(root,"CompilerAssemblyNames.txt"),result.assemblies);
                // Unity returns assembly identifiers here, not necessarily paths.
                var files=Directory.GetFiles(output,"*.dll").Select(Path.GetFullPath).ToArray();
                if(result.assemblies.Count==0)throw new InvalidOperationException("Compiler returned no assemblies");
                foreach(string name in new[]{"Edrath.Runtime.dll","Edrath.Veldrath.dll","Edrath.InventoryDemo.dll"})if(!files.Any(p=>Path.GetFileName(p)==name&&File.Exists(p)))throw new InvalidOperationException("Missing compiled player assembly: "+name);
                File.WriteAllText(Path.Combine(root,"PlayerCompilation.json"),JsonUtility.ToJson(new Receipt{success=true,unityVersion=Application.unityVersion,target="StandaloneWindows64",mode="Non-development Mono maintenance update; existing content retained",assemblies=files},true));
                File.WriteAllText(Path.Combine(root,"Prepared.json"),"{\"success\":true}");EditorApplication.Exit(0);
            }
            catch(Exception e){Directory.CreateDirectory(root);File.WriteAllText(Path.Combine(root,"Error.txt"),e.ToString());Debug.LogException(e);EditorApplication.Exit(2);}
        }
    }
}
