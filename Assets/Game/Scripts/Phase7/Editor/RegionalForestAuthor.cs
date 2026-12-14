using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Exploration;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVeldrathAuthor
    {
        const string ForestFolder=Folder+"/ExteriorForest_v001";
        [Serializable]sealed class ForestReceipt
        {public string scope;public int trees,undergrowth,batches,colliders;public float bakeSeconds;public string[] reusedFamilies;}
        static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b)
        {var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.00001f,d.sqrMagnitude)));}
        static float RoadDistance(VeldrathRegionalRoadNetwork roads,Vector2 p)
        {float d=float.MaxValue;foreach(var r in roads.Routes)for(int i=1;i<r.Points.Length;i++)d=Mathf.Min(d,SegmentDistance(p,XZ(r.Points[i-1]),XZ(r.Points[i])));return d;}
        // Reserve the existing cartographic waterways; this does not build/discover a river.
        static List<Vector2[]> ReservedRiverLines()
        {
            var main=new[]{new Vector2(.70f,.95f),new Vector2(.66f,.8f),new Vector2(.63f,.63f),new Vector2(.52f,.49f),new Vector2(.40f,.34f),new Vector2(.34f,.25f),new Vector2(.43f,.12f),new Vector2(.40f,.03f)};
            var controls=new[]{main,new[]{new Vector2(.20f,.69f),new Vector2(.31f,.59f),main[2]},new[]{new Vector2(.88f,.69f),new Vector2(.80f,.59f),main[2]}};
            var paths=new List<Vector2[]>();foreach(var control in controls)
            {
                var points=new List<Vector2>{Physical(control[0])};
                for(int k=0;k<control.Length-1;k++)for(int s=1;s<=20;s++)
                {var a=control[Mathf.Max(0,k-1)];var b=control[k];var c=control[k+1];var d=control[Mathf.Min(control.Length-1,k+2)];float t=s/20f;points.Add(Physical(.5f*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)));}paths.Add(points.ToArray());
            }return paths;
        }
        static void BuildRegionalForest()
        {
            if(Directory.Exists(ForestFolder)||File.Exists("Assets/Game/Resources/F9RegionalForest.asset"))throw new IOException("Forest exists; inspect rather than reroll or duplicate.");
            for(int n=0;n<SceneManager.sceneCount;n++)if(SceneManager.GetSceneAt(n).isDirty)throw new InvalidOperationException("Preserve unsaved scenes first.");
            var scene=SceneManager.GetSceneByPath(PhaseSevenScenes.Reference);bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var ground=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VeldrathGround>(true)).Single();var grid=ground.RegionalSurface;
                var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");if(grid==null||roads==null||library==null)throw new InvalidOperationException("Shared ground, roads and foliage library required.");
                var rivers=ReservedRiverLines();var region=AtlasCatalogue.Load().Region("veldrath");var sites=region.sites.Where(s=>s.kind==AtlasSiteKind.City||s.kind==AtlasSiteKind.Dungeon).Select(s=>(position:Physical(s.uv),radius:s.kind==AtlasSiteKind.City?32f:24f)).ToArray();
                var treeIds=new[]{"DryTree","TwistedTree","WitheredTree","DryTreeB","TwistedTreeB"};var grassIds=new[]{"DryGrass","DarkGrass","DarkGrassB","WitheredFern","DarkShrubB"};var all=treeIds.Concat(grassIds).ToArray();
                foreach(var id in all)if(library.Find(id)?.Prefab==null)throw new InvalidDataException("Existing family missing: "+id);
                var random=new System.Random(94201);float Unit()=>(float)random.NextDouble();var placements=new List<VeldrathRegionalForest.Placement>();var occupied=new Dictionary<Vector2Int,List<Vector2>>();int trees=0,small=0;
                bool Place(Vector2 p,string family,bool solid)
                {
                    if(solid&&trees>=3500||!solid&&small>=12000||VeldrathRegionalTerrainGrid.InLegacy(p)||!grid.TrySample(p,out float y))return false;
                    // Keep the seam/F7 approaches, all authored portals/sources/NPC/city sites clear.
                    if(p.x> -58&&p.x<58&&p.y> -22&&p.y<110)return false;
                    foreach(var site in sites)if(Vector2.Distance(p,site.position)<site.radius)return false;
                    foreach(var path in rivers)for(int n=1;n<path.Length;n++)if(SegmentDistance(p,path[n-1],path[n])<14)return false;
                    float road=RoadDistance(roads,p);if(road<(solid?8.5f:3.9f))return false;
                    if(!grid.TrySample(p+Vector2.right,out float hx)||!grid.TrySample(p+Vector2.up,out float hz)||Mathf.Max(Mathf.Abs(y-hx),Mathf.Abs(y-hz))>Mathf.Tan(20*Mathf.Deg2Rad))return false;
                    if(solid)
                    {
                        var cell=new Vector2Int(Mathf.FloorToInt(p.x/7),Mathf.FloorToInt(p.y/7));
                        for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++)if(occupied.TryGetValue(cell+new Vector2Int(dx,dz),out var points)&&points.Any(q=>(q-p).sqrMagnitude<49))return false;
                        if(!occupied.TryGetValue(cell,out var list)){list=new List<Vector2>();occupied.Add(cell,list);}list.Add(p);trees++;
                    }else small++;
                    placements.Add(new VeldrathRegionalForest.Placement{Family=family,Position=new Vector3(p.x,y,p.y),Solid=solid});return true;
                }
                // Readable forest edges along the routes, then seeded interior coverage.
                foreach(var route in roads.Routes)for(int k=1;k<route.Points.Length;k++)
                {
                    var a=XZ(route.Points[k-1]);var b=XZ(route.Points[k]);var right=new Vector2(b.y-a.y,a.x-b.x).normalized;int count=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/9));
                    for(int n=0;n<count;n++)for(int side=-1;side<=1;side+=2)
                    {var p=Vector2.Lerp(a,b,(n+.5f)/count)+right*side*(9.5f+Unit()*3);Place(p,treeIds[random.Next(treeIds.Length)],true);}
                }
                for(float z=grid.Origin.y+8;z<grid.Origin.y+grid.CellsZ*grid.Step-8;z+=14)
                for(float x=grid.Origin.x+8;x<grid.Origin.x+grid.CellsX*grid.Step-8;x+=14)
                {var p=new Vector2(x+(Unit()-.5f)*8,z+(Unit()-.5f)*8);Place(p,treeIds[random.Next(treeIds.Length)],true);}
                // Small groups, no per-blade GameObjects and no fake harvestable props.
                foreach(var tree in placements.ToArray())for(int n=0;n<3;n++)
                {float angle=Unit()*Mathf.PI*2;var p=XZ(tree.Position)+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(1.6f+Unit()*2.5f);Place(p,grassIds[random.Next(grassIds.Length)],false);}
                foreach(var route in roads.Routes)for(int k=1;k<route.Points.Length;k++)
                {var a=XZ(route.Points[k-1]);var b=XZ(route.Points[k]);var right=new Vector2(b.y-a.y,a.x-b.x).normalized;int count=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/3));for(int n=0;n<count;n++)for(int side=-1;side<=1;side+=2)Place(Vector2.Lerp(a,b,(n+.5f)/count)+right*side*(4.8f+Unit()),grassIds[random.Next(grassIds.Length)],false);}
                var data=ScriptableObject.CreateInstance<VeldrathRegionalForest>();data.Placements=placements.ToArray();data.Validate();Directory.CreateDirectory(ForestFolder);AssetDatabase.Refresh();
                var meshes=new Dictionary<string,Mesh>();var materials=new Dictionary<string,Material>();
                foreach(var id in all)
                {
                    var e=library.Find(id);float ppu=e.Sprite.pixelsPerUnit,w=e.Sprite.rect.width/ppu,h=e.Sprite.rect.height/ppu,l=-e.Sprite.pivot.x/ppu,b=-e.Sprite.pivot.y/ppu;
                    var mesh=new Mesh{name=id+"RegionalQuad"};mesh.vertices=new[]{new Vector3(l,b,0),new Vector3(l+w,b,0),new Vector3(l,b+h,0),new Vector3(l+w,b+h,0)};mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};mesh.triangles=new[]{0,2,1,2,3,1};mesh.normals=Enumerable.Repeat(Vector3.back,4).ToArray();mesh.colors=Enumerable.Repeat(Color.white,4).ToArray();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,ForestFolder+"/"+id+".asset");meshes.Add(id,mesh);
                    var mat=new Material(e.Prefab.GetComponentInChildren<SpriteRenderer>().sharedMaterial){name=id+"RegionalInstanced",enableInstancing=true};mat.SetTexture("_MainTex",e.Sprite.texture);mat.SetFloat("_GpuBillboard",1);AssetDatabase.CreateAsset(mat,ForestFolder+"/"+id+".mat");materials.Add(id,mat);
                }
                var geometry=scene.GetRootGameObjects().Single(g=>g.name=="VeldrathGeometry");var root=new GameObject("VeldrathRegionalForest");root.transform.SetParent(geometry.transform,false);var treeRoot=new GameObject("TreeCollision");treeRoot.transform.SetParent(root.transform,false);
                foreach(var p in placements.Where(p=>p.Solid))
                {
                    var original=library.Find(p.Family).Prefab.GetComponent<CapsuleCollider>();if(original==null)throw new InvalidDataException("Existing trunk proxy missing.");var go=new GameObject("Trunk_"+treeRoot.transform.childCount);go.transform.SetParent(treeRoot.transform,false);go.transform.position=p.Position;go.isStatic=true;
                    var c=go.AddComponent<CapsuleCollider>();c.radius=original.radius;c.height=original.height;c.center=original.center;c.direction=original.direction;
                }
                var report=new ForestReceipt{trees=trees,undergrowth=small,colliders=treeRoot.transform.childCount,reusedFamilies=all,scope="Seeded existing F7 pixel foliage, batched in24m cells with maximum400 matrices, conservative path/site/river reservations. Original footprint/library/shader/terrain/navigation retained. New tree proxies and new navigation only. Requires motor, visual and performance verification; not final art, settlements, rivers, encounters or F9 closure."};
                foreach(bool solid in new[]{true,false})
                {
                    var batches=new List<VeldrathGrassBatch.Batch>();foreach(var group in placements.Where(p=>p.Solid==solid).GroupBy(p=>p.Family+":"+Mathf.FloorToInt(p.Position.x/24)+":"+Mathf.FloorToInt(p.Position.z/24)))
                    {
                        var list=group.ToArray();string id=list[0].Family;float width=library.Find(id).Sprite.bounds.size.x,height=library.Find(id).Sprite.bounds.size.y;var bounds=new Bounds(list[0].Position,Vector3.zero);
                        foreach(var p in list){bounds.Encapsulate(p.Position+new Vector3(width*.55f,height+.12f,width*.55f));bounds.Encapsulate(p.Position-new Vector3(width*.55f,.12f,width*.55f));}
                        for(int start=0;start<list.Length;start+=400)batches.Add(new VeldrathGrassBatch.Batch{Mesh=meshes[id],Material=materials[id],Matrices=list.Skip(start).Take(400).Select(p=>Matrix4x4.TRS(p.Position,Quaternion.identity,Vector3.one)).ToArray(),Bounds=bounds});
                    }
                    var go=new GameObject(solid?"TreeInstances":"UndergrowthInstances");go.transform.SetParent(root.transform,false);var renderer=go.AddComponent<VeldrathGrassBatch>();renderer.Batches=batches.ToArray();renderer.RenderDistance=solid?100:42;renderer.Shadows=solid?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;report.batches+=batches.Count;
                }
                AssetDatabase.CreateAsset(data,"Assets/Game/Resources/F9RegionalForest.asset");var nav=geometry.GetComponent<NavMeshSurface>();float began=Time.realtimeSinceStartup;nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();if(nav.navMeshData==null)throw new InvalidDataException("Forest navigation failed.");AssetDatabase.CreateAsset(nav.navMeshData,ForestFolder+"/ForestNavigation.asset");report.bakeSeconds=Time.realtimeSinceStartup-began;
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Evidence+"/RegionalForestAuthor.json",JsonUtility.ToJson(report,true));
            }
            finally{if(opened&&scene.isLoaded)EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
