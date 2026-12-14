using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    public static class NivoriaDungeonKitAuthor
    {
        const string Folder="Assets/Game/Resources/Nivoria/DungeonExpansion/Models/";
        [Serializable]class Row{public int index,triangles,vertices;public Vector3 bounds;}
        [Serializable]class Report{public bool success;public int totalTriangles;public Row[] parts;}
        public static void Create()
        {
            AssetDatabase.Refresh();
            foreach(string key in new[]{"basecolor","normal","metallic","roughness"}){
                var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+key+".png");importer.maxTextureSize=2048;importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.sRGBTexture=key=="basecolor";importer.textureType=key=="normal"?TextureImporterType.NormalMap:TextureImporterType.Default;importer.isReadable=key=="metallic"||key=="roughness";importer.textureCompression=importer.isReadable?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            var metal=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"metallic.png");var rough=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"roughness.png");var mp=metal.GetPixels();var rp=rough.GetPixels();for(int i=0;i<mp.Length;i++)mp[i]=new Color(mp[i].r,mp[i].r,mp[i].r,1-rp[i].r);var packed=new Texture2D(metal.width,metal.height,TextureFormat.RGBA32,false,true);packed.SetPixels(mp);packed.Apply();File.WriteAllBytes(Folder+"MetalSmooth.png",packed.EncodeToPNG());UnityEngine.Object.DestroyImmediate(packed);AssetDatabase.ImportAsset(Folder+"MetalSmooth.png");var pi=(TextureImporter)AssetImporter.GetAtPath(Folder+"MetalSmooth.png");pi.sRGBTexture=false;pi.mipmapEnabled=true;pi.SaveAndReimport();
            foreach(string key in new[]{"metallic","roughness"}){var ti=(TextureImporter)AssetImporter.GetAtPath(Folder+key+".png");ti.isReadable=false;ti.textureCompression=TextureImporterCompression.CompressedHQ;ti.SaveAndReimport();}
            string matPath=Folder+"DungeonKitPBR.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="NivoriaDungeonStudioPBR"};AssetDatabase.CreateAsset(mat,matPath);}mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"basecolor.png"));mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"normal.png"));mat.EnableKeyword("_NORMALMAP");mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"MetalSmooth.png"));mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_Smoothness",.6f);mat.SetFloat("_BumpScale",1);EditorUtility.SetDirty(mat);
            var rows=new System.Collections.Generic.List<Row>();
            for(int i=0;i<16;i++){
                string name="Prop"+i.ToString("00"),file=Folder+name+".fbx",prefab=Folder+name+".prefab";if(File.Exists(prefab))throw new IOException("Preserve existing dungeon prefab "+prefab);
                var importer=(ModelImporter)AssetImporter.GetAtPath(file);importer.importAnimation=false;importer.animationType=ModelImporterAnimationType.None;importer.addCollider=false;importer.isReadable=true;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.importNormals=ModelImporterNormals.Import;importer.SaveAndReimport();var model=AssetDatabase.LoadAssetAtPath<GameObject>(file);var root=new GameObject(name);var visual=UnityEngine.Object.Instantiate(model,root.transform,false);foreach(var r in visual.GetComponentsInChildren<MeshRenderer>())r.sharedMaterial=mat;var filters=visual.GetComponentsInChildren<MeshFilter>();var renderers=visual.GetComponentsInChildren<Renderer>();var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);rows.Add(new Row{index=i,triangles=filters.Sum(f=>f.sharedMesh.triangles.Length/3),vertices=filters.Sum(f=>f.sharedMesh.vertexCount),bounds=b.size});PrefabUtility.SaveAsPrefabAsset(root,prefab);UnityEngine.Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();var result=new Report{parts=rows.ToArray(),totalTriangles=rows.Sum(r=>r.triangles),success=rows.Count==16&&rows.All(r=>r.triangles>500)&&rows.Sum(r=>r.triangles)==980066};File.WriteAllText(".phase-evidence/NivoriaDungeonExpansion_20261208/ImportResult.json",JsonUtility.ToJson(result,true));if(!result.success)throw new IOException("Dungeon batch geometry audit failed");
        }
    }
}
