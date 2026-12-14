using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Phase6;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVisualCorrectionAuthor
    {
        const string TownDetailFolder=Folder+"/TownDetails";
        struct StreetVertex{public Vector2 p;public float field;public StreetVertex(Vector2 point,float value){p=point;field=value;}}
        static float SegmentGap(Vector2 p,Vector2 a,Vector2 b){var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.00001f,d.sqrMagnitude)));}
        static Mesh OrganicSmallTownStreets(VeldrathSettlementContent data)
        {
            var c=Centres[1];var lines=new List<Vector2[]>();var ring=new List<Vector2>();
            for(int i=0;i<=128;i++){float a=i*Mathf.PI*2/128,r=35+3.5f*Mathf.Sin(a*3+.5f);ring.Add(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r);}lines.Add(ring.ToArray());
            lines.Add(Enumerable.Range(0,101).Select(i=>c+new Vector2(i-50,7*Mathf.Sin((i-50)/18f)+3)).ToArray());
            lines.Add(Enumerable.Range(0,101).Select(i=>c+new Vector2(5*Mathf.Sin((i-50)/22f)-2,i-50)).ToArray());
            foreach(var house in data.Buildings.Where(b=>b.Settlement==1))
            {
                var target=Xz(house.Position)+(c-Xz(house.Position)).normalized*(house.Size.x*.61f);var from=lines.SelectMany(l=>l).OrderBy(p=>(p-target).sqrMagnitude).First();var d=target-from;var side=new Vector2(-d.y,d.x).normalized;
                lines.Add(Enumerable.Range(0,17).Select(i=>Vector2.Lerp(from,target,i/16f)+side*(Mathf.Sin(i*Mathf.PI/16)*1.5f)).ToArray());
            }
            var houses=data.Buildings.Where(b=>b.Settlement==1).Select(b=>GameObject.Find(b.Id).GetComponentsInChildren<BoxCollider>().Where(x=>x.enabled).Select(x=>x.bounds)).SelectMany(b=>b).ToArray();
            float Field(Vector2 p)
            {
                float best=TownRoadGap(p)-3.25f,half=1.65f+.35f*Mathf.Sin(p.x*.09f+p.y*.13f);
                foreach(var line in lines)for(int i=1;i<line.Length;i++)best=Mathf.Min(best,SegmentGap(p,line[i-1],line[i])-half);
                best=Mathf.Max(best,Vector2.Distance(p,c)-50);
                foreach(var b in houses){float outside=Mathf.Max(Mathf.Abs(p.x-b.center.x)-b.extents.x,Mathf.Abs(p.y-b.center.z)-b.extents.z);best=Mathf.Max(best,.15f-outside);}
                if(townGround.RegionalSurface.RiverTerrain.Nearest(p,out _,out float gap))best=Mathf.Max(best,4.65f-gap);return best;
            }
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            void Triangle(Vector2 a,Vector2 b,Vector2 d)
            {
                var input=new[]{new StreetVertex(a,Field(a)),new StreetVertex(b,Field(b)),new StreetVertex(d,Field(d))};var result=new List<Vector2>();var previous=input[2];
                foreach(var current in input){if((current.field<0)!=(previous.field<0))result.Add(Vector2.LerpUnclamped(previous.p,current.p,previous.field/(previous.field-current.field)));if(current.field<0)result.Add(current.p);previous=current;}
                if(result.Count<3)return;int n=vertices.Count;foreach(var p in result){vertices.Add(townGround.At(p)+Vector3.up*.044f);uv.Add(p/2.8f);}for(int i=1;i<result.Count-1;i++){float area=Cross(result[i]-result[0],result[i+1]-result[0]);if(Mathf.Abs(area)<.00001f)continue;if(area>0)triangles.AddRange(new[]{n,n+i+1,n+i});else triangles.AddRange(new[]{n,n+i,n+i+1});}
            }
            int x0=Mathf.FloorToInt(c.x-51),x1=Mathf.CeilToInt(c.x+51),z0=Mathf.FloorToInt(c.y-51),z1=Mathf.CeilToInt(c.y+51);
            for(int z=z0;z<z1;z++)for(int x=x0;x<x1;x++){var a=new Vector2(x,z);Triangle(a,a+Vector2.up,a+Vector2.one);Triangle(a,a+Vector2.one,a+Vector2.right);}
            var raw=new Mesh{name="SmallTownOrganicSoilRaw",indexFormat=IndexFormat.UInt32};raw.SetVertices(vertices);raw.SetUVs(0,uv);raw.SetTriangles(triangles,0);raw.RecalculateNormals();raw.RecalculateBounds();var mesh=RoadWithoutBridge(raw,townGround);Object.DestroyImmediate(raw);var final=mesh.vertices;for(int i=0;i<final.Length;i++)final[i].y+=.019f;mesh.vertices=final;mesh.name="SmallTownOrganicSoil";mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static void UserServiceModels(VeldrathSettlementContent data)
        {
            int index=0;
            foreach(var service in data.Services)
            {
                string model=service.Kind==ResourceSourceKind.Merchant?"Merchant":service.Kind==ResourceSourceKind.Workbench?"Workbench":"Blacksmith";var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Resources/InventoryProps/"+model+".prefab");if(source==null)throw new FileNotFoundException("Existing user service model: "+model);
                var root=(GameObject)PrefabUtility.InstantiatePrefab(source,townScene);root.name="UserService_"+index+"_"+model;root.transform.position=Vector3.zero;
                // Reuse the existing grounded label structure, keeping the user's model/material/selection component.
                var signSource=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Data/Phase9Veldrath/CitySlice_v001/Service"+(int)(service.Kind-ResourceSourceKind.Merchant)+".prefab");
                foreach(Transform t in signSource.transform)if(t.name.StartsWith("GroundedSign")||t.name=="ShopSignWood"||t.name=="LegibleServiceLabel")
                {var sign=Object.Instantiate(t.gameObject,root.transform,false);sign.name=t.name;var text=sign.GetComponent<TextMesh>();if(text!=null)text.text=service.Kind==ResourceSourceKind.Merchant?"SUMINISTROS":service.Kind==ResourceSourceKind.Workbench?"ARTESANÍA":"HERRERÍA";}
                var rendered=root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.GetComponent<TextMesh>()==null&&!r.name.Contains("Sign")).ToArray();var bounds=rendered[0].bounds;foreach(var r in rendered)bounds.Encapsulate(r.bounds);
                var volume=GameObject.Find("Nav_"+service.Id).GetComponent<NavMeshModifierVolume>();volume.transform.position=service.Position;volume.center=bounds.center;volume.size=new Vector3(bounds.size.x+.2f,Mathf.Max(2.6f,bounds.size.y+.2f),bounds.size.z+.2f);
                service.Visual=PrefabUtility.SaveAsPrefabAsset(root,TownDetailFolder+"/Service"+(index++)+"_"+model+".prefab");Object.DestroyImmediate(root);
            }
            EditorUtility.SetDirty(data);
        }
        static void UrbanDetails(Transform root,VeldrathSettlementContent data)
        {
            var life=Resources.Load<UrbanLifeDefinition>("F9CitySliceLife");var random=new System.Random(251126);int count=0;
            foreach(var b in data.Buildings)
            {
                var toward=(Centres[b.Settlement]-Xz(b.Position)).normalized;var side=new Vector2(-toward.y,toward.x);var p=Xz(b.Position)+side*(b.Size.x*.65f)+toward*1.4f;
                if(TownRoadGap(p)<4.6f||!TownRiverClear(p,10)||data.Services.Any(s=>Vector2.Distance(Xz(s.Position),p)<3.5f)||life.Streets.Any(s=>s.Points.Any(q=>Vector2.Distance(Xz(q),p)<2.6f)))continue;
                if(data.Buildings.Any(other=>other!=b&&Vector2.Distance(Xz(other.Position),p)<other.Size.x*.6f))continue;
                string source=count%3==0?"Items/House/EA03_Items_House_Firewood_01a_PRE.prefab":count%3==1?"Prop/Container/EA03_Prop_Container_Crate_01a_PRE.prefab":"Prop/Container/EA03_Prop_Container_Barrel_01d_PRE.prefab";
                TownModel(root,source,townGround.At(p),b.Yaw+(float)random.NextDouble()*12-6,count%3==0?1.4f:.8f,"GroundedHouseholdDetail_"+(count++),true);
            }
            foreach(var offset in new[]{new Vector2(-14,15),new Vector2(18,-15),new Vector2(24,27),new Vector2(-25,-22)})
            {
                var p=Centres[0]+offset;if(data.Buildings.Any(b=>Vector2.Distance(Xz(b.Position),p)<7)||TownRoadGap(p)<4.4f)continue;TownModel(root,"Prop/Furniture/EA03_Prop_Town_Bench_01a_PRE.prefab",townGround.At(p),Mathf.Atan2(offset.x,offset.y)*Mathf.Rad2Deg,1.8f,"PublicBench_"+(count++),true);
            }
            File.WriteAllText(Evidence+"/UrbanDetailsCount.json","{\"props\":"+count+",\"scope\":\"Existing free kit details, clear of services/known reference walking routes. No new merchant or transaction owner.\"}");
        }
        public static void TownDetails()
        {
            Saved();if(Directory.Exists(TownDetailFolder))throw new IOException("Preserve town detail revision.");var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                townScene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);townGround=All<VeldrathGround>(townScene).Single();townRoads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var data=Resources.Load<VeldrathSettlementContent>("F9Settlements");var nav=All<NavMeshSurface>(townScene).Single();Directory.CreateDirectory(TownDetailFolder);AssetDatabase.Refresh();townPalette=GameObject.Find(data.Buildings[0].Id).GetComponentsInChildren<MeshRenderer>().First(r=>r.enabled).sharedMaterial;
                var root=TownGo("F9UrbanFunctionalDetails",nav.transform);var mesh=OrganicSmallTownStreets(data);AssetDatabase.CreateAsset(mesh,TownDetailFolder+"/SmallTownOrganicSoil.asset");GameObject.Find("CityStreetNetwork1").GetComponent<MeshFilter>().sharedMesh=mesh;
                UserServiceModels(data);UrbanDetails(root.transform,data);Physics.SyncTransforms();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,TownDetailFolder+"/Navigation.asset");EditorUtility.SetDirty(data);EditorSceneManager.MarkSceneDirty(townScene);EditorSceneManager.SaveScene(townScene);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/TownDetails.json","{\"success\":true,\"userServices\":6,\"scope\":\"Organic second-town soil network, actual six user service-model prefabs with labels, local navigation footprints and household props. IDs and transactions unchanged; validation pending.\"}");
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
