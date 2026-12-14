using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using Edrath.Veldrath.Editor;
using Unity.AI.Navigation;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    [InitializeOnLoad] public static partial class StudioMapIntegrationAuthor
    {
        public const string Doc="Docs/Phase9/TripoMapIntegration_20261125_01";
        public static string AssetsFolder="Assets/Game/Data/Phase9Veldrath/StudioMapIntegration";
        public const string Candidates="Assets/Game/Art/Phase9TripoStudioCandidates_v001/";
        [Serializable]sealed class Request {public string id,command;}
        [Serializable]sealed class Envelope {public string id,command,utc,unity,error;public bool success;}
        static StudioMapIntegrationAuthor(){if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string path="Temp/EdrathStudioMapRequest.json";
            if(Application.isBatchMode||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(path))return;
            var request=JsonUtility.FromJson<Request>(File.ReadAllText(path));
            if(request==null||!System.Text.RegularExpressions.Regex.IsMatch(request.id??"","^[A-Za-z0-9_-]+$"))return;
            File.Move(path,"Temp/EdrathStudioMapRequest_"+request.id+".json");
            Directory.CreateDirectory(Doc+"/Runs");string output=Doc+"/Runs/"+request.id+".json";
            if(File.Exists(output))throw new IOException("Fresh request/result required.");
            var result=new Envelope{id=request.id,command=request.command,utc=DateTime.UtcNow.ToString("O"),unity=Application.unityVersion};
            try
            {
                if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Unexpected Editor version.");
                if(request.command=="inspect")Inspect(request.id);
                else if(request.command=="capture-before")CaptureScene(request.id,false);
                else if(request.command=="refresh")AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                else ExecuteIntegration(request.command,request.id);
                result.success=true;
            }
            catch(Exception e){result.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(output,JsonUtility.ToJson(result,true));Debug.Log("[STUDIO-MAP] "+JsonUtility.ToJson(result));
        }
        public static void RunBatch()
        {
            var args=Environment.GetCommandLineArgs();int a=Array.IndexOf(args,"-studio-map-action"),b=Array.IndexOf(args,"-studio-map-id");
            if(a<0||b<0||a+1>=args.Length||b+1>=args.Length)throw new ArgumentException("Explicit fresh map action/id required.");
            string command=args[a+1],id=args[b+1];
            if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^[A-Za-z0-9_-]+$"))throw new ArgumentException("Invalid evidence id.");
            Directory.CreateDirectory(Doc+"/Runs");string path=Doc+"/Runs/"+id+".json";if(File.Exists(path))throw new IOException("Preserve prior result.");
            var result=new Envelope{id=id,command=command,utc=DateTime.UtcNow.ToString("O"),unity=Application.unityVersion};
            try
            {
                if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Unexpected Editor version.");
                if(command=="inspect")Inspect(id);
                else if(command=="capture-before")CaptureScene(id,false);
                else ExecuteIntegration(command,id);
                result.success=true;
            }
            catch(Exception e){result.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(path,JsonUtility.ToJson(result,true));Debug.Log("[STUDIO-MAP] "+JsonUtility.ToJson(result));EditorApplication.Exit(result.success?0:2);
        }
        static void ExecuteIntegration(string command,string id)
        {
            if(command=="apply")Apply(id);
            else if(command=="capture-after")CaptureScene(id,true);
            else if(command=="verify")Verify(id);
            else if(command=="build")BuildIntegratedCampaign(id);
            else if(command=="scale-apply")ApplyWorldScale(id);
            else if(command=="scale-porch")CorrectScaledPorches(id);
            else if(command=="scale-keepers")CorrectKeeperClearance(id);
            else if(command=="scale-build")BuildIntegratedCampaign(id,ScaleDoc);
            else if(command=="polish-inspect")InspectPolish(id);
            else if(command=="polish-apply")ApplyPolish(id);
            else if(command=="polish-details")FinishPolishDetails(id);
            else if(command=="polish-accents")RefinePolishAccents(id);
            else if(command=="polish-town-mask")MaskPolishTownPaving(id);
            else if(command=="npc-neck-inspect")InspectNpcNeck(id);
            else if(command=="npc-neck-apply")PromoteNpcNeck(id);
            else if(command=="npc-neck-build")BuildIntegratedCampaign(id,NpcNeckDoc);
            else if(command=="polish-build")BuildIntegratedCampaign(id,PolishDoc);
            else throw new InvalidOperationException("Unknown fixed integration action: "+command);
        }
        static IEnumerable<T> All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true));
        static Scene Open()
        {
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved Editor scenes first.");
            return EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);
        }
        static Bounds BoundsOf(GameObject go)
        {var rr=go.GetComponentsInChildren<Renderer>(true);if(rr.Length==0)throw new InvalidDataException("No renderer: "+go.name);var b=rr[0].bounds;foreach(var r in rr.Skip(1))b.Encapsulate(r.bounds);return b;}
        public static Mesh CopyReadable(Mesh source)
        {
            using(var data=MeshUtility.AcquireReadOnlyMeshData(source))
            using(var v=new NativeArray<Vector3>(data[0].vertexCount,Allocator.TempJob))
            using(var n=new NativeArray<Vector3>(data[0].vertexCount,Allocator.TempJob))
            using(var uv=new NativeArray<Vector2>(data[0].vertexCount,Allocator.TempJob))
            {
                data[0].GetVertices(v);data[0].GetNormals(n);data[0].GetUVs(0,uv);
                var mesh=new Mesh{name=source.name+"_DerivedCopy",indexFormat=source.indexFormat};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.subMeshCount=data[0].subMeshCount;
                for(int sub=0;sub<data[0].subMeshCount;sub++)
                {var desc=data[0].GetSubMesh(sub);using(var ix=new NativeArray<int>(desc.indexCount,Allocator.TempJob)){data[0].GetIndices(ix,sub);mesh.SetIndices(ix.ToArray(),desc.topology,sub);}}
                mesh.RecalculateBounds();mesh.RecalculateTangents();return mesh;
            }
        }
        static Mesh CandidateMesh(string id,out Material material)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Candidates+id+"/Candidate_"+id+".prefab");
            if(prefab==null)throw new InvalidDataException("Unknown candidate "+id);
            var clone=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var filters=clone.GetComponentsInChildren<MeshFilter>();if(filters.Length!=1)throw new InvalidDataException("Explicit single mesh source required.");
                var f=filters[0];material=f.GetComponent<MeshRenderer>().sharedMaterial;var mesh=CopyReadable(f.sharedMesh);
                var matrix=clone.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;var normal=matrix.inverse.transpose;
                mesh.vertices=mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();mesh.normals=mesh.normals.Select(n=>normal.MultiplyVector(n).normalized).ToArray();
                var points=mesh.vertices;var normals=mesh.normals;var indices=mesh.triangles;double agreement=0;
                for(int i=0;i<indices.Length;i+=3)agreement+=Vector3.Dot(Vector3.Cross(points[indices[i+1]]-points[indices[i]],points[indices[i+2]]-points[indices[i]]),normals[indices[i]]+normals[indices[i+1]]+normals[indices[i+2]]);
                // Baking a reflected FBX hierarchy into positions must also bake its culling handedness.
                // Native renderers handle that reflection; an identity-transform derived mesh cannot omit it.
                if(agreement<0){for(int i=0;i<indices.Length;i+=3){int swap=indices[i+1];indices[i+1]=indices[i+2];indices[i+2]=swap;}mesh.triangles=indices;}
                Debug.Log("[STUDIO-SOURCE] "+id+" determinant="+matrix.determinant+" normalAgreement="+agreement+" windingReversed="+(agreement<0));
                mesh.RecalculateBounds();mesh.RecalculateTangents();return mesh;
            }
            finally{Object.DestroyImmediate(clone);}
        }
        [Serializable]sealed class SourceMeshDiagnostic {public Vector3[] vertices;public int[] triangles;}
        [Serializable]sealed class SourceRow {public string id;public Vector3 size;public int triangles;public float deckHeight,deckMinX,deckMaxX,laneHalfWidth;public float[] highestAreaBands;}
        [Serializable]sealed class ObjectRow {public string name;public Vector3 position,size,rotation;public int colliders,renderers;}
        [Serializable]sealed class BridgeRow {public string id;public float length,width,minY,maxY,waterY;public Vector3 start,end,centre;}
        [Serializable]sealed class Context
        {public string utc,navGeometry;public int layer;public Vector2 origin;public Vector3 gridSize;public SourceRow[] sources;public ObjectRow[] walls,relief;public BridgeRow[] bridges;public Vector3 transition;}
        static void Inspect(string id)
        {
            var scene=Open();var ground=All<VeldrathGround>(scene).Single();var net=ground.RegionalSurface.RiverTerrain;
            var report=new Context {utc=DateTime.UtcNow.ToString("O"),navGeometry=All<NavMeshSurface>(scene).Single().useGeometry.ToString(),layer=All<NavMeshSurface>(scene).Single().gameObject.layer,
                origin=ground.RegionalSurface.Origin,gridSize=new Vector3(ground.RegionalSurface.CellsX*4,0,ground.RegionalSurface.CellsZ*4),transition=ground.At(new Vector2(595.2f,570.4f))};
            var sources=new List<SourceRow>();
            foreach(string name in new[]{"BridgeMainTimberSpan_v003","BridgeSecondaryStoneSpan_v002"})
            {
                var mesh=CandidateMesh(name,out _);try
                {
                    Directory.CreateDirectory(Doc+"/Context");File.WriteAllText(Doc+"/Context/"+id+"-"+name+"-mesh.json",JsonUtility.ToJson(new SourceMeshDiagnostic{vertices=mesh.vertices,triangles=mesh.triangles}));
                    var floor=new FloorField(mesh);sources.Add(new SourceRow{id=name,size=mesh.bounds.size,triangles=mesh.triangles.Length/3,deckHeight=floor.Height,
                        deckMinX=floor.MinX,deckMaxX=floor.MaxX,laneHalfWidth=floor.HalfWidth,highestAreaBands=floor.TopBands});
                }finally{Object.DestroyImmediate(mesh);}
            }
            report.sources=sources.ToArray();ObjectRow Row(Transform t)=>new ObjectRow{name=t.name,position=t.position,rotation=t.eulerAngles,size=BoundsOf(t.gameObject).size,
                colliders=t.GetComponentsInChildren<Collider>(true).Length,renderers=t.GetComponentsInChildren<Renderer>(true).Length};
            report.walls=All<Transform>(scene).Where(t=>t.name.StartsWith("StoreCityWall_")&&t.gameObject.activeInHierarchy).Select(Row).ToArray();
            report.relief=All<Transform>(scene).Where(t=>(t.name.StartsWith("NaturalOutcrop_")||t.name.StartsWith("EasternCoastRock_"))&&t.gameObject.activeInHierarchy).Select(Row).ToArray();
            report.bridges=net.Bridges.Select(b=>{int middle=b.Left.Length/2;var centre=(b.Left[middle]+b.Right[middle])*.5f;net.Nearest(new Vector2(centre.x,centre.z),out var water,out _);return new BridgeRow{id=b.Id,length=b.Length,width=b.Width,minY=b.Left.Concat(b.Right).Min(p=>p.y),maxY=b.Left.Concat(b.Right).Max(p=>p.y),start=(b.Left[0]+b.Right[0])*.5f,end=(b.Left.Last()+b.Right.Last())*.5f,centre=centre,waterY=water.y};}).ToArray();
            var installed=All<StudioEnvironmentIntegration>(scene).SingleOrDefault();if(installed!=null)foreach(var fit in installed.Bridges)
            {var copy=CopyReadable(fit.Presentation.sharedMesh);File.WriteAllText(Doc+"/Context/"+id+"-"+fit.BridgeId+"-fitted.json",JsonUtility.ToJson(new SourceMeshDiagnostic{vertices=copy.vertices,triangles=copy.triangles}));Object.DestroyImmediate(copy);}
            Directory.CreateDirectory(Doc+"/Context");File.WriteAllText(Doc+"/Context/"+id+".json",JsonUtility.ToJson(report,true));
        }
        static void CaptureScene(string id,bool after)
        {
            var scene=Open();var ground=All<VeldrathGround>(scene).Single();string folder=Doc+"/Captures/"+id;if(Directory.Exists(folder))throw new IOException("Preserve prior captures.");Directory.CreateDirectory(folder);
            var go=new GameObject("Transient Studio map review camera");var cam=go.AddComponent<Camera>();cam.enabled=false;cam.aspect=16f/9;cam.fieldOfView=52;cam.nearClipPlane=.05f;cam.farClipPlane=500;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.12f,.16f,.18f);
            bool fog=RenderSettings.fog;RenderSettings.fog=false;
            try
            {
                void Shot(string name,Vector3 target,Vector3 offset)
                {cam.transform.position=target+offset;cam.transform.LookAt(target);foreach(var batch in All<VeldrathGrassBatch>(scene).Where(b=>b.isActiveAndEnabled))batch.Submit(cam);VeldrathCapture.Render(cam,folder+"/"+name+".png",1600,900);}
                int i=0;foreach(var b in ground.RegionalSurface.RiverTerrain.Bridges)
                {int middle=b.Left.Length/2;var centre=(b.Left[middle]+b.Right[middle])*.5f;Shot("Bridge"+(++i),centre,new Vector3(22,14,-27));Shot("Bridge"+i+"-landing",(b.Left[0]+b.Right[0])*.5f,new Vector3(7,4,-9));}
                for(i=0;i<2;i++){var c=ground.At(new Vector2(i==0?249.6f:297.6f,i==0?21.6f:357.6f));Shot("Town"+(i+1),c,new Vector3(95,105,-115));Shot("Town"+(i+1)+"-wall",c+new Vector3(0,0,68),new Vector3(15,10,-20));}
                var at=ground.At(new Vector2(595.2f,570.4f));Shot("Coast",at,new Vector3(65,70,-88));Shot("Frontier",at,new Vector3(16,10,-23));
                File.WriteAllText(folder+"/Scope.txt","Saved cumulative scene, native camera renders. Fog temporarily disabled for geometry review; no camera settings saved. No human art approval inferred.");
            }
            finally{RenderSettings.fog=fog;Object.DestroyImmediate(go);}
        }
        // Spatially indexed upward faces identify the actual walk deck, not a guessed fixed Y.
        sealed class FloorField
        {
            public readonly float Height,MinX,MaxX,HalfWidth;public readonly float[] TopBands;
            public readonly int[] FaceIndices;
            readonly Vector3[] pts;readonly int[] indices;readonly Dictionary<Vector2Int,List<int>> bins=new Dictionary<Vector2Int,List<int>>();
            const float Cell=.35f;
            public FloorField(Mesh mesh)
            {
                pts=mesh.vertices;indices=mesh.triangles;var bands=new Dictionary<int,float>();var eligible=new List<int>();
                for(int i=0;i<indices.Length;i+=3)
                {
                    var a=pts[indices[i]];var b=pts[indices[i+1]];var c=pts[indices[i+2]];var n=Vector3.Cross(b-a,c-a);float y=(a.y+b.y+c.y)/3;
                    if(n.y<=0||n.normalized.y<.65f||y<mesh.bounds.size.y*.3f||y>mesh.bounds.size.y*.86f)continue;
                    int band=Mathf.RoundToInt(y/.06f);bands.TryGetValue(band,out float area);bands[band]=area+n.y;eligible.Add(i);
                }
                if(bands.Count==0)throw new InvalidDataException("No source deck surface found.");TopBands=bands.OrderByDescending(p=>p.Value).Take(6).Select(p=>p.Key*.06f).ToArray();
                // The timber deck slopes along its source X axis. Follow its highest central
                // upward surface instead of confusing a single area band with the whole deck.
                const int samples=65;var central=new float[samples];
                for(int s=0;s<samples;s++)
                {
                    float x=Mathf.Lerp(mesh.bounds.min.x+.04f,mesh.bounds.max.x-.04f,s/(samples-1f));float top=float.NegativeInfinity;
                    foreach(float z in new[]{-.2f,0,.2f})foreach(int i in eligible)
                        if(VeldrathRiverNetwork.Triangle(new Vector2(x,z),pts[indices[i]],pts[indices[i+1]],pts[indices[i+2]],out float y))top=Mathf.Max(top,y);
                    central[s]=top;
                }
                var usable=central.Where(float.IsFinite).OrderBy(y=>y).ToArray();if(usable.Length<samples/2)throw new InvalidDataException("Source central deck profile incomplete.");Height=usable[usable.Length/2];
                for(int s=0;s<samples;s++)if(!float.IsFinite(central[s])){int near=Enumerable.Range(0,samples).Where(j=>float.IsFinite(central[j])).OrderBy(j=>Mathf.Abs(j-s)).First();central[s]=central[near];}
                float Profile(float x){float q=Mathf.Clamp01((x-(mesh.bounds.min.x+.04f))/(mesh.bounds.size.x-.08f))*(samples-1);int k=Mathf.Min(Mathf.FloorToInt(q),samples-2);return Mathf.Lerp(central[k],central[k+1],q-k);}
                var valid=eligible.Where(i=>{var centre=(pts[indices[i]]+pts[indices[i+1]]+pts[indices[i+2]])/3;return Mathf.Abs(centre.y-Profile(centre.x))<.2f;}).ToArray();
                FaceIndices=valid;
                MinX=valid.Min(i=>Mathf.Min(pts[indices[i]].x,Mathf.Min(pts[indices[i+1]].x,pts[indices[i+2]].x)));
                MaxX=valid.Max(i=>Mathf.Max(pts[indices[i]].x,Mathf.Max(pts[indices[i+1]].x,pts[indices[i+2]].x)));
                foreach(int i in valid)
                {
                    var a=pts[indices[i]];var b=pts[indices[i+1]];var c=pts[indices[i+2]];
                    for(int z=Mathf.FloorToInt(Mathf.Min(a.z,Mathf.Min(b.z,c.z))/Cell);z<=Mathf.FloorToInt(Mathf.Max(a.z,Mathf.Max(b.z,c.z))/Cell);z++)
                    for(int x=Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x))/Cell);x<=Mathf.FloorToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))/Cell);x++)
                    {var key=new Vector2Int(x,z);if(!bins.TryGetValue(key,out var list))bins[key]=list=new List<int>();list.Add(i);}
                }
                var widths=new List<float>();
                for(int x=1;x<10;x++)
                {
                    float at=Mathf.Lerp(MinX,MaxX,x/10f),left=0,right=0;
                    float gap=0;
                    for(float z=0;z<mesh.bounds.extents.z;z+=.025f){if(Try(at,z,out _)){left=z;gap=0;}else if((gap+=.025f)>.125f)break;}
                    gap=0;
                    for(float z=0;z<mesh.bounds.extents.z;z+=.025f){if(Try(at,-z,out _)){right=z;gap=0;}else if((gap+=.025f)>.125f)break;}
                    if(Mathf.Min(left,right)>.4f)widths.Add(Mathf.Min(left,right));
                }
                widths.Sort();if(widths.Count==0)throw new InvalidDataException("Source has no continuous central deck.");HalfWidth=widths[widths.Count/2]*.94f;
            }
            public bool Try(float x,float z,out float y)
            {
                y=float.NegativeInfinity;if(!bins.TryGetValue(new Vector2Int(Mathf.FloorToInt(x/Cell),Mathf.FloorToInt(z/Cell)),out var list))return false;
                foreach(int i in list)if(VeldrathRiverNetwork.Triangle(new Vector2(x,z),pts[indices[i]],pts[indices[i+1]],pts[indices[i+2]],out float h))y=Mathf.Max(y,h);
                return !float.IsNegativeInfinity(y);
            }
            public float At(float x,float z){if(Try(x,z,out float h)||Try(Mathf.Clamp(x,MinX+.01f,MaxX-.01f),0,out h))return h;return Height;}
        }
    }
}
