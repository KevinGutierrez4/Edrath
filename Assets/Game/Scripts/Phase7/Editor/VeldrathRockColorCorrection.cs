using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Edrath.Veldrath.Editor
{
    public static class VeldrathRockColorCorrection
    {
        public static void Apply()
        {
            const string receipt="Docs/Phase7/Evidence/20261116-01/RockColorCorrection.json";if(File.Exists(receipt))throw new IOException("Color correction already recorded");var meshes=new Mesh[4];
            for(int i=0;i<4;i++){meshes[i]=AssetDatabase.LoadAssetAtPath<Mesh>(VeldrathTerrainBuilder.Folder+"/MossRock"+i+".asset");foreach(var c in meshes[i].colors)if(Mathf.Abs(c.r-.25f)>.001f&&Mathf.Abs(c.r-.38f)>.001f)throw new InvalidOperationException("Expected original authored sRGB colors");}
            foreach(var mesh in meshes){var colors=mesh.colors;for(int i=0;i<colors.Length;i++)colors[i]=colors[i].linear;mesh.colors=colors;EditorUtility.SetDirty(mesh);}AssetDatabase.SaveAssets();File.WriteAllText(receipt,"{\"meshes\":4,\"verticesChanged\":false,\"operation\":\"Authored sRGB vertex colors converted to linear shader inputs; same stone/moss hue, geometry and palette intent.\"}");
        }
    }
}
