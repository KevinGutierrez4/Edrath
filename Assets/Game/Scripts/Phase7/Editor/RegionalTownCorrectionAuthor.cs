using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVisualCorrectionAuthor
    {
        const string StoreKit="Assets/EmaceArt/Slavic World Free/Prefabs/";
        const string TownFolder=Folder+"/TownComposition";
        static Scene townScene;static VeldrathGround townGround;static VeldrathRegionalRoadNetwork townRoads;static Material townPalette,townStone;
        static GameObject TownGo(string name,Transform parent)
        {var go=new GameObject(name);SceneManager.MoveGameObjectToScene(go,townScene);if(parent!=null)go.transform.SetParent(parent,false);return go;}
        static float TownRoadGap(Vector2 p)
        {float best=float.PositiveInfinity;foreach(var r in townRoads.Routes)for(int i=1;i<r.Points.Length;i++){var a=Xz(r.Points[i-1]);var d=Xz(r.Points[i])-a;best=Mathf.Min(best,Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude))));}return best;}
        static bool TownRiverClear(Vector2 p,float margin)=>!townGround.RegionalSurface.RiverTerrain.Nearest(p,out _,out float d)||d>margin;
        static GameObject TownModel(Transform parent,string source,Vector3 position,float yaw,float width,string name,bool solid)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(StoreKit+source);if(prefab==null)throw new FileNotFoundException(source);var root=TownGo(name,parent);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,townScene);model.transform.SetParent(root.transform,false);var rs=model.GetComponentsInChildren<MeshRenderer>();var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
            float scale=width/Mathf.Max(bounds.size.x,bounds.size.z);model.transform.localScale=Vector3.one*scale;model.transform.localPosition=-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;root.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            foreach(var r in rs)r.sharedMaterials=r.sharedMaterials.Select(_=>townPalette).ToArray();foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var group in model.GetComponentsInChildren<LODGroup>()){var lod=group.GetLODs();for(int i=0;i<lod.Length;i++)lod[i].screenRelativeTransitionHeight=i==lod.Length-1?.002f:i==0?.22f:.08f;group.SetLODs(lod);group.RecalculateBounds();}
            if(solid){var c=TownGo("Collision",root.transform).AddComponent<BoxCollider>();c.center=Vector3.up*(bounds.size.y*scale*.42f);c.size=new Vector3(bounds.size.x*.87f,bounds.size.y*.84f,bounds.size.z*.87f)*scale;}
            foreach(var t in root.GetComponentsInChildren<Transform>()){t.gameObject.isStatic=true;t.gameObject.layer=0;}return root;
        }
        static void Foundation(GameObject house,string id)
        {
            var b=BoundsOf(house);var inset=new Vector2(Mathf.Max(1,b.extents.x*.86f),Mathf.Max(1,b.extents.z*.86f));float top=b.min.y+.14f;
            var corners=new[]{new Vector2(b.center.x-inset.x,b.center.z-inset.y),new Vector2(b.center.x+inset.x,b.center.z-inset.y),new Vector2(b.center.x+inset.x,b.center.z+inset.y),new Vector2(b.center.x-inset.x,b.center.z+inset.y)};
            var v=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int side=0;side<4;side++)
            {
                var a=corners[side];var z=corners[(side+1)%4];int steps=Mathf.CeilToInt(Vector2.Distance(a,z));
                for(int k=0;k<steps;k++)
                {
                    var p=Vector2.Lerp(a,z,k/(float)steps);var q=Vector2.Lerp(a,z,(k+1)/(float)steps);var lowP=townGround.At(p)-Vector3.up*.08f;var lowQ=townGround.At(q)-Vector3.up*.08f;int n=v.Count;
                    v.AddRange(new[]{lowP,new Vector3(p.x,top,p.y),new Vector3(q.x,top,q.y),lowQ});uv.AddRange(new[]{new Vector2(k,lowP.y),new Vector2(k,top),new Vector2(k+1,top),new Vector2(k+1,lowQ.y)});triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                }
            }
            var mesh=new Mesh{name=id+"_ContourFoundation"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,TownFolder+"/"+mesh.name+".asset");
            var go=TownGo("ContourFoundation_"+id,house.transform.parent);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=townStone;go.AddComponent<MeshCollider>().sharedMesh=mesh;go.isStatic=true;
        }
        static void ExpandStone(Transform parent)
        {
            var original=GameObject.Find("FirstCityContinuousStone").GetComponent<MeshFilter>().sharedMesh;var points=original.vertices;var old=original.triangles;
            var edges=new Dictionary<(int,int),(int count,int a,int b)>();
            for(int i=0;i<old.Length;i+=3)for(int k=0;k<3;k++){int a=old[i+k],b=old[i+(k+1)%3];var key=(Mathf.Min(a,b),Mathf.Max(a,b));if(edges.TryGetValue(key,out var e))edges[key]=(e.count+1,e.a,e.b);else edges[key]=(1,a,b);}
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            foreach(var e in edges.Values.Where(e=>e.count==1))
            {
                var a=Xz(points[e.a]);var b=Xz(points[e.b]);var centre=(a+b)*.5f;var d=b-a;
                if(Vector2.Distance(centre,Centres[0])<52||Vector2.Dot(new Vector2(-d.y,d.x),centre-Centres[0])<=0)continue;
                var outerA=Centres[0]+(a-Centres[0]).normalized*68;var outerB=Centres[0]+(b-Centres[0]).normalized*68;int sections=Mathf.CeilToInt(Mathf.Max(Vector2.Distance(a,outerA),Vector2.Distance(b,outerB)));
                for(int k=0;k<sections;k++)
                {
                    var quad=new[]{Vector2.Lerp(a,outerA,k/(float)sections),Vector2.Lerp(b,outerB,k/(float)sections),Vector2.Lerp(b,outerB,(k+1)/(float)sections),Vector2.Lerp(a,outerA,(k+1)/(float)sections)};
                    if(quad.Any(p=>!TownRiverClear(p,4.65f)||OverBridge(townGround.RegionalSurface.RiverTerrain,p)))continue;
                    int n=v.Count;foreach(var p in quad){v.Add(townGround.At(p)+Vector3.up*.044f);uv.Add(p*.7f);}float area=Cross(quad[1]-quad[0],quad[2]-quad[0]);if(area>0)t.AddRange(new[]{n,n+2,n+1,n,n+3,n+2});else t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                }
            }
            var mesh=new Mesh{name="FirstCityStoneAnnex",indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,TownFolder+"/"+mesh.name+".asset");var go=TownGo(mesh.name,parent);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=GameObject.Find("FirstCityContinuousStone").GetComponent<MeshRenderer>().sharedMaterial;go.isStatic=true;
        }
        static void RelocateUrbanFoliage()
        {
            var data=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");var random=new System.Random(251109);var moves=new Dictionary<Vector3,Vector3>();
            Vector3 Outside(Vector3 before,bool solid)
            {
                for(int attempt=0;attempt<4000;attempt++)
                {float angle=(float)random.NextDouble()*Mathf.PI*2,r=79+(float)random.NextDouble()*42;var p=Centres[0]+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*r;if(!townGround.RegionalSurface.TrySample(p,out _)||!TownRiverClear(p,solid?14:10)||TownRoadGap(p)<(solid?9:4.2f)||VeldrathRegionalTerrainGrid.InLegacy(p))continue;if(solid&&data.Placements.Any(other=>other.Solid&&(Xz(other.Position)-p).sqrMagnitude<49))continue;return townGround.At(p);}
                throw new InvalidDataException("Cannot preserve relocated urban foliage.");
            }
            foreach(var p in data.Placements.Where(p=>Vector2.Distance(Xz(p.Position),Centres[0])<73)){var old=p.Position;p.Position=Outside(old,p.Solid);moves.Add(old,p.Position);}EditorUtility.SetDirty(data);
            foreach(var c in All<CapsuleCollider>(townScene))if(moves.TryGetValue(c.transform.position,out var target))c.transform.position=target;
            foreach(var batcher in All<VeldrathGrassBatch>(townScene))
            {
                if(batcher.Batches==null)continue;var groups=new Dictionary<string,List<Matrix4x4>>();var templates=new Dictionary<string,VeldrathGrassBatch.Batch>();
                foreach(var batch in batcher.Batches)foreach(var old in batch.Matrices)
                {
                    var matrix=old;var p=(Vector3)matrix.GetColumn(3);if(moves.TryGetValue(p,out var target))p=target;else if(batcher.name=="StoreGroundCoverInstances"&&Vector2.Distance(Xz(p),Centres[0])<73)p=Outside(p,false);matrix.SetColumn(3,new Vector4(p.x,p.y,p.z,1));
                    string key=AssetDatabase.GetAssetPath(batch.Mesh)+"/"+AssetDatabase.GetAssetPath(batch.Material)+"/"+Mathf.FloorToInt(p.x/24)+"/"+Mathf.FloorToInt(p.z/24);if(!groups.TryGetValue(key,out var list)){groups[key]=list=new List<Matrix4x4>();templates[key]=batch;}list.Add(matrix);
                }
                var result=new List<VeldrathGrassBatch.Batch>();foreach(var group in groups){var template=templates[group.Key];for(int start=0;start<group.Value.Count;start+=400){var matrices=group.Value.Skip(start).Take(400).ToArray();float padding=batcher.name=="TreeInstances"?20:4;var bounds=new Bounds((Vector3)matrices[0].GetColumn(3),Vector3.one*padding);foreach(var m in matrices)bounds.Encapsulate((Vector3)m.GetColumn(3));bounds.Expand(padding);result.Add(new VeldrathGrassBatch.Batch{Mesh=template.Mesh,Material=template.Material,Matrices=matrices,Bounds=bounds});}}batcher.Batches=result.ToArray();EditorUtility.SetDirty(batcher);
            }
        }
        public static void TownComposition()
        {
            Saved();if(Directory.Exists(TownFolder))throw new IOException("Preserve town composition revision.");var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                townScene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);townGround=All<VeldrathGround>(townScene).Single();townRoads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var data=Resources.Load<VeldrathSettlementContent>("F9Settlements");var nav=All<NavMeshSurface>(townScene).Single();Directory.CreateDirectory(TownFolder);AssetDatabase.Refresh();
                townPalette=GameObject.Find(data.Buildings[0].Id).GetComponentsInChildren<MeshRenderer>().First(r=>r.enabled).sharedMaterial;townStone=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase9Veldrath/Settlements_v001/ColdStone.mat");var root=TownGo("F9VisualUrbanComposition",nav.transform);var buildings=data.Buildings.ToList();var random=new System.Random(251125);int added=0;
                for(int attempt=0;attempt<8000&&added<12;attempt++)
                {
                    float angle=attempt*2.399963f,radius=53+(float)random.NextDouble()*7;var p=Centres[0]+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                    if(!townGround.RegionalSurface.TrySample(p,out _)||!TownRiverClear(p,14)||TownRoadGap(p)<9||buildings.Any(b=>Vector2.Distance(Xz(b.Position),p)<11.5f))continue;
                    var delta=Centres[0]-p;float yaw=Quaternion.LookRotation(new Vector3(delta.x,0,delta.y)).eulerAngles.y+180;int index=21+added;
                    var spec=new VeldrathSettlementContent.Building{Id="F9Town1Building"+index,Settlement=0,Position=townGround.At(p),Yaw=yaw,Size=Vector2.one*7.8f};
                    TownModel(root.transform,added%2==0?"Town/Building/EA03_Town_House_Comp_01a_PRE.prefab":"Town/Building/EA03_Town_House_Comp_03c_PRE.prefab",spec.Position,yaw,7.8f,spec.Id,true);buildings.Add(spec);added++;
                }
                if(added!=12)throw new InvalidDataException("Insufficient safe lots; preserve existing city.");data.Buildings=buildings.ToArray();data.FirstBoundaryRadius=68;data.SecondBoundaryRadius=54;
                foreach(var t in All<Transform>(townScene).Where(t=>t.gameObject.activeInHierarchy&&t.name.StartsWith("StoreCityWall_0_")))t.gameObject.SetActive(false);
                for(int i=0;i<104;i++)
                {float a=(i+.5f)*Mathf.PI*2/104;var p=Centres[0]+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*68;if(!townGround.RegionalSurface.TrySample(p,out _)||!TownRiverClear(p,14)||TownRoadGap(p)<7)continue;TownModel(root.transform,"Fence/Wall/EA03_Fence_Wall_01b_PRE.prefab",townGround.At(p),-a*Mathf.Rad2Deg-90,4.4f,"ExpandedCityWall_0_"+i,true);}
                RelocateUrbanFoliage();ExpandStone(root.transform);foreach(var b in data.Buildings)Foundation(GameObject.Find(b.Id),b.Id);
                data.Validate();EditorUtility.SetDirty(data);Physics.SyncTransforms();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,TownFolder+"/Navigation.asset");EditorSceneManager.MarkSceneDirty(townScene);EditorSceneManager.SaveScene(townScene);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/TownComposition.json",JsonUtility.ToJson(data,true));
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
