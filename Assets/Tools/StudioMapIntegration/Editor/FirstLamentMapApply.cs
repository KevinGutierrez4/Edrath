using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    { public static void BuildFirstLamentMap(string id) { BuildIntegratedCampaign(id,FirstLamentMapAuthor.Doc); } }

    public static partial class FirstLamentMapAuthor
    {
        [Serializable]sealed class AppliedRow { public string id,kind,zone,prefab;public Vector3 position,size;public float yaw,roadGap,groundRange;public int triangles,colliders; }
        [Serializable]sealed class Applied { public string utc;public List<AppliedRow> placements=new List<AppliedRow>();public bool priorObjectsUnchanged;public List<string> pathsBefore=new List<string>(),pathsAfter=new List<string>(); }
        static Vector2 XZ(Vector3 v)=>new Vector2(v.x,v.z);
        public static float RoadGap(Vector2 p)
        {
            var network=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");float best=VeldrathLayout.NearestRoute(p);
            foreach(var road in network.Routes)for(int i=1;i<road.Points.Length;i++){var a=XZ(road.Points[i-1]);var d=XZ(road.Points[i])-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude));best=Mathf.Min(best,Vector2.Distance(p,a+t*d));}
            return best;
        }
        static Dictionary<Object,string> OriginalStates(Scene scene)
        {
            var rows=new Dictionary<Object,string>();
            foreach(var t in All<Transform>(scene))rows[t]=t.name+"|"+t.gameObject.activeSelf+"|"+t.position+"|"+t.rotation+"|"+t.lossyScale;
            foreach(var c in All<Collider>(scene))rows[c]=c.enabled+"|"+c.isTrigger+"|"+c.bounds;
            foreach(var r in All<Renderer>(scene))rows[r]=r.enabled+"|"+r.bounds+"|"+string.Join(",",r.sharedMaterials.Select(m=>m==null?"null":AssetDatabase.GetAssetPath(m)));
            foreach(var c in All<Camera>(scene))rows[c]=EditorJsonUtility.ToJson(c);
            return rows;
        }
        static List<string> Paths(VeldrathGround ground)
        {
            var result=new List<string>();var start=ground.At(new Vector2(0,8));
            foreach(var p in Enumerable.Range(0,4).Select(i=>VeldrathRegionalLocations.ExteriorXZ(i)+new Vector2(0,8)).Concat(new[]{new Vector2(249.6f,21.6f),new Vector2(297.6f,357.6f)}))
            {
                bool a=NavMesh.SamplePosition(start,out var from,5,NavMesh.AllAreas),b=NavMesh.SamplePosition(ground.At(p),out var to,7,NavMesh.AllAreas);var path=new NavMeshPath();bool ok=a&&b&&NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
                result.Add(p+"="+ok);
            }
            return result;
        }
        static string CreatePrefab(Part part,MeshFilter source,Material material)
        {
            string file=Kit+"/Prefabs/"+part.id+"_"+part.kind+".prefab";if(File.Exists(file))throw new IOException("Preserve part prefab");
            var root=PartObject(source,material);root.name="FirstLament_"+part.id+"_"+part.kind;
            try
            {
                var model=root.transform.GetChild(0);var b=BoundsOf(root);float factor=part.targetHeight/b.size.y;model.localScale*=factor;model.localPosition*=factor;b=BoundsOf(root);
                var lod=root.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.02f,root.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(root,file);return file;
            }
            finally{Object.DestroyImmediate(root);}
        }
        static bool Spot(VeldrathGround ground,Vector2 p,float radius,float height,List<AppliedRow> placed,out float y,out float range)
        {
            y=0;range=0;
            if(RoadGap(p)<radius+4.5f)return false;
            if(ground.RegionalSurface.RiverTerrain.Nearest(p,out _,out float water)&&water<radius+6)return false;
            if(Enumerable.Range(0,4).Any(i=>Vector2.Distance(p,VeldrathRegionalLocations.ExteriorXZ(i))<radius+12))return false;
            if(new[]{new Vector2(-2.4f,-4),new Vector2(-3.4f,80)}.Any(q=>Vector2.Distance(p,q)<radius+6))return false;
            var towns=Resources.Load<VeldrathSettlementContent>("F9Settlements");if(towns.Services.Any(s=>Vector2.Distance(p,XZ(s.Position))<radius+5))return false;
            if(placed.Any(r=>Vector2.Distance(p,XZ(r.position))<radius+Mathf.Min(4.5f,Mathf.Max(r.size.x,r.size.z)*.5f)+1.2f))return false;
            var heights=new List<float>();
            try{heights.Add(ground.At(p).y);foreach(var d in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down})heights.Add(ground.At(p+d*Mathf.Min(radius,3)).y);}catch(ArgumentOutOfRangeException){return false;}
            range=heights.Max()-heights.Min();if(range>.38f)return false;y=heights.Min()-.06f;
            var hits=Physics.OverlapBox(new Vector3(p.x,y+Mathf.Min(height,2)*.5f+.15f,p.y),new Vector3(Mathf.Min(radius,2),Mathf.Min(height,2)*.5f,Mathf.Min(radius,2)),Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(hits.Any(c=>!(c is TerrainCollider)&&!(c is MeshCollider)))return false;
            return true;
        }
        static Vector3 FindSpot(VeldrathGround ground,Part part,Bounds bounds,List<AppliedRow> placed,out float range)
        {
            float radius=Mathf.Max(.3f,new Vector2(bounds.size.x,bounds.size.z).magnitude*.5f);range=0;
            for(int trial=0;trial<260;trial++)
            {
                float angle=trial*137.50776f*Mathf.Deg2Rad,r=trial==0?0:Mathf.Sqrt(trial)*3.2f;var p=part.desired+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*r;
                if(Spot(ground,p,radius,part.targetHeight,placed,out float y,out range))return new Vector3(p.x,y,p.y);
            }
            throw new InvalidOperationException("No safe grounded spot for "+part.id+" near "+part.desired);
        }
        static void Box(Transform parent,string name,Vector3 centre,Vector3 size)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.layer=parent.gameObject.layer;var c=go.AddComponent<BoxCollider>();c.center=centre;c.size=size;go.isStatic=true;}
        static void WalkableProxy(GameObject root,Transform collision,Bounds bounds)
        {
            var filter=root.GetComponentInChildren<MeshFilter>();var copy=StudioMapIntegrationAuthor.CopyReadable(filter.sharedMesh);
            try
            {
                var matrix=root.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;var vertices=copy.vertices.Select(matrix.MultiplyPoint3x4).ToArray();var indices=copy.triangles;
                float ceiling=bounds.size.y*.48f;var faces=new List<(Vector3 a,Vector3 b,Vector3 c)>();var normals=copy.normals;var normalMatrix=matrix.inverse.transpose;
                for(int i=0;i<indices.Length;i+=3){var a=vertices[indices[i]];var b=vertices[indices[i+1]];var c=vertices[indices[i+2]];var n=normalMatrix.MultiplyVector(normals[indices[i]]);if(Vector3.Dot(Vector3.Cross(b-a,c-a),n)<0){var swap=b;b=c;c=swap;}if(Mathf.Max(a.y,Mathf.Max(b.y,c.y))<ceiling&&Vector3.Cross(b-a,c-a).normalized.y>.45f)faces.Add((a,b,c));}
                const int resolution=22;var points=new Vector3[(resolution+1)*(resolution+1)];var valid=new bool[points.Length];var triangles=new List<int>();
                for(int z=0;z<=resolution;z++)for(int x=0;x<=resolution;x++)
                {
                    int k=z*(resolution+1)+x;var p=new Vector2(Mathf.Lerp(bounds.min.x,bounds.max.x,x/(float)resolution),Mathf.Lerp(bounds.min.z,bounds.max.z,z/(float)resolution));float y=float.NegativeInfinity;
                    foreach(var f in faces)if(VeldrathRiverNetwork.Triangle(p,f.a,f.b,f.c,out float h))y=Mathf.Max(y,h);
                    valid[k]=float.IsFinite(y);points[k]=new Vector3(p.x,valid[k]?y:0,p.y);
                }
                for(int z=0;z<resolution;z++)for(int x=0;x<resolution;x++)
                {int a=z*(resolution+1)+x,b=a+1,c=a+resolution+1,d=c+1;if(!valid[a]||!valid[b]||!valid[c]||!valid[d])continue;float lo=Mathf.Min(points[a].y,Mathf.Min(points[b].y,Mathf.Min(points[c].y,points[d].y))),hi=Mathf.Max(points[a].y,Mathf.Max(points[b].y,Mathf.Max(points[c].y,points[d].y)));if(hi-lo>.38f)continue;triangles.AddRange(new[]{a,c,b,b,c,d});}
                if(triangles.Count<6)throw new InvalidOperationException("No physical floor profile for "+root.name);
                var mesh=new Mesh{name="CollisionProfile_"+root.name,vertices=points,triangles=triangles.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();Directory.CreateDirectory(Kit+"/Collision");AssetDatabase.CreateAsset(mesh,Kit+"/Collision/"+root.name+".asset");var collider=collision.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=mesh;
                var upper=vertices.Where(p=>p.y>bounds.size.y*.72f).ToArray();if(upper.Length>0){var min=upper.Aggregate((a,b)=>Vector3.Min(a,b));var max=upper.Aggregate((a,b)=>Vector3.Max(a,b));Box(collision,"Upper masonry",new Vector3((min.x+max.x)*.5f,bounds.size.y*.5f,(min.z+max.z)*.5f),new Vector3(Mathf.Max(.15f,max.x-min.x),bounds.size.y,Mathf.Max(.15f,max.z-min.z)));}
            }
            finally{Object.DestroyImmediate(copy);}
        }
        static void Proxies(GameObject root,Bounds bounds,string kind,int layer,Transform parent)
        {
            var collision=new GameObject(root.name+"_Collision");collision.layer=layer;collision.transform.SetParent(parent,false);collision.transform.SetPositionAndRotation(root.transform.position,root.transform.rotation);var b=bounds;var s=b.size;var center=b.center;
            if(kind.Contains("Growth")||kind=="BonePile"||kind=="Banner")return;
            if(kind.StartsWith("Tree")||kind=="CorruptTreeLantern"||kind=="StumpTall")
            {
                var capsule=collision.AddComponent<CapsuleCollider>();capsule.radius=Mathf.Clamp(Mathf.Min(s.x,s.z)*.16f,.15f,.55f);capsule.height=Mathf.Max(capsule.radius*2,s.y*.58f);capsule.center=new Vector3(center.x,capsule.height*.5f,center.z);collision.isStatic=true;return;
            }
            if(kind=="StoneArch"||kind=="RootArch"||kind=="RootLoop")
            {
                float leg=s.z*.22f;
                foreach(int sign in new[]{-1,1})Box(collision.transform,"Jamb",new Vector3(center.x,s.y*.42f,center.z+sign*(s.z-leg)*.5f),new Vector3(s.x*.7f,s.y*.84f,leg));
                Box(collision.transform,"Lintel",new Vector3(center.x,s.y*.90f,center.z),new Vector3(s.x*.7f,s.y*.20f,s.z*.82f));return;
            }
            if(kind=="RitualRuins"||kind=="AltarRuins"||kind=="RuinStairs"){WalkableProxy(root,collision.transform,bounds);return;}
            float solid=1;
            Box(collision.transform,"Solid",new Vector3(center.x,s.y*solid*.5f,center.z),new Vector3(s.x*.8f,s.y*solid,s.z*.8f));
        }
        static void ApplyMap(string id)
        {
            var scene=Open();if(All<FirstLamentMapIntegration>(scene).Any())throw new IOException("Collection already integrated; do not duplicate");
            var before=OriginalStates(scene);var ground=All<VeldrathGround>(scene).Single();var nav=All<NavMeshSurface>(scene).Single();
            var report=new Applied{utc=DateTime.UtcNow.ToString("O"),pathsBefore=Paths(ground)};
            var plan=JsonUtility.FromJson<Catalogue>(File.ReadAllText(Doc+"/SelectedParts.json"));if(plan.parts.Length!=33)throw new InvalidDataException("Audited 33-part plan required");
            Directory.CreateDirectory(Kit+"/Prefabs");AssetDatabase.Refresh();var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+"/FirstLamentParts.fbx");var sources=asset.GetComponentsInChildren<MeshFilter>().ToDictionary(f=>f.name);var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var root=new GameObject("F9FirstLamentCollection");root.transform.SetParent(nav.transform,false);var state=root.AddComponent<FirstLamentMapIntegration>();var visual=new GameObject("Presentation");visual.transform.SetParent(root.transform,false);state.Presentation=visual;var physical=new GameObject("CollisionProxies");physical.transform.SetParent(root.transform,false);physical.layer=nav.gameObject.layer;
            var records=new List<FirstLamentMapIntegration.Placement>();Physics.SyncTransforms();
            foreach(var part in plan.parts)
            {
                string prefab=CreatePrefab(part,sources[part.id],material);var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));go.transform.SetParent(visual.transform,false);var bounds=BoundsOf(go);var position=FindSpot(ground,part,bounds,report.placements,out float range);float yaw=(part.row*79+part.column*43)%360;
                go.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));go.isStatic=true;Proxies(go,bounds,part.kind,nav.gameObject.layer,physical.transform);
                float gap=RoadGap(XZ(position));records.Add(new FirstLamentMapIntegration.Placement{PartId=part.id,Kind=part.kind,Root=go,Triangles=part.triangles,TargetHeight=part.targetHeight,RoadClearance=gap});report.placements.Add(new AppliedRow{id=part.id,kind=part.kind,zone=part.zone,prefab=prefab,position=position,size=bounds.size,yaw=yaw,roadGap=gap,groundRange=range,triangles=part.triangles});Physics.SyncTransforms();
            }
            state.Placements=records.ToArray();var after=OriginalStates(scene);report.priorObjectsUnchanged=before.All(r=>after.TryGetValue(r.Key,out var v)&&v==r.Value);if(!report.priorObjectsUnchanged)throw new InvalidOperationException("Original transforms/renderers/colliders/cameras changed");
            if(nav.useGeometry!=NavMeshCollectGeometry.PhysicsColliders)throw new InvalidOperationException("Preserve proxy-based navigation");
            nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,Kit+"/Navigation.asset");report.pathsAfter=Paths(ground);
            for(int n=0;n<report.pathsBefore.Count;n++)if(report.pathsBefore[n].EndsWith("True")&&!report.pathsAfter[n].EndsWith("True"))throw new InvalidOperationException("Previously reachable route blocked: "+report.pathsBefore[n]);
            File.WriteAllText(Doc+"/PlacementResult.json",JsonUtility.ToJson(report,true));AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");VerifyMap(id);
        }
        static void VerifyMap(string id)
        {
            var scene=Open();var state=All<FirstLamentMapIntegration>(scene).Single();
            if(state.Placements.Length!=33||state.Placements.Select(p=>p.PartId).Distinct().Count()!=33||state.Placements.Sum(p=>p.Triangles)!=884932)throw new InvalidDataException("Missing, duplicated or changed collection parts");
            foreach(var p in state.Placements)if(p.Root==null||!p.Root.activeInHierarchy||p.Root.transform.localScale!=Vector3.one)throw new InvalidDataException("Invalid placed part "+p.PartId);
            var physical=state.transform.Find("CollisionProxies");
            foreach(var c in physical.GetComponentsInChildren<MeshCollider>(true))if(c.sharedMesh==null||!AssetDatabase.GetAssetPath(c.sharedMesh).StartsWith(Kit+"/Collision/")||c.sharedMesh.triangles.Length/3>1024)throw new InvalidDataException("Only bounded simplified floor proxies allowed");
        }
        static void RefineFacing(string id)
        {
            var scene=Open();var state=All<FirstLamentMapIntegration>(scene).Single();var physical=state.transform.Find("CollisionProxies");var ground=All<VeldrathGround>(scene).Single();var nav=All<NavMeshSurface>(scene).Single();var before=Paths(ground);var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");
            foreach(var p in state.Placements.Where(p=>!(p.Kind.StartsWith("Tree")||p.Kind.StartsWith("Stump")||p.Kind.Contains("Rock")||p.Kind.Contains("Growth")||p.Kind=="Boulder"||p.Kind=="BonePile")))
            {
                Vector2 point=XZ(p.Root.transform.position),nearest=point;float best=float.PositiveInfinity;
                var lines=roads.Routes.Select(r=>r.Points.Select(XZ).ToArray()).Concat(VeldrathLayout.Routes);
                foreach(var line in lines)for(int i=1;i<line.Length;i++){var d=line[i]-line[i-1];float t=Mathf.Clamp01(Vector2.Dot(point-line[i-1],d)/Mathf.Max(.0001f,d.sqrMagnitude));var q=line[i-1]+d*t;float gap=(q-point).sqrMagnitude;if(gap<best){best=gap;nearest=q;}}
                var facing=nearest-point;float yaw=Mathf.Atan2(-facing.y,facing.x)*Mathf.Rad2Deg;p.Root.transform.rotation=Quaternion.Euler(0,yaw,0);var proxy=physical.Find(p.Root.name+"_Collision");if(proxy!=null)proxy.rotation=p.Root.transform.rotation;
            }
            Physics.SyncTransforms();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,Kit+"/Navigation_Facing.asset");var after=Paths(ground);for(int n=0;n<before.Count;n++)if(before[n].EndsWith("True")&&!after[n].EndsWith("True"))throw new InvalidOperationException("Facing adjustment changed accessibility");
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Facing save failed");VerifyMap(id);
        }
    }
}
