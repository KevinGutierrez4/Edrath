using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVeldrathAuthor
    {
        const string RoadFolder=Folder+"/ExteriorRoads_v001";
        const string RoadResource="Assets/Game/Resources/F9RegionalRoads.asset";
        [Serializable]sealed class RoadReceipt{public string scope;public int routes,triangles,physicalAdjustments;public float width,maximumSlope;public VeldrathRegionalRoadNetwork.Route[] details;}
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static bool SafeRoadSegment(VeldrathGround ground,Vector2 a,Vector2 b,out float maximum)
        {
            maximum=0;float length=Vector2.Distance(a,b);if(length<.001f)return false;
            var right=new Vector2(b.y-a.y,a.x-b.x).normalized;int steps=Mathf.Max(1,Mathf.CeilToInt(length/.5f));
            var previous=new float[3];
            for(int n=0;n<=steps;n++)
            {
                float t=n/(float)steps;var centre=Vector2.Lerp(a,b,t);var h=new float[3];
                for(int rail=0;rail<3;rail++)
                {
                    var p=centre+right*((rail-1)*3);
                    if(VeldrathRegionalTerrainGrid.InLegacy(p)||!ground.RegionalSurface.TrySample(p,out h[rail]))return false;
                    if(n>0)maximum=Mathf.Max(maximum,Mathf.Atan(Mathf.Abs(h[rail]-previous[rail])/(length/steps))*Mathf.Rad2Deg);
                }
                maximum=Mathf.Max(maximum,Mathf.Atan(Mathf.Abs(h[0]-h[1])/3)*Mathf.Rad2Deg,Mathf.Atan(Mathf.Abs(h[1]-h[2])/3)*Mathf.Rad2Deg);
                if(maximum>25)return false;previous=h;
            }
            return true;
        }
        sealed class RoadHeap
        {
            readonly List<(int key,float score)> values=new List<(int,float)>();public int Count=>values.Count;
            public void Add(int key,float score){values.Add((key,score));int i=values.Count-1;while(i>0){int parent=(i-1)/2;if(values[parent].score<=score)break;values[i]=values[parent];i=parent;}values[i]=(key,score);}
            public int Take(){int result=values[0].key;var last=values[values.Count-1];values.RemoveAt(values.Count-1);if(values.Count==0)return result;int i=0;while(i*2+1<values.Count){int child=i*2+1;if(child+1<values.Count&&values[child+1].score<values[child].score)child++;if(values[child].score>=last.score)break;values[i]=values[child];i=child;}values[i]=last;return result;}
        }
        static List<Vector2> SafeRoadDetour(VeldrathGround ground,Vector2 start,Vector2 finish)
        {
            var grid=ground.RegionalSurface;int Key(Vector2 p){var q=(p-grid.Origin)/grid.Step;return Mathf.FloorToInt(q.y)*grid.CellsX+Mathf.FloorToInt(q.x);}
            Vector2 Point(int key)=>grid.VertexXZ(key%grid.CellsX,key/grid.CellsX)+Vector2.one*(grid.Step*.5f);
            int first=Key(start),last=Key(finish);var open=new RoadHeap();var cost=new Dictionary<int,float>{{first,0}};var previous=new Dictionary<int,int>();var closed=new HashSet<int>();
            if(!SafeRoadSegment(ground,start,Point(first),out _)||!SafeRoadSegment(ground,Point(last),finish,out _))throw new InvalidDataException("Endpoint cannot join a safe six-metre road.");
            open.Add(first,Vector2.Distance(start,finish));
            while(open.Count>0)
            {
                int current=open.Take();if(!closed.Add(current))continue;if(closed.Count>60000)throw new InvalidDataException("Bounded regional road search exhausted.");
                if(current==last)
                {
                    var path=new List<Vector2>{finish};int k=last;path.Add(Point(k));while(k!=first){k=previous[k];path.Add(Point(k));}path.Add(start);path.Reverse();
                    var simplified=new List<Vector2>{path[0]};int index=0;
                    while(index<path.Count-1){int next=Mathf.Min(path.Count-1,index+24);while(next>index+1&&!SafeRoadSegment(ground,path[index],path[next],out _))next--;simplified.Add(path[next]);index=next;}
                    return simplified;
                }
                int x=current%grid.CellsX,z=current/grid.CellsX;
                for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++)
                {
                    if(dx==0&&dz==0||!grid.IsLand(x+dx,z+dz))continue;int next=(z+dz)*grid.CellsX+x+dx;if(closed.Contains(next))continue;
                    var a=Point(current);var b=Point(next);if(!SafeRoadSegment(ground,a,b,out float slope))continue;
                    float value=cost[current]+Vector2.Distance(a,b)*(1+slope/40);
                    if(cost.TryGetValue(next,out float old)&&old<=value)continue;cost[next]=value;previous[next]=current;open.Add(next,value+Vector2.Distance(b,finish));
                }
            }
            throw new InvalidDataException("No safe regional route; preserve terrain and inspect the plan.");
        }
        static List<Vector2> ClipRoad(List<Vector2> polygon,Vector2 a,Vector2 b,Vector2 c)
        {
            float Cross(Vector2 u,Vector2 v)=>u.x*v.y-u.y*v.x;
            float sign=Mathf.Sign(Cross(b-a,c-a));var edges=new[]{a,b,c};
            for(int edge=0;edge<3&&polygon.Count>0;edge++)
            {
                var start=edges[edge];var direction=edges[(edge+1)%3]-start;var result=new List<Vector2>();var last=polygon[polygon.Count-1];float lastD=sign*Cross(direction,last-start);
                foreach(var point in polygon){float d=sign*Cross(direction,point-start);if((d>=0)!=(lastD>=0))result.Add(Vector2.LerpUnclamped(last,point,lastD/(lastD-d)));if(d>=0)result.Add(point);last=point;lastD=d;}polygon=result;
            }
            return polygon;
        }
        static Mesh RoadMesh(VeldrathGround ground,IList<Vector2> path,string name)
        {
            var grid=ground.RegionalSurface;var vertices=new List<Vector3>();var uvs=new List<Vector2>();var triangles=new List<int>();
            void AddPolygon(List<Vector2> p)
            {
                if(p.Count<3)return;int first=vertices.Count;foreach(var q in p){vertices.Add(ground.At(q)+Vector3.up*.025f);uvs.Add(q/2.8f);}
                for(int n=1;n<p.Count-1;n++){var u=p[n]-p[0];var v=p[n+1]-p[0];if(u.x*v.y-u.y*v.x>0)triangles.AddRange(new[]{first,first+n+1,first+n});else triangles.AddRange(new[]{first,first+n,first+n+1});}
            }
            void AddFootprint(List<Vector2> quad)
            {
                var lo=new Vector2(quad.Min(p=>p.x),quad.Min(p=>p.y));var hi=new Vector2(quad.Max(p=>p.x),quad.Max(p=>p.y));
                void Cells(Vector2 origin,float step,int nx,int nz,bool fine)
                {
                    int x0=Mathf.Max(0,Mathf.FloorToInt((lo.x-origin.x)/step)),x1=Mathf.Min(nx-1,Mathf.FloorToInt((hi.x-origin.x)/step));
                    int z0=Mathf.Max(0,Mathf.FloorToInt((lo.y-origin.y)/step)),z1=Mathf.Min(nz-1,Mathf.FloorToInt((hi.y-origin.y)/step));
                    for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)
                    {
                        var p=origin+new Vector2(x,z)*step;var centre=p+Vector2.one*(step*.5f);
                        if(VeldrathRegionalTerrainGrid.InLegacy(centre)||!grid.TrySample(centre,out _)||!fine&&grid.InSeam(centre))continue;
                        var q=p+Vector2.up*step;var r=p+Vector2.one*step;var s=p+Vector2.right*step;
                        AddPolygon(ClipRoad(new List<Vector2>(quad),p,q,r));AddPolygon(ClipRoad(new List<Vector2>(quad),p,r,s));
                    }
                }
                Cells(grid.Origin,grid.Step,grid.CellsX,grid.CellsZ,false);Cells(grid.SeamOrigin,grid.SeamStep,grid.SeamCellsX,grid.SeamCellsZ,true);
            }
            for(int segment=1;segment<path.Count;segment++)
            {
                var a=path[segment-1];var b=path[segment];var right=new Vector2(b.y-a.y,a.x-b.x).normalized*3;
                AddFootprint(new List<Vector2>{a-right,a+right,b+right,b-right});
            }
            // Adjacent ribbons use different normals. Fill the outer wedges instead of
            // leaving triangular soil gaps. Same world UV and ground plane as the strips.
            for(int n=1;n<path.Count-1;n++)
            {
                var p=path[n];var a=(p-path[n-1]).normalized;var b=(path[n+1]-p).normalized;
                if(Vector2.Angle(a,b)<.01f)continue;var ra=new Vector2(a.y,-a.x)*3;var rb=new Vector2(b.y,-b.x)*3;
                AddFootprint(new List<Vector2>{p,p+ra,p+rb});AddFootprint(new List<Vector2>{p,p-ra,p-rb});
            }
            // Rounded ends join the shared junction and the dungeon thresholds.
            foreach(var p in new[]{path[0],path[path.Count-1]})for(int n=0;n<16;n++)
            {
                float a=n*Mathf.PI/8,b=(n+1)*Mathf.PI/8;
                AddFootprint(new List<Vector2>{p,p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*3,p+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*3});
            }
            var mesh=new Mesh{name=name};if(vertices.Count>65000)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static void RepairRegionalRoadJoins()
        {
            const string receipt=Evidence+"/RegionalRoadJoinRepair.json";if(File.Exists(receipt))throw new IOException("Join repair already recorded; inspect instead of repeat.");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scene first.");
            var scene=SceneManager.GetSceneByPath(PhaseSevenScenes.Reference);bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var ground=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VeldrathGround>(true)).Single();var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");roads.Validate();int triangles=0;
                for(int i=0;i<roads.Routes.Length;i++)
                {
                    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(RoadFolder+"/Road_"+i+".asset");if(mesh==null)throw new InvalidDataException("Preserve the existing road assets/GUIDs.");
                    var repaired=RoadMesh(ground,roads.Routes[i].Points.Select(XZ).ToList(),mesh.name);triangles+=repaired.triangles.Length/3;EditorUtility.CopySerialized(repaired,mesh);UnityEngine.Object.DestroyImmediate(repaired);EditorUtility.SetDirty(mesh);
                }
                AssetDatabase.SaveAssets();File.WriteAllText(receipt,"{\"success\":true,\"routes\":6,\"triangles\":"+triangles+",\"scope\":\"Road outer bends and round end caps only, exact ground clipping. Same mesh GUIDs, paths, ground, colliders, navigation and scene bytes. Validation still required.\"}");
            }
            finally{if(opened&&scene.isLoaded)EditorSceneManager.CloseScene(scene,true);}
        }
        static void BuildRegionalRoads()
        {
            if(Directory.Exists(RoadFolder)||File.Exists(RoadResource))throw new IOException("Existing roads must be inspected, not duplicated.");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scene first.");
            var scene=SceneManager.GetSceneByPath(PhaseSevenScenes.Reference);bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var ground=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VeldrathGround>(true)).Single();if(ground.RegionalSurface==null)throw new InvalidOperationException("Physical surface required.");
                var region=AtlasCatalogue.Load().Region("veldrath");var city=Physical(region.sites[4].uv);var plans=new List<(string id,string destination,List<Vector2> points)>();
                foreach(var site in region.sites.Where(s=>s.kind==AtlasSiteKind.Dungeon||s.kind==AtlasSiteKind.City).Where(s=>s.id!=region.sites[4].id))
                {
                    var points=new List<Vector2>();for(int n=0;n<=80;n++){float t=n/80f;points.Add(Physical(Vector2.Lerp(region.sites[4].uv,site.uv,t)+new Vector2(Mathf.Sin(t*Mathf.PI*2)*.012f,Mathf.Sin(t*Mathf.PI)*.018f)));}plans.Add(("road:"+site.id,site.id,points));
                }
                plans.Add(("road:f7-connector",region.sites[4].id,new List<Vector2>{new Vector2(52,40),city}));
                var network=ScriptableObject.CreateInstance<VeldrathRegionalRoadNetwork>();var routes=new List<VeldrathRegionalRoadNetwork.Route>();var report=new RoadReceipt{width=6,scope="Six physical-ground road overlays on approved G2 endpoints, with slope-safe detour where required. No new colliders, terrain alteration, river/bridges/settlements/encounters/final art or motor journey claimed. Existing ground owns collision; exact triangle clipping prevents coplanar ground poke-through."};
                var paths=new List<List<Vector2>>();
                foreach(var plan in plans)
                {
                    var path=plan.points;bool safe=true;for(int n=1;n<path.Count;n++)if(!SafeRoadSegment(ground,path[n-1],path[n],out _)){safe=false;break;}
                    if(!safe){path=SafeRoadDetour(ground,path[0],path[path.Count-1]);report.physicalAdjustments++;}
                    float max=0,length=0;for(int n=1;n<path.Count;n++){if(!SafeRoadSegment(ground,path[n-1],path[n],out float slope))throw new InvalidDataException("Unsafe final route.");max=Mathf.Max(max,slope);length+=Vector3.Distance(ground.At(path[n-1]),ground.At(path[n]));}
                    routes.Add(new VeldrathRegionalRoadNetwork.Route{Id=plan.id,Destination=plan.destination,Width=6,Length=length,MaximumMeasuredSlope=max,Points=path.Select(p=>ground.At(p)).ToArray(),AdjustedForPhysicalSlope=!safe});paths.Add(path);report.maximumSlope=Mathf.Max(report.maximumSlope,max);
                }
                network.Routes=routes.ToArray();network.Validate();Directory.CreateDirectory(RoadFolder);AssetDatabase.Refresh();
                var parent=scene.GetRootGameObjects().Single(g=>g.name=="VeldrathGeometry").transform;var root=new GameObject("VeldrathRegionalRoads");root.transform.SetParent(parent,false);
                var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="RegionalEarthRoad"};mat.SetTexture("_BaseMap",ground.Ground.terrainData.terrainLayers[1].diffuseTexture);mat.SetFloat("_Smoothness",0);AssetDatabase.CreateAsset(mat,RoadFolder+"/RegionalEarthRoad.mat");
                for(int i=0;i<paths.Count;i++){var mesh=RoadMesh(ground,paths[i],"RegionalRoad_"+i);AssetDatabase.CreateAsset(mesh,RoadFolder+"/Road_"+i+".asset");var go=new GameObject("RegionalRoad_"+i);go.transform.SetParent(root.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;go.isStatic=true;report.triangles+=mesh.triangles.Length/3;}
                AssetDatabase.CreateAsset(network,RoadResource);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);report.routes=routes.Count;report.details=network.Routes;File.WriteAllText(Evidence+"/RegionalRoadAuthor.json",JsonUtility.ToJson(report,true));
            }
            finally{if(opened&&scene.isLoaded)EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
