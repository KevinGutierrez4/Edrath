using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Edrath.Core;
using Edrath.Veldrath;

namespace Edrath.StudioMap.Editor
{
    public static class DungeonEntranceAuthor
    {
        public const string Art="Assets/Game/Art/Phase9Entrances_v001",Doc="Docs/Phase9/Entrances_20261205_01";
        [Serializable]class Receipt{public string id,action,error;public bool success;}
        public static void RunBatch()
        {
            string Arg(string k){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,k);return i>=0&&i+1<a.Length?a[i+1]:null;}
            var r=new Receipt{id=Arg("-living-id"),action=Arg("-living-action")};
            try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Pinned Unity required");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve dirty scene");if(r.action=="apply")Apply();else if(r.action=="refine")Refine();else if(r.action=="audit")Audit(r.id);else if(r.action=="build")DungeonEntranceBuild.Build(r.id);else throw new IOException("Unsupported action");r.success=true;}
            catch(Exception e){r.error=e.ToString();Debug.LogError(r.error);}Directory.CreateDirectory(Doc+"/Runs");File.WriteAllText(Doc+"/Runs/"+r.id+".json",JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:1);
        }
        static T[] All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
        static void Refine()
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var m=All<DungeonThresholdPresentation>(scene).Single();
                foreach(var e in m.Entries.Where(e=>e.Index>0))
                {
                    if(e.AlignedLandmark!=null)throw new IOException("Preserve refined candidate");
                    e.LegacyLandmark=All<Transform>(scene).Single(t=>t.name=="D"+(e.Index+1)+"_NewTripo_2_0").gameObject;
                    var clone=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/DungeonExteriorSectors_v001/D"+(e.Index+1)+"/Part2.prefab"),scene);
                    clone.name="D"+(e.Index+1)+"_AlignedOriginalGateway";clone.transform.SetParent(e.Root,false);clone.transform.localScale=e.LegacyLandmark.transform.localScale;clone.transform.localRotation=Quaternion.identity;clone.transform.localPosition=Vector3.down*.04f;
                    foreach(var c in clone.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
                    e.AlignedLandmark=clone;clone.SetActive(false);
                    foreach(string suffix in new[]{"_ThresholdFrame","_EmbeddedRecess","_RecessDepth"}){var t=e.Root.Find("D"+(e.Index+1)+suffix);if(t!=null)t.gameObject.SetActive(false);}
                }
                foreach(var c in m.CollisionRoot.GetComponentsInChildren<Collider>().Where(c=>c.name.Contains("_RecessSide")||c.name.Contains("_RecessBack")).ToArray())UnityEngine.Object.DestroyImmediate(c.gameObject);
                // Inactive originals remain serialized; only the aligned clone renders at runtime.
                m.ViewProps=m.GetComponentsInChildren<Renderer>(true).Where(r=>!r.name.Contains("_ThresholdFrame")&&!r.name.Contains("_EmbeddedRecess")&&!r.name.Contains("_RecessDepth")).ToArray();
                m.AuthoredTriangles=m.GetComponentsInChildren<MeshFilter>().Where(f=>AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Art+"/Meshes/")).Sum(f=>f.sharedMesh.triangles.Length/3);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        static Material Mat(string source,string name,Color tint)
        {
            var m=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9DungeonComposition_v001/Materials/"+source+".mat")){name=name};m.SetColor("_BaseColor",tint);m.SetFloat("_Wind",0);m.SetFloat("_Cull",0);AssetDatabase.CreateAsset(m,Art+"/Materials/"+name+".mat");return m;
        }
        sealed class Shape
        {
            readonly List<Vector3> v=new List<Vector3>();readonly List<int> t=new List<int>();public int Count=>t.Count/3;
            public void Tri(Vector3 a,Vector3 b,Vector3 c){int n=v.Count;v.AddRange(new[]{a,b,c});t.AddRange(new[]{n,n+1,n+2});}
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){Tri(a,b,c);Tri(a,c,d);}
            public void Box(Vector3 p,Vector3 size)
            {
                var a=p-size*.5f;var b=p+size*.5f;Quad(new Vector3(a.x,a.y,a.z),new Vector3(a.x,b.y,a.z),new Vector3(b.x,b.y,a.z),new Vector3(b.x,a.y,a.z));Quad(new Vector3(b.x,a.y,b.z),new Vector3(b.x,b.y,b.z),new Vector3(a.x,b.y,b.z),new Vector3(a.x,a.y,b.z));Quad(new Vector3(a.x,a.y,b.z),new Vector3(a.x,b.y,b.z),new Vector3(a.x,b.y,a.z),new Vector3(a.x,a.y,a.z));Quad(new Vector3(b.x,a.y,a.z),new Vector3(b.x,b.y,a.z),new Vector3(b.x,b.y,b.z),new Vector3(b.x,a.y,b.z));Quad(new Vector3(a.x,b.y,a.z),new Vector3(a.x,b.y,b.z),new Vector3(b.x,b.y,b.z),new Vector3(b.x,b.y,a.z));
            }
            public void Root(Func<float,Vector3> curve,float radius)
            {
                const int rings=26,sides=10;int start=v.Count;for(int j=0;j<rings;j++){float q=j/(float)(rings-1);var p=curve(q);var axis=(curve(Mathf.Min(1,q+.005f))-curve(Mathf.Max(0,q-.005f))).normalized;var u=Vector3.Cross(axis,Vector3.forward).normalized;var w=Vector3.Cross(axis,u);for(int n=0;n<sides;n++){float a=n*Mathf.PI*2/sides;v.Add(p+(u*Mathf.Cos(a)+w*Mathf.Sin(a))*radius*(.95f+.05f*Mathf.Sin(q*17)));}}
                for(int j=0;j<rings-1;j++)for(int n=0;n<sides;n++){int a=start+j*sides+n,b=start+j*sides+(n+1)%sides,c=b+sides,d=a+sides;t.AddRange(new[]{a,b,c,a,c,d});}
            }
            public void Recess()
            {
                Vector3 Outer(float angle,float depth){float q=depth/6;float r=Mathf.Sqrt(Mathf.Max(0,1-q*q));float ripple=1+.035f*Mathf.Sin(angle*5+depth);return new Vector3(Mathf.Cos(angle)*4.6f*r*ripple,-.8f+Mathf.Sin(angle)*5.4f*r,-depth);}
                for(int d=0;d<12;d++)for(int n=0;n<28;n++){float a=n*Mathf.PI/28,b=(n+1)*Mathf.PI/28;Quad(Outer(a,d*.5f),Outer(b,d*.5f),Outer(b,(d+1)*.5f),Outer(a,(d+1)*.5f));}
                for(int n=0;n<28;n++){float a=n*Mathf.PI/28,b=(n+1)*Mathf.PI/28;Vector3 Inner(float ang,float z)=>new Vector3(Mathf.Cos(ang)*1.37f,1.8f+Mathf.Sin(ang)*1.37f,z);Quad(Inner(a,0),Inner(b,0),Outer(b,0),Outer(a,0));Quad(Inner(a,0),Inner(a,-3.7f),Inner(b,-3.7f),Inner(b,0));}
                foreach(float side in new[]{-1f,1}){Quad(new Vector3(side*1.37f,0,0),new Vector3(side*1.37f,1.8f,0),new Vector3(side*4.6f,-.8f,0),new Vector3(side*4.6f,-.8f,-.4f));Quad(new Vector3(side*1.37f,0,0),new Vector3(side*1.37f,0,-3.7f),new Vector3(side*1.37f,1.8f,-3.7f),new Vector3(side*1.37f,1.8f,0));}
            }
            public void Vault()
            {
                foreach(float side in new[]{-1f,1})Box(new Vector3(side*1.685f,.95f,0),new Vector3(.63f,1.9f,.72f));
                for(int i=0;i<13;i++)
                {
                    float a=i*Mathf.PI/13+.008f,b=(i+1)*Mathf.PI/13-.008f;
                    Vector3 At(float angle,float radius,float depth)=>new Vector3(Mathf.Cos(angle)*radius,1.9f+Mathf.Sin(angle)*radius,depth);
                    var aa=At(a,1.37f,-.36f);var bb=At(b,1.37f,-.36f);var cc=At(b,2.0f,-.36f);var dd=At(a,2.0f,-.36f);Quad(aa,bb,cc,dd);Quad(aa+Vector3.forward*.72f,dd+Vector3.forward*.72f,cc+Vector3.forward*.72f,bb+Vector3.forward*.72f);Quad(aa,aa+Vector3.forward*.72f,bb+Vector3.forward*.72f,bb);Quad(dd,cc,cc+Vector3.forward*.72f,dd+Vector3.forward*.72f);
                }
            }
            public MeshRenderer Save(string name,Transform parent,Material mat,bool smooth=false)
            {
                var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.SetUVs(0,v.Select(p=>new Vector2(p.x,p.z)).ToList());mesh.SetColors(Enumerable.Repeat(Color.white,v.Count).ToList());mesh.RecalculateNormals();if(smooth){var normals=mesh.normals;var sums=new Dictionary<Vector3,Vector3>();for(int i=0;i<v.Count;i++){if(!sums.ContainsKey(v[i]))sums[v[i]]=Vector3.zero;sums[v[i]]+=normals[i];}for(int i=0;i<v.Count;i++)normals[i]=sums[v[i]].normalized;mesh.normals=normals;}mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/Meshes/"+name+".asset");var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;return r;
            }
        }
        static void Apply()
        {
            if(Directory.Exists(Art+"/Meshes"))throw new IOException("Preserve existing entrance candidate");foreach(var p in new[]{Art,Art+"/Meshes",Art+"/Materials"})Directory.CreateDirectory(p);AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                var sectors=All<DungeonExteriorSector>(scene).OrderBy(s=>s.DungeonIndex).ToArray();if(sectors.Length!=4)throw new IOException("Existing four approaches required");
                var root=new GameObject("DungeonThresholds_v001");var marker=root.AddComponent<DungeonThresholdPresentation>();var col=new GameObject("EntranceCollision");col.transform.SetParent(root.transform,false);marker.CollisionRoot=col.transform;
                int solidLayer=sectors[0].GetComponentsInChildren<Collider>().First().gameObject.layer;
                var stone=Mat("C2_ForgottenStone","ThresholdMasonry",new Color(.73f,.72f,.59f));var bark=Mat("C2_RootBark","ThresholdBark",new Color(.77f,.71f,.53f));var bronze=Mat("C4_OldBronzeInlay","OldBrass",new Color(.8f,.65f,.32f));var slate=Mat("C2_Limestone","NameSlate",new Color(.19f,.24f,.20f));var soil=Mat("C2_MoistLoam","RecessSoil",new Color(.52f,.56f,.38f));var dark=Mat("C2_RootBark","RecessDepth",new Color(.09f,.12f,.08f));var ground=All<VeldrathGround>(scene).Single();var entries=new List<DungeonThresholdPresentation.Entrance>();var views=new List<Renderer>();
                void Proxy(string name,Vector3 center,Quaternion rotation,Vector3 size)
                {
                    var g=new GameObject(name);g.transform.SetParent(col.transform,false);g.layer=solidLayer;g.transform.SetPositionAndRotation(center,rotation);var box=g.AddComponent<BoxCollider>();box.size=size;var nav=g.AddComponent<NavMeshObstacle>();nav.shape=NavMeshObstacleShape.Box;nav.size=size;nav.carving=true;
                }
                for(int i=0;i<4;i++)
                {
                    var sector=sectors[i];var portal=ground.At(VeldrathRegionalLocations.ExteriorXZ(i));var outward=sector.WalkPoints.Last()-portal;outward.y=0;outward.Normalize();var rot=Quaternion.LookRotation(outward);var go=new GameObject("Entrance"+(i+1));go.transform.SetParent(root.transform,false);go.transform.SetPositionAndRotation(portal,rot);
                    var entry=new DungeonThresholdPresentation.Entrance{Index=i,Root=go.transform,Portal=portal,Outward=outward,Approach=sector.WalkPoints,SignPosition=go.transform.TransformPoint(new Vector3(3.7f,1.5f,1.43f)),SignRotation=Quaternion.LookRotation(-outward)};entries.Add(entry);
                    var arch=new Shape();if(i==2)arch.Vault();else if(i>0)
                    {
                        foreach(float side in new[]{-1f,1})arch.Root(t=>{float a=t*Mathf.PI*.5f;return new Vector3(side*(1.70f*Mathf.Cos(a)),Mathf.Sin(a)*(i==3?4.15f:3.75f),.08f*Mathf.Sin(t*7));},i==3?.3f:.26f);
                    }
                    if(i>0){var r=arch.Save("D"+(i+1)+"_ThresholdFrame",go.transform,i==2?stone:bark);marker.AuthoredTriangles+=arch.Count;views.Add(r);}
                    if(i>0)
                    {
                        var recess=new Shape();recess.Recess();views.Add(recess.Save("D"+(i+1)+"_EmbeddedRecess",go.transform,i==2?stone:soil,true));marker.AuthoredTriangles+=recess.Count;
                        var depth=new Shape();depth.Box(new Vector3(0,1.65f,-3.8f),new Vector3(2.8f,3.3f,.12f));depth.Save("D"+(i+1)+"_RecessDepth",go.transform,dark);marker.AuthoredTriangles+=depth.Count;
                        foreach(float side in new[]{-1f,1})Proxy("D"+(i+1)+"_RecessSide",go.transform.TransformPoint(new Vector3(side*3.1f,2,-2.8f)),rot,new Vector3(3,4,5.6f));
                        Proxy("D"+(i+1)+"_RecessBack",go.transform.TransformPoint(new Vector3(0,2,-4.8f)),rot,new Vector3(8,4,2));
                    }
                    if(i==3)
                    {
                        var veil=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Phase9LivingDungeons_v001/Prefabs/14_RootBarrier.prefab"),scene);veil.transform.SetParent(go.transform,false);veil.name="SanctuaryProgressVeil";veil.transform.localPosition=new Vector3(0,0,-.3f);veil.transform.localScale=Vector3.one*2.7f;foreach(var c in veil.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);marker.SanctuaryVeil=veil;
                        Proxy("SanctuaryProgressProxy",go.transform.TransformPoint(new Vector3(0,1.35f,-.3f)),rot,new Vector3(2.7f,2.7f,.2f));marker.SanctuaryBarrier=col.GetComponentsInChildren<BoxCollider>().Last();marker.SanctuaryObstacle=marker.SanctuaryBarrier.GetComponent<NavMeshObstacle>();
                        marker.ReusedTriangles+=veil.GetComponentsInChildren<MeshFilter>().Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(int)f.sharedMesh.GetIndexCount(s)/3));
                    }
                    var board=new Shape();board.Box(new Vector3(3.7f,1.5f,1.3f),new Vector3(2.9f,1.3f,.18f));board.Box(new Vector3(3.7f,.55f,1.3f),new Vector3(.28f,1.1f,.28f));var boardRenderer=board.Save("D"+(i+1)+"_NameStone",go.transform,slate);views.Add(boardRenderer);marker.AuthoredTriangles+=board.Count;
                    var trim=new Shape();foreach(float x in new[]{2.25f,5.15f})trim.Box(new Vector3(x,1.5f,1.42f),new Vector3(.045f,1.25f,.04f));foreach(float y in new[]{.875f,2.125f})trim.Box(new Vector3(3.7f,y,1.42f),new Vector3(2.9f,.045f,.04f));trim.Save("D"+(i+1)+"_NameBrass",go.transform,bronze);marker.AuthoredTriangles+=trim.Count;
                    Proxy("D"+(i+1)+"_SignProxy",go.transform.TransformPoint(new Vector3(3.7f,1.05f,1.3f)),rot,new Vector3(2.95f,2.1f,.28f));
                    var trail=new Shape();for(int n=0;n<14;n++)
                    {
                        var p=Vector3.Lerp(sector.WalkPoints[Mathf.Max(0,sector.WalkPoints.Length-5)],sector.WalkPoints.Last(),n/13f);var local=go.transform.InverseTransformPoint(p);local.y+=.016f;local.x+=Mathf.Sin(n*1.7f)*.3f;trail.Box(local,new Vector3(n%2==0?1.2f:.8f,.025f,.38f));
                    }trail.Save("D"+(i+1)+"_ThresholdTrail",go.transform,stone);marker.AuthoredTriangles+=trail.Count;
                    string prefab=i==1?"Assets/Game/Art/Phase9LivingDungeons_v001/Prefabs/06_RootStump.prefab":i==2?"Assets/Game/Art/Phase9LivingDungeons_v001/Prefabs/12_CollapsedNiche.prefab":i==3?"Assets/Game/Art/Phase9LivingDungeons_v001/Prefabs/16_RootColumn.prefab":"Assets/Game/Art/Phase9FirstLamentKit_v001/Prefabs/FLP_21_MossRock.prefab";
                    foreach(float side in new[]{-1f,1})
                    {
                        var art=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab),scene);art.transform.SetParent(go.transform,false);art.name="D"+(i+1)+"_SideArchitecture";foreach(var c in art.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);var rs=art.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);float width=i==3?2.2f:2.6f;art.transform.localScale*=width/Mathf.Max(b.size.x,b.size.z);b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);var local=new Vector3(side*(side>0?6.3f:4.6f),0,-1.8f);var p=ground.At(new Vector2(go.transform.TransformPoint(local).x,go.transform.TransformPoint(local).z));art.transform.position+=new Vector3(p.x-b.center.x,p.y-b.min.y-.14f,p.z-b.center.z);var lod=art.GetComponent<LODGroup>();if(lod!=null)lod.RecalculateBounds();views.AddRange(rs);
                        int tris=art.GetComponentsInChildren<MeshFilter>().Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(int)f.sharedMesh.GetIndexCount(s)/3));marker.ReusedTriangles+=tris;
                        var bounds=rs[0].bounds;foreach(var r in rs.Skip(1))bounds.Encapsulate(r.bounds);Proxy("D"+(i+1)+"_ArchitectureProxy",new Vector3(p.x,p.y+Mathf.Min(bounds.size.y,3)*.5f,p.z),Quaternion.identity,new Vector3(width*.7f,Mathf.Min(bounds.size.y,3),Mathf.Min(bounds.size.z*.7f,2.6f)));
                    }
                    var lamp=new GameObject("D"+(i+1)+"_ThresholdLight");lamp.transform.SetParent(go.transform,false);lamp.transform.localPosition=new Vector3(-1.6f,2.2f,1);var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.shadows=LightShadows.None;light.range=8;light.intensity=1.7f;light.color=i==1?new Color(.55f,.72f,.46f):i==2?new Color(.78f,.64f,.42f):new Color(.79f,.71f,.47f);
                }
                marker.Entries=entries.ToArray();marker.ViewProps=views.ToArray();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        [Serializable]class AuditRow{public int index;public Vector3 portal,lastApproach;public int originalModels;}
        [Serializable]class AuditResult{public AuditRow[] entrances;public int colliders,thresholdColliders;}
        static void Audit(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);try{var m=All<DungeonThresholdPresentation>(scene).SingleOrDefault();File.WriteAllText(Doc+"/"+id+"-Audit.json",JsonUtility.ToJson(new AuditResult{entrances=All<DungeonExteriorSector>(scene).OrderBy(s=>s.DungeonIndex).Select(s=>new AuditRow{index=s.DungeonIndex,portal=s.transform.position,lastApproach=s.WalkPoints.Last(),originalModels=s.NewModelInstances}).ToArray(),colliders=All<Collider>(scene).Length,thresholdColliders=m!=null?m.CollisionRoot.GetComponentsInChildren<Collider>().Length:0},true));}finally{EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
