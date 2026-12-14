using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.ArtTests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Prologue.Editor
{
    public static class PrologueRuinsFloorSafety
    {
        const string AssetRoot="Assets/Game/Prologue/Completion/";
        [Serializable] sealed class Query { public string assetPath,modelSha256;public bool editorQueryOnly=true,dynamicGateExcluded=true; }
        public static void BakeQuery()
        {
            string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);
            try
            {
                EditorSceneManager.OpenScene(PrologueScenes.Ruins);var actor=UnityEngine.Object.FindAnyObjectByType<Edrath.Player.ProtagonistController>();var gate=UnityEngine.Object.FindAnyObjectByType<PrologueMechanicalGate>();Physics.SyncTransforms();
                var bounds=new Bounds(new Vector3(0,12,-88),new Vector3(110,80,235));var sources=new List<NavMeshBuildSource>();var markups=new List<NavMeshBuildMarkup>{new NavMeshBuildMarkup{root=gate.Blocker.transform,ignoreFromBuild=true}};NavMeshBuilder.CollectSources(bounds,actor.Settings.GroundLayers,NavMeshCollectGeometry.PhysicsColliders,0,markups,sources);
                var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=actor.Settings.Radius+.08f;settings.agentHeight=actor.Settings.Height;settings.agentClimb=actor.Settings.StepHeight;settings.agentSlope=actor.Settings.SlopeLimit;settings.overrideVoxelSize=true;settings.voxelSize=actor.Settings.Radius/3;
                var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);if(data==null)throw new Exception("Editor navigation query failed");
                const string asset="Assets/Game/Prologue/Editor/Generated/RuinsFloorContinuityQuery_v001.asset";if(File.Exists(asset))throw new Exception("Preserve query asset");AssetDatabase.CreateAsset(data,asset);AssetDatabase.SaveAssets();
                const string reference=".phase-evidence/PrologueProduction_20261208/RuinsNavigationQuery.json";var query=JsonUtility.FromJson<Query>(File.ReadAllText(reference));File.Copy(reference,".phase-backups/RuinsFloor_20261211/RuinsNavigationQuery.json",false);query.assetPath=asset;File.WriteAllText(reference,JsonUtility.ToJson(query,true));File.WriteAllText(root+"/Prepared.json","{\"success\":true,\"editorQueryOnly\":true}");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);File.WriteAllText(root+"/Failure.txt",e.ToString());EditorApplication.Exit(1);}
        }
        static readonly List<Vector3> vertices=new List<Vector3>();static readonly List<int> triangles=new List<int>();static readonly List<Vector2> uv=new List<Vector2>();
        static void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{new Vector2(0,0),new Vector2(Vector3.Distance(a,b)*.5f,0),new Vector2(Vector3.Distance(a,b)*.5f,Vector3.Distance(b,c)*.5f),new Vector2(0,Vector3.Distance(b,c)*.5f)});triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
        static void Slab(Vector3[] top,float thickness)
        {
            // Each supplied footprint is convex. Face winding is checked in world space.
            for(int i=1;i<top.Length-1;i++)
            {var a=top[0];var b=top[i];var c=top[i+1];if(Vector3.Cross(b-a,c-a).y<0){var t=b;b=c;c=t;}Face(a,b,c,c);Face(a-Vector3.up*thickness,c-Vector3.up*thickness,b-Vector3.up*thickness,b-Vector3.up*thickness);}
            for(int i=0;i<top.Length;i++){var a=top[i];var b=top[(i+1)%top.Length];Face(a,a-Vector3.up*thickness,b-Vector3.up*thickness,b);Face(b,b-Vector3.up*thickness,a-Vector3.up*thickness,a);}
        }
        static Mesh SaveMesh(string name)
        {var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,AssetRoot+name+".asset");vertices.Clear();triangles.Clear();uv.Clear();return mesh;}
        static Vector3[] Footprint(float y,params float[] xz)
        {var p=new Vector3[xz.Length/2];for(int i=0;i<p.Length;i++)p[i]=new Vector3(xz[i*2],y,xz[i*2+1]);return p;}
        static GameObject Geometry(Transform parent,Mesh mesh,Material material,int layer)
        {var o=new GameObject(mesh.name);o.layer=layer;o.transform.SetParent(parent,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=material;o.AddComponent<MeshCollider>().sharedMesh=mesh;return o;}
        public static void Repair()
        {
            string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);
            try
            {
                if(File.Exists(AssetRoot+"RuinsFloorContinuity_v001.asset"))throw new Exception("Keep the installed repair; no overwrite");
                var scene=EditorSceneManager.OpenScene(PrologueScenes.Ruins);var architecture=GameObject.Find("Ruinas prohibidas · Siete zonas");
                var node=new GameObject("Continuidad de suelo y remates · Ruinas");int layer=architecture.GetComponentInChildren<MeshCollider>().gameObject.layer;
                var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Prologue/Models/ForbiddenRuins/Materials/Origin_RuinStone.mat");
                var footprints=new[]{Footprint(-.03f,-13,-53,-7,-53,-7,-59,-13,-59),Footprint(-1.53f,-13,-88,-6,-88,-6,-97,-20,-98,-20,-94),Footprint(-1.53f,-20,-120,-11,-120,-11,-126,-20,-126),Footprint(-3.03f,-1,-142,5,-142,5,-146,-1,-147),Footprint(-.03f,-4,10,4,10,4,15,-4,15)};
                foreach(var p in footprints)Slab(p,.65f);Geometry(node.transform,SaveMesh("RuinsFloorContinuity_v001"),material,layer);Physics.SyncTransforms();
                int walls=0;
                foreach(var p in footprints)for(int i=0;i<p.Length;i++)
                {
                    var a=p[i];var b=p[(i+1)%p.Length];var tangent=(b-a).normalized;var outward=Vector3.Cross(Vector3.up,tangent);var center=p.Aggregate(Vector3.zero,(s,v)=>s+v)/p.Length;if(Vector3.Dot(outward,(a+b)*.5f-center)<0)outward=-outward;
                    int count=Mathf.CeilToInt(Vector3.Distance(a,b)/.65f);
                    for(int j=0;j<count;j++)
                    {
                        var first=Vector3.Lerp(a,b,j/(float)count);var last=Vector3.Lerp(a,b,(j+1f)/count);var mid=(first+last)*.5f;
                        bool supported=Physics.RaycastAll(mid+outward*.7f+Vector3.up*1.15f,Vector3.down,2.15f,1<<layer,QueryTriggerInteraction.Ignore).Any(h=>h.normal.y>.7f&&Mathf.Abs(h.point.y-mid.y)<.5f);
                        if(supported)continue;
                        // Masonry stands inside the supported lip, never as an invisible collider over the void.
                        var edge=new[]{first-outward*.65f,last-outward*.65f,last+outward*.03f,first+outward*.03f};for(int k=0;k<edge.Length;k++)edge[k]+=Vector3.up*3.2f;Slab(edge,3.35f);walls++;
                    }
                }
                Geometry(node.transform,SaveMesh("RuinsPerimeterMasonry_v001"),material,layer);Physics.SyncTransforms();
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                File.WriteAllText(root+"/Installed.json","{\"floorPatches\":5,\"masonrySegments\":"+walls+",\"originalModelUnchanged\":true,\"cameraAndControlsUnchanged\":true}");
                File.WriteAllText(root+"/Prepared.json","{\"success\":true}");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);File.WriteAllText(root+"/Failure.txt",e.ToString());EditorApplication.Exit(1);}
        }
        public static void InspectReachableEdges()
        {
            string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);
            try
            {
                EditorSceneManager.OpenScene(PrologueScenes.Ruins);Physics.SyncTransforms();
                var grid=new Dictionary<Vector2Int,Vector3>();var reached=new HashSet<Vector2Int>();var queue=new Queue<Vector2Int>();
                for(int x=-32;x<=42;x++)for(int z=-194;z<=16;z++)
                    if(Physics.Raycast(new Vector3(x,1.7f,z),Vector3.down,out var h,8,~0,QueryTriggerInteraction.Ignore)&&h.normal.y>.7f)
                        grid[new Vector2Int(x,z)]=h.point;
                foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("WalkPoint_")))
                {var key=new Vector2Int(Mathf.RoundToInt(t.position.x),Mathf.RoundToInt(t.position.z));if(grid.ContainsKey(key)&&reached.Add(key))queue.Enqueue(key);}
                var edges=new List<Sample>();var directions=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
                while(queue.Count>0)
                {
                    var a=queue.Dequeue();var p=grid[a];
                    foreach(var d in directions)
                    {
                        var b=a+d;var dir=new Vector3(d.x,0,d.y);
                        if(Physics.SphereCast(p+Vector3.up*.9f,.27f,dir,out _,1,~0,QueryTriggerInteraction.Ignore))continue;
                        if(!grid.TryGetValue(b,out var next)){edges.Add(new Sample{point=p+dir*.5f,direction=dir,supported=false,surface="reachable floor ends without wall"});continue;}
                        if(Mathf.Abs(next.y-p.y)>.5f)continue;
                        if(reached.Add(b))queue.Enqueue(b);
                    }
                }
                File.WriteAllText(root+"/Edges.json",JsonUtility.ToJson(new Audit{floor=edges,geometry=reached.Select(k=>new Item{name="reachable",center=grid[k]}).ToList()},true));
                File.WriteAllText(root+"/Prepared.json","{\"success\":true}");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);File.WriteAllText(root+"/Failure.txt",e.ToString());EditorApplication.Exit(1);}
        }
        [Serializable] sealed class Item { public string name; public Vector3 center,size; public bool collider; }
        [Serializable] sealed class Sample { public Vector3 point,direction; public bool supported; public string surface; }
        [Serializable] sealed class Audit { public Vector3 fragment,approach; public List<Item> geometry=new List<Item>(); public List<Sample> floor=new List<Sample>(); public List<Sample> perimeter=new List<Sample>(); }
        static void Render(Camera c,string path){var rt=RenderTexture.GetTemporary(1280,900,24);var old=RenderTexture.active; c.targetTexture=rt;c.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,900),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);}
        public static void Inspect()
        {
            string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);
            try
            {
                EditorSceneManager.OpenScene(PrologueScenes.Ruins);
                var fragment=UnityEngine.Object.FindAnyObjectByType<PrologueFragmentPresentation>();
                var audit=new Audit{fragment=fragment.transform.position,approach=GameObject.Find("ApproachFragment").transform.position};
                foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
                    if(Vector3.Distance(r.bounds.ClosestPoint(audit.fragment),audit.fragment)<22)
                        audit.geometry.Add(new Item{name=r.name,center=r.bounds.center,size=r.bounds.size,collider=r.GetComponent<Collider>()!=null});
                Physics.SyncTransforms();
                for(float x=-28;x<=28;x+=.5f)for(float z=-28;z<=28;z+=.5f)
                {
                    var p=audit.fragment+new Vector3(x,0,z);p.y=audit.approach.y+1;
                    bool hit=Physics.Raycast(p,Vector3.down,out var h,4,~0,QueryTriggerInteraction.Ignore)&&h.normal.y>.7f;
                    audit.floor.Add(new Sample{point=hit?h.point:p,supported=hit,surface=h.collider!=null?h.collider.name:""});
                }
                File.WriteAllText(root+"/Audit.json",JsonUtility.ToJson(audit,true));
                for(int i=0;i<360;i++)
                {
                    var d=Quaternion.Euler(0,i,0)*Vector3.forward;var c=new Vector3(0,-2.15f,-166);
                    bool blocked=Physics.SphereCast(c+d*17,.25f,d,out var hit,9,~0,QueryTriggerInteraction.Ignore);
                    audit.perimeter.Add(new Sample{point=c+d*22,supported=blocked,surface=blocked?hit.collider.name:""});
                }
                File.WriteAllText(root+"/Audit.json",JsonUtility.ToJson(audit,true));
                if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null){File.WriteAllText(root+"/Prepared.json","{\"success\":true}");EditorApplication.Exit(0);return;}
                var camera=new GameObject("Temporary floor audit camera").AddComponent<Camera>();camera.transform.position=audit.fragment+new Vector3(9,4,-12);camera.transform.LookAt(audit.fragment+Vector3.down*2);camera.nearClipPlane=.1f;camera.farClipPlane=100;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.04f,.05f,.06f);Render(camera,root+"/Before.png");camera.transform.position=audit.fragment+new Vector3(0,1,-3);camera.transform.LookAt(audit.fragment+new Vector3(0,-2,-25));Render(camera,root+"/Behind.png");UnityEngine.Object.DestroyImmediate(camera.gameObject);
                File.WriteAllText(root+"/Prepared.json","{\"success\":true,\"inspectionOnly\":true}");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);File.WriteAllText(root+"/Failure.txt",e.ToString());EditorApplication.Exit(1);}
        }
    }
}
