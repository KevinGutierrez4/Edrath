using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Edrath.Editor
{
    public static class MenuDepthSetup
    {
        public static void Prepare()
        {
            if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Pinned Editor required");
            AssetDatabase.Refresh();
            foreach(string label in new[]{"VeldrathCanopy_v001","VeldrathFerns_v001"})
            {
                var importer=AssetImporter.GetAtPath("Assets/Game/Resources/UIIdentity/"+label+".png") as TextureImporter;
                if(importer==null)throw new InvalidOperationException("Missing depth layer: "+label);
                importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;
                importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;
                importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=true;
                importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.isReadable=false;
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            File.WriteAllText("Docs/UI/MenuDepth_20261202_01/Import.json","{\"success\":true,\"utc\":\""+DateTime.UtcNow.ToString("O")+"\"}");
        }
    }
}
