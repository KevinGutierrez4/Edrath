using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {public static void BuildEnvironmentPolish(string id)=>BuildIntegratedCampaign(id,EnvironmentPolishAuthor.Doc,BuildOptions.CompressWithLz4HC);}
    public static partial class EnvironmentPolishAuthor
    {
        public const string Doc="Docs/Phase9/EnvironmentPolish_20261130_01",Art="Assets/Game/Art/Phase9EnvironmentPolish_v001";
        static VeldrathGround ground;static VeldrathRiverNetwork river;static VeldrathRegionalRoadNetwork roads;static VeldrathLandscapeFinish landscape;static NaturalEnvironmentFinish natural;static DungeonExteriorSector[] sectors;static EnvironmentPolish state;static Vector3[][] paths;static Transform root;static int serial;
        [Serializable]sealed class Receipt{public bool success;public int clearedPlants,recomposedTrees,relief,details;public string message;}
        public static void Batch()
        {
            var args=Environment.GetCommandLineArgs();string Read(string k){int i=Array.IndexOf(args,k);if(i<0||i+1>=args.Length)throw new ArgumentException(k);return args[i+1];}string id=Read("-sector-id");Directory.CreateDirectory(Doc+"/Runs");
            try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Pinned Unity required");if(Read("-sector-action")=="apply")Apply(id);else if(Read("-sector-action")=="refine")Refine(id);else if(Read("-sector-action")=="bind-regional")BindRegional(id);else if(Read("-sector-action")=="clear-prefabs")ClearPrefabs(id);else if(Read("-sector-action")=="build")StudioMapIntegrationAuthor.BuildEnvironmentPolish(id);else throw new ArgumentException("Scoped action");EditorApplication.Exit(0);}
            catch(Exception e){File.WriteAllText(Doc+"/Runs/"+id+"-error.json",JsonUtility.ToJson(new Receipt{message=e.ToString()},true));Debug.LogException(e);EditorApplication.Exit(2);}
        }
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static float Hash(int i,int seed){unchecked{uint h=(uint)(i*374761393+seed*668265263);h=(h^(h>>13))*1274126177;return(h^(h>>16))/(float)uint.MaxValue;}}
        static float Gap(Vector3 p,Vector3 a,Vector3 b){var d=XZ(b-a);return Vector2.Distance(XZ(p),XZ(a)+d*Mathf.Clamp01(Vector2.Dot(XZ(p-a),d)/Mathf.Max(.001f,d.sqrMagnitude)));}
        static float PathGap(Vector3 p)=>paths.Min(line=>Enumerable.Range(1,line.Length-1).Min(i=>Gap(p,line[i-1],line[i])));
        static float RoadGap(Vector3 p)=>roads.Routes.Min(line=>Enumerable.Range(1,line.Points.Length-1).Min(i=>Gap(p,line.Points[i-1],line.Points[i])-line.Width*.5f));
        static bool OnLand(Vector3 p)=>!VeldrathRegionalTerrainGrid.InLegacy(XZ(p))&&ground.RegionalSurface.TrySample(XZ(p),out _);
        static bool Wet(Vector3 p,float r=0)=>river.Nearest(XZ(p),out _,out float gap)&&gap<9+r;
        static bool NearView(Vector3 p,float pad)
        {
            for(int i=0;i<state.ClearViewPoints.Length;i++){var v=state.ClearViewPoints[i];var target=i<4?sectors[i].transform.position:natural.RiverViewTarget;var d=Vector3.ProjectOnPlane(target-v,Vector3.up).normalized;if(Gap(p,v-d*12,v+d*2)<pad)return true;}return false;
        }
        static bool TreeSafe(Vector3 p)=>OnLand(p)&&!Wet(p,1)&&PathGap(p)>7&&RoadGap(p)>7&&!NearView(p,5)&&sectors.All(s=>Vector2.Distance(XZ(p),XZ(s.transform.position))>16)&&!Physics.OverlapSphere(p+Vector3.up,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>c is BoxCollider);
        static Vector3 Recompose(Vector3 at,int seed)
        {
            for(int n=0;n<28;n++){float a=Hash(seed+n*17,5)*Mathf.PI*2,r=2+Hash(seed+n*13,9)*7;var p=at+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);if(TreeSafe(p)){p=ground.At(XZ(p));return p;}}return at;
        }
        static void Bounds(VeldrathGrassBatch.Batch b)
        {if(b.Matrices.Length==0)return;var bounds=new Bounds((Vector3)b.Matrices[0].GetColumn(3),Vector3.zero);foreach(var m in b.Matrices){var p=(Vector3)m.GetColumn(3);float h=Mathf.Max(1,b.Mesh.bounds.size.y*m.lossyScale.y);bounds.Encapsulate(p+new Vector3(h,h,h));bounds.Encapsulate(p-new Vector3(h,.5f,h));}b.Bounds=bounds;}
        static void VisibilityAndTrees()
        {
            // Clear existing diagnostic vistas and actual walking corridors without touching camera code.
            foreach(var draw in landscape.GetComponentsInChildren<VeldrathGrassBatch>().Concat(natural.GetComponentsInChildren<VeldrathGrassBatch>()))
            {
                foreach(var b in draw.Batches)
                {
                    bool tree=b.Material.name.Contains("Tree"),plant=b.Mesh.vertexCount==4;
                    if(tree)
                    {
                        for(int i=0;i<b.Matrices.Length;i++){var m=b.Matrices[i];var at=(Vector3)m.GetColumn(3);var next=Recompose(at,serial++);var proxy=landscape.GetComponentsInChildren<CapsuleCollider>().FirstOrDefault(c=>Vector2.Distance(XZ(c.transform.position),XZ(at))<.15f);if(proxy!=null)proxy.transform.position=next;else next=at;float scale=.82f+Hash(serial,41)*.30f;b.Matrices[i]=Matrix4x4.TRS(next,m.rotation,m.lossyScale*scale);state.RecomposedTrees++;}
                    }
                    else if(plant){int before=b.Matrices.Length;b.Matrices=b.Matrices.Where(m=>{var p=(Vector3)m.GetColumn(3);return PathGap(p)>=3.2f&&!NearView(p,3.8f);}).ToArray();state.ClearedPlants+=before-b.Matrices.Length;}
                    Bounds(b);
                }
                draw.Batches=draw.Batches.Where(b=>b.Matrices.Length>0).ToArray();EditorUtility.SetDirty(draw);
            }
            landscape.GroundcoverInstances=landscape.GetComponentsInChildren<VeldrathGrassBatch>().Where(d=>d.name!="BillboardCanopy").Sum(d=>d.TotalInstances);natural.BankPlantInstances=natural.GetComponentsInChildren<VeldrathGrassBatch>().Single(d=>d.name=="Batched2DBankVegetation").TotalInstances;
            foreach(var sector in sectors)foreach(var t in sector.transform.Find("Visuals").Cast<Transform>().Where(t=>t.name.StartsWith("BillboardTree_")))
            {
                var at=t.position;var next=Recompose(at,serial++);var proxy=sector.transform.Find("Collision/BillboardTrunk_"+t.name.Substring("BillboardTree_".Length));if(proxy!=null){proxy.position=next;t.position=next;}t.localScale*=.82f+Hash(serial,72)*.33f;state.RecomposedTrees++;
            }
        }
        static Material Material(string name,Color tint)
        {var m=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9NaturalFinish_v002/MossedSmallStone.mat")){name=name,enableInstancing=true};m.SetColor("_BaseColor",tint);AssetDatabase.CreateAsset(m,Art+"/"+name+".mat");return m;}
        static void Relief()
        {
            var centers=new List<Vector3>();var radii=new List<float>();var mat=Material("RootedEarthRelief",new Color(.29f,.34f,.22f));
            foreach(var sector in sectors)
            {
                int made=0;for(int attempt=0;attempt<90&&made<3;attempt++)
                {
                    float a=Hash(attempt,sector.DungeonIndex+11)*Mathf.PI*2,r=28+Hash(attempt,sector.DungeonIndex+21)*38,radius=4.8f+Hash(attempt,7)*2.8f;var c=sector.transform.position+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                    var ring=Enumerable.Range(0,24).Select(k=>c+new Vector3(Mathf.Cos(k*Mathf.PI/12)*radius,0,Mathf.Sin(k*Mathf.PI/12)*radius)).Append(c).ToArray();
                    if(ring.Any(p=>!OnLand(p)||Wet(p,1)||PathGap(p)<5||RoadGap(p)<6||NearView(p,4)||sectors.Any(s=>Vector2.Distance(XZ(p),XZ(s.transform.position))<19))||centers.Any(p=>Vector2.Distance(XZ(p),XZ(c))<radius+9))continue;
                    if(Physics.OverlapSphere(ground.At(XZ(c))+Vector3.up*2,radius).Any(col=>col is BoxCollider||col is CapsuleCollider))continue;
                    float height=.65f+Hash(attempt,8)*.75f;var vs=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();const int rings=6,sides=24;
                    for(int n=0;n<=rings;n++)for(int k=0;k<=sides;k++){float f=n/(float)rings,angle=k*Mathf.PI*2/sides;var p=ground.At(XZ(c+new Vector3(Mathf.Cos(angle)*radius*f,0,Mathf.Sin(angle)*radius*f*.8f)));p.y+=height*Mathf.Pow(1-f*f,2);vs.Add(p);uv.Add(XZ(p)*.17f);if(n>0&&k<sides){int b=n*(sides+1)+k,t=b-sides-1;ix.AddRange(new[]{t,t+1,b,t+1,b+1,b});}}
                    var mesh=new Mesh{name="D"+(sector.DungeonIndex+1)+"_LowRelief_"+made};mesh.SetVertices(vs);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/"+mesh.name+".asset");var go=new GameObject(mesh.name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var rr=go.AddComponent<MeshRenderer>();rr.sharedMaterial=mat;rr.shadowCastingMode=ShadowCastingMode.Off;go.AddComponent<MeshCollider>().sharedMesh=mesh;
                    var obstacle=go.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=ground.At(XZ(c))+Vector3.up*height*.5f;obstacle.size=new Vector3(radius*1.6f,height,radius*1.3f);obstacle.carving=true;centers.Add(c);radii.Add(radius);made++;
                }
            }
            state.ReliefCount=centers.Count;state.ReliefCenters=centers.ToArray();state.ReliefRadii=radii.ToArray();if(centers.Count<8)throw new IOException("At least eight genuinely clear relief patches required; found "+centers.Count);
        }
        static VeldrathGrassBatch.Batch[] Pack(Mesh mesh,Material mat,IEnumerable<Matrix4x4> matrices)=>matrices.GroupBy(m=>new Vector2Int(Mathf.FloorToInt(m.m03/16),Mathf.FloorToInt(m.m23/16))).Select(g=>{var b=new VeldrathGrassBatch.Batch{Mesh=mesh,Material=mat,Matrices=g.ToArray()};Bounds(b);return b;}).ToArray();
        static void Signatures()
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Art/Phase9NaturalFinish_v002/SharedChippedStone.asset");Color[] colors={new Color(.39f,.28f,.12f),new Color(.26f,.34f,.24f),new Color(.19f,.21f,.15f),new Color(.37f,.39f,.29f)};string[] names={"OldSapRootFragments","WhisperingGroveCairns","BrokenNurseryBeds","SanctuaryProcessionalRemains"};
            foreach(var sector in sectors)
            {
                int index=sector.DungeonIndex;var batches=new List<VeldrathGrassBatch.Batch>();var stones=new List<Matrix4x4>();var plants=new List<Matrix4x4>();int sites=0;
                foreach(var loop in landscape.Loops.Where(l=>l.Dungeon==index))
                {
                    var anchor=loop.Points[loop.Points.Length/2];var away=Vector3.ProjectOnPlane(anchor-sector.transform.position,Vector3.up).normalized;var right=Vector3.Cross(Vector3.up,away);
                    for(int n=0;n<3;n++){var p=anchor+right*(n-1)*3.2f+away*(5+n*.8f);if(!OnLand(p)||Wet(p)||PathGap(p)<3.4f||RoadGap(p)<4)continue;p=ground.At(XZ(p));
                        for(int k=0;k<5;k++){var offset=index==2?new Vector3((k%2==0?-1:1)*1.2f,0,(k/2)*.6f):new Vector3(Mathf.Cos(k*1.23f)*1.2f,0,Mathf.Sin(k*1.23f)*1.2f);var q=ground.At(XZ(p+offset));var scale=index==0?new Vector3(1.3f,.13f,.55f):index==1?new Vector3(.55f,.6f+k*.16f,.4f):index==2?new Vector3(.35f,.22f,1.2f):new Vector3(.5f,.8f+k*.1f,.4f);stones.Add(Matrix4x4.TRS(q,Quaternion.Euler(0,k*37+index*29,0),scale));}
                        plants.Add(Matrix4x4.TRS(p,Quaternion.identity,Vector3.one*(index==3?.8f:1)));sites++;
                    }
                }
                var mat=Material(names[index],colors[index]);batches.AddRange(Pack(mesh,mat,stones));var lib=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");string family=new[]{"ExposedRoots","Vines","CorruptedPlant","FlowerGroup"}[index];var e=lib.Find(family);var sprite=e.Sprite;float l=-sprite.pivot.x/sprite.pixelsPerUnit,b=-sprite.pivot.y/sprite.pixelsPerUnit,w=sprite.rect.width/sprite.pixelsPerUnit,h=sprite.rect.height/sprite.pixelsPerUnit;
                var quad=new Mesh{name="D"+(index+1)+"_Signature2D"};quad.vertices=new[]{new Vector3(l,b,0),new Vector3(l+w,b,0),new Vector3(l,b+h,0),new Vector3(l+w,b+h,0)};quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};quad.triangles=new[]{0,2,1,2,3,1};quad.normals=Enumerable.Repeat(Vector3.back,4).ToArray();quad.colors=Enumerable.Repeat(Color.white,4).ToArray();quad.RecalculateBounds();AssetDatabase.CreateAsset(quad,Art+"/"+quad.name+".asset");var vegetation=new Material(e.Prefab.GetComponentInChildren<SpriteRenderer>().sharedMaterial){name=family+"_Signature",enableInstancing=true};vegetation.SetTexture("_MainTex",sprite.texture);vegetation.SetFloat("_GpuBillboard",e.Ground?0:1);AssetDatabase.CreateAsset(vegetation,Art+"/D"+(index+1)+"_Signature.mat");batches.AddRange(Pack(quad,vegetation,plants.Select(m=>Matrix4x4.TRS((Vector3)m.GetColumn(3),e.Ground?Quaternion.Euler(90,0,0):Quaternion.identity,m.lossyScale))));
                var go=new GameObject("D"+(index+1)+"_"+names[index]);go.transform.SetParent(root,false);var draw=go.AddComponent<VeldrathGrassBatch>();draw.RenderDistance=48;draw.Batches=batches.ToArray();state.SignatureDetails+=sites;
            }
            if(state.SignatureDetails<12)throw new IOException("At least three signature clusters per sector required");
        }
        static void TuneDistance()
        {
            // Measurement found millions of triangles at the river. Discard only tiny decorative
            // kit props, preserving the large entry silhouettes and every original mesh asset.
            foreach(var sector in sectors)foreach(var lod in sector.GetComponentsInChildren<LODGroup>())
            {if(lod.name.EndsWith("_2_0"))continue;var levels=lod.GetLODs();if(levels.Length==1&&levels[0].screenRelativeTransitionHeight<.04f){levels[0].screenRelativeTransitionHeight=.04f;lod.SetLODs(levels);}}
            var draws=landscape.GetComponentsInChildren<VeldrathGrassBatch>().Concat(natural.GetComponentsInChildren<VeldrathGrassBatch>()).Where(d=>d.RenderDistance>42).ToArray();state.TunedBatches=draws;state.BeforeCullDistances=draws.Select(d=>d.RenderDistance).ToArray();foreach(var draw in draws)draw.RenderDistance=Mathf.Min(draw.RenderDistance,draw.name=="BillboardCanopy"?96:draw.name=="BatchedSmallRubble"?60:44);
        }
        static void Apply(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);if(Object.FindAnyObjectByType<EnvironmentPolish>()!=null||Directory.Exists(Art))throw new IOException("Preserve previous revision");ground=Object.FindAnyObjectByType<VeldrathGround>();river=ground.RegionalSurface.RiverTerrain;roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");landscape=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();natural=Object.FindAnyObjectByType<NaturalEnvironmentFinish>();sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();paths=landscape.Loops.Select(l=>l.Points).Concat(sectors.Select(s=>s.WalkPoints)).ToArray();Directory.CreateDirectory(Art);AssetDatabase.Refresh();root=new GameObject("VeldrathEnvironmentPolish_v001").transform;state=root.gameObject.AddComponent<EnvironmentPolish>();state.ClearViewPoints=landscape.Vistas.Concat(new[]{natural.RiverViewPosition}).ToArray();
            VisibilityAndTrees();Relief();Signatures();TuneDistance();Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new Receipt{success=true,clearedPlants=state.ClearedPlants,recomposedTrees=state.RecomposedTrees,relief=state.ReliefCount,details=state.SignatureDetails},true));
        }
    }
}
