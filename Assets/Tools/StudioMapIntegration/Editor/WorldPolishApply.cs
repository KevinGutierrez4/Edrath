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
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {
        static string polishFolder;static WorldPolishPresentation polish;
        static float Noise(Vector2 p,float seed=0)=>Mathf.PerlinNoise(p.x*.17f+seed,p.y*.17f+seed*.31f);
        static float PolishTownOpacity(Vector2 p)
        {var settlements=Resources.Load<VeldrathSettlementContent>("F9Settlements");float opacity=1;for(int i=0;i<TownCentres.Length;i++)opacity=Mathf.Min(opacity,Mathf.SmoothStep(0,1,Mathf.InverseLerp(settlements.BoundaryRadius(i)+2,settlements.BoundaryRadius(i)+8,Vector2.Distance(p,TownCentres[i]))));return opacity;}
        static Vector2 KeyPoint(Vector3 p)=>new Vector2(Mathf.Round(p.x*100)/100,Mathf.Round(p.z*100)/100);
        static Material BlendMaterial(Material source,string name,float tint=1)
        {
            var m=new Material(Shader.Find("Edrath/WorldPolishGroundBlend")){name=name};m.SetTexture("_BaseMap",source.GetTexture("_BaseMap"));m.SetColor("_BaseColor",source.GetColor("_BaseColor")*new Color(tint,tint,tint,1));AssetDatabase.CreateAsset(m,polishFolder+"/"+name+".mat");return m;
        }
        // Three contour bands; fades out over the existing physical terrain, never adds collision.
        static Mesh Ribbon(IList<Vector3> line,Func<Vector3,Vector2,float[]> widths,string name,float spacing=1.25f)
        {
            var points=new List<Vector3>();for(int i=1;i<line.Count;i++){int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(line[i-1],line[i])/spacing));for(int k=0;k<n;k++)points.Add(Vector3.Lerp(line[i-1],line[i],k/(float)n));}points.Add(line.Last());
            var v=new List<Vector3>();var colors=new List<Color>();var tri=new List<int>();
            for(int i=0;i<points.Count;i++)
            {
                var d=XZ(points[Mathf.Min(i+1,points.Count-1)]-points[Mathf.Max(0,i-1)]).normalized;var side=new Vector2(d.y,-d.x);var ww=widths(points[i],side);
                for(int k=0;k<3;k++){var p=XZ(points[i])+side*ww[k];bool valid=ground.RegionalSurface.TrySample(p,out float y)&&!VeldrathRegionalTerrainGrid.InLegacy(p)&&!ground.RegionalSurface.RiverTerrain.Bridges.Any(b=>b.TryHeight(p,out _));v.Add(new Vector3(p.x,y+.028f,p.y));colors.Add(new Color(1,1,1,valid&&k==1?.93f*PolishTownOpacity(p):0));}
                if(i==0)continue;for(int k=0;k<2;k++){int n=(i-1)*3+k;var a=v[n];var b=v[n+3];var c=v[n+1];bool upward=Vector3.Cross(b-a,c-a).y>0;tri.AddRange(upward?new[]{n,n+3,n+1,n+1,n+3,n+4}:new[]{n,n+1,n+3,n+1,n+4,n+3});}
            }
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetColors(colors);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,polishFolder+"/"+name+".asset");return mesh;
        }
        static void VisualMesh(Mesh mesh,Material mat,string name)
        {var go=Go(name,polish.DetailRoot.transform);go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;go.isStatic=true;polish.DetailTriangles+=mesh.triangles.Length/3;}
        static VeldrathGrassBatch.Batch[] Pack(IEnumerable<(Matrix4x4 matrix,Mesh mesh,Material material)> list,int cell=32)
        {
            var result=new List<VeldrathGrassBatch.Batch>();foreach(var group in list.GroupBy(x=>AssetDatabase.GetAssetPath(x.mesh)+"|"+AssetDatabase.GetAssetPath(x.material)+"|"+Mathf.FloorToInt(x.matrix.m03/cell)+"|"+Mathf.FloorToInt(x.matrix.m23/cell)))
            {
                var items=group.ToArray();for(int start=0;start<items.Length;start+=400){var part=items.Skip(start).Take(400).ToArray();var b=new Bounds(part[0].matrix.GetColumn(3),Vector3.zero);foreach(var item in part){var p=(Vector3)item.matrix.GetColumn(3);float pad=Mathf.Max(item.mesh.bounds.size.x,item.mesh.bounds.size.y)+1;b.Encapsulate(p+Vector3.one*pad);b.Encapsulate(p-Vector3.one*pad);}result.Add(new VeldrathGrassBatch.Batch{Mesh=part[0].mesh,Material=part[0].material,Bounds=b,Matrices=part.Select(p=>p.matrix).ToArray()});}
            }return result.ToArray();
        }
        static void PolishForest(UnityEngine.SceneManagement.Scene scene)
        {
            var data=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");var oldToNew=new Dictionary<Vector2,Vector3>();var shifts=new List<WorldPolishPresentation.Shift>();
            var trunks=All<CapsuleCollider>(scene).Where(c=>c.name.StartsWith("Trunk_")).ToDictionary(c=>KeyPoint(c.transform.position),c=>c.transform);
            var occupied=new Dictionary<Vector2Int,List<Vector2>>();void Add(Vector2 p){var k=new Vector2Int(Mathf.FloorToInt(p.x/6),Mathf.FloorToInt(p.y/6));if(!occupied.TryGetValue(k,out var l)){l=new List<Vector2>();occupied.Add(k,l);}l.Add(p);}
            foreach(var p in data.Placements.Where(p=>p.Solid))Add(XZ(p.Position));
            foreach(var p in data.Placements.Where(p=>p.Solid))
            {
                var before=p.Position;var q=XZ(before);var cell=new Vector2(Mathf.Floor(q.x/35)*35+17.5f,Mathf.Floor(q.y/35)*35+17.5f);var delta=Vector2.ClampMagnitude((cell-q)*.27f,2.7f);delta+=new Vector2(Noise(q,17)-.5f,Noise(q,53)-.5f)*1.4f;var at=q+delta;
                bool valid=RoadGap(at)>=8.6f&&!VeldrathRegionalTerrainGrid.InLegacy(at)&&ground.RegionalSurface.TrySample(at,out _)&&TownCentres.All(c=>Vector2.Distance(at,c)>85)&&Enumerable.Range(0,4).All(i=>Vector2.Distance(at,VeldrathRegionalLocations.ExteriorXZ(i))>26)&&(!ground.RegionalSurface.RiverTerrain.Nearest(at,out _,out float waterGap)||waterGap>12)&&!(at.x>-58&&at.x<58&&at.y>-22&&at.y<110);
                var key=new Vector2Int(Mathf.FloorToInt(at.x/6),Mathf.FloorToInt(at.y/6));for(int dz=-1;dz<=1&&valid;dz++)for(int dx=-1;dx<=1&&valid;dx++)if(occupied.TryGetValue(key+new Vector2Int(dx,dz),out var points)&&points.Any(v=>(v-q).sqrMagnitude>.001f&&(v-at).sqrMagnitude<36))valid=false;
                if(!valid||!trunks.TryGetValue(KeyPoint(before),out var trunk))continue;var after=ground.At(at);p.Position=after;oldToNew[KeyPoint(before)]=after;trunk.position=after;shifts.Add(new WorldPolishPresentation.Shift{target=trunk,before=before,after=after});Add(at);
            }
            var bindings=new List<WorldPolishPresentation.Instances>();foreach(var b in All<VeldrathGrassBatch>(scene).Where(b=>b.name=="TreeInstances"||b.name=="UndergrowthInstances"))
            {
                var before=b.Batches;var list=new List<(Matrix4x4,Mesh,Material)>();foreach(var batch in before)foreach(var m in batch.Matrices){var next=m;if(oldToNew.TryGetValue(KeyPoint(m.GetColumn(3)),out var at)){next.m03=at.x;next.m13=at.y;next.m23=at.z;}list.Add((next,batch.Mesh,batch.Material));}var after=Pack(list,b.name=="TreeInstances"?40:28);b.Batches=after;bindings.Add(new WorldPolishPresentation.Instances{target=b,before=before,after=after});EditorUtility.SetDirty(b);
            }
            polish.TreeShifts=shifts.ToArray();polish.InstanceBindings=bindings.ToArray();data.Validate();EditorUtility.SetDirty(data);
        }
        static void ApplyPolish(string id)
        {
            var scene=Open();if(All<WorldPolishPresentation>(scene).Any())throw new InvalidOperationException("Polish already present; preserve and inspect");polishFolder="Assets/Game/Data/Phase9Veldrath/WorldPolish/"+id;if(Directory.Exists(polishFolder))throw new IOException("Fresh polish output required");Directory.CreateDirectory(polishFolder);AssetDatabase.Refresh();ground=All<VeldrathGround>(scene).Single();roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");
            var root=Go("F9WorldPolish",All<NavMeshSurface>(scene).Single().transform);polish=root.AddComponent<WorldPolishPresentation>();polish.DetailRoot=Go("VisualEdgesAndGardens",root.transform);polish.SkyBefore=RenderSettings.ambientSkyColor;polish.EquatorBefore=RenderSettings.ambientEquatorColor;polish.GroundBefore=RenderSettings.ambientGroundColor;polish.ReflectionBefore=RenderSettings.reflectionIntensity;polish.Fill=All<Light>(scene).FirstOrDefault(l=>l.name=="VeldrathSoftFill");if(polish.Fill!=null){polish.FillBefore=polish.Fill.intensity;polish.FillAfter=polish.FillBefore*1.16f;}
            var materialClones=new Dictionary<Material,Material>();var bindings=new List<WorldPolishPresentation.Materials>();
            foreach(var r in All<MeshRenderer>(scene).Where(r=>r.gameObject.activeInHierarchy))
            {
                var old=r.sharedMaterials;var adjusted=old.ToArray();bool changed=false;
                for(int i=0;i<old.Length;i++){var mat=old[i];if(mat==null||!AssetDatabase.GetAssetPath(mat).StartsWith(Candidates)||mat.shader.name!="Universal Render Pipeline/Lit")continue;if(!materialClones.TryGetValue(mat,out var clone)){clone=new Material(mat){name=mat.name+"_Weathered"};clone.SetTexture("_MetallicGlossMap",null);clone.DisableKeyword("_METALLICSPECGLOSSMAP");clone.SetFloat("_Metallic",0);clone.SetFloat("_Smoothness",mat.name.Contains("BridgeMain")?.24f:.16f);AssetDatabase.CreateAsset(clone,polishFolder+"/Material"+materialClones.Count+".mat");materialClones.Add(mat,clone);}adjusted[i]=clone;changed=true;}
                if(changed){r.sharedMaterials=adjusted;bindings.Add(new WorldPolishPresentation.Materials{target=r,before=old,after=adjusted});}
            }polish.MaterialBindings=bindings.ToArray();
            var roadMat=All<MeshRenderer>(scene).SelectMany(r=>r.sharedMaterials).First(m=>m!=null&&m.name=="RegionalEarthRoad");var shoulder=BlendMaterial(roadMat,"OrganicEarthShoulder");var wet=BlendMaterial(roadMat,"DampBankSoil",.67f);
            foreach(var route in roads.Routes)foreach(int sign in new[]{-1,1}){var mesh=Ribbon(route.Points,(p,s)=>{float edge=4.1f+(Noise(XZ(p),8)-.5f)*1.15f;return new[]{sign*2.72f,sign*3.04f,sign*edge};},"RoadShoulder_"+(polish.RoadStrips++));VisualMesh(mesh,shoulder,mesh.name);}
            foreach(var arm in ground.RegionalSurface.RiverTerrain.Arms)foreach(int sign in new[]{-1,1}){var mesh=Ribbon(arm.Points,(p,s)=>{float noise=Noise(XZ(p),31);return new[]{sign*4.2f,sign*(5.1f+noise*.65f),sign*(7.2f+noise*2.1f)};},"BankShoulder_"+(polish.BankStrips++));VisualMesh(mesh,wet,mesh.name);}
            PolishGardens(scene);PolishForest(scene);polish.SetDetailed(true);
            var nav=All<NavMeshSurface>(scene).Single();Physics.SyncTransforms();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,polishFolder+"/Navigation.asset");EditorUtility.SetDirty(polish);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Polish scene save failed");
            File.WriteAllText(PolishDoc+"/"+id+".json","{\"roads\":"+polish.RoadStrips+",\"banks\":"+polish.BankStrips+",\"triangles\":"+polish.DetailTriangles+",\"treeShifts\":"+polish.TreeShifts.Length+",\"gardenInstances\":"+polish.GardenInstances+",\"materialBindings\":"+polish.MaterialBindings.Length+"}");
        }
        static void PolishGardens(UnityEngine.SceneManagement.Scene scene)
        {
            var source=All<VeldrathGrassBatch>(scene).Single(b=>b.name=="StoreGroundCoverInstances");var sample=source.Batches[0];var entries=new List<(Matrix4x4,Mesh,Material)>();var settlements=Resources.Load<VeldrathSettlementContent>("F9Settlements");var access=All<VeldrathHouseAccess>(scene).Single(a=>a.gameObject.activeInHierarchy);
            foreach(var building in settlements.Buildings)foreach(int side in new[]{-1,1})
            {
                var b=BoundsOf(GameObject.Find(building.Id));for(int i=0;i<7;i++){float t=i/6f;var p=new Vector2(b.center.x+side*(b.extents.x+.65f+(Noise(new Vector2(i,building.Position.x),4)-.5f)*.5f),Mathf.Lerp(b.min.z,b.max.z,t));if(!ground.RegionalSurface.TrySample(p,out _)||access.Landings.Any(l=>Vector2.Distance(XZ(l.Platform),p)<2.2f||Vector2.Distance(XZ(l.Approach),p)<1.5f)||settlements.Services.Any(s=>Vector2.Distance(XZ(s.Position),p)<4)||RoadGap(p)<4)continue;entries.Add((Matrix4x4.TRS(ground.At(p),Quaternion.Euler(0,Noise(p)*360,0),Vector3.one*(.7f+Noise(p,4)*.5f)),sample.Mesh,sample.Material));}
            }
            var go=Go("WorldPolishGardenInstances",polish.DetailRoot.transform);var renderer=go.AddComponent<VeldrathGrassBatch>();renderer.Batches=Pack(entries,24);renderer.RenderDistance=42;renderer.Shadows=ShadowCastingMode.Off;polish.GardenInstances=entries.Count;
        }
    }
}
