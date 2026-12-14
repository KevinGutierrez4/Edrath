using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Edrath.Enemies.Editor
{
    public static class EnemyCoordinationTasks
    {
        public static void Configure()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stopped Editor required.");
            const string directory="Docs/Phase4/Evidence/AdvancedCoordination";Directory.CreateDirectory(directory);
            string id="configuration-01";var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-run-id");if(i>=0)id=args[i+1];
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^[a-z0-9-]+$"))throw new ArgumentException("Safe fresh identifier required.");
            string output=directory+"/"+id+".json";if(File.Exists(output))throw new IOException("Preserve prior evidence.");
            var settings=AssetDatabase.LoadAssetAtPath<CombatBalanceSettings>("Assets/Game/Resources/CombatBalanceP0.asset");if(settings==null)throw new InvalidOperationException("Reuse the existing balance resource.");
            settings.Validate();EditorUtility.SetDirty(settings);AssetDatabase.SaveAssetIfDirty(settings);
            File.WriteAllText(output,JsonUtility.ToJson(settings,true));Debug.Log("[COORDINATION] Existing balance retained; contextual timing persisted. No scene, geometry or profiles changed.");
        }
    }
}
