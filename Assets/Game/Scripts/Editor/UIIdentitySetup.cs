using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Edrath.Editor
{
    public static class UIIdentitySetup
    {
        [MenuItem("Edrath/Interfaz/Preparar identidad visual")]
        public static void Prepare()
        {
            if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Preserve Unity6000.5.5f1");
            // Existing installed uGUI includes TMP; this imports its bundled shaders/defaults, not a new dependency.
            if(!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                AssetDatabase.importPackageCompleted+=PackageReady;
                AssetDatabase.importPackageFailed+=PackageFailed;
                TMP_PackageResourceImporter.ImportResources(true,false,false);
                return;
            }
            Finish();
        }
        static void PackageReady(string name){AssetDatabase.importPackageCompleted-=PackageReady;AssetDatabase.importPackageFailed-=PackageFailed;EditorApplication.delayCall+=Finish;}
        static void PackageFailed(string name,string reason){Debug.LogError("TMP bundled resource import failed: "+reason);if(Application.isBatchMode)EditorApplication.Exit(2);}
        static void Finish()
        {
            AssetDatabase.Refresh();
            var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Game/Resources/UIIdentity/VeldrathGate.png");
            importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.isReadable=false;importer.SaveAndReimport();
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Docs/UI/Identity_20261202_01");
            File.WriteAllText("Docs/UI/Identity_20261202_01/Import.json",JsonUtility.ToJson(new Receipt{utc=DateTime.UtcNow.ToString("O"),unity=Application.unityVersion,success=Resources.Load<Texture2D>("UIIdentity/VeldrathGate")!=null&&Resources.Load<Font>("UIIdentity/Inter-Regular")!=null&&Shader.Find("TextMeshPro/Distance Field")!=null},true));
            if(Application.isBatchMode)EditorApplication.Exit(Shader.Find("TextMeshPro/Distance Field")!=null?0:2);
        }
        [Serializable]sealed class Receipt{public string utc,unity;public bool success;}
        [MenuItem("Edrath/Interfaz/Ver menú integrado")]
        public static void OpenForReview()
        {
            if(EditorApplication.isPlaying)return;
            if(!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Edrath.Core.PhaseOneScenes.Boot);
            EditorApplication.delayCall+=()=>EditorApplication.isPlaying=true;
        }
    }
}
