using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
namespace Edrath.Enemies.Editor
{
    public static class EnemyAttackArtTasks
    {
        public static void Prepare()
        {
            try
            {
                const string root="Assets/Game/Resources/EnemyAttackArt_v001/";AssetDatabase.Refresh();
                var shader=AssetDatabase.LoadAssetAtPath<Shader>(root+"Filament.shader");if(shader==null)throw new InvalidOperationException("Shader missing");
                var errors=ShaderUtil.GetShaderMessages(shader).Where(m=>m.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).ToArray();if(errors.Length>0)throw new InvalidOperationException(string.Join(";",errors.Select(m=>m.message)));
                if(!File.Exists(root+"Filament.mat"))AssetDatabase.CreateAsset(new Material(shader){name="Enemy shared contact filaments"},root+"Filament.mat");AssetDatabase.SaveAssets();
                string folder=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/Prepared.json","{\"success\":true,\"shaderErrors\":0,\"packagesInstalled\":0}");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
        }
    }
}
