using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Phase6.Editor
{
    // Derives only project-owned import settings/materials; source maps stay byte-identical.
    public static class UserChestAuthoring
    {
        const string Folder="Assets/Models/Interactable/UserChest";
        [MenuItem("Tools/Edrath/Fase 6/Integrar cofre del usuario")]
        public static void Prepare()
        {
            AssetDatabase.Refresh();
            foreach(var entry in new[]{("Albedo.png",false),("Normal.png",true)})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/"+entry.Item1);
                if(importer==null)throw new FileNotFoundException(entry.Item1);
                importer.textureType=entry.Item2?TextureImporterType.NormalMap:TextureImporterType.Default;
                importer.textureShape=TextureImporterShape.Texture2D;
                importer.sRGBTexture=!entry.Item2;importer.maxTextureSize=4096;importer.mipmapEnabled=true;importer.isReadable=false;
                importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            // Technical channel packing: Unity metal R, smoothness A = 1 - source roughness.
            string mask=Folder+"/MetalSmoothness.png";
            if(!File.Exists(mask))
            {
                string raw="ArtDirection/raw/3d/UserChest/source/Textures.original/texture_pbr_20250901";
                var metal=new Texture2D(2,2,TextureFormat.RGBA32,false,true);var rough=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
                try
                {
                    if(!metal.LoadImage(File.ReadAllBytes(raw+"_metallic.png"))||!rough.LoadImage(File.ReadAllBytes(raw+"_roughness.png"))||metal.width!=rough.width||metal.height!=rough.height)throw new InvalidDataException("Source mask dimensions");
                    var m=metal.GetPixels32();var r=rough.GetPixels32();for(int i=0;i<m.Length;i++)m[i]=new Color32(m[i].r,0,0,(byte)(255-r[i].r));
                    metal.SetPixels32(m);metal.Apply();File.WriteAllBytes(mask,metal.EncodeToPNG());
                }
                finally{Object.DestroyImmediate(metal);Object.DestroyImmediate(rough);}
                AssetDatabase.ImportAsset(mask);
            }
            var mi=(TextureImporter)AssetImporter.GetAtPath(mask);mi.sRGBTexture=false;mi.maxTextureSize=4096;mi.isReadable=false;mi.mipmapEnabled=true;mi.filterMode=FilterMode.Trilinear;mi.textureCompression=TextureImporterCompression.CompressedHQ;mi.SaveAndReimport();
            var modelImporter=(ModelImporter)AssetImporter.GetAtPath(Folder+"/UserChest.fbx");modelImporter.globalScale=.01f;
            modelImporter.isReadable=false;modelImporter.importAnimation=false;modelImporter.animationType=ModelImporterAnimationType.None;modelImporter.addCollider=false;
            modelImporter.materialImportMode=ModelImporterMaterialImportMode.None;modelImporter.meshCompression=ModelImporterMeshCompression.Off;modelImporter.importNormals=ModelImporterNormals.Import;modelImporter.importTangents=ModelImporterTangents.CalculateMikk;modelImporter.SaveAndReimport();
            string materialPath=Folder+"/UserChest.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="UserChest"};AssetDatabase.CreateAsset(material,materialPath);}
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Albedo.png"));material.SetColor("_BaseColor",Color.white);
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Normal.png"));material.SetFloat("_BumpScale",1);material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(mask));material.EnableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Smoothness",1);material.SetFloat("_Metallic",1);EditorUtility.SetDirty(material);
            const string prefab="Assets/Game/Resources/InventoryProps/Chest.prefab";
            var contents=PrefabUtility.LoadPrefabContents(prefab);
            try
            {
                var previous=contents.transform.Find("Model");if(previous!=null)Object.DestroyImmediate(previous.gameObject);
                var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/UserChest.fbx"));
                model.name="Model";model.transform.SetParent(contents.transform,false);model.transform.localScale*=1.6f;model.transform.localRotation=Quaternion.Euler(0,180,0)*model.transform.localRotation;
                foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=contents.layer;
                foreach(var renderer in model.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=material;
                var lid=model.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Lid");
                var view=contents.GetComponent<InventoryPropView>();view.Lid=lid;view.LidClosedEuler=lid.localEulerAngles;view.LidOpenEuler=view.LidClosedEuler+new Vector3(-45,0,0);view.OpenSeconds=.65f;
                // Match the original prop footprint; root and interaction position stay unchanged.
                if(view.Selection!=null){var p=view.Selection.localPosition;p.y=1.1f;view.Selection.localPosition=p;}
                PrefabUtility.SaveAsPrefabAsset(contents,prefab);
            }
            finally{PrefabUtility.UnloadPrefabContents(contents);}
            AssetDatabase.SaveAssets();
            var imported=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/UserChest.fbx");
            var meshes=imported.GetComponentsInChildren<MeshFilter>(true);
            var audit=new Audit{rootScale=imported.transform.localScale,meshes=meshes.Select(f=>new MeshRow{name=f.name,vertices=f.sharedMesh.vertexCount,triangles=(int)(f.sharedMesh.GetIndexCount(0)/3),readable=f.sharedMesh.isReadable,position=f.transform.localPosition,euler=f.transform.localEulerAngles}).ToArray()};
            string evidence="Docs/Phase6/Evidence/UserChest-20261115-01";Directory.CreateDirectory(evidence);File.WriteAllText(evidence+"/UnityModelAudit.json",JsonUtility.ToJson(audit,true));
            Debug.Log("[USER-CHEST] "+JsonUtility.ToJson(audit));
        }
        [Serializable]sealed class MeshRow{public string name;public int vertices,triangles;public bool readable;public Vector3 position,euler;}
        [Serializable]sealed class Audit{public Vector3 rootScale;public MeshRow[] meshes;}
    }
}
