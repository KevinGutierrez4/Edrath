using UnityEditor;
namespace Edrath.Atlas.Editor
{
    public sealed class AtlasModuleImporter:AssetPostprocessor
    {
        public const string Path="Assets/Game/Resources/AtlasModulesG2.png";
        void OnPreprocessTexture(){if(assetPath!=Path)return;Configure((TextureImporter)assetImporter);}
        static void Configure(TextureImporter t){t.textureType=TextureImporterType.Default;t.isReadable=true;t.alphaIsTransparency=true;t.mipmapEnabled=true;t.wrapMode=UnityEngine.TextureWrapMode.Clamp;t.filterMode=UnityEngine.FilterMode.Bilinear;t.textureCompression=TextureImporterCompression.Uncompressed;t.maxTextureSize=2048;}
        [InitializeOnLoadMethod]static void Ensure(){if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.delayCall+=()=>{var t=AssetImporter.GetAtPath(Path)as TextureImporter;if(t!=null&&(!t.isReadable||t.textureCompression!=TextureImporterCompression.Uncompressed)){Configure(t);t.SaveAndReimport();}};}
    }
}
