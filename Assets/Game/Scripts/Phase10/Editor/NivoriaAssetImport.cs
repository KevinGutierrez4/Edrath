using UnityEditor;
namespace Edrath.Nivoria.Editor
{
    // Applies only to new regional art. Original package/protagonist importers are untouched.
    [InitializeOnLoad] public static class NivoriaAssetImport
    {
        static NivoriaAssetImport(){EditorApplication.delayCall+=Prepare;}
        public static void Prepare()
        {
            PrepareLibrary();
            PrepareRegional("Assets/Game/Resources/Nivoria/SurfaceAtlas.png",false);
            PrepareRegional("Assets/Game/Resources/Nivoria/RegionalCast.png",true);
            PrepareRegional("Assets/Game/Resources/Nivoria/FinishFamilies.png",true);
            PrepareRegional("Assets/Game/Resources/Nivoria/FinishFamilyWalk.png",true);
            PrepareRegional("Assets/Game/Resources/Nivoria/FamilyAttacks.png",true);
            PrepareRegional("Assets/Game/Resources/Nivoria/FinishBossPoses.png",true);
            const string path="Assets/Game/Resources/Nivoria/Captain.png";var texture=AssetImporter.GetAtPath(path) as TextureImporter;if(texture==null)return;
            if(texture.textureType==TextureImporterType.Default&&texture.filterMode==UnityEngine.FilterMode.Point&&!texture.mipmapEnabled&&texture.isReadable&&texture.alphaIsTransparency&&texture.textureCompression==TextureImporterCompression.Uncompressed&&texture.maxTextureSize==2048)return;
            texture.textureType=TextureImporterType.Default;
            texture.filterMode=UnityEngine.FilterMode.Point;texture.mipmapEnabled=false;texture.isReadable=true;
            texture.alphaIsTransparency=true;texture.textureCompression=TextureImporterCompression.Uncompressed;texture.maxTextureSize=2048;
            texture.SaveAndReimport();
        }
        static void PrepareLibrary()
        {
            const string path="Assets/Game/Resources/Nivoria/ArtLibrary.asset";
            if(AssetDatabase.LoadAssetAtPath<NivoriaRegionalArtLibrary>(path)!=null)return;
            var source=AssetDatabase.LoadAssetAtPath<Edrath.Enemies.EnemyDefinition>("Assets/Game/Data/Phase4Demo/Armored.asset");if(source==null)throw new System.InvalidOperationException("Existing armored art reference missing");
            var library=UnityEngine.ScriptableObject.CreateInstance<NivoriaRegionalArtLibrary>();library.BuriedKnight=source;AssetDatabase.CreateAsset(library,path);AssetDatabase.SaveAssetIfDirty(library);
        }
        static void PrepareRegional(string path,bool sprites)
        {
            var t=AssetImporter.GetAtPath(path) as TextureImporter;if(t==null)return;
            var filter=sprites?UnityEngine.FilterMode.Point:UnityEngine.FilterMode.Trilinear;
            if(t.npotScale==TextureImporterNPOTScale.None&&t.filterMode==filter&&t.mipmapEnabled==!sprites&&t.isReadable==sprites&&t.textureCompression==TextureImporterCompression.Uncompressed&&t.maxTextureSize==2048&&t.alphaIsTransparency==sprites)return;
            t.textureType=TextureImporterType.Default;t.npotScale=TextureImporterNPOTScale.None;t.filterMode=filter;t.mipmapEnabled=!sprites;t.anisoLevel=sprites?1:4;t.isReadable=sprites;t.alphaIsTransparency=sprites;t.textureCompression=TextureImporterCompression.Uncompressed;t.maxTextureSize=2048;t.SaveAndReimport();
        }
    }
}
