using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Phase6.Editor
{
    [InitializeOnLoad]public static class Phase6ModelAuthoring
    {
        const string Evidence="Docs/Phase6/Evidence/ModelIntegration-20261115-01";
        static Phase6ModelAuthoring(){if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string inbox="Temp/Phase6ModelsAuthorRequest.json";
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(inbox))return;
            File.Move(inbox,inbox+".consumed");
            try{Prepare();File.WriteAllText(Evidence+"/AuthorReceipt.json","{\"success\":true,\"utc\":\""+DateTime.UtcNow.ToString("O")+"\"}");}
            catch(Exception ex){File.WriteAllText(Evidence+"/AuthorReceipt.json",JsonUtility.ToJson(new Failure{error=ex.ToString()},true));Debug.LogException(ex);}
        }
        [Serializable]sealed class Failure{public string error;}
        [Serializable]sealed class Report{public Row[] models;}
        [Serializable]sealed class Row{public string kind,shader;public int triangles,vertices;public Vector3 dimensions,modelScale,rootScale;public bool uv,normals;}
        [MenuItem("Tools/Edrath/Fase 6/Integrar modelos contextuales")]
        public static void Prepare()
        {
            var rows=new System.Collections.Generic.List<Row>();
            foreach(var kind in new[]{ResourceSourceKind.Workbench,ResourceSourceKind.Blacksmith,ResourceSourceKind.Merchant,ResourceSourceKind.Mineral,ResourceSourceKind.Plant,ResourceSourceKind.Quest})
            {
                string folder="Assets/Models/Interactable/User"+kind;
                foreach(var name in new[]{"Albedo","Normal","Metallic","Roughness"})
                {
                    var t=(TextureImporter)AssetImporter.GetAtPath(folder+"/"+name+".png");if(t==null)throw new FileNotFoundException(folder+name);
                    t.textureType=name=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;t.textureShape=TextureImporterShape.Texture2D;t.sRGBTexture=name=="Albedo";t.maxTextureSize=4096;t.mipmapEnabled=true;t.isReadable=false;t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;t.textureCompression=TextureImporterCompression.CompressedHQ;t.SaveAndReimport();
                }
                string mask=folder+"/MetalSmoothness.png";
                if(!File.Exists(mask))
                {
                    var m=new Texture2D(2,2,TextureFormat.RGBA32,false,true);var r=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
                    try{m.LoadImage(File.ReadAllBytes(folder+"/Metallic.png"));r.LoadImage(File.ReadAllBytes(folder+"/Roughness.png"));if(m.width!=r.width||m.height!=r.height)throw new InvalidDataException("Mask sizes");var a=m.GetPixels32();var b=r.GetPixels32();for(int i=0;i<a.Length;i++)a[i]=new Color32(a[i].r,0,0,(byte)(255-b[i].r));m.SetPixels32(a);m.Apply();File.WriteAllBytes(mask,m.EncodeToPNG());}finally{Object.DestroyImmediate(m);Object.DestroyImmediate(r);}AssetDatabase.ImportAsset(mask);
                }
                var maskImporter=(TextureImporter)AssetImporter.GetAtPath(mask);maskImporter.textureShape=TextureImporterShape.Texture2D;maskImporter.sRGBTexture=false;maskImporter.isReadable=false;maskImporter.mipmapEnabled=true;maskImporter.maxTextureSize=4096;maskImporter.textureCompression=TextureImporterCompression.CompressedHQ;maskImporter.SaveAndReimport();
                string modelPath=folder+"/"+kind+".fbx";var imp=(ModelImporter)AssetImporter.GetAtPath(modelPath);imp.globalScale=1;imp.importAnimation=false;imp.animationType=ModelImporterAnimationType.None;imp.addCollider=false;imp.materialImportMode=ModelImporterMaterialImportMode.None;imp.importNormals=ModelImporterNormals.Import;imp.importTangents=ModelImporterTangents.CalculateMikk;imp.isReadable=false;imp.SaveAndReimport();
                string matPath=folder+"/User"+kind+"Surface.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,matPath);}
                mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/Albedo.png"));mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/Normal.png"));mat.EnableKeyword("_NORMALMAP");mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(mask));mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_Metallic",1);mat.SetFloat("_Smoothness",1);EditorUtility.SetDirty(mat);
                mat.SetTexture("_MainTex",mat.GetTexture("_BaseMap"));
                string prefab="Assets/Game/Resources/InventoryProps/"+kind+".prefab";var root=PrefabUtility.LoadPrefabContents(prefab);
                try
                {
                    var old=root.transform.Find("Model");if(old!=null)Object.DestroyImmediate(old.gameObject);var view=root.GetComponent<InventoryPropView>();view.Gatherable=null;
                    var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));model.name="Model";model.transform.SetParent(root.transform,false);model.transform.localRotation=Quaternion.Euler(0,180,0)*model.transform.localRotation;
                    foreach(var renderer in model.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=mat;
                    var bounds=BoundsOf(model);float dimension=kind==ResourceSourceKind.Workbench?bounds.size.x:bounds.size.y;float target=kind==ResourceSourceKind.Workbench?1.5f:kind==ResourceSourceKind.Merchant?1.9f:kind==ResourceSourceKind.Blacksmith?.95f:kind==ResourceSourceKind.Mineral?.8f:kind==ResourceSourceKind.Plant?.65f:.8f;
                    if(dimension<=0||float.IsNaN(dimension))throw new InvalidDataException("Model bounds");model.transform.localScale*=target/dimension;bounds=BoundsOf(model);model.transform.localPosition-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)-root.transform.position;bounds=BoundsOf(model);
                    bool gather=kind==ResourceSourceKind.Mineral||kind==ResourceSourceKind.Plant;if(gather)view.Gatherable=model;
                    // Preserve gameplay root, add/fit simple proxy rather than a render MeshCollider.
                    var collider=root.GetComponent<BoxCollider>();if(collider==null)collider=root.AddComponent<BoxCollider>();collider.isTrigger=gather;collider.center=root.transform.InverseTransformPoint(bounds.center);collider.size=bounds.size;var obstacle=root.GetComponent<UnityEngine.AI.NavMeshObstacle>();if(obstacle!=null){obstacle.center=collider.center;obstacle.size=collider.size;}
                    if(view.Selection!=null){var p=view.Selection.localPosition;p.y=.015f;view.Selection.localPosition=p;}
                    var meshes=model.GetComponentsInChildren<MeshFilter>();rows.Add(new Row{kind=kind.ToString(),rootScale=root.transform.localScale,modelScale=model.transform.localScale,dimensions=bounds.size,shader=mat.shader.name,triangles=meshes.Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(i=>(int)f.sharedMesh.GetIndexCount(i)/3)),vertices=meshes.Sum(f=>f.sharedMesh.vertexCount),uv=meshes.All(f=>f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)),normals=meshes.All(f=>f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal))});
                    PrefabUtility.SaveAsPrefabAsset(root,prefab);
                }finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            AssetDatabase.SaveAssets();Directory.CreateDirectory(Evidence);File.WriteAllText(Evidence+"/UnityModelAudit.json",JsonUtility.ToJson(new Report{models=rows.ToArray()},true));
        }
        static Bounds BoundsOf(GameObject model){var r=model.GetComponentsInChildren<Renderer>();if(r.Length==0)throw new InvalidDataException("No renderer");var b=r[0].bounds;foreach(var x in r.Skip(1))b.Encapsulate(x.bounds);return b;}
    }
}
