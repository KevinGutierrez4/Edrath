using System;
using System.IO;
using System.Linq;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentArchitectureAuthor
    {
        const string Kit=Art+"/Collection",Raw="ArtDirection/raw/3d/FirstLamentArchitecture_20261128_01";
        static Texture2D ImportMap(string source,string target,bool normal=false)
        {File.Copy(source,target,false);AssetDatabase.ImportAsset(target,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(target);importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=!normal;importer.mipmapEnabled=true;importer.isReadable=false;importer.maxTextureSize=2048;importer.anisoLevel=4;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(target);}
        static void InstallKit(Receipt receipt)
        {
            var scene=Open();var state=All<FirstLamentArchitecture>(scene).Single();if(Directory.Exists(Kit))throw new IOException("Collection already imported; preserve it");Directory.CreateDirectory(Kit+"/Prefabs");AssetDatabase.Refresh();
            string modelPath=Kit+"/Parts.fbx";File.Copy("ArtDirection/derived/3d/FirstLamentArchitecture_20261128_01/Parts.fbx",modelPath,false);AssetDatabase.ImportAsset(modelPath,ImportAssetOptions.ForceSynchronousImport);var importer=(ModelImporter)AssetImporter.GetAtPath(modelPath);importer.isReadable=false;importer.importAnimation=false;importer.addCollider=false;importer.importNormals=ModelImporterNormals.Import;importer.importTangents=ModelImporterTangents.CalculateMikk;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.meshCompression=ModelImporterMeshCompression.Off;importer.SaveAndReimport();
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="VaultCollectionURP"};material.SetTexture("_BaseMap",ImportMap(Raw+"/texture-0.jpeg",Kit+"/Albedo.jpeg"));material.SetTexture("_BumpMap",ImportMap(Raw+"/texture-2.png",Kit+"/Normal.png",true));material.EnableKeyword("_NORMALMAP");
            var orm=new Texture2D(2,2,TextureFormat.RGBA32,false,true);orm.LoadImage(File.ReadAllBytes(Raw+"/texture-1.jpeg"));var pixels=orm.GetPixels32();for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(pixels[i].b,pixels[i].r,0,(byte)(255-pixels[i].g));orm.SetPixels32(pixels);orm.Apply();File.WriteAllBytes(Kit+"/MetalOcclusionSmoothness.png",orm.EncodeToPNG());Object.DestroyImmediate(orm);AssetDatabase.ImportAsset(Kit+"/MetalOcclusionSmoothness.png",ImportAssetOptions.ForceSynchronousImport);var maskImporter=(TextureImporter)AssetImporter.GetAtPath(Kit+"/MetalOcclusionSmoothness.png");maskImporter.sRGBTexture=false;maskImporter.mipmapEnabled=true;maskImporter.maxTextureSize=2048;maskImporter.SaveAndReimport();var mask=AssetDatabase.LoadAssetAtPath<Texture2D>(Kit+"/MetalOcclusionSmoothness.png");material.SetTexture("_MetallicGlossMap",mask);material.SetTexture("_OcclusionMap",mask);material.EnableKeyword("_METALLICSPECGLOSSMAP");material.EnableKeyword("_OCCLUSIONMAP");material.SetFloat("_Metallic",0);material.SetFloat("_Smoothness",.65f);AssetDatabase.CreateAsset(material,Kit+"/VaultCollectionURP.mat");
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);var filters=source.GetComponentsInChildren<MeshFilter>().OrderBy(f=>f.name,StringComparer.Ordinal).ToArray();if(filters.Length!=6)throw new InvalidDataException("Six pieces required");
            var group=new GameObject("CollectionDetails");group.transform.SetParent(state.Presentation.transform,false);
            // source IDs: intact vault, buttress, broken vault, broken edge, rib arch, window wall.
            var positions=new[]{new Vector3(1,-.04f,16),new Vector3(-8,-.04f,-1),new Vector3(-2,-.04f,76),new Vector3(9.7f,-.04f,62),new Vector3(0,-.04f,41.8f),new Vector3(-13.8f,-.04f,95)};
            var heights=new[]{9.7f,6.7f,9.8f,6.2f,9.2f,7f};var yaw=new[]{90f,180f,90f,180f,90f,0f};
            foreach(var f in filters)
            {
                int index=int.Parse(f.name.Substring(f.name.LastIndexOf('_')+1));var root=new GameObject(f.name);var model=new GameObject("Model");model.transform.SetParent(root.transform,false);model.transform.localRotation=f.transform.rotation;model.transform.localScale=f.transform.lossyScale;model.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;var renderer=model.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;var bounds=renderer.bounds;
                float scale=heights[index]/bounds.size.y;model.transform.localScale*=scale;bounds=renderer.bounds;model.transform.localPosition-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);string prefab=Kit+"/Prefabs/"+f.name+".prefab";PrefabUtility.SaveAsPrefabAsset(root,prefab);Object.DestroyImmediate(root);
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab),scene);instance.transform.SetParent(group.transform,false);instance.transform.SetPositionAndRotation(positions[index],Quaternion.Euler(0,yaw[index],0));state.CollectionTriangles+=Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(int)f.sharedMesh.GetIndexCount(s)/3);state.CollectionPieces++;
            }
            if(state.CollectionTriangles!=113390||state.CollectionPieces!=6)throw new InvalidDataException("Source counts differ");receipt.triangles=state.Triangles;receipt.roofPanels=state.RoofPanels;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Verify(scene);
        }
    }
}
