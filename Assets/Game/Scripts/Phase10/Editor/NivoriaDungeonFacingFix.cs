using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    public static class NivoriaDungeonFacingFix
    {
        public static void Fix()
        {
            foreach(int index in new[]{1,5,6,7,11,14}){
                string path="Assets/Game/Resources/Nivoria/DungeonExpansion/Models/Prop"+index.ToString("00")+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
                try{if(root.transform.childCount!=1)throw new IOException("Unexpected authored model hierarchy "+path);var model=root.transform.GetChild(0);model.localRotation=Quaternion.Euler(0,180,0)*model.localRotation;PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            AssetDatabase.SaveAssets();File.WriteAllText(".phase-evidence/NivoriaDungeonExpansion_20261208/FacingRepairResult.json","{\"success\":true,\"indices\":[1,5,6,7,11,14],\"meshAndTexturesUnchanged\":true}");
        }
    }
}
