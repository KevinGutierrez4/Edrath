using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using Edrath.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {public static void BuildLandscapeFinish(string id)=>BuildIntegratedCampaign(id,LandscapeFinishAuthor.Doc);}
    public static partial class LandscapeFinishAuthor
    {
        public const string Doc="Docs/Phase9/LandscapeFinish_20261130_01",Art="Assets/Game/Art/Phase9LandscapeFinish_v001";
        const string Kit="Assets/Game/Art/DungeonExteriorSectors_v001";
        static VeldrathGround ground;static VeldrathRegionalRoadNetwork roads;static VeldrathVegetationLibrary library;
        static Transform root,collision;static Material earth,grassEdge,stone,wood;static int serial,architecture,plants,trees;static readonly List<Plant> foliage=new List<Plant>();
        sealed class Plant{public string Family;public Vector3 Position;public float Scale;}
        [Serializable]sealed class Receipt{public bool success;public int routes,loops,architecture,plants,trees,meshes;public VeldrathLandscapeFinish.WalkLoop[] paths;}
        public static void Batch()
        {
            var args=Environment.GetCommandLineArgs();string Read(string key){int i=Array.IndexOf(args,key);if(i<0||i+1>=args.Length)throw new ArgumentException(key);return args[i+1];}string id=Read("-sector-id");Directory.CreateDirectory(Doc+"/Runs");
            try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Preserve pinned Unity");if(Read("-sector-action")=="apply")Apply(id);else if(Read("-sector-action")=="refine")Refine(id);else if(Read("-sector-action")=="sightlines")Sightlines(id);else if(Read("-sector-action")=="river-placement")RiverPlacement(id);else if(Read("-sector-action")=="build")StudioMapIntegrationAuthor.BuildLandscapeFinish(id);else throw new ArgumentException("Scoped action");EditorApplication.Exit(0);}
            catch(Exception e){File.WriteAllText(Doc+"/Runs/"+id+"-error.json",JsonUtility.ToJson(new Error{message=e.ToString()},true));Debug.LogException(e);EditorApplication.Exit(2);}
        }
        [Serializable]sealed class Error{public string message;}
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static Vector3 At(Vector3 p)=>ground.At(XZ(p));
        static float Distance(Vector3 p,Vector3 a,Vector3 b){var d=XZ(b-a);return Vector2.Distance(XZ(p),XZ(a)+d*Mathf.Clamp01(Vector2.Dot(XZ(p-a),d)/Mathf.Max(.001f,d.sqrMagnitude)));}
        static float RoadDistance(Vector3 p)=>roads.Routes.Min(r=>Enumerable.Range(1,r.Points.Length-1).Min(i=>Distance(p,r.Points[i-1],r.Points[i])));
        static bool Wet(Vector3 p)
        {var river=ground.RegionalSurface?.RiverTerrain;if(river==null)return false;return river.Arms.Any(a=>Enumerable.Range(1,a.Points.Length-1).Any(i=>Distance(p,a.Points[i-1],a.Points[i])<river.WaterHalfWidth+2));}
        static bool Protected(Vector3 p,float radius=12)
        {if(roads.Routes.Skip(4).Any(r=>Vector2.Distance(XZ(p),XZ(r.Points.Last()))<60))return true;for(int i=0;i<4;i++){var v=VeldrathRegionalLocations.ExteriorXZ(i);if(Vector2.Distance(XZ(p),v+new Vector2(-6,-5))<radius||Vector2.Distance(XZ(p),v+new Vector2(8,-10))<radius)return true;}return false;}
        static bool Clear(Vector3[] points)
        {
            Physics.SyncTransforms();for(int i=1;i<points.Length;i++)
            {
                var delta=points[i]-points[i-1];if(Wet(points[i]))return false;
                foreach(var h in Physics.CapsuleCastAll(points[i-1]+Vector3.up*.65f,points[i-1]+Vector3.up*1.5f,.36f,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(h.normal.y<.55f)return false;
            }return true;
        }
        // Offline authoring search against actual collision; runtime navigation remains unchanged.
        static Vector3[] Route(Vector3 start,Vector3 goal)
        {
            const float step=1.5f;var target=new Vector2Int(Mathf.RoundToInt((goal.x-start.x)/step),Mathf.RoundToInt((goal.z-start.z)/step));var zero=Vector2Int.zero;var open=new List<Vector2Int>{zero};var cost=new Dictionary<Vector2Int,float>{{zero,0}};var previous=new Dictionary<Vector2Int,Vector2Int>();var closed=new HashSet<Vector2Int>();var positions=new Dictionary<Vector2Int,Vector3>();
            Vector3 Position(Vector2Int key){if(!positions.TryGetValue(key,out var p)){p=At(start+new Vector3(key.x*step,0,key.y*step));positions[key]=p;}return p;}
            bool Solid(Vector3 p)=>Wet(p)||Physics.OverlapCapsule(p+Vector3.up*.65f,p+Vector3.up*1.5f,.36f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>(c is BoxCollider||c is CapsuleCollider||c is CharacterController)&&c.bounds.max.y>p.y+.22f);
            if(Solid(goal))return null;
            while(open.Count>0&&closed.Count<3000)
            {
                var current=open.OrderBy(k=>cost[k]+Vector2Int.Distance(k,target)).First();open.Remove(current);if(current==target)
                {var keys=new List<Vector2Int>{current};while(previous.TryGetValue(current,out var prev)){current=prev;keys.Add(current);}keys.Reverse();var result=keys.Select(Position).ToList();result[0]=start;if(Clear(new[]{result.Last(),goal}))result.Add(goal);else return null;return result.ToArray();}
                closed.Add(current);
                for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++)
                {if(dx==0&&dz==0)continue;var next=current+new Vector2Int(dx,dz);if(Mathf.Abs(next.x)>30||Mathf.Abs(next.y)>30||closed.Contains(next))continue;var a=Position(current);var b=Position(next);if(Solid(b)||Mathf.Abs(b.y-a.y)>Vector2.Distance(XZ(a),XZ(b))*.46f||!Clear(new[]{a,b}))continue;float value=cost[current]+Vector2Int.Distance(current,next);if(cost.TryGetValue(next,out float old)&&old<=value)continue;cost[next]=value;previous[next]=current;if(!open.Contains(next))open.Add(next);}
            }return null;
        }
        static Material Mat(string name,Color color)
        {var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.08f);AssetDatabase.CreateAsset(m,Art+"/"+name+".mat");return m;}
        static GameObject MeshObject(string name,Vector3[] vertices,int[] indices,Vector2[] uv,Material mat,bool solid=false)
        {
            var mesh=new Mesh{name=name};if(vertices.Length>65000)mesh.indexFormat=IndexFormat.UInt32;mesh.vertices=vertices;mesh.triangles=indices;mesh.uv=uv;mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/"+(serial++)+"_"+name+".asset");
            var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=solid?ShadowCastingMode.On:ShadowCastingMode.Off;
            if(solid){var physics=new GameObject(name+"_Surface");physics.transform.SetParent(collision,false);physics.AddComponent<MeshCollider>().sharedMesh=mesh;}return go;
        }
        static void Strip(string name,Vector3[] points,float halfWidth,Material mat,bool variable=true)
        {
            var vs=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();float walked=0;
            for(int i=0;i<points.Length;i++)
            {
                if(i>0)walked+=Vector3.Distance(points[i-1],points[i]);var d=points[Mathf.Min(points.Length-1,i+1)]-points[Mathf.Max(0,i-1)];d.y=0;var side=Vector3.Cross(Vector3.up,d.normalized);float width=halfWidth*(variable?1+.11f*Mathf.Sin(i*.67f)+.06f*Mathf.Sin(i*1.9f):1);
                for(int n=0;n<2;n++){var p=At(points[i]+side*(n==0?-width:width))+Vector3.up*.055f;vs.Add(p);uv.Add(new Vector2(n,walked/5));}
                if(i>0){int a=(i-1)*2,b=i*2;ix.AddRange(new[]{a,b,a+1,a+1,b,b+1});}
            }MeshObject(name,vs.ToArray(),ix.ToArray(),uv.ToArray(),mat);
        }
        static Vector3[] Sample(Vector3[] points,float step=1)
        {var list=new List<Vector3>();for(int i=1;i<points.Length;i++){int count=Mathf.CeilToInt(Vector3.Distance(points[i-1],points[i])/step);for(int n=0;n<count;n++)list.Add(At(Vector3.Lerp(points[i-1],points[i],n/(float)count)));}list.Add(At(points.Last()));return list.ToArray();}
        static void Bank(string name,Vector3 center,float radius,float height)
        {
            center=At(center);if(RoadDistance(center)<radius+6||Wet(center)||Protected(center,radius+3))return;
            var vs=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();const int rings=9,sides=40;
            for(int r=0;r<=rings;r++)for(int k=0;k<=sides;k++)
            {float f=r/(float)rings,a=k/(float)sides*Mathf.PI*2;float edge=radius*(1+.09f*Mathf.Sin(a*3)+.05f*Mathf.Cos(a*5));var p=center+new Vector3(Mathf.Cos(a)*edge*f,0,Mathf.Sin(a)*edge*f*.72f);p=At(p);p.y+=height*Mathf.Pow(Mathf.Max(0,1-f*f),2)*(1+.12f*Mathf.Sin(a*3)*f);vs.Add(p);uv.Add(XZ(p)*.17f);if(r>0&&k<sides){int b=r*(sides+1)+k,t=b-sides-1;ix.AddRange(new[]{t,t+1,b,t+1,b+1,b});}}
            MeshObject(name,vs.ToArray(),ix.ToArray(),uv.ToArray(),earth,true);
            var proxy=new GameObject(name+"_Navigation");proxy.transform.SetParent(collision);proxy.transform.position=center+Vector3.up*height*.4f;var obstacle=proxy.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.size=new Vector3(radius*1.5f,height,radius);obstacle.carving=true;
        }
        static GameObject Prop(int dungeon,int part,Vector3 p,float width,float yaw)
        {
            p=At(p);if(Wet(p)||Protected(p,5))return null;var source=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+"/D"+(dungeon+1)+"/Part"+part+".prefab");var go=(GameObject)PrefabUtility.InstantiatePrefab(source);go.name="ConnectedKit_D"+(dungeon+1)+"_"+(architecture++);go.transform.SetParent(root,false);
            var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);go.transform.localScale=Vector3.one*(width/b.size.x);go.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));rs=go.GetComponentsInChildren<Renderer>();b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
            float support=new[]{new Vector2(b.min.x,b.min.z),new Vector2(b.min.x,b.max.z),new Vector2(b.max.x,b.min.z),new Vector2(b.max.x,b.max.z)}.Min(v=>ground.At(v).y);go.transform.position+=Vector3.up*Mathf.Min(0,support-.10f-b.min.y);
            var proxy=new GameObject(go.name+"_Proxy");proxy.transform.SetParent(collision,false);proxy.transform.position=p;var body=proxy.AddComponent<BoxCollider>();body.size=new Vector3(Mathf.Min(3,width*.55f),Mathf.Min(3,b.size.y),Mathf.Min(3,b.size.z*.55f));body.center=Vector3.up*body.size.y*.5f;var obstacle=proxy.AddComponent<NavMeshObstacle>();obstacle.center=body.center;obstacle.size=body.size;obstacle.carving=true;return go;
        }
        static void Sign(Vector3 at,string title)
        {
            if(Wet(at))return;at=At(at);var sign=new GameObject("Wayfinding_"+title.Replace('\n','_'));sign.transform.SetParent(root,false);sign.transform.position=at;
            void Cube(Vector3 p,Vector3 size){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.transform.SetParent(sign.transform,false);g.transform.localPosition=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=wood;Object.DestroyImmediate(g.GetComponent<Collider>());}
            Cube(new Vector3(0,1.2f,0),new Vector3(.16f,2.4f,.18f));Cube(new Vector3(0,2.05f,0),new Vector3(3.4f,.85f,.18f));
            var label=new GameObject("ReadableRouteLabel");label.transform.SetParent(sign.transform,false);label.transform.localPosition=new Vector3(0,2.05f,-.13f);var text=label.AddComponent<TextMesh>();text.text=title;text.fontSize=48;text.characterSize=.105f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=new Color32(223,219,186,255);label.AddComponent<CanonicalWorldLabel>();
        }
        static void AddPlant(string family,Vector3 p,float scale=1,bool tree=false)
        {
            if(Wet(p)||VeldrathRegionalTerrainGrid.InLegacy(XZ(p))||Protected(p,tree?14:3)||RoadDistance(p)<(tree?8.8f:3.6f))return;
            p=At(p);foreach(var hit in Physics.RaycastAll(p+Vector3.up*12,Vector3.down,15,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(hit.collider is MeshCollider&&hit.collider.transform.IsChildOf(collision)&&hit.normal.y>.55f)p.y=Mathf.Max(p.y,hit.point.y);
            foliage.Add(new Plant{Family=family,Position=p,Scale=scale});if(!tree){plants++;return;}trees++;
            var proxy=new GameObject("BillboardTrunk_"+trees);proxy.transform.SetParent(collision,false);proxy.transform.position=p;var c=proxy.AddComponent<CapsuleCollider>();c.radius=.42f;c.height=2.8f;c.center=Vector3.up*1.4f;var o=proxy.AddComponent<NavMeshObstacle>();o.shape=NavMeshObstacleShape.Capsule;o.center=c.center;o.radius=c.radius;o.height=c.height;o.carving=true;
        }
        static void BakeFoliage()
        {
            var go=new GameObject("GreenUnderstoryAnd2DTrees");go.transform.SetParent(root,false);var draw=go.AddComponent<VeldrathGrassBatch>();draw.RenderDistance=105;var batches=new List<VeldrathGrassBatch.Batch>();
            foreach(var family in foliage.GroupBy(p=>p.Family))
            {
                var e=library.Find(family.Key);if(e?.Sprite==null)throw new IOException("Existing vegetation missing "+family.Key);var s=e.Sprite;float pp=s.pixelsPerUnit,l=-s.pivot.x/pp,b=-s.pivot.y/pp,w=s.rect.width/pp,h=s.rect.height/pp;
                var mesh=new Mesh{name=family.Key+"_BillboardQuad"};mesh.vertices=new[]{new Vector3(l,b,0),new Vector3(l+w,b,0),new Vector3(l,b+h,0),new Vector3(l+w,b+h,0)};mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};mesh.triangles=new[]{0,2,1,2,3,1};mesh.normals=Enumerable.Repeat(Vector3.back,4).ToArray();mesh.colors=Enumerable.Repeat(Color.white,4).ToArray();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/"+family.Key+"_Quad.asset");
                var mat=new Material(e.Prefab.GetComponentInChildren<SpriteRenderer>().sharedMaterial){name=family.Key+"_Landscape",enableInstancing=true};mat.SetTexture("_MainTex",s.texture);mat.SetFloat("_GpuBillboard",e.Ground?0:1);AssetDatabase.CreateAsset(mat,Art+"/"+family.Key+".mat");
                foreach(var cell in family.GroupBy(p=>new Vector2Int(Mathf.FloorToInt(p.Position.x/24),Mathf.FloorToInt(p.Position.z/24))))
                {var list=cell.ToArray();var bounds=new Bounds(list[0].Position,Vector3.zero);foreach(var p in list){bounds.Encapsulate(p.Position+new Vector3(w*p.Scale,h*p.Scale,w*p.Scale));bounds.Encapsulate(p.Position-new Vector3(w*p.Scale,.3f,w*p.Scale));}batches.Add(new VeldrathGrassBatch.Batch{Mesh=mesh,Material=mat,Bounds=bounds,Matrices=list.Select(p=>Matrix4x4.TRS(p.Position,e.Ground?Quaternion.Euler(90,0,0):Quaternion.identity,Vector3.one*p.Scale)).ToArray()});}
            }draw.Batches=batches.ToArray();
        }
        static void Apply(string id)
        {
            if(Directory.Exists(Art))throw new IOException("Preserve authored landscape version");var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);if(Object.FindAnyObjectByType<VeldrathLandscapeFinish>()!=null)throw new IOException("Already integrated");
            ground=Object.FindAnyObjectByType<VeldrathGround>();roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");Directory.CreateDirectory(Art);AssetDatabase.Refresh();root=new GameObject("VeldrathLandscapeFinish_v001").transform;collision=new GameObject("Collision").transform;collision.SetParent(root,false);var owner=root.gameObject.AddComponent<VeldrathLandscapeFinish>();
            earth=Mat("RootedGreenEarth",new Color(.19f,.25f,.15f));stone=Mat("WeatheredStone",new Color(.27f,.30f,.24f));wood=Mat("AgedSignWood",new Color(.16f,.12f,.075f));grassEdge=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9FirstLamentExterior_v001/EntranceEarthApproach.mat")){name="IrregularGreenRoadShoulder"};grassEdge.SetColor("_BaseColor",new Color(.36f,.55f,.32f));AssetDatabase.CreateAsset(grassEdge,Art+"/RoadShoulder.mat");
            var loops=new List<VeldrathLandscapeFinish.WalkLoop>();var vistas=new List<Vector3>();var sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();var random=new System.Random(301126);
            for(int index=0;index<4;index++)
            {
                var sector=sectors[index];var portal=sector.transform.position;var outward=(sector.WalkPoints.Last()-portal);outward.y=0;outward.Normalize();var right=Vector3.Cross(Vector3.up,outward);float yaw=Mathf.Atan2(outward.x,outward.z)*Mathf.Rad2Deg;
                // A connected precinct/backdrop leaves the existing canonical interaction circle open.
                for(int side=-1;side<=1;side+=2)
                {
                    var center=portal-outward*(index==3?18:15)+right*side*(index==3?18:15);Bank("D"+(index+1)+"_RootedBank_"+side,center,index==3?11:8,index==3?5:3);
                    int part=index==0?1:index==1?5:index==2?3:3;for(int j=0;j<2;j++)Prop(index,part,portal-outward*(7+j*4)+right*side*(9+j*4),index==3?7:5,yaw+(side>0?-15:15));
                    Prop(index,index==3?0:index==2?1:4,portal-outward*3+right*side*8,index==3?2.3f:3.4f,yaw);
                }
                for(int branch=0;branch<2;branch++)
                {
                    var start=sector.WalkPoints[(int)(sector.WalkPoints.Length*(branch==0?.25f:.55f))];var end=sector.WalkPoints[Mathf.Min(sector.WalkPoints.Length-5,(int)(sector.WalkPoints.Length*(branch==0?.43f:.70f)))];var dir=(end-start).normalized;var side=Vector3.Cross(Vector3.up,dir).normalized*(branch==0?1:-1);Vector3[] path=null;Vector3 goal=default;
                    foreach(float offset in new[]{14f,18f,22f,10f,-14f,-18f})
                    {goal=At((start+end)*.5f+side*offset);var outwardPath=Route(start,goal);var returnPath=outwardPath==null?null:Route(goal,end);if(returnPath!=null){path=outwardPath.Concat(returnPath.Skip(1)).ToArray();break;}}
                    if(path==null)throw new IOException("No physically clear lateral loop D"+(index+1)+":"+branch);
                    loops.Add(new VeldrathLandscapeFinish.WalkLoop{Dungeon=index,Name="D"+(index+1)+"_"+(branch==0?"Vista":"EnvironmentalDetail"),Points=path});if(branch==0)vistas.Add(goal);
                    Strip("D"+(index+1)+"_LateralTrail_"+branch,path,.95f,grassEdge);
                    var feature=goal+side*4;Prop(index,index==0?1:index==1?4:index==2?1:5,feature,index==3?6:4,yaw+35);
                    if(index==0)Strip("SapStainedStone_"+branch,Sample(new[]{goal+side*2,goal+side*4}),.9f,stone);
                    Sign(start+side*4,index==2?"Vivero antiguo":branch==0?"Claro del bosque":"Ruinas del sendero");
                }
                // Dense but irregular green patches, retaining the original pixel sprites.
                var families=index==2?new[]{"Broadleaf","Mushrooms","Vines","WitheredFern","DarkShrub"}:new[]{"Broadleaf","DarkShrub","WitheredFern","SmallFlowers","Vines"};
                for(int n=0;n<420;n++)
                {var p=portal+outward*((float)random.NextDouble()*sector.ApproachLength)+right*((float)random.NextDouble()-.5f)*sector.Width;bool nearPath=loops.Where(l=>l.Dungeon==index).Any(l=>Enumerable.Range(1,l.Points.Length-1).Any(k=>Distance(p,l.Points[k-1],l.Points[k])<2.4f));if(!nearPath)AddPlant(families[n%families.Length],p,.8f+(float)random.NextDouble()*.65f);}
                for(int n=0;n<12;n++)
                {var p=portal-outward*(8+n%3*5)+right*(n%2==0?-1:1)*(14+n/3*3);if(loops.All(l=>l.Dungeon!=index||l.Points.All(v=>Vector2.Distance(XZ(v),XZ(p))>4)))AddPlant(index==1?"TwistedTree":"DryTreeB",p,.8f+(n%3)*.15f,true);}
            }
            // Finish all six established regional routes without altering destinations, encounters or paving.
            for(int r=0;r<roads.Routes.Length;r++)
            {
                var route=roads.Routes[r];var sampled=Sample(route.Points,2);var shoulderA=new List<Vector3>();var shoulderB=new List<Vector3>();
                for(int i=0;i<sampled.Length;i++)
                {
                    var p=sampled[i];var d=sampled[Mathf.Min(sampled.Length-1,i+1)]-sampled[Mathf.Max(0,i-1)];d.y=0;var side=Vector3.Cross(Vector3.up,d.normalized);float edge=route.Width*.5f+.15f+Mathf.Sin(i*.7f)*.25f;
                    if(!Wet(p)&&!Protected(p,10)){shoulderA.Add(At(p+side*edge));shoulderB.Add(At(p-side*edge));}else{if(shoulderA.Count>1){Strip("Route"+r+"_GreenEdgeA",shoulderA.ToArray(),.55f,grassEdge);Strip("Route"+r+"_GreenEdgeB",shoulderB.ToArray(),.55f,grassEdge);}shoulderA.Clear();shoulderB.Clear();}
                    if(i%9==0)for(int n=0;n<8;n++)for(int sign=-1;sign<=1;sign+=2)AddPlant(n%3==0?"Broadleaf":n%3==1?"DarkGrass":"SmallFlowers",p+side*sign*(4.6f+(float)random.NextDouble()*4)+d.normalized*((float)random.NextDouble()-.5f)*7,.85f+(float)random.NextDouble()*.4f);
                }
                if(shoulderA.Count>1){Strip("Route"+r+"_GreenEdgeA",shoulderA.ToArray(),.55f,grassEdge);Strip("Route"+r+"_GreenEdgeB",shoulderB.ToArray(),.55f,grassEdge);}
                var site=AtlasCatalogue.Load().Site(route.Destination);foreach(float fraction in new[]{.12f,.70f}){int k=Mathf.Clamp((int)(sampled.Length*fraction),1,sampled.Length-2);var side=Vector3.Cross(Vector3.up,(sampled[k+1]-sampled[k-1]).normalized);Sign(sampled[k]+side*5,site.name.Replace(" de ","\nde "));}
            }
            BakeFoliage();owner.Loops=loops.ToArray();owner.Vistas=vistas.ToArray();owner.RegionalRoutes=roads.Routes.Length;owner.GroundcoverInstances=plants;owner.BillboardTreeInstances=trees;owner.NewArchitectureInstances=architecture;
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new Receipt{success=true,routes=roads.Routes.Length,loops=loops.Count,architecture=architecture,plants=plants,trees=trees,meshes=serial,paths=owner.Loops},true));
        }
    }
}
