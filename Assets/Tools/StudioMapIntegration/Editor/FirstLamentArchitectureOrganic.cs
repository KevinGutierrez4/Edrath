using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    { public static void BuildOrganic(string id)=>BuildIntegratedCampaign(id,FirstLamentArchitectureAuthor.OrganicDoc); }
    public static partial class FirstLamentArchitectureAuthor
    {
        public const string OrganicDoc="Docs/Phase9/FirstLamentOrganic_20261128_01",OrganicArt="Assets/Game/Art/Phase9FirstLamentOrganic_v001";
        [Serializable]sealed class OrganicReceipt{public string id,action,utc,error;public bool success;public int triangles,wallSegments,pavers;public float floorArea;}
        public static void RunOrganicBatch()
        {
            var args=Environment.GetCommandLineArgs();string action=args[Array.IndexOf(args,"-first-lament-action")+1],id=args[Array.IndexOf(args,"-first-lament-id")+1];
            Directory.CreateDirectory(OrganicDoc+"/Runs");var r=new OrganicReceipt{id=id,action=action,utc=DateTime.UtcNow.ToString("O")};string file=OrganicDoc+"/Runs/"+id+".json";if(File.Exists(file))throw new IOException("Fresh receipt required");
            try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Preserve Editor");if(action=="organic")Organic(r);else if(action=="solids")RestoreOrganicSolids();else if(action=="refine")RefineOrganicWalls();else if(action=="repair")SealOrganic(r);else if(action=="verify")Verify(Open());else if(action=="build")StudioMapIntegrationAuthor.BuildOrganic(id);else throw new ArgumentException(action);r.success=true;}catch(Exception e){r.error=e.ToString();Debug.LogException(e);}File.WriteAllText(file,JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:2);
        }
        static Vector2[] Curve(float[] coordinates)
        {
            var p=Enumerable.Range(0,coordinates.Length/2).Select(i=>new Vector2(coordinates[2*i],coordinates[2*i+1])).ToArray();var result=new List<Vector2>();
            for(int i=0;i<p.Length;i++){var a=p[(i+p.Length-1)%p.Length];var b=p[i];var c=p[(i+1)%p.Length];var d=p[(i+2)%p.Length];int steps=Mathf.Max(3,Mathf.CeilToInt(Vector2.Distance(b,c)/.65f));for(int k=0;k<steps;k++){float t=k/(float)steps;result.Add(.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t));}}
            return result.ToArray();
        }
        public static Area[] OrganicPlan()=>new[]{
            new Area("Entry",true,Array.Empty<float>()){Points=Curve(new float[]{-6,-6,4,-6,8,-3,10,1,9,5,7,8,8,11,4,14,-4,14,-8,11,-10,6,-8,2,-10,-1})},
            new Area("GalleryA",true,new float[]{-3,13,3,13,5,16,5,20,-1,20,-1,17,-3,16}),
            new Area("Mural",true,Array.Empty<float>()){Points=Curve(new float[]{-7,18,4,18,9,21,13,24,12,29,14,33,10,37,5,41,-4,42,-10,39,-14,36,-12,31,-14,27,-12,22})},
            new Area("GalleryB",true,new float[]{-3,40,3,40,5,46,3,52,-3,52,-1,46}),
            new Area("Sap",true,Array.Empty<float>()){Points=Curve(new float[]{-5,50,5,50,8,53,10,58,7,62,9,66,4,70,-5,70,-9,66,-8,62,-10,57,-8,53})},
            new Area("GalleryC",true,new float[]{-3,68,3,68,1,76,3,84,-3,84,-5,76}),
            new Area("Guardian",true,Array.Empty<float>()){Points=Curve(new float[]{-6,82,6,82,11,86,14,91,11,95,13,100,6,105,-3,106,-10,103,-14,97,-12,91,-10,86})},
            new Area("Secret",true,Array.Empty<float>()){Points=Curve(new float[]{-22,23,-19,22,-17,25,-18,30,-17,36,-19,40,-23,38,-24,32})},
            new Area("SecretA",true,new float[]{-19,24,-12,24,-12,28,-19,28}),
            new Area("SecretB",true,new float[]{-19,36,-11,36,-11,40,-19,40})
        };
        static float Cross2(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static IEnumerable<Vector2[]> EarTriangles(Vector2[] points)
        {
            var ring=points.ToList();int guard=0;while(ring.Count>3&&guard++<points.Length*points.Length){bool found=false;for(int i=0;i<ring.Count;i++){var a=ring[(i+ring.Count-1)%ring.Count];var b=ring[i];var c=ring[(i+1)%ring.Count];if(Cross2(b-a,c-b)<.00001f)continue;
                bool Contains(Vector2 p)=>Cross2(b-a,p-a)>=-.00001f&&Cross2(c-b,p-b)>=-.00001f&&Cross2(a-c,p-c)>=-.00001f;
                if(ring.Where((p,k)=>k!=i&&k!=(i+1)%ring.Count&&k!=(i+ring.Count-1)%ring.Count).Any(Contains))continue;
                yield return new[]{a,b,c};ring.RemoveAt(i);found=true;break;}
                if(!found)throw new InvalidDataException("Invalid simple organic polygon");}
            if(ring.Count==3)yield return ring.ToArray();
        }
        static List<Vector2> Half(List<Vector2> polygon,Vector2 origin,Vector2 normal,float offset)
        {
            var result=new List<Vector2>();if(polygon.Count==0)return result;float D(Vector2 p)=>offset-Vector2.Dot(p-origin,normal);var a=polygon[polygon.Count-1];float da=D(a);
            foreach(var b in polygon){float db=D(b);if((da>=0)!=(db>=0))result.Add(Vector2.Lerp(a,b,da/(da-db)));if(db>=0)result.Add(b);a=b;da=db;}return result;
        }
        static void Polygon(Geo g,IList<Vector2> p,float y)
        {for(int i=1;i<p.Count-1;i++)g.Tri(new Vector3(p[0].x,y,p[0].y),new Vector3(p[i+1].x,y,p[i+1].y),new Vector3(p[i].x,y,p[i].y));}
        static GameObject SaveOrganic(Geo geo,string name,Transform parent,Material material)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);var mesh=geo.Mesh(name);AssetDatabase.CreateAsset(mesh,OrganicArt+"/"+name+".asset");go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;return go;}
        static void Tube(Geo g,List<Vector3> points,float radius)
        {
            const int sides=7;for(int j=0;j<points.Count-1;j++){var axis=(points[Mathf.Min(j+1,points.Count-1)]-points[Mathf.Max(0,j-1)]).normalized;var u=Vector3.Cross(axis,Vector3.right).normalized;if(u.sqrMagnitude<.1f)u=Vector3.forward;var v=Vector3.Cross(axis,u).normalized;float r=radius*(1-j/(float)points.Count*.7f),r2=radius*(1-(j+1f)/points.Count*.7f);
                for(int k=0;k<sides;k++){Vector3 Ring(int n,float rr)=>rr*(u*Mathf.Cos(n*Mathf.PI*2/sides)+v*Mathf.Sin(n*Mathf.PI*2/sides));g.Quad(points[j]+Ring(k,r),points[j]+Ring(k+1,r),points[j+1]+Ring(k+1,r2),points[j+1]+Ring(k,r2));}}
        }
        static void Organic(OrganicReceipt receipt)
        {
            var scene=Open();var state=All<FirstLamentArchitecture>(scene).Single();if(Directory.Exists(OrganicArt))throw new IOException("Candidate exists; inspect instead of repeat");Directory.CreateDirectory(OrganicArt);AssetDatabase.Refresh();
            var oldPresentation=state.Presentation;var oldCollision=state.Collision;
            var retainedNames=new[]{"CollectionDetails","MuralSequenceInlay","MuralRelief","MuralReadingSpot","SapPools","CreepingRoots","RoofOpeningSkyBackdrop"};
            var presentation=new GameObject("OrganicPresentation");presentation.transform.SetParent(state.transform,false);var collision=new GameObject("OrganicCollision");collision.transform.SetParent(state.transform,false);
            foreach(string name in retainedNames){var child=oldPresentation.transform.Find(name);if(child!=null)child.SetParent(presentation.transform,true);}
            var oldRenderers=oldPresentation.GetComponentsInChildren<Renderer>(true);var oldColliders=oldCollision.GetComponentsInChildren<Collider>(true);foreach(var r in oldRenderers)r.enabled=false;foreach(var c in oldColliders)c.enabled=false;
            state.SupersededRenderers=state.SupersededRenderers.Concat(oldRenderers).Distinct().ToArray();state.SupersededColliders=state.SupersededColliders.Concat(oldColliders).Distinct().ToArray();state.Presentation=presentation;state.Collision=collision;state.Triangles=0;state.RoofPanels=0;
            var plans=OrganicPlan();var stone=AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/RuinsLimestone.mat");var earth=AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/DampEarth.mat");var bark=AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/Roots.mat");
            var stoneVariants=new[]{"Floor_A","Floor_B","Floor_C"}.Select(n=>AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/"+n+".mat")).ToArray();var floors=new[]{new Geo(),new Geo(),new Geo()};var roots=new Geo();var triangles=plans.ToDictionary(a=>a.Name,a=>EarTriangles(a.Points).ToArray());
            foreach(var area in plans)
            {
                var bed=new Geo();foreach(var t in triangles[area.Name]){Polygon(bed,t,-.025f);receipt.floorArea+=Mathf.Abs(Cross2(t[1]-t[0],t[2]-t[0]))*.5f;}var bedObject=SaveOrganic(bed,area.Name+"_EarthBed",presentation.transform,earth);var ground=new GameObject(area.Name+"_FloorProxy");ground.transform.SetParent(collision.transform,false);ground.AddComponent<MeshCollider>().sharedMesh=bedObject.GetComponent<MeshFilter>().sharedMesh;state.Triangles+=bed.t.Count/3;
                var walls=new Geo();var roof=new Geo();Vector2 center=new Vector2(area.Points.Average(p=>p.x),area.Points.Average(p=>p.y));int count=area.Points.Length;
                float H(Vector2 p)=>5.6f+.28f*Mathf.Sin(p.y*.45f)+.2f*Mathf.Cos(p.x*.7f);
                for(int i=0;i<count;i++)
                {
                    Vector2 p=area.Points[i],q=area.Points[(i+1)%count];int segments=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(p,q)/.6f));
                    for(int s=0;s<segments;s++)
                    {
                        var a=Vector2.Lerp(p,q,s/(float)segments);var b=Vector2.Lerp(p,q,(s+1f)/segments);var mid=(a+b)*.5f;var along=new Vector3(b.x-a.x,0,b.y-a.y).normalized;var outward=Vector3.Cross(Vector3.up,along);var probe=mid+new Vector2(outward.x,outward.z)*.18f;
                        if(plans.Any(other=>other!=area&&Inside(probe,other.Points)))continue;
                        float height=Mathf.Max(H(a),H(b))+.3f;var left=new Vector3(a.x,0,a.y);var right=new Vector3(b.x,0,b.y);
                        // Faceted stone follows the curve at each course; it is not a flat box wall.
                        AddContinuousWall(walls,a,b,center,height,Vector2.Distance(area.Points[0],a));
                        Box(collision.transform,area.Name+"_ClosedWallProxy",(left+right)*.5f+Vector3.up*height*.5f+outward*.25f,new Vector3(Vector3.Distance(left,right)+.04f,height,.65f),Quaternion.LookRotation(outward));receipt.wallSegments++;
                        if((i*segments+s)%9==0&&Vector2.Distance(mid,center)>4){var path=new List<Vector3>();for(int j=0;j<=8;j++){float y=j*.65f;var point=Vector3.Lerp((left+right)*.5f,new Vector3(center.x,0,center.y),Mathf.Max(0,(y-4.2f))*.09f)-outward*(.22f+.12f*Mathf.Sin(j+mid.y));point.y=y;path.Add(point);}Tube(roots,path,.2f);}
                    }
                    for(int ring=0;ring<12;ring++)
                    {
                        float t0=ring/12f,t1=(ring+1f)/12;
                        Vector3 V(Vector2 boundary,float t){var pos=Vector2.Lerp(center,boundary,t);float y=H(boundary)+2.2f*(1-t*t);return new Vector3(pos.x,y,pos.y);}
                        var mid=Vector2.Lerp(center,(p+q)*.5f,(t0+t1)*.5f);if(Hole(area,mid))continue;
                        roof.Quad(V(p,t0),V(p,t1),V(q,t1),V(q,t0));state.RoofPanels++;
                    }
                }
                SaveOrganic(walls,area.Name+"_Masonry",presentation.transform,stone);state.Triangles+=walls.t.Count/3;
                var vault=SaveOrganic(roof,area.Name+"_Vault",presentation.transform,stone);var roofProxy=new GameObject(area.Name+"_VaultProxy");roofProxy.transform.SetParent(collision.transform,false);roofProxy.AddComponent<MeshCollider>().sharedMesh=vault.GetComponent<MeshFilter>().sharedMesh;state.Triangles+=roof.t.Count/3;
            }
            // One deterministic Voronoi paving field across the whole union, no square tile grid.
            var random=new System.Random(281128);var seeds=new List<Vector2>();for(float z=-8;z<109;z+=1.3f)for(float x=-26;x<17;x+=1.3f)seeds.Add(new Vector2(x+(float)random.NextDouble()*1.05f,z+(float)random.NextDouble()*1.05f));
            for(int si=0;si<seeds.Count;si++)
            {
                var seed=seeds[si];if(!plans.Any(a=>Inside(seed,a.Points)))continue;var cell=new List<Vector2>{seed+new Vector2(-2,-2),seed+new Vector2(2,-2),seed+new Vector2(2,2),seed+new Vector2(-2,2)};
                foreach(var other in seeds){var d=other-seed;if(d.sqrMagnitude<.0001f||d.sqrMagnitude>16)continue;cell=Half(cell,seed,d,d.sqrMagnitude*.5f-.022f*d.magnitude);if(cell.Count<3)break;}
                if(cell.Count<3)continue;var floor=floors[si%3];bool drawn=false;
                foreach(var area in plans)
                {
                    if(cell.All(p=>Inside(p,area.Points))){Polygon(floor,cell,.002f);drawn=true;break;}
                    if(!cell.Any(p=>Inside(p,area.Points))&&!Inside(seed,area.Points))continue;
                    foreach(var tri in triangles[area.Name]){var clip=new List<Vector2>(cell);for(int e=0;e<3;e++){var a=tri[e];var d=tri[(e+1)%3]-a;clip=Half(clip,a,new Vector2(d.y,-d.x),0);}if(clip.Count>2){Polygon(floor,clip,.002f);drawn=true;}}
                }
                if(drawn)receipt.pavers++;
            }
            for(int i=0;i<3;i++){SaveOrganic(floors[i],"IrregularFlagstones"+i,presentation.transform,stoneVariants[i]);state.Triangles+=floors[i].t.Count/3;}
            SaveOrganic(roots,"RootButtresses",presentation.transform,bark);state.Triangles+=roots.t.Count/3;
            // Keep the three existing detail proxies in the new collision owner.
            foreach(var c in oldColliders.Where(c=>c.name.StartsWith("DressingSolid_CAP_"))){c.transform.SetParent(collision.transform,true);c.enabled=true;state.SupersededColliders=state.SupersededColliders.Where(x=>x!=c).ToArray();}
            var surface=All<NavMeshSurface>(scene).Single();surface.RemoveData();surface.BuildNavMesh();var nav=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(Navigation);EditorUtility.CopySerialized(surface.navMeshData,nav);surface.RemoveData();surface.navMeshData=nav;surface.AddData();EditorUtility.SetDirty(nav);
            receipt.triangles=state.Triangles;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Save failed");Verify(scene);
            File.WriteAllText(OrganicDoc+"/Plan.json",JsonUtility.ToJson(new OrganicPlanRecord{areas=plans.Select(a=>new OrganicAreaRecord{name=a.Name,points=a.Points}).ToArray()},true));
        }
        static void AddContinuousWall(Geo g,Vector2 a,Vector2 b,Vector2 center,float height,float u)
        {
            Vector3 V(Vector2 p,float y){var d=(p-center).normalized;var v=p+d*(.03f*Mathf.Sin(p.x*.43f+p.y*.72f+y*1.3f));return new Vector3(v.x,y,v.y);}
            for(float y=0;y<height;y+=.68f){float top=Mathf.Min(y+.68f,height),width=Vector2.Distance(a,b);int n=g.uv.Count;g.Quad(V(a,y),V(b,y),V(b,top),V(a,top));var uv=new[]{new Vector2(u,y),new Vector2(u+width,y),new Vector2(u+width,top),new Vector2(u,y),new Vector2(u+width,top),new Vector2(u,top)};for(int k=0;k<6;k++)g.uv[n+k]=uv[k];}
        }
        static void RefineOrganicWalls()
        {
            var scene=Open();var state=All<FirstLamentArchitecture>(scene).Single();var areas=OrganicPlan();var source=AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/RuinsLimestone.mat");string materialPath=OrganicArt+"/CurvedStone.mat";if(File.Exists(materialPath))throw new IOException("Refinement exists");var material=new Material(source){name="CurvedStone"};material.SetTextureScale("_BaseMap",new Vector2(.35f,.35f));material.SetTextureScale("_BumpMap",new Vector2(.35f,.35f));material.SetFloat("_BumpScale",.18f);AssetDatabase.CreateAsset(material,materialPath);
            foreach(var area in areas){var mesh=new Geo();Vector2 center=new Vector2(area.Points.Average(p=>p.x),area.Points.Average(p=>p.y));float perimeter=0;
                for(int i=0;i<area.Points.Length;i++){var p=area.Points[i];var q=area.Points[(i+1)%area.Points.Length];int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(p,q)/.6f));for(int j=0;j<steps;j++){var a=Vector2.Lerp(p,q,j/(float)steps);var b=Vector2.Lerp(p,q,(j+1f)/steps);var mid=(a+b)*.5f;var d=(b-a).normalized;var probe=mid+new Vector2(d.y,-d.x)*.18f;if(areas.Any(other=>other!=area&&Inside(probe,other.Points)))continue;float H(Vector2 v)=>5.6f+.28f*Mathf.Sin(v.y*.45f)+.2f*Mathf.Cos(v.x*.7f);AddContinuousWall(mesh,a,b,center,Mathf.Max(H(a),H(b))+.3f,perimeter+Vector2.Distance(p,a));}perimeter+=Vector2.Distance(p,q);}
                var replacement=mesh.Mesh(area.Name+"_Masonry");var asset=AssetDatabase.LoadAssetAtPath<Mesh>(OrganicArt+"/"+area.Name+"_Masonry.asset");EditorUtility.CopySerialized(replacement,asset);Object.DestroyImmediate(replacement);EditorUtility.SetDirty(asset);state.Presentation.transform.Find(area.Name+"_Masonry").GetComponent<Renderer>().sharedMaterial=material;}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Verify(scene);
        }
        static void RestoreOrganicSolids()
        {
            var scene=Open();var state=All<FirstLamentArchitecture>(scene).Single();var proxies=state.SupersededColliders.Where(c=>c.name.StartsWith("DressingSolid_CAP_")).ToArray();if(proxies.Length!=3)throw new IOException("Expected three retained proxies");foreach(var c in proxies){c.transform.SetParent(state.Collision.transform,true);c.enabled=true;}state.SupersededColliders=state.SupersededColliders.Except(proxies).ToArray();
            var surface=All<NavMeshSurface>(scene).Single();surface.RemoveData();surface.BuildNavMesh();var nav=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(Navigation);EditorUtility.CopySerialized(surface.navMeshData,nav);surface.RemoveData();surface.navMeshData=nav;surface.AddData();EditorUtility.SetDirty(nav);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Verify(scene);
        }
        [Serializable]sealed class OrganicAreaRecord{public string name;public Vector2[] points;}
        [Serializable]sealed class OrganicPlanRecord{public OrganicAreaRecord[] areas;}
    }
}
