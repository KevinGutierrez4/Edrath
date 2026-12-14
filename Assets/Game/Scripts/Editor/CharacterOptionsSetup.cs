using System;
using System.IO;
using Edrath.InputSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Edrath.Editor
{
    public static class CharacterOptionsSetup
    {
        public static void Prepare()
        {
            if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Pinned Editor required");
            AssetDatabase.Refresh();const string path="Assets/Game/Resources/EdrathControls.asset";
            var catalog=AssetDatabase.LoadAssetAtPath<EdrathControlCatalog>(path);
            if(catalog==null){catalog=ScriptableObject.CreateInstance<EdrathControlCatalog>();AssetDatabase.CreateAsset(catalog,path);}
            catalog.Source=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            if(catalog.Source==null)throw new InvalidOperationException("Existing control asset missing");
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            File.WriteAllText("Docs/UI/CharacterAndOptions_20261202_01/Import.json","{\"success\":true,\"utc\":\""+DateTime.UtcNow.ToString("O")+"\"}");
        }
    }
}
