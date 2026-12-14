using System;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class DungeonExteriorSectorAuthor
    {
        public const string Doc="Docs/Phase9/DungeonExteriorSectors_20261129_01",Art="Assets/Game/Art/DungeonExteriorSectors_v001";
        [Serializable]public sealed class PartReceipt{public string code,prefab;public int index,triangles;public Vector3 size;}
        [Serializable]sealed class ImportReceipt{public bool success;public string id;public PartReceipt[] parts;}
        public static void Batch()
        {
            var args=Environment.GetCommandLineArgs();string Read(string key){int index=Array.IndexOf(args,key);if(index<0||index+1>=args.Length)throw new ArgumentException(key);return args[index+1];}
            string id=Read("-sector-id"),action=Read("-sector-action");Directory.CreateDirectory(Doc+"/Runs");
            try
            {
                if(Application.unityVersion!="6000.5.5f1")throw new IOException("Preserve pinned Editor");
                if(action=="import")Import(Read("-sector-kit"),id);
                else if(action=="assemble")Assemble(id);
                else if(action=="join")JoinFirstApproach(id);
                else if(action=="ground")GroundModels(id);
                else if(action=="build")StudioMapIntegrationAuthor.BuildDungeonExteriorSectors(id);
                else throw new ArgumentException("Unsupported scoped sector action");
                EditorApplication.Exit(0);
            }
            catch(Exception error){File.WriteAllText(Doc+"/Runs/"+id+"-error.json",JsonUtility.ToJson(new ErrorReceipt{error=error.ToString()},true));Debug.LogException(error);EditorApplication.Exit(2);}
        }
        [Serializable]sealed class ErrorReceipt{public string error;}
        static void Import(string code,string id)
        {
            if(!new[]{"D1","D2","D3","D4"}.Contains(code))throw new ArgumentException(code);
            string source="ArtDirection/derived/3d/DungeonExteriorSectors_v001/"+code,destination=Art+"/"+code;
            if(Directory.Exists(destination))throw new IOException("Preserve imported kit");Directory.CreateDirectory(destination);
            File.Copy(source+"/"+code+"-Parts.fbx",destination+"/Parts.fbx");
            File.Copy(Directory.GetFiles(source,"*basecolor.jpg").Single(),destination+"/Albedo.jpg");
            File.Copy(Directory.GetFiles(source,"*normal.jpg").Single(),destination+"/Normal.jpg");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach(string name in new[]{"Albedo","Normal"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(destination+"/"+name+".jpg");importer.textureType=name=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=name!="Normal";importer.maxTextureSize=4096;importer.mipmapEnabled=true;importer.isReadable=false;importer.anisoLevel=4;importer.filterMode=FilterMode.Trilinear;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            var model=(ModelImporter)AssetImporter.GetAtPath(destination+"/Parts.fbx");model.materialImportMode=ModelImporterMaterialImportMode.None;model.animationType=ModelImporterAnimationType.None;model.importBlendShapes=false;model.isReadable=false;model.importNormals=ModelImporterNormals.Import;model.importTangents=ModelImporterTangents.Import;model.meshCompression=ModelImporterMeshCompression.Off;model.SaveAndReimport();
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=code+"_WeatheredStoneAndRoots"};material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(destination+"/Albedo.jpg"));material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(destination+"/Normal.jpg"));material.EnableKeyword("_NORMALMAP");material.SetFloat("_Metallic",0);material.SetFloat("_Smoothness",.13f);AssetDatabase.CreateAsset(material,destination+"/Kit.mat");
            var imported=AssetDatabase.LoadAssetAtPath<GameObject>(destination+"/Parts.fbx");var filters=imported.GetComponentsInChildren<MeshFilter>();if(filters.Length!=6)throw new IOException("Six separated source objects required");
            var preview=EditorSceneManager.NewPreviewScene();var receipts=new System.Collections.Generic.List<PartReceipt>();
            try
            {
                for(int i=0;i<6;i++)
                {
                    var sourceFilter=filters.Single(f=>f.name==code+"_Part"+i);var root=new GameObject(code+"_Part"+i);SceneManager.MoveGameObjectToScene(root,preview);
                    var child=Object.Instantiate(sourceFilter.gameObject);child.name="Model";child.transform.SetParent(root.transform,false);child.transform.localPosition=sourceFilter.transform.position;child.transform.localRotation=sourceFilter.transform.rotation;child.transform.localScale=sourceFilter.transform.lossyScale;
                    var renderers=child.GetComponentsInChildren<Renderer>();foreach(var r in renderers){r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.On;}
                    var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);child.transform.localPosition-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                    var lod=root.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.018f,renderers)});lod.RecalculateBounds();
                    string file=destination+"/Part"+i+".prefab";PrefabUtility.SaveAsPrefabAsset(root,file);
                    int triangles=Enumerable.Range(0,sourceFilter.sharedMesh.subMeshCount).Sum(s=>(int)sourceFilter.sharedMesh.GetIndexCount(s)/3);
                    receipts.Add(new PartReceipt{code=code,index=i,prefab=file,triangles=triangles,size=bounds.size});Object.DestroyImmediate(root);
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(preview);}
            AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new ImportReceipt{success=true,id=id,parts=receipts.ToArray()},true));
        }
    }
}
