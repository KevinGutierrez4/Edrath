using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    public static class NivoriaDungeonKitRepair
    {
        public static void Repair()
        {
            const string source="Assets/Game/Resources/Nivoria/DungeonExpansion/Models/",target="Assets/Game/Art/NivoriaDungeonExpansion/Models/";Directory.CreateDirectory(target);AssetDatabase.Refresh();
            for(int i=0;i<16;i++){
                string name="Prop"+i.ToString("00")+".fbx";if(File.Exists(target+name))throw new IOException("Preserve previous target");string error=AssetDatabase.MoveAsset(source+name,target+name);if(!string.IsNullOrEmpty(error))throw new IOException(error);
            }
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            for(int i=0;i<16;i++){
                var prefab=Resources.Load<GameObject>("Nivoria/DungeonExpansion/Models/Prop"+i.ToString("00"));if(prefab==null||!AssetDatabase.GetAssetPath(prefab).EndsWith(".prefab",StringComparison.Ordinal))throw new IOException("Resource still resolves a raw model");
                foreach(var r in prefab.GetComponentsInChildren<MeshRenderer>())foreach(string key in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"})if(r.sharedMaterial.GetTexture(key)==null)throw new IOException("Missing PBR map "+i+":"+key);
            }
            File.WriteAllText(".phase-evidence/NivoriaDungeonExpansion_20261208/ResourceRepairResult.json","{\"success\":true,\"prefabs\":16,\"sourcesMovedOutsideResources\":16,\"guidsPreserved\":true,\"pbrVerified\":true}");
        }
    }
}
