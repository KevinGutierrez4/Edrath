using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    public static partial class StudioMapIntegrationAuthor
    {
        static readonly Vector2[] TownCentres={new Vector2(249.6f,21.6f),new Vector2(297.6f,357.6f)};
        static VeldrathGround ground;
        static VeldrathRegionalRoadNetwork roads;
        static StudioEnvironmentIntegration state;
        static Transform visuals,proxies;
        static readonly List<StudioEnvironmentIntegration.Placement> placed=new List<StudioEnvironmentIntegration.Placement>();
        static readonly List<Renderer> oldRenderers=new List<Renderer>();
        static readonly List<bool> oldRendererStates=new List<bool>();
        static readonly List<LODGroup> oldLods=new List<LODGroup>();
        static readonly List<bool> oldLodStates=new List<bool>();
        static readonly List<Collider> oldReliefColliders=new List<Collider>();
        static readonly Dictionary<string,Bounds> prefabBounds=new Dictionary<string,Bounds>();
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static GameObject Go(string name,Transform parent)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);return go;}
        static void HidePrevious(GameObject root,bool removeCollision=false)
        {
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))if(!oldRenderers.Contains(r)){oldRenderers.Add(r);oldRendererStates.Add(r.enabled);r.enabled=false;}
            foreach(var lod in root.GetComponentsInChildren<LODGroup>(true))if(!oldLods.Contains(lod)){oldLods.Add(lod);oldLodStates.Add(lod.enabled);lod.enabled=false;}
            if(removeCollision)foreach(var c in root.GetComponentsInChildren<Collider>(true))if(c.enabled){oldReliefColliders.Add(c);c.enabled=false;}
        }
        static Bounds SourceBounds(string source)
        {
            if(prefabBounds.TryGetValue(source,out var b))return b;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Candidates+source+"/Candidate_"+source+".prefab");
            if(prefab==null)throw new InvalidDataException("Prepared candidate missing: "+source);
            b=BoundsOf(prefab);prefabBounds[source]=b;return b;
        }
        static int TriangleCount(GameObject go)=>go.GetComponentsInChildren<MeshFilter>(true).Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(int)f.sharedMesh.GetIndexCount(s)/3));
        static GameObject Place(string source,string role,Vector3 at,float yaw,Vector3 size,bool box=false)
        {
            var root=Go("Studio_"+role+"_"+placed.Count,visuals);root.transform.position=at;root.transform.rotation=Quaternion.Euler(0,yaw,0);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Candidates+source+"/Candidate_"+source+".prefab"));
            model.name="Model";model.transform.SetParent(root.transform,false);var bounds=SourceBounds(source);
            model.transform.localScale=new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,size.z/bounds.size.z);
            model.transform.localPosition=-Vector3.Scale(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z),model.transform.localScale);
            root.isStatic=true;
            placed.Add(new StudioEnvironmentIntegration.Placement{SourceId=source,Role=role,Root=root,Triangles=TriangleCount(root)});
            if(box)AddBox(role,at+Vector3.up*size.y*.4f,Quaternion.Euler(0,yaw,0),new Vector3(size.x*.72f,size.y*.8f,size.z*.72f));
            return root;
        }
        static void AddBox(string name,Vector3 centre,Quaternion rotation,Vector3 size)
        {
            var go=Go("Proxy_"+name,proxies);go.layer=proxies.gameObject.layer;go.transform.SetPositionAndRotation(centre,rotation);go.AddComponent<BoxCollider>().size=size;go.isStatic=true;
        }
        static float RoadGap(Vector2 p)
        {
            float best=float.PositiveInfinity;
            foreach(var road in roads.Routes)for(int i=1;i<road.Points.Length;i++)
            {var a=XZ(road.Points[i-1]);var d=XZ(road.Points[i])-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude));best=Mathf.Min(best,Vector2.Distance(p,a+d*t));}
            return best;
        }
        static bool Safe(Vector2 p,float radius,bool towns=false)
        {
            if(VeldrathRegionalTerrainGrid.InLegacy(p)||!ground.RegionalSurface.TrySample(p,out _)||RoadGap(p)<radius+4)return false;
            if(ground.RegionalSurface.RiverTerrain.Nearest(p,out _,out float waterGap)&&waterGap<radius+6)return false;
            if(!towns&&TownCentres.Any(c=>Vector2.Distance(c,p)<92))return false;
            for(int i=0;i<4;i++)if(Vector2.Distance(p,VeldrathRegionalLocations.ExteriorXZ(i))<radius+28)return false;
            foreach(var prior in placed.Where(p=>p.Role=="RegionalRelief"))if(Vector2.Distance(XZ(prior.Root.transform.position),p)<radius+6)return false;
            return true;
        }
        static float BaseHeight(Vector2 p,float radius)
        {
            float lowest=ground.RegionalSurface.TrySample(p,out var h)?h:0;
            foreach(var offset in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down})if(ground.RegionalSurface.TrySample(p+offset*radius,out h))lowest=Mathf.Min(lowest,h);
            return lowest-.2f;
        }
        static GameObject Natural(string source,string role,Vector2 p,float largest,float yaw,bool collide=true)
        {
            var b=SourceBounds(source);var size=b.size*(largest/Mathf.Max(b.size.x,b.size.y,b.size.z));
            return Place(source,role,new Vector3(p.x,BaseHeight(p,Mathf.Min(size.x,size.z)*.38f),p.y),yaw,size,collide);
        }
        static void Apply(string id)
        {
            AssetsFolder="Assets/Game/Data/Phase9Veldrath/StudioMapIntegration/"+id;
            try{ApplyContent(id);}
            catch{EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);throw;}
        }
        static void ApplyContent(string id)
        {
            var scene=Open();if(All<StudioEnvironmentIntegration>(scene).Any())throw new IOException("Integration already exists; inspect instead of duplicating.");
            if(Directory.Exists(AssetsFolder))throw new IOException("Fresh integration output required.");
            ground=All<VeldrathGround>(scene).Single();roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");roads.Validate();
            placed.Clear();oldRenderers.Clear();oldRendererStates.Clear();oldLods.Clear();oldLodStates.Clear();oldReliefColliders.Clear();prefabBounds.Clear();
            Directory.CreateDirectory(AssetsFolder+"/Meshes");AssetDatabase.Refresh();
            var geometry=All<NavMeshSurface>(scene).Single();if(geometry.useGeometry!=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders)throw new InvalidDataException("Retain the existing proxy-only navigation contract.");
            var root=Go("F9TripoStudioEnvironment",geometry.transform);state=root.AddComponent<StudioEnvironmentIntegration>();
            visuals=Go("Presentation",root.transform).transform;proxies=Go("CollisionProxies",root.transform).transform;proxies.gameObject.layer=geometry.gameObject.layer;
            state.Presentation=visuals.gameObject;
            BuildFittedBridges(scene);
            BuildWalls(scene);
            BuildRelief(scene);
            state.Placements=placed.ToArray();state.PreviousRenderers=oldRenderers.ToArray();state.PreviousRendererEnabled=oldRendererStates.ToArray();
            state.PreviousLods=oldLods.ToArray();state.PreviousLodEnabled=oldLodStates.ToArray();state.ReplacedReliefColliders=oldReliefColliders.ToArray();
            if(placed.Select(p=>p.SourceId).Distinct().Count()!=27)throw new InvalidDataException("Every delivered candidate must have an explicit useful placement.");
            Physics.SyncTransforms();geometry.RemoveData();geometry.navMeshData=null;geometry.BuildNavMesh();AssetDatabase.CreateAsset(geometry.navMeshData,AssetsFolder+"/Navigation.asset");
            EditorUtility.SetDirty(state);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Campaign scene save failed.");
            WritePlacementReceipt(id,state);
        }
        static void BuildWalls(Scene scene)
        {
            var walls=All<Transform>(scene).Where(t=>t.name.StartsWith("StoreCityWall_")&&t.gameObject.activeInHierarchy).ToArray();
            foreach(var wall in walls)
            {
                var b=BoundsOf(wall.gameObject);int index=int.Parse(wall.name.Split('_').Last());
                // The old tangent and physical footprint remain authoritative; only the visual is replaced.
                var r=wall.GetComponentsInChildren<MeshRenderer>(true).First();var local=r.localBounds;
                float length=4.4f,thickness=1.35f,height=Mathf.Max(3.1f,b.size.y);
                var p=XZ(b.center);float y=BaseHeight(p,1.5f);
                HidePrevious(wall.gameObject);
                var go=Place(index%9==4?"WallBattered":"WallStraight","CityWall",new Vector3(p.x,y,p.y),wall.eulerAngles.y,new Vector3(length,height+.2f,thickness));
                if(index%12==0)
                {var at=go.transform.position+go.transform.right*2.05f;if(RoadGap(XZ(at))>8)Place("WallPillar_v002","CityPillar",at,wall.eulerAngles.y,new Vector3(1.3f,4.1f,1.3f));}
                if(index%37==0)Place("WallCap_v002","WallCoping",go.transform.position+Vector3.up*(height+.04f),wall.eulerAngles.y,new Vector3(4.4f,.35f,1.5f));
            }
            var towns=Resources.Load<VeldrathSettlementContent>("F9Settlements");
            for(int town=0;town<2;town++)
            {
                var centre=TownCentres[town];var route=roads.Routes.OrderBy(r=>r.Points.Min(p=>Vector2.Distance(XZ(p),centre))).First();
                int nearest=Enumerable.Range(1,route.Points.Length-1).OrderBy(i=>Mathf.Abs(Vector2.Distance(XZ(route.Points[i]),centre)-towns.BoundaryRadius(town))).First();
                var at=route.Points[nearest];var forward=Vector3.ProjectOnPlane(route.Points[nearest]-route.Points[nearest-1],Vector3.up).normalized;
                at=ground.At(XZ(at));float yaw=Quaternion.LookRotation(forward).eulerAngles.y;
                Place("WallGate","CityGateway",at-Vector3.up*.16f,yaw,new Vector3(14,7,2));
                var side=Quaternion.Euler(0,yaw,0)*Vector3.right;
                foreach(float sign in new[]{-1f,1f})AddBox("GatewayJamb",at+side*(sign*5.65f)+Vector3.up*2.9f,Quaternion.Euler(0,yaw,0),new Vector3(2.65f,5.8f,1.6f));
            }
        }
        static void BuildRelief(Scene scene)
        {
            var old=All<Transform>(scene).Where(t=>(t.name.StartsWith("NaturalOutcrop_")||t.name.StartsWith("EasternCoastRock_"))&&t.gameObject.activeInHierarchy).ToArray();
            foreach(var t in old)HidePrevious(t.gameObject,true);
            string[] families={"RockFlat","RockUpright","RockSplitCluster","RootRockBank","CliffSlope","CliffCorner","CliffStraight_v002","CliffShoreUndercut","MonumentRuinedArch","MonumentTerracedRuin"};
            var seeds=old.Where(t=>t.name.StartsWith("NaturalOutcrop_")).GroupBy(t=>t.name.Split('_')[1]).Select(g=>g.Aggregate(Vector2.zero,(sum,t)=>sum+XZ(t.position))/g.Count()).ToList();
            for(int i=0;i<families.Length;i++)
            {
                Vector2 chosen=default;bool found=false;
                foreach(var seed in seeds.Skip(i%Math.Max(1,seeds.Count)).Concat(seeds))
                {for(int attempt=0;attempt<32;attempt++){var p=seed+new Vector2(Mathf.Sin(attempt*2.4f)*attempt*1.5f,Mathf.Cos(attempt*1.7f)*attempt*1.5f);if(Safe(p,7)){chosen=p;found=true;break;}}if(found)break;}
                if(!found)throw new InvalidDataException("No safe retained regional site for "+families[i]);
                Natural(families[i],"RegionalRelief",chosen,i<4?6.5f:i<8?10:13,37+i*43);
                if(i==8)
                {
                    var at=chosen+new Vector2(8,4);if(!Safe(at,3))at=chosen+new Vector2(-8,-4);
                    Place("WallCorner_v002","RuinCorner",new Vector3(at.x,BaseHeight(at,1),at.y),72,new Vector3(2,3.5f,2),true);
                    Place("WallButtress_v002","RuinButtress",new Vector3(at.x+2,BaseHeight(at+Vector2.right*2,1),at.y),72,new Vector3(1.2f,3,1.4f),true);
                }
            }
            // Interlocking masses replace the previous picket-fence coast. No new land or continent.
            string[] coast={"MountainWide","CliffShoreUndercut","MountainSaddle","CliffCorner","MountainRidge","CliffStraight_v002","MountainWide"};
            var coastPoints=old.Where(t=>t.name.StartsWith("EasternCoastRock_")).OrderBy(t=>int.Parse(t.name.Split('_').Last())).Select(t=>XZ(t.position)).ToArray();
            if(coastPoints.Length<8)throw new InvalidDataException("Existing approved coastal corridor missing.");
            for(int i=0;i<coast.Length;i++)
            {
                var p=coastPoints[Mathf.RoundToInt(i*(coastPoints.Length-1f)/(coast.Length-1))];p.x-=i%2==0?3:9;p.y+=Mathf.Sin(i*1.9f)*4;
                if(!ground.RegionalSurface.TrySample(p,out _))p=coastPoints[Mathf.RoundToInt(i*(coastPoints.Length-1f)/(coast.Length-1))];
                Natural(coast[i],"CoastalRelief",p,new[]{32f,20f,26f,18f,34f,21f,28f}[i],16+i*39);
            }
            var anchor=new Vector2(595.2f,570.4f);var atAnchor=ground.At(anchor);
            Natural("TransitionCliffPass","ReservedFrontier",anchor+new Vector2(-10,8),20,105);
            Natural("TransitionCollapsedCauseway","ReservedFrontier",anchor+new Vector2(7,-4),17,112);
            Place("BridgeBankAbutment","OldQuay",atAnchor+new Vector3(5,-.35f,-12),22,new Vector3(6,3.2f,3.5f),true);
            Place("BridgePier_v002","OldQuayPier",atAnchor+new Vector3(10,-.4f,-12),22,new Vector3(1.5f,3.2f,1.5f),true);
            Place("BridgeRailModule_v002","OldQuayRail",atAnchor+new Vector3(3,2.7f,-12),22,new Vector3(4,1.1f,.35f));
        }
        [Serializable]sealed class PlacementReport {public string utc,scope;public int placements,sources,bridges;public string[] sourceIds;public StudioEnvironmentIntegration.BridgeFit[] fits;}
        static void WritePlacementReceipt(string id,StudioEnvironmentIntegration integration)
        {
            var report=new PlacementReport{utc=DateTime.UtcNow.ToString("O"),scope="Existing cumulative Veldrath scene; original bridges/colliders/river data, services and campaign IDs retained. Old visuals are recoverable. No new narrative or continent.",
                placements=integration.Placements.Length,sources=integration.Placements.Select(p=>p.SourceId).Distinct().Count(),bridges=integration.Bridges.Length,
                sourceIds=integration.Placements.Select(p=>p.SourceId).Distinct().OrderBy(s=>s).ToArray(),fits=integration.Bridges};
            File.WriteAllText(Doc+"/Runs/"+id+"-placements.json",JsonUtility.ToJson(report,true));
        }
        static void Verify(string id)
        {
            var scene=Open();var integration=All<StudioEnvironmentIntegration>(scene).Single();
            if(integration.Bridges.Length!=6||integration.Placements.Select(p=>p.SourceId).Distinct().Count()!=27)throw new InvalidDataException("Incomplete map integration.");
            foreach(var fit in integration.Bridges)if(fit.SourceTriangles>30000||fit.MaximumFloorError>.1f||fit.FloorChecks<10)throw new InvalidDataException("Unverified bridge fit "+fit.BridgeId);
            foreach(var p in integration.Placements)
            {if(p.Root==null||p.Root.transform.localScale!=Vector3.one||p.Triangles>30000)throw new InvalidDataException("Invalid placement "+p.SourceId);
             foreach(var r in p.Root.GetComponentsInChildren<MeshRenderer>())if(r.sharedMaterials.Any(m=>m==null||m.shader.name!="Universal Render Pipeline/Lit"))throw new InvalidDataException("Invalid URP material.");}
            WritePlacementReceipt(id,integration);
        }
    }
}
