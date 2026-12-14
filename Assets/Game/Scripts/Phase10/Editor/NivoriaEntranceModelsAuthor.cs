using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    public static class NivoriaEntranceModelsAuthor
    {
        const string Folder="Assets/Game/Resources/Nivoria/Entrances/Models/";
        [Serializable]class Row{public string name;public int triangles,vertices,renderers,colliders;public Vector3 bounds,center;}
        [Serializable]class Report{public bool success;public Row[] models;public int triangles;public string note;}
        public static void Create()
        {
            AssetDatabase.Refresh();
            var importer=(ModelImporter)AssetImporter.GetAtPath(Folder+"EntranceKit.fbx");importer.importAnimation=false;importer.animationType=ModelImporterAnimationType.None;importer.addCollider=false;importer.isReadable=true;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.importNormals=ModelImporterNormals.Import;importer.SaveAndReimport();
            foreach(string name in new[]{"basecolor","metallic","roughness","normal"}){var ti=(TextureImporter)AssetImporter.GetAtPath(Folder+name+".png");ti.maxTextureSize=2048;ti.mipmapEnabled=true;ti.filterMode=FilterMode.Trilinear;ti.anisoLevel=4;ti.sRGBTexture=name=="basecolor";ti.textureType=name=="normal"?TextureImporterType.NormalMap:TextureImporterType.Default;ti.isReadable=name=="metallic"||name=="roughness";ti.textureCompression=name=="metallic"||name=="roughness"?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;ti.SaveAndReimport();}
            var metal=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"metallic.png");var rough=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"roughness.png");var pixels=metal.GetPixels();var rp=rough.GetPixels();for(int i=0;i<pixels.Length;i++)pixels[i]=new Color(pixels[i].r,pixels[i].r,pixels[i].r,1-rp[i].r);var packed=new Texture2D(metal.width,metal.height,TextureFormat.RGBA32,false,true);packed.SetPixels(pixels);packed.Apply();File.WriteAllBytes(Folder+"MetalSmooth.png",packed.EncodeToPNG());UnityEngine.Object.DestroyImmediate(packed);AssetDatabase.ImportAsset(Folder+"MetalSmooth.png");var pi=(TextureImporter)AssetImporter.GetAtPath(Folder+"MetalSmooth.png");pi.sRGBTexture=false;pi.mipmapEnabled=true;pi.anisoLevel=4;pi.SaveAndReimport();
            foreach(string name in new[]{"metallic","roughness"}){var ti=(TextureImporter)AssetImporter.GetAtPath(Folder+name+".png");ti.isReadable=false;ti.textureCompression=TextureImporterCompression.CompressedHQ;ti.SaveAndReimport();}
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="NivoriaEntranceBatchPBR"};material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"basecolor.png"));material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"normal.png"));material.EnableKeyword("_NORMALMAP");material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"MetalSmooth.png"));material.EnableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Smoothness",.65f);material.SetFloat("_BumpScale",1);AssetDatabase.CreateAsset(material,Folder+"EntranceBatch.mat");
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"EntranceKit.fbx");var rows=new System.Collections.Generic.List<Row>();
            foreach(string key in new[]{"Ship","Observatory","Bridge","Crypt"})
            {
                string path=Folder+key+".prefab";if(File.Exists(path))throw new IOException("Preserve existing prefab "+path);
                var source=model.GetComponentsInChildren<Transform>(true).Single(t=>t.name==key);var root=new GameObject("HeroEntrance_"+key);var visual=UnityEngine.Object.Instantiate(source.gameObject,root.transform,false);visual.name="Model";
                foreach(var r in visual.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterial=material;
                var filters=visual.GetComponentsInChildren<MeshFilter>(true);var renderers=visual.GetComponentsInChildren<MeshRenderer>(true);var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                var row=new Row{name=key,triangles=filters.Sum(f=>f.sharedMesh.triangles.Length/3),vertices=filters.Sum(f=>f.sharedMesh.vertexCount),renderers=renderers.Length,colliders=root.GetComponentsInChildren<Collider>().Length,bounds=bounds.size,center=bounds.center};rows.Add(row);
                PrefabUtility.SaveAsPrefabAsset(root,path);UnityEngine.Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();var report=new Report{success=rows.Count==4&&rows.Sum(r=>r.triangles)==158772&&rows.All(r=>r.colliders==0),models=rows.ToArray(),triangles=rows.Sum(r=>r.triangles),note="One generated batch; exact triangles/UVs retained, separate collision proxies. 2K shared PBR maps. Budget estimate remains provisional; no human preset comparison claimed."};File.WriteAllText("Docs/Phase10/EntrancesImplementation_20261207/AuthorResult.json",JsonUtility.ToJson(report,true));if(!report.success)throw new IOException("Model import audit failed");
        }
    }
}
