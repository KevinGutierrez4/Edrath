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
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor{public static void BuildFirstLamentArchitecture(string id)=>BuildIntegratedCampaign(id,FirstLamentArchitectureAuthor.Doc);}
    public static partial class FirstLamentArchitectureAuthor
    {
        public const string Doc="Docs/Phase9/FirstLamentArchitecture_20261128_01",Art="Assets/Game/Art/Phase9FirstLamentArchitecture_v001",Navigation=Art+"/Navigation.asset";
        [Serializable]sealed class Receipt{public string id,action,utc,error;public bool success;public int triangles,roofPanels,disabledColliders;}
        public sealed class Area
        {
            public string Name;public Vector2[] Points;public Vector2[] Doors;public bool Vault;
            public Area(string n,bool roof,float[] points,params Vector2[] doors){Name=n;Vault=roof;Points=Enumerable.Range(0,points.Length/2).Select(i=>new Vector2(points[i*2],points[i*2+1])).ToArray();Doors=doors;}
        }
        public static Area[] Plan()=>new[]{
            new Area("Entry",true,new float[]{-8,-6,8,-6,10,-2,10,9,6,14,-5,14,-10,9,-10,-2},new Vector2(0,14)),
            new Area("GalleryA",true,new float[]{-3,14,3,14,5,16,5,18,-1,18,-1,17,-3,16}),
            new Area("Mural",true,new float[]{-14,22,-10,18,8,18,14,24,14,36,8,42,-9,42,-14,37},new Vector2(2,18),new Vector2(0,42),new Vector2(-14,26),new Vector2(-13,38)),
            new Area("GalleryB",true,new float[]{-3,42,3,42,5,46,3,50,-3,50,-1,46}),
            new Area("Sap",true,new float[]{-8,50,6,50,10,55,10,65,6,70,-6,70,-10,65,-10,55},new Vector2(0,50),new Vector2(0,70)),
            new Area("GalleryC",true,new float[]{-3,70,3,70,1,76,3,82,-3,82,-5,76}),
            new Area("Guardian",true,new float[]{-8,82,8,82,14,88,14,100,8,106,-8,106,-14,100,-14,88},new Vector2(0,82)),
            new Area("Secret",true,new float[]{-23,24,-19,22,-17,25,-17,36,-19,40,-23,38},new Vector2(-17,26),new Vector2(-17,38)),
            new Area("SecretA",true,new float[]{-17,24,-14,24,-14,28,-17,28}),
            new Area("SecretB",true,new float[]{-17,36,-12,36,-11,40,-17,40})
        };
        public static bool Inside(Vector2 p,Vector2[] polygon)
        {bool inside=false;for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++){var a=polygon[i];var b=polygon[j];if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;}return inside;}
        static Scene Open(){for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve dirty scene");return EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);}
        static IEnumerable<T> All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true));
        public static void RunBatch()
        {
            var args=Environment.GetCommandLineArgs();string action=args[Array.IndexOf(args,"-first-lament-action")+1],id=args[Array.IndexOf(args,"-first-lament-id")+1];Directory.CreateDirectory(Doc+"/Runs");var r=new Receipt{id=id,action=action,utc=DateTime.UtcNow.ToString("O")};string file=Doc+"/Runs/"+id+".json";if(File.Exists(file))throw new IOException("Fresh receipt required");
            try{if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Preserve Editor");if(action=="apply")Apply(r);else if(action=="finish")Finish(r);else if(action=="kit")InstallKit(r);else if(action=="refine")Refine(r);else if(action=="repair")Repair(r);else if(action=="solids")AddDressingSolids(r);else if(action=="verify")Verify(Open());else if(action=="build")StudioMapIntegrationAuthor.BuildFirstLamentArchitecture(id);else throw new ArgumentException("Unknown action");r.success=true;}catch(Exception e){r.error=e.ToString();Debug.LogException(e);}File.WriteAllText(file,JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:2);
        }
        sealed class Geo
        {
            public List<Vector3> v=new List<Vector3>();public List<Vector2> uv=new List<Vector2>();public List<int> t=new List<int>();
            public void Tri(Vector3 a,Vector3 b,Vector3 c){int n=v.Count;v.AddRange(new[]{a,b,c});uv.AddRange(new[]{new Vector2(a.x+a.y,a.z+a.y),new Vector2(b.x+b.y,b.z+b.y),new Vector2(c.x+c.y,c.z+c.y)});t.AddRange(new[]{n,n+1,n+2});}
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){Tri(a,b,c);Tri(a,c,d);}
            public Mesh Mesh(string name){var mesh=new Mesh{name=name,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;}
            public GameObject Save(string name,Transform root,Material material){var go=new GameObject(name);go.transform.SetParent(root,false);var mesh=Mesh(name);AssetDatabase.CreateAsset(mesh,Art+"/"+name+".asset");go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.On;return go;}
        }
        static List<Vector2> Clip(Vector2[] input,float x,float z,float size)
        {
            var list=input.ToList();for(int edge=0;edge<4;edge++){var result=new List<Vector2>();if(list.Count==0)return list;
                float D(Vector2 p)=>edge==0?p.x-x:edge==1?x+size-p.x:edge==2?p.y-z:z+size-p.y;
                var prev=list[list.Count-1];float dp=D(prev);foreach(var next in list){float dn=D(next);if((dp>=0)!=(dn>=0))result.Add(Vector2.Lerp(prev,next,dp/(dp-dn)));if(dn>=0)result.Add(next);prev=next;dp=dn;}list=result;}
            return list;
        }
        static bool Opening(Vector2 p,Area area)
        {
            if(area.Doors.Any(d=>Vector2.Distance(p,d)<((area.Name=="Mural"&&d.x< -12)||area.Name=="Secret"?1.95f:3.15f)))return true;
            // Only the room boundaries own seam closures. Gallery seams are open to their rooms.
            if(area.Name.StartsWith("Gallery")||area.Name.StartsWith("SecretA")||area.Name.StartsWith("SecretB"))
            {if(area.Name=="GalleryA")return p.y<14.05f||p.y>17.95f;
             if(area.Name=="GalleryB")return p.y<42.05f||p.y>49.95f;
             if(area.Name=="GalleryC")return p.y<70.05f||p.y>81.95f;
             return p.x<-16.95f||p.x>-14.05f;}
            return false;
        }
        static bool Hole(Area a,Vector2 p)
        {
            if(a.Name=="Entry")return p.x>0&&p.y<2;
            if(a.Name=="Mural")return (p-new Vector2(4,30)).sqrMagnitude<12;
            if(a.Name=="Sap")return (p-new Vector2(-4,61)).sqrMagnitude<5;
            if(a.Name=="Guardian")return (p-new Vector2(1,96)).sqrMagnitude<20;
            return false;
        }
        static float Height(Area a,Vector2 p)
        {float center=a.Points.Average(q=>q.x),radius=Mathf.Max(3,a.Points.Max(q=>Mathf.Abs(q.x-center)));float x=Mathf.Clamp((p.x-center)/radius,-1,1);return FirstLamentArchitecture.SpringHeight+(a.Name=="Guardian"?2.8f:2.1f)*Mathf.Sqrt(Mathf.Max(0,1-x*x));}
        static void Box(Transform parent,string name,Vector3 center,Vector3 size,Quaternion rotation)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.SetPositionAndRotation(center,rotation);var c=go.AddComponent<BoxCollider>();c.size=size;go.isStatic=true;}
        static void Apply(Receipt report)
        {
            var scene=Open();if(All<FirstLamentArchitecture>(scene).Any()||Directory.Exists(Art))throw new IOException("Architecture exists; inspect instead of duplicating");Directory.CreateDirectory(Art);AssetDatabase.Refresh();
            var geometry=scene.GetRootGameObjects().Single(g=>g.name=="FirstLamentRootboundRuins");var surface=geometry.GetComponent<NavMeshSurface>();
            var state=new GameObject("FirstLamentArchitecture").AddComponent<FirstLamentArchitecture>();state.transform.SetParent(geometry.transform,false);
            state.Presentation=new GameObject("Presentation");state.Presentation.transform.SetParent(state.transform,false);state.Collision=new GameObject("Collision");state.Collision.transform.SetParent(state.transform,false);
            var oldArt=All<FirstLamentRoomArt>(scene).Single();state.SupersededRenderers=geometry.GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="RootboundFlagstone"||r.name=="MossyRuinsWall"||r.transform.IsChildOf(oldArt.VisualRoot.transform)).ToArray();
            state.SupersededColliders=geometry.GetComponentsInChildren<Collider>(true).Where(c=>c.name=="FloorCollision"||c.name=="WallCollision").ToArray();foreach(var r in state.SupersededRenderers)r.enabled=false;foreach(var c in state.SupersededColliders)c.enabled=false;report.disabledColliders=state.SupersededColliders.Length;
            var stone=AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/RuinsLimestone.mat");var floor=AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/Floor_A.mat");
            foreach(var area in Plan())
            {
                var floors=new Geo();var roofs=new Geo();var min=new Vector2(area.Points.Min(p=>p.x),area.Points.Min(p=>p.y));var max=new Vector2(area.Points.Max(p=>p.x),area.Points.Max(p=>p.y));
                for(float z=Mathf.Floor(min.y);z<max.y;z++)for(float x=Mathf.Floor(min.x);x<max.x;x++)
                {
                    var ring=Clip(area.Points,x,z,1);if(ring.Count<3)continue;var origin=ring[0];
                    for(int i=1;i<ring.Count-1;i++)floors.Tri(new Vector3(origin.x,0,origin.y),new Vector3(ring[i+1].x,0,ring[i+1].y),new Vector3(ring[i].x,0,ring[i].y));
                    if(!Hole(area,new Vector2(x+.5f,z+.5f))){for(int i=1;i<ring.Count-1;i++)
                    {Vector3 P(Vector2 p,float offset=0)=>new Vector3(p.x,Height(area,p)+offset,p.y);
                        roofs.Tri(P(origin),P(ring[i]),P(ring[i+1]));roofs.Tri(P(origin,.28f),P(ring[i+1],.28f),P(ring[i],.28f));}
                        for(int i=0;i<ring.Count;i++){Vector3 P(Vector2 p,float offset)=>new Vector3(p.x,Height(area,p)+offset,p.y);var a=ring[i];var b=ring[(i+1)%ring.Count];roofs.Quad(P(a,0),P(a,.28f),P(b,.28f),P(b,0));}state.RoofPanels++;}
                }
                var ground=floors.Save(area.Name+"_Flagstones",state.Presentation.transform,floor);state.Triangles+=floors.t.Count/3;
                var groundCollision=new GameObject(area.Name+"_FloorProxy");groundCollision.transform.SetParent(state.Collision.transform,false);groundCollision.AddComponent<MeshCollider>().sharedMesh=ground.GetComponent<MeshFilter>().sharedMesh;
                if(roofs.v.Count>0){var roof=roofs.Save(area.Name+"_Vault",state.Presentation.transform,stone);state.Triangles+=roofs.t.Count/3;var proxy=new GameObject(area.Name+"_VaultProxy");proxy.transform.SetParent(state.Collision.transform,false);proxy.AddComponent<MeshCollider>().sharedMesh=roof.GetComponent<MeshFilter>().sharedMesh;}
                var walls=new Geo();
                for(int edge=0;edge<area.Points.Length;edge++)
                {
                    var a=area.Points[edge];var b=area.Points[(edge+1)%area.Points.Length];var delta=b-a;int steps=Mathf.CeilToInt(delta.magnitude/.5f);
                    for(int step=0;step<steps;step++)
                    {
                        var p=Vector2.Lerp(a,b,step/(float)steps);var q=Vector2.Lerp(a,b,(step+1f)/steps);var mid=(p+q)*.5f;if(Opening(mid,area))continue;
                        Vector3 left=new Vector3(p.x,0,p.y),right=new Vector3(q.x,0,q.y);float height=Mathf.Max(Height(area,p),Height(area,q))+.2f;
                        walls.Quad(left,right,right+Vector3.up*height,left+Vector3.up*height);walls.Quad(right,left,left+Vector3.up*height,right+Vector3.up*height);
                        Vector3 along=(right-left).normalized,outward=Vector3.Cross(Vector3.up,along);Box(state.Collision.transform,area.Name+"_WallProxy",(left+right)*.5f+Vector3.up*height*.5f+outward*FirstLamentArchitecture.WallThickness*.5f,new Vector3(Vector3.Distance(left,right)+.01f,height,FirstLamentArchitecture.WallThickness),Quaternion.LookRotation(outward));
                    }
                }
                if(walls.v.Count>0){walls.Save(area.Name+"_Masonry",state.Presentation.transform,stone);state.Triangles+=walls.t.Count/3;}
            }
            // Keep the canonical floor clue and sap visible, with their original materials and positions.
            foreach(string name in new[]{"MuralSequenceInlay","MuralRelief","MuralReadingSpot","SapPools","CreepingRoots"})
            {var source=oldArt.VisualRoot.transform.Find(name);if(source!=null){var clone=Object.Instantiate(source.gameObject,state.Presentation.transform);clone.name=name;foreach(var r in clone.GetComponentsInChildren<Renderer>())r.enabled=true;}}
            surface.RemoveData();surface.navMeshData=null;Physics.SyncTransforms();surface.BuildNavMesh();if(surface.navMeshData==null)throw new IOException("Navigation bake failed");AssetDatabase.CreateAsset(surface.navMeshData,Navigation);AssetDatabase.SaveAssets();
            report.triangles=state.Triangles;report.roofPanels=state.RoofPanels;EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Save failed");Verify(scene);
        }
        static void Verify(Scene scene)
        {var a=All<FirstLamentArchitecture>(scene).Single();if(a.SupersededColliders.Any(c=>c.enabled)||a.SupersededRenderers.Any(r=>r.enabled))throw new InvalidDataException("Duplicate environment");if(a.Presentation.GetComponentsInChildren<Collider>().Length!=0||a.RoofPanels<200)throw new InvalidDataException("Separate shell/proxies required");if(AssetDatabase.GetAssetPath(All<NavMeshSurface>(scene).Single().navMeshData)!=Navigation)throw new InvalidDataException("Navigation mismatch");}
    }
}
