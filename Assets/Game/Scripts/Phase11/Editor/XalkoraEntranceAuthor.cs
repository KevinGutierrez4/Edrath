using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
namespace Edrath.Xalkora.Editor
{
    public static class XalkoraEntranceAuthor
    {
        const string Art="Assets/Game/Art/XalkoraEntranceKit_v001",Folder="Assets/Game/Resources/Phase11/Entrances";
        public static void Prepare()
        {
            if(File.Exists(Folder+"/Library.asset"))throw new IOException("Keep imported kit");Directory.CreateDirectory(Folder);AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var ormImporter=(TextureImporter)AssetImporter.GetAtPath(Art+"/Texture1.jpg");ormImporter.isReadable=true;ormImporter.sRGBTexture=false;ormImporter.SaveAndReimport();var orm=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Texture1.jpg");var packed=new Texture2D(orm.width,orm.height,TextureFormat.RGBA32,false,true);var colors=orm.GetPixels32();for(int i=0;i<colors.Length;i++)colors[i]=new Color32(colors[i].b,0,0,(byte)(255-colors[i].g));packed.SetPixels32(colors);packed.Apply();File.WriteAllBytes(Art+"/MetallicSmoothness.png",packed.EncodeToPNG());UnityEngine.Object.DestroyImmediate(packed);ormImporter.isReadable=false;ormImporter.SaveAndReimport();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var normal=(TextureImporter)AssetImporter.GetAtPath(Art+"/Texture2.png");normal.textureType=TextureImporterType.NormalMap;normal.sRGBTexture=false;normal.SaveAndReimport();var mask=(TextureImporter)AssetImporter.GetAtPath(Art+"/MetallicSmoothness.png");mask.sRGBTexture=false;mask.SaveAndReimport();
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="HumidMossStoneRoots_PBR"};material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Texture0.jpg"));material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Texture2.png"));material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/MetallicSmoothness.png"));material.SetTexture("_OcclusionMap",orm);material.SetFloat("_Smoothness",.55f);material.SetFloat("_OcclusionStrength",.85f);material.SetFloat("_BumpScale",.8f);material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICSPECGLOSSMAP");material.EnableKeyword("_OCCLUSIONMAP");AssetDatabase.CreateAsset(material,Folder+"/EntrancePBR.mat");
            string[] names={"Root","Rock","Fungi","Temple"};float[] heights={14,15,10,16};var entries=new XalkoraVisualLibrary.Entry[4];var report="{\"parts\":[";
            for(int id=0;id<4;id++){
                var modelImporter=(ModelImporter)AssetImporter.GetAtPath(Art+"/"+names[id]+".fbx");modelImporter.importAnimation=false;modelImporter.isReadable=true;modelImporter.SaveAndReimport();var source=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"/"+names[id]+".fbx");var root=new GameObject(names[id]+"Entrance");var model=UnityEngine.Object.Instantiate(source,root.transform);model.name="Model";var renderers=model.GetComponentsInChildren<Renderer>();Bounds bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);model.transform.localScale*=heights[id]/bounds.size.y;bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);if(bounds.center.z<0)model.transform.localRotation=Quaternion.Euler(0,180,0)*model.transform.localRotation;
                long triangles=0;foreach(var filter in model.GetComponentsInChildren<MeshFilter>()){triangles+=filter.sharedMesh.triangles.Length/3;var collider=filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;}
                foreach(var renderer in renderers){renderer.sharedMaterials=Enumerable.Repeat(material,renderer.sharedMaterials.Length).ToArray();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;renderer.receiveShadows=true;}Physics.SyncTransforms();bool open=true;foreach(float x in new[]{-.5f,0,.5f})foreach(float y in new[]{.5f,1.3f,2.1f})foreach(var collider in model.GetComponentsInChildren<MeshCollider>())if(collider.Raycast(new Ray(new Vector3(x,y,-4),Vector3.forward),out var hit,35))open=false;
                foreach(var collider in root.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(collider);entries[id]=new XalkoraVisualLibrary.Entry{id=names[id],prefab=PrefabUtility.SaveAsPrefabAsset(root,Folder+"/"+names[id]+".prefab")};report+=(id==0?"":",")+"{\"id\":\""+names[id]+"\",\"triangles\":"+triangles+",\"centralOpeningClear\":"+(open?"true":"false")+"}";UnityEngine.Object.DestroyImmediate(root);
            }
            var library=ScriptableObject.CreateInstance<XalkoraVisualLibrary>();library.entries=entries;AssetDatabase.CreateAsset(library,Folder+"/Library.asset");AssetDatabase.SaveAssets();File.WriteAllText("Docs/Phase11/ExteriorIdentity/Import.json",report+"]}");File.WriteAllText("Docs/Phase11/Verification/Prepared.json","{\"success\":true,\"scope\":\"Four entrance prefab candidates imported; consult opening gates\"}");EditorApplication.Exit(0);
        }
    }
}
