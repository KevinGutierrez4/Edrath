using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Edrath.TripoStudio.Editor
{
    // Read-only inspection of the completed candidate library plus temporary seam assemblies.
    public static class StudioLibraryInspection
    {
        const string Root="Assets/Game/Art/Phase9TripoStudioCandidates_v001/";
        [Serializable] public sealed class Job {public string runId,outputDirectory;public string[] ids;}
        [Serializable] public sealed class TextureRow {public string path,format;public int width,height,mips;public bool readable;public long residentBytes;}
        [Serializable] public sealed class Row
        {
            public string id,prefab,model;public long triangles;public int meshCount,materialCount,colliderCount;
            public bool allReadWriteOff,allUrp,hasNormals,hasUV,rootUnitScale,notInCampaignDependencies;
            public Vector3 size,pivotToMin,pivotToMax;public TextureRow[] textures;
        }
        [Serializable] public sealed class AssemblyRow {public string id;public int instances;public long triangles;public bool unitRoots;public string[] captures;}
        [Serializable] public sealed class Receipt
        {
            public string runId,utc,unityVersion,error,captureKind;
            public bool executed,success,campaignSceneSaved,humanArtApproved,campaignHasNoCandidateReferences;
            public Row[] items;public AssemblyRow[] assemblies;
        }
        static Bounds BoundsOf(GameObject go)
        {var rs=go.GetComponentsInChildren<Renderer>(true);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
        static long Triangles(GameObject go)=>go.GetComponentsInChildren<MeshFilter>(true).Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(long)f.sharedMesh.GetIndexCount(s)/3));
        static Row Inspect(string id,HashSet<string> dependencies)
        {
            var prefab=Root+id+"/Candidate_"+id+".prefab";var model=Root+id+"/"+id+(File.Exists(Root+id+"/"+id+".fbx")?".fbx":".obj");
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(prefab);if(asset==null)throw new InvalidDataException("Missing candidate "+id);
            var importer=AssetImporter.GetAtPath(model) as ModelImporter;if(importer==null)throw new InvalidDataException("Missing native model importer "+id);
            var meshes=asset.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh).Distinct().ToArray();
            var materials=asset.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
            var textures=materials.SelectMany(m=>m.GetTexturePropertyNames().Select(n=>m.GetTexture(n))).OfType<Texture2D>().Distinct().ToArray();
            var b=BoundsOf(asset);
            var row=new Row {id=id,prefab=prefab,model=model,triangles=Triangles(asset),meshCount=meshes.Length,
                materialCount=materials.Length,colliderCount=asset.GetComponentsInChildren<Collider>(true).Length,
                allReadWriteOff=!importer.isReadable&&meshes.All(m=>!m.isReadable)&&textures.All(t=>!t.isReadable),
                allUrp=materials.All(m=>m!=null&&m.shader!=null&&m.shader.name=="Universal Render Pipeline/Lit"&&!ShaderUtil.ShaderHasError(m.shader)),
                hasNormals=meshes.All(m=>m.HasVertexAttribute(VertexAttribute.Normal)),hasUV=meshes.All(m=>m.HasVertexAttribute(VertexAttribute.TexCoord0)),
                rootUnitScale=asset.transform.localScale==Vector3.one,notInCampaignDependencies=!dependencies.Contains(prefab),
                size=b.size,pivotToMin=b.min,pivotToMax=b.max,
                textures=textures.Select(t=>new TextureRow {path=AssetDatabase.GetAssetPath(t),format=t.format.ToString(),width=t.width,height=t.height,mips=t.mipmapCount,
                    readable=t.isReadable,residentBytes=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)}).ToArray()};
            if(row.triangles>30000||row.triangles<1||!row.allReadWriteOff||!row.allUrp||!row.hasNormals||!row.hasUV||!row.rootUnitScale||!row.notInCampaignDependencies||row.colliderCount!=0)
                throw new InvalidDataException("Candidate library gate failed "+JsonUtility.ToJson(row));
            return row;
        }
        static AssemblyRow Assembly(string id,string output)
        {
            var root=new GameObject(id);
            GameObject Add(string asset,Vector3 p,float yaw=0)
            {
                var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+asset+"/Candidate_"+asset+".prefab"));
                go.transform.SetParent(root.transform,false);go.transform.localPosition=p;go.transform.localRotation=Quaternion.Euler(0,yaw,0);return go;
            }
            try
            {
                if(id=="RailThreeFourMeterModules")
                {
                    for(int i=0;i<3;i++)Add("BridgeRailModule_v002",new Vector3(4*i,0,0));
                    var b=BoundsOf(root);if(Mathf.Abs(b.size.x-12)>.001f||Mathf.Abs(b.size.z-.35f)>.001f)throw new InvalidDataException("Rail module mating planes drifted.");
                }
                else
                {
                    Add("WallCorner_v002",Vector3.zero);Add("WallStraight",new Vector3(2,0,.4f));Add("WallStraight",new Vector3(.4f,0,2),-90);
                    Add("WallPillar_v002",new Vector3(6,0,.4f));Add("WallPillar_v002",new Vector3(.4f,0,6));
                    Add("WallButtress_v002",new Vector3(3.5f,0,-1));
                }
                return new AssemblyRow {id=id,instances=root.transform.childCount,triangles=Triangles(root),
                    unitRoots=root.transform.Cast<Transform>().All(t=>t.localScale==Vector3.one),captures=StudioCandidateAudit.Capture(root,id,output)};
            }
            finally {Object.DestroyImmediate(root);}
        }
        public static void RunBatch()
        {
            var args=Environment.GetCommandLineArgs();int k=Array.IndexOf(args,"-tripoStudioLibraryJob");
            if(k<0||k+1>=args.Length)throw new ArgumentException("Fresh library job required.");
            var job=JsonUtility.FromJson<Job>(File.ReadAllText(args[k+1]));
            if(Directory.Exists(job.outputDirectory))throw new IOException("Preserve old evidence.");Directory.CreateDirectory(job.outputDirectory);
            var receipt=new Receipt {runId=job.runId,utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,executed=true,
                captureKind="Temporary native asset assemblies, never saved into campaign. Not gameplay or performance approval."};
            var rows=new List<Row>();var assemblies=new List<AssemblyRow>();
            try
            {
                if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Preserve Unity version.");
                var deps=new HashSet<string>(AssetDatabase.GetDependencies("Assets/Scenes/VeldrathReference.unity",true));
                receipt.campaignHasNoCandidateReferences=deps.All(p=>!p.StartsWith(Root,StringComparison.Ordinal));
                if(!receipt.campaignHasNoCandidateReferences)throw new InvalidDataException("Candidate leaked into campaign dependencies.");
                foreach(var id in job.ids)rows.Add(Inspect(id,deps));
                assemblies.Add(Assembly("RailThreeFourMeterModules",job.outputDirectory));assemblies.Add(Assembly("WallCornerJunction",job.outputDirectory));
                receipt.success=true;
            }
            catch(Exception e){receipt.error=e.ToString();Debug.LogException(e);}
            receipt.items=rows.ToArray();receipt.assemblies=assemblies.ToArray();
            File.WriteAllText(Path.Combine(job.outputDirectory,"receipt.json"),JsonUtility.ToJson(receipt,true));
            Debug.Log("[TRIPO-LIBRARY] "+JsonUtility.ToJson(receipt));if(Application.isBatchMode)EditorApplication.Exit(receipt.success?0:2);
        }
    }
}
