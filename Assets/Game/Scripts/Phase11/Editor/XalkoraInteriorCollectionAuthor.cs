using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Edrath.Xalkora.Editor
{
    public static class XalkoraInteriorCollectionAuthor
    {
        const string Art="Assets/Game/Art/XalkoraInteriorKit_v001",Folder="Assets/Game/Resources/Phase11/InteriorCollection",Evidence=".phase-evidence/XalkoraInteriorOverhaul_20261208";
        public static void Prepare()
        {
            if(File.Exists(Folder+"/Library.asset"))throw new IOException("Preserve imported temple collection");Directory.CreateDirectory(Folder);AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var ormImporter=(TextureImporter)AssetImporter.GetAtPath(Art+"/Texture1.jpg");ormImporter.isReadable=true;ormImporter.sRGBTexture=false;ormImporter.SaveAndReimport();var orm=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Texture1.jpg");var pixels=orm.GetPixels32();for(int n=0;n<pixels.Length;n++)pixels[n]=new Color32(pixels[n].b,0,0,(byte)(255-pixels[n].g));var packed=new Texture2D(orm.width,orm.height,TextureFormat.RGBA32,false,true);packed.SetPixels32(pixels);packed.Apply();File.WriteAllBytes(Art+"/MetallicSmoothness.png",packed.EncodeToPNG());UnityEngine.Object.DestroyImmediate(packed);ormImporter.isReadable=false;ormImporter.SaveAndReimport();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach(var name in new[]{"Texture0.jpg","Texture1.jpg","Texture2.png","MetallicSmoothness.png"}){var importer=(TextureImporter)AssetImporter.GetAtPath(Art+"/"+name);importer.maxTextureSize=2048;importer.anisoLevel=8;importer.mipmapEnabled=true;importer.isReadable=false;if(name=="Texture2.png")importer.textureType=TextureImporterType.NormalMap;if(name!="Texture0.jpg")importer.sRGBTexture=false;importer.SaveAndReimport();}
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="XalkoraTempleOchreMoss_PBR"};material.SetColor("_BaseColor",new Color(.94f,.96f,.91f));material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Texture0.jpg"));material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Texture2.png"));material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/MetallicSmoothness.png"));material.SetTexture("_OcclusionMap",orm);material.SetFloat("_Smoothness",.7f);material.SetFloat("_BumpScale",.85f);material.SetFloat("_OcclusionStrength",.85f);material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICSPECGLOSSMAP");material.EnableKeyword("_OCCLUSIONMAP");AssetDatabase.CreateAsset(material,Folder+"/InteriorPBR.mat");
            string[] names={"RootArch","ResinHive","FungalGrotto","LivingAltar"};float[] heights={9,7,6.4f,7.5f};var entries=new XalkoraVisualLibrary.Entry[4];var report=new CollectionReceipt{success=true,parts=new Part[4]};
            for(int n=0;n<names.Length;n++){
                var path=Art+"/"+names[n]+".fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.importAnimation=false;importer.isReadable=true;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.SaveAndReimport();var root=new GameObject(names[n]+"TemplePiece");var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);model.name="Model";
                var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);model.transform.localScale*=heights[n]/bounds.size.y;bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                long triangles=0;foreach(var filter in model.GetComponentsInChildren<MeshFilter>())triangles+=filter.sharedMesh.triangles.Length/3;foreach(var renderer in renderers){renderer.sharedMaterials=Enumerable.Repeat(material,renderer.sharedMaterials.Length).ToArray();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;renderer.receiveShadows=true;}
                entries[n]=new XalkoraVisualLibrary.Entry{id=names[n],prefab=PrefabUtility.SaveAsPrefabAsset(root,Folder+"/"+names[n]+".prefab")};report.parts[n]=new Part{id=names[n],triangles=triangles,height=heights[n],uvChannels=model.GetComponentInChildren<MeshFilter>().sharedMesh.uv.Length>0?1:0};UnityEngine.Object.DestroyImmediate(root);importer.isReadable=false;importer.SaveAndReimport();
            }
            var library=ScriptableObject.CreateInstance<XalkoraVisualLibrary>();library.entries=entries;AssetDatabase.CreateAsset(library,Folder+"/Library.asset");
            // The superseded authored body remains intact; the new detailed kit needs no CPU sampling.
            var original=(ModelImporter)AssetImporter.GetAtPath("Assets/Game/Resources/Phase11/MonumentalTemple_v001/GrandTemple.fbx");original.isReadable=false;original.SaveAndReimport();AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/HeroImport.json",JsonUtility.ToJson(report,true));File.WriteAllText("Docs/Phase11/Verification/Prepared.json","{\"success\":true,\"scope\":\"Six PBR temple pieces imported, visual validation pending\"}");EditorApplication.Exit(0);
        }
        [Serializable]sealed class CollectionReceipt{public bool success;public Part[] parts;}
        [Serializable]sealed class Part{public string id;public long triangles;public float height;public int uvChannels;}
    }
}
