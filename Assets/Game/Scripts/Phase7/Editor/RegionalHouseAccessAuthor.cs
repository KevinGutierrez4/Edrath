using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVisualCorrectionAuthor
    {
        public static void StairEnvelopes()
        {
            Saved();string folder=Folder+"/HouseAccess_v006";if(Directory.Exists(folder))throw new IOException("Preserve stair envelope revision");var setup=EditorSceneManager.GetSceneManagerSetup();try
            {
                townScene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);townGround=All<VeldrathGround>(townScene).Single();var nav=All<NavMeshSurface>(townScene).Single();var access=All<VeldrathHouseAccess>(townScene).Single(a=>a.gameObject.activeInHierarchy);Directory.CreateDirectory(folder);AssetDatabase.Refresh();Physics.SyncTransforms();int count=0;
                foreach(var entry in access.Landings)
                {
                    var house=GameObject.Find(entry.BuildingId);var originals=house.GetComponentsInChildren<MeshCollider>().Where(c=>c.enabled&&c.name.StartsWith("PublicPorchMesh_")).ToArray();var forward=Vector3.ProjectOnPlane(entry.Platform-entry.Approach,Vector3.up).normalized;float length=Vector3.ProjectOnPlane(entry.Platform-entry.Approach,Vector3.up).magnitude;var nodes=new List<Vector2>{new Vector2(0,entry.Approach.y)};
                    for(float s=.08f;s<length;s+=.08f)
                    {var p=entry.Approach+forward*s;float y=townGround.At(Xz(p)).y+.014f;foreach(var c in originals)if(c.Raycast(new Ray(p+Vector3.up*4,Vector3.down),out var hit,8)&&hit.normal.y>.65f&&hit.point.y<entry.Platform.y+.05f)y=Mathf.Max(y,hit.point.y+.025f);nodes.Add(new Vector2(s,y));}
                    nodes.Add(new Vector2(length,entry.Platform.y));var hull=new List<Vector2>();foreach(var point in nodes){while(hull.Count>1&&Cross(hull[hull.Count-1]-hull[hull.Count-2],point-hull[hull.Count-1])>=0)hull.RemoveAt(hull.Count-1);hull.Add(point);}
                    float slope=0;for(int i=1;i<hull.Count;i++)slope=Mathf.Max(slope,Mathf.Atan2(hull[i].y-hull[i-1].y,hull[i].x-hull[i-1].x)*Mathf.Rad2Deg);if(slope>44)throw new InvalidDataException("Measured stair envelope exceeds existing motor limit: "+entry.Id+" / "+slope);
                    var old=access.GetComponentsInChildren<BoxCollider>().Single(c=>c.enabled&&c.name=="SmoothPublicStair_"+entry.Id);old.enabled=false;var root=TownGo("MeasuredStairEnvelope_"+entry.Id,access.transform);var side=Vector3.Cross(Vector3.up,forward);var vertices=new List<Vector3>();var triangles=new List<int>();
                    foreach(var p in hull){var at=entry.Approach+forward*p.x;at.y=p.y;vertices.Add(at-side*entry.Width*.5f);vertices.Add(at+side*entry.Width*.5f);}
                    for(int i=0;i<hull.Count-1;i++){int n=i*2;var normal=Vector3.Cross(vertices[n+2]-vertices[n],vertices[n+1]-vertices[n]);if(normal.y>0)triangles.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3});else triangles.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}
                    var mesh=new Mesh{name="StairEnvelope_"+count++};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,folder+"/"+mesh.name+".asset");root.AddComponent<MeshCollider>().sharedMesh=mesh;root.isStatic=true;entry.Slope=slope;
                }
                EditorUtility.SetDirty(access);Physics.SyncTransforms();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,folder+"/Navigation.asset");EditorSceneManager.MarkSceneDirty(townScene);EditorSceneManager.SaveScene(townScene);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/StairEnvelopes.json","{\"count\":"+count+",\"scope\":\"Upper hull through measured step nosings; original visible stairs and collision walls retained, production motor unchanged. Requires actual motor verification.\"}");
            }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        sealed class PendingPorch{public string house,id;public Transform porch;public Bounds bounds;public Vector3 centre,outward;public float depth,transverse;public List<MeshCollider> meshes=new List<MeshCollider>();}
        static Bounds PorchLocalBounds(Transform root,MeshRenderer[] parts)
        {
            bool first=true;Bounds result=default;foreach(var r in parts)
            {var f=r.GetComponent<MeshFilter>();if(f==null)continue;var b=f.sharedMesh.bounds;for(int i=0;i<8;i++){var p=root.InverseTransformPoint(r.transform.TransformPoint(new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z)));if(first){result=new Bounds(p,Vector3.zero);first=false;}else result.Encapsulate(p);}}return result;
        }
        static MeshRenderer[] FirstLodParts(GameObject root)
        {
            var parts=new HashSet<MeshRenderer>();foreach(var g in root.GetComponentsInChildren<LODGroup>()){var lod=g.GetLODs();if(lod.Length==0)continue;foreach(var r in lod[0].renderers)if(r is MeshRenderer m)parts.Add(m);}
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>())if(r.GetComponentInParent<LODGroup>()==null)parts.Add(r);return parts.ToArray();
        }
        static GameObject PhysicalProxy(Transform parent,MeshRenderer source,string name)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);go.transform.localScale=source.transform.lossyScale;go.isStatic=true;go.layer=0;return go;
        }
        static List<Vector3> PorchTops(PendingPorch row,Vector3 point)
        {
            var result=new List<Vector3>();foreach(var collider in row.meshes)
            {
                var origin=new Vector3(point.x,row.bounds.max.y+1,point.z);
                if(collider.Raycast(new Ray(origin,Vector3.down),out var hit,row.bounds.size.y+3)&&hit.normal.y>.7f&&hit.point.y<row.bounds.max.y-.03f)result.Add(hit.point);
            }
            if(result.Count==0)return result;float top=result.Max(p=>p.y);return result.Where(p=>p.y>=top-.003f).ToList();
        }
        static bool BroadPorchTop(PendingPorch row,Vector3 point)
        {
            var side=Vector3.Cross(Vector3.up,row.outward);
            foreach(var offset in new[]{side*.32f,-side*.32f,row.outward*.17f,-row.outward*.17f})if(!PorchTops(row,point+offset).Any(p=>Mathf.Abs(p.y-point.y)<.08f))return false;return true;
        }
        public static void HouseAccess(bool amended=false,bool strictVisible=false,bool oriented=false)
        {
            Saved();string folder=Folder+(oriented?"/HouseAccess_v004":strictVisible?"/HouseAccess_v003":amended?"/HouseAccess_v002":"/HouseAccess");if(Directory.Exists(folder))throw new IOException("Preserve house access revision.");var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                townScene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);townGround=All<VeldrathGround>(townScene).Single();var nav=All<NavMeshSurface>(townScene).Single();Directory.CreateDirectory(folder);AssetDatabase.Refresh();if(amended)foreach(var previous in All<VeldrathHouseAccess>(townScene).Where(a=>a.gameObject.activeInHierarchy))previous.gameObject.SetActive(false);var root=TownGo(oriented?"F9HouseAccessSurfaces_v004":strictVisible?"F9HouseAccessSurfaces_v003":amended?"F9HouseAccessSurfaces_v002":"F9HouseAccessSurfaces",nav.transform);var metadata=root.AddComponent<VeldrathHouseAccess>();var pending=new List<PendingPorch>();
                foreach(var spec in Resources.Load<VeldrathSettlementContent>("F9Settlements").Buildings)
                {
                    var house=GameObject.Find(spec.Id);var parts=FirstLodParts(house);var walls=parts.Where(r=>PathOf(r.transform).Contains("Wall")&&!PathOf(r.transform).Contains("Porch")&&r.GetComponent<MeshFilter>()!=null).ToArray();if(walls.Length==0)throw new InvalidDataException("No validated structural wall modules: "+spec.Id);
                    foreach(var c in house.GetComponentsInChildren<Collider>().Where(c=>c.enabled))c.enabled=false;var owner=TownGo("AccessCollision_"+spec.Id,house.transform);
                    foreach(var r in walls)
                    {
                        var mesh=r.GetComponent<MeshFilter>().sharedMesh;var go=PhysicalProxy(owner.transform,r,"StructuralWall_"+metadata.StructuralProxies++);var c=go.AddComponent<BoxCollider>();c.center=mesh.bounds.center;var scale=r.transform.lossyScale;c.size=Vector3.Max(mesh.bounds.size,new Vector3(.18f/Mathf.Max(.001f,Mathf.Abs(scale.x)),.18f/Mathf.Max(.001f,Mathf.Abs(scale.y)),.18f/Mathf.Max(.001f,Mathf.Abs(scale.z))));
                    }
                    int index=0;
                    foreach(var porch in house.GetComponentsInChildren<Transform>().Where(t=>t.name.Contains("Porch")&&!t.name.Contains("LOD")&&t.GetComponentsInChildren<MeshRenderer>().Length>0))
                    {
                        bool nested=false;for(var t=porch.parent;t!=null&&t!=house.transform;t=t.parent)if(t.name.Contains("Porch")){nested=true;break;}if(nested)continue;
                        var bounds=BoundsOf(porch.gameObject);var porchParts=FirstLodParts(porch.gameObject);var outward=Vector3.ProjectOnPlane(bounds.center-house.transform.position,Vector3.up).normalized;if(outward.sqrMagnitude<.1f)outward=-house.transform.forward;
                        var centre=bounds.center;float depth=Mathf.Abs(outward.x)*bounds.extents.x+Mathf.Abs(outward.z)*bounds.extents.z;var side=Vector3.Cross(Vector3.up,outward);float transverse=Mathf.Abs(side.x)*bounds.size.x+Mathf.Abs(side.z)*bounds.size.z;
                        if(oriented)
                        {
                            var local=PorchLocalBounds(porch,porchParts);bool shortX=local.size.x<local.size.z;var axis=shortX?Vector3.right:Vector3.forward;outward=Vector3.ProjectOnPlane(porch.TransformDirection(axis),Vector3.up).normalized;centre=porch.TransformPoint(local.center);var scale=porch.lossyScale;depth=(shortX?local.extents.x*Mathf.Abs(scale.x):local.extents.z*Mathf.Abs(scale.z));transverse=shortX?local.size.z*Mathf.Abs(scale.z):local.size.x*Mathf.Abs(scale.x);
                            var wall=walls.OrderBy(r=>r.bounds.SqrDistance(centre)).First();var toPorch=centre-wall.bounds.center;if(Vector3.Dot(outward,toPorch)<0)outward=-outward;
                        }
                        var row=new PendingPorch{house=spec.Id,id=spec.Id+":porch:"+index++,porch=porch,bounds=bounds,centre=centre,outward=outward,depth=depth,transverse=transverse};
                        foreach(var r in porchParts)
                        {var f=r.GetComponent<MeshFilter>();if(f==null||f.sharedMesh==null)continue;var go=PhysicalProxy(owner.transform,r,"PublicPorchMesh_"+metadata.PorchMeshes++);var collider=go.AddComponent<MeshCollider>();collider.sharedMesh=f.sharedMesh;row.meshes.Add(collider);}
                        if(row.meshes.Count==0)throw new InvalidDataException("No physical porch mesh "+row.id);pending.Add(row);
                    }
                }
                Physics.SyncTransforms();var landings=new List<VeldrathHouseAccess.Landing>();
                foreach(var row in pending)
                {
                    float depth=row.depth,transverse=row.transverse;var candidates=new List<Vector3>();
                    for(int i=0;i<=16;i++)
                    {
                        var p=row.centre+row.outward*Mathf.Lerp(-depth+.15f,depth-.15f,i/16f);
                        if(amended)candidates.AddRange(PorchTops(row,p).Where(q=>BroadPorchTop(row,q)));
                        else{var ray=new Ray(new Vector3(p.x,row.bounds.max.y+1,p.z),Vector3.down);foreach(var collider in row.meshes)if(collider.Raycast(ray,out var hit,row.bounds.size.y+3)&&hit.normal.y>.65f&&hit.point.y<=row.porch.position.y+.18f)candidates.Add(hit.point);}
                    }
                    if(candidates.Count==0)throw new InvalidDataException("No measured stair/porch top "+row.id);
                    var platform=candidates.OrderBy(p=>Vector3.Dot(p-row.centre,row.outward)).First();
                    if(amended)
                    {
                        bool found=false;foreach(float offset in new[]{.45f,.25f,0f})
                        {var tops=PorchTops(row,platform+row.outward*offset).Where(p=>BroadPorchTop(row,p)).OrderBy(p=>Mathf.Abs(p.y-platform.y)).ToArray();if(tops.Length==0)continue;platform=tops[0]+Vector3.up*.014f;found=true;break;}
                        if(!found)throw new InvalidDataException("No visible support at shifted landing "+row.id);
                    }
                    else platform+=row.outward*.45f+Vector3.up*.014f;
                    var approachXZ=Xz(row.centre+row.outward*(depth+.75f));var approach=townGround.At(approachXZ)+Vector3.up*.014f;var direction=platform-approach;float slope=Mathf.Atan2(Mathf.Abs(direction.y),Vector3.ProjectOnPlane(direction,Vector3.up).magnitude)*Mathf.Rad2Deg;if(slope>35)throw new InvalidDataException("Porch approach exceeds existing safe slope: "+row.id+"/"+slope);
                    float width=Mathf.Clamp(transverse*.55f,.9f,1.4f);var ramp=TownGo("SmoothPublicStair_"+row.id,root.transform);ramp.transform.rotation=Quaternion.LookRotation(direction.normalized,Vector3.up);ramp.transform.position=(approach+platform)*.5f-ramp.transform.up*.06f;var box=ramp.AddComponent<BoxCollider>();box.size=new Vector3(width,.12f,direction.magnitude);ramp.isStatic=true;
                    landings.Add(new VeldrathHouseAccess.Landing{Id=row.id,BuildingId=row.house,Approach=approach,Platform=platform,Width=width,Slope=slope});
                }
                metadata.Landings=landings.ToArray();Physics.SyncTransforms();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,folder+"/Navigation.asset");EditorUtility.SetDirty(metadata);EditorSceneManager.MarkSceneDirty(townScene);EditorSceneManager.SaveScene(townScene);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+(oriented?"/HouseAccess04.json":strictVisible?"/HouseAccess03.json":amended?"/HouseAccess02.json":"/HouseAccess.json"),JsonUtility.ToJson(metadata,true));
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
