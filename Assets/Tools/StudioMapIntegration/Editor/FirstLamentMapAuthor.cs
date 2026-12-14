using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentMapAuthor
    {
        public const string Doc="Docs/Phase9/FirstLamentMapIntegration_20261127_01";
        public const string Kit="Assets/Game/Art/Phase9FirstLamentKit_v001";
        const string Source="ArtDirection/derived/3d/FirstLamentKit_v001/FirstLamentParts.fbx";
        const string MaterialPath="Assets/Game/Art/Phase9TripoStudioCandidates_v001/FirstLamentCollection_v001/Materials/FirstLamentCollection_v001_URP.mat";
        [Serializable] public sealed class Part { public string id,kind,zone; public int triangles,row,column; public Vector3 size; public Vector2 desired; public float targetHeight; }
        [Serializable] public sealed class Catalogue { public string utc; public Part[] parts; public int triangles; }
        [Serializable] public sealed class Receipt { public string id,action,utc,error; public bool success; public int parts,triangles; }
        static IEnumerable<T> All<T>(Scene s) where T:Component => s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true));
        static Scene Open()
        {
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve unsaved scenes");
            return EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);
        }
        public static void RunBatch()
        {
            var args=Environment.GetCommandLineArgs();int a=Array.IndexOf(args,"-first-lament-action"),i=Array.IndexOf(args,"-first-lament-id");
            if(a<0||i<0)throw new ArgumentException("Explicit action/id required");string action=args[a+1],id=args[i+1];
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^[A-Za-z0-9_-]+$"))throw new ArgumentException("Unsafe id");
            Directory.CreateDirectory(Doc+"/Runs");string output=Doc+"/Runs/"+id+".json";if(File.Exists(output))throw new IOException("Fresh result required");
            var receipt=new Receipt{id=id,action=action,utc=DateTime.UtcNow.ToString("O")};
            try
            {
                if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Preserve Editor version");
                if(action=="parts") { var parts=ImportParts();receipt.parts=parts.parts.Length;receipt.triangles=parts.triangles;InspectWorld(id); }
                else if(action=="inspect")InspectDungeon(id);
                else if(action=="apply")ApplyDungeon(id);
                else if(action=="verify")VerifyDungeon(id);
                else if(action=="refine")throw new InvalidOperationException("Exterior refinement withdrawn; interior uses explicit authored placements");
                else if(action=="build")StudioMapIntegrationAuthor.BuildFirstLamentMap(id);
                else throw new ArgumentException("Unsupported stage: "+action);
                receipt.success=true;
            }
            catch(Exception e){receipt.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(output,JsonUtility.ToJson(receipt,true));Debug.Log("[FIRST-LAMENT-MAP] "+JsonUtility.ToJson(receipt));EditorApplication.Exit(receipt.success?0:2);
        }
        static Bounds BoundsOf(GameObject go)
        {
            var renderers=go.GetComponentsInChildren<Renderer>();if(renderers.Length==0)throw new InvalidDataException("No visible part");
            var b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);return b;
        }
        static GameObject PartObject(MeshFilter source,Material material)
        {
            var root=new GameObject(source.name);var model=new GameObject("Model");model.transform.SetParent(root.transform,false);
            model.transform.localRotation=source.transform.rotation;model.transform.localScale=source.transform.lossyScale;
            model.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;model.AddComponent<MeshRenderer>().sharedMaterial=material;
            var b=BoundsOf(root);model.transform.localPosition-=new Vector3(b.center.x,b.min.y,b.center.z);return root;
        }
        static Catalogue ImportParts()
        {
            if(Directory.Exists(Kit))throw new IOException("Preserve existing kit; no repeated import");
            Directory.CreateDirectory(Kit);File.Copy(Source,Kit+"/FirstLamentParts.fbx",false);
            AssetDatabase.ImportAsset(Kit+"/FirstLamentParts.fbx",ImportAssetOptions.ForceSynchronousImport);
            var importer=(ModelImporter)AssetImporter.GetAtPath(Kit+"/FirstLamentParts.fbx");importer.isReadable=false;importer.importAnimation=false;importer.addCollider=false;importer.importNormals=ModelImporterNormals.Import;importer.importTangents=ModelImporterTangents.CalculateMikk;importer.meshCompression=ModelImporterMeshCompression.Off;importer.SaveAndReimport();
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+"/FirstLamentParts.fbx");var filters=source.GetComponentsInChildren<MeshFilter>().OrderBy(f=>f.name,StringComparer.Ordinal).ToArray();
            if(filters.Length!=33)throw new InvalidDataException("33 components required");var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);if(material==null)throw new InvalidDataException("Shared approved source material missing");
            var rows=new List<Part>();var sheet=new Texture2D(1536,1536,TextureFormat.RGBA32,false);sheet.SetPixels(Enumerable.Repeat(new Color(.07f,.09f,.10f),1536*1536).ToArray());
            try
            {
                foreach(var f in filters)
                {
                    var root=PartObject(f,material);
                    try
                    {
                        var b=BoundsOf(root);int index=rows.Count;int triangles=Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(int)f.sharedMesh.GetIndexCount(s)/3);
                        var row=new Part{id=f.name,size=b.size,triangles=triangles,row=index/6,column=index%6};rows.Add(row);
                        var image=Preview(root,b);sheet.SetPixels(row.column*256,(5-row.row)*256,256,256,image.GetPixels());Object.DestroyImmediate(image);
                    }
                    finally{Object.DestroyImmediate(root);}
                }
                sheet.Apply();File.WriteAllBytes(Doc+"/PartsSheet.png",sheet.EncodeToPNG());
            }
            finally{Object.DestroyImmediate(sheet);}
            var catalogue=new Catalogue{utc=DateTime.UtcNow.ToString("O"),parts=rows.ToArray(),triangles=rows.Sum(r=>r.triangles)};
            if(catalogue.triangles!=884932)throw new InvalidDataException("Separated mesh triangle count changed");
            File.WriteAllText(Doc+"/PartCatalogue.json",JsonUtility.ToJson(catalogue,true));AssetDatabase.SaveAssets();return catalogue;
        }
        static Texture2D Preview(GameObject root,Bounds bounds)
        {
            var preview=new PreviewRenderUtility();
            try
            {
                var clone=Object.Instantiate(root);preview.AddSingleGO(clone);preview.camera.orthographic=true;preview.camera.aspect=1;preview.camera.clearFlags=CameraClearFlags.SolidColor;preview.camera.backgroundColor=new Color(.07f,.09f,.10f);preview.camera.nearClipPlane=.0001f;preview.camera.farClipPlane=100;
                preview.camera.transform.position=bounds.center+new Vector3(1,.45f,-1).normalized*(bounds.size.magnitude+2);preview.camera.transform.LookAt(bounds.center);
                float maxX=0,maxY=0;for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2){var p=preview.camera.transform.InverseTransformPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z)));maxX=Mathf.Max(maxX,Mathf.Abs(p.x));maxY=Mathf.Max(maxY,Mathf.Abs(p.y));}
                preview.camera.orthographicSize=Mathf.Max(maxX,maxY)*1.18f;preview.lights[0].intensity=1.6f;preview.lights[0].transform.rotation=Quaternion.Euler(35,30,0);preview.lights[1].intensity=1;preview.ambientColor=new Color(.5f,.5f,.5f);
                preview.BeginStaticPreview(new Rect(0,0,256,256));preview.Render(true);return preview.EndStaticPreview();
            }
            finally{preview.Cleanup();}
        }
        [Serializable] sealed class WorldContext { public Vector3 spawn,dungeonEntrance; public List<string> names=new List<string>(); public int colliders; }
        static void InspectWorld(string id)
        {
            var scene=Open();var ground=All<VeldrathGround>(scene).Single();var context=new WorldContext{dungeonEntrance=ground.At(VeldrathRegionalLocations.ExteriorXZ(0)),colliders=All<Collider>(scene).Count()};
            foreach(var t in All<Transform>(scene))if(t.name.IndexOf("Spawn",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("Rest",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("Entrance",StringComparison.OrdinalIgnoreCase)>=0)context.names.Add(t.name+"="+t.position);
            File.WriteAllText(Doc+"/"+id+"-world.json",JsonUtility.ToJson(context,true));
        }
    }
}
