using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Edrath.Veldrath;

namespace Edrath.StudioMap.Editor
{
    public static partial class LivingDungeonAuthor
    {
        public const string Doc="Docs/Phase9/DungeonLivingInteriors_20261204_01";
        public const string Art="Assets/Game/Art/Phase9LivingDungeons_v001";
        [Serializable] public sealed class Maps {public string color,normal,orm;}
        [Serializable] public sealed class Source {public string id,fbx,sha256;public int triangles;public Maps textures;}
        [Serializable] sealed class Sources {public Source[] models;}
        [Serializable] public sealed class ModelRow {public string id,prefab,material;public int triangles,vertices;public Vector3 size;public bool normals,uv,finite;}
        [Serializable] sealed class Models {public bool success;public ModelRow[] models;}
        [Serializable] sealed class Receipt {public bool success;public string action,id,utc,error;}
        public static void RunBatch()
        {
            string Arg(string key){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null;}
            var r=new Receipt{action=Arg("-living-action"),id=Arg("-living-id"),utc=DateTime.UtcNow.ToString("O")};
            try
            {
                if(Application.unityVersion!="6000.5.5f1"||!System.Text.RegularExpressions.Regex.IsMatch(r.id??"","^[a-zA-Z0-9_-]+$"))throw new IOException("Pinned editor and fresh scoped id required");
                for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve dirty Editor scenes");
                if(r.action=="import")Import();else if(r.action=="apply")Apply();else if(r.action=="refine")Refine();else if(r.action=="finish")Finish();else if(r.action=="solids")Solids();else if(r.action=="audit")Audit();else throw new IOException("Unknown scoped action");
                r.success=true;
            }
            catch(Exception e){r.error=e.ToString();Debug.LogError(r.error);}
            Directory.CreateDirectory(Doc+"/Runs");File.WriteAllText(Doc+"/Runs/"+r.id+".json",JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:1);
        }
        static Bounds Bounds(GameObject g){var rs=g.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)throw new IOException("Model has no renderers");var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
        static Texture2D Tex(string source,string target,bool normal,bool linear=false)
        {
            File.Copy(source,target,false);AssetDatabase.ImportAsset(target,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(target);importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!normal&&!linear;importer.maxTextureSize=2048;importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.isReadable=false;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(target);
        }
        static Material Material(Source item)
        {
            string folder=Art+"/Materials/"+item.id;Directory.CreateDirectory(folder);
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=item.id+"_URP",enableInstancing=true};
            mat.SetTexture("_BaseMap",Tex(item.textures.color,folder+"/Color.jpg",false));
            mat.SetTexture("_BumpMap",Tex(item.textures.normal,folder+"/Normal.png",true));mat.EnableKeyword("_NORMALMAP");
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false,true);var output=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            try
            {
                if(!source.LoadImage(File.ReadAllBytes(item.textures.orm)))throw new IOException("Unreadable ORM");
                output.Reinitialize(source.width,source.height);var pixels=source.GetPixels32();
                for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(pixels[i].b,0,0,(byte)(255-pixels[i].g));
                output.SetPixels32(pixels);output.Apply();string temp=Doc+"/MetallicSmoothness_"+item.id+".png";File.WriteAllBytes(temp,output.EncodeToPNG());
                mat.SetTexture("_MetallicGlossMap",Tex(temp,folder+"/MetallicSmoothness.png",false,true));mat.SetFloat("_Metallic",1);mat.SetFloat("_Smoothness",1);mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            finally{UnityEngine.Object.DestroyImmediate(source);UnityEngine.Object.DestroyImmediate(output);}
            // Root silhouettes are reused mirrored and viewed from both sides.
            mat.SetFloat("_Cull",0);AssetDatabase.CreateAsset(mat,folder+"/Surface.mat");return mat;
        }
        static void Import()
        {
            if(Directory.Exists(Art))throw new IOException("Preserve existing imported kit; no implicit overwrite");
            var sources=JsonUtility.FromJson<Sources>(File.ReadAllText(Doc+"/PreparedModels.json")).models;
            if(sources.Length!=18)throw new IOException("Eighteen prepared objects required");
            Directory.CreateDirectory(Art+"/Models");Directory.CreateDirectory(Art+"/Prefabs");Directory.CreateDirectory(Art+"/Meshes");Directory.CreateDirectory(Art+"/Navigation");AssetDatabase.Refresh();
            var rows=new List<ModelRow>();var materials=new Dictionary<string,Material>();
            foreach(var item in sources)
            {
                string fbx=Art+"/Models/"+item.id+".fbx";File.Copy(item.fbx,fbx,false);AssetDatabase.ImportAsset(fbx,ImportAssetOptions.ForceSynchronousImport);
                var importer=(ModelImporter)AssetImporter.GetAtPath(fbx);importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.importAnimation=false;
                importer.importNormals=ModelImporterNormals.Import;importer.importTangents=ModelImporterTangents.CalculateMikk;importer.addCollider=false;importer.isReadable=true;importer.SaveAndReimport();
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(fbx);var row=new ModelRow{id=item.id,finite=true,normals=true,uv=true};
                foreach(var mesh in model.GetComponentsInChildren<MeshFilter>(true).Select(m=>m.sharedMesh).Distinct())
                {
                    row.vertices+=mesh.vertexCount;row.triangles+=mesh.triangles.Length/3;row.normals&=mesh.normals.Length==mesh.vertexCount;row.uv&=mesh.uv.Length==mesh.vertexCount;
                    row.finite&=mesh.vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z));
                }
                if(row.triangles!=item.triangles||row.triangles>30000||!row.normals||!row.uv||!row.finite)throw new IOException("Invalid import "+item.id);
                if(!materials.TryGetValue(item.textures.color,out var mat)){mat=Material(item);materials.Add(item.textures.color,mat);}
                var root=new GameObject(item.id);try
                {
                    var visual=(GameObject)PrefabUtility.InstantiatePrefab(model);visual.name="Model";visual.transform.SetParent(root.transform,false);
                    foreach(var renderer in visual.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=Enumerable.Repeat(mat,renderer.sharedMaterials.Length).ToArray();
                    var b=Bounds(root);float scale=1/Mathf.Max(.001f,b.size.x);visual.transform.localScale*=scale;b=Bounds(root);
                    visual.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);row.size=Bounds(root).size;
                    row.prefab=Art+"/Prefabs/"+item.id+".prefab";row.material=AssetDatabase.GetAssetPath(mat);
                    PrefabUtility.SaveAsPrefabAsset(root,row.prefab);
                }
                finally{UnityEngine.Object.DestroyImmediate(root);}
                importer.isReadable=false;importer.SaveAndReimport();rows.Add(row);
            }
            AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/ImportedModels.json",JsonUtility.ToJson(new Models{success=true,models=rows.ToArray()},true));
        }
    }
}
