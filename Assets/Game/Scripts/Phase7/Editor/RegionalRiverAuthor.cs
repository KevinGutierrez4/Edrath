using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    // Versioned authoring in the existing campaign. No package, camera or URP setup changes.
    public static class RegionalRiverAuthor
    {
        static string Folder="Assets/Game/Data/Phase9Veldrath/WaterAndBridges_v001";
        const string Evidence="Docs/Phase9/Evidence/FreeImplementation_20261121_01";
        [Serializable]sealed class Profile { public ArmProfile[] profiles; }
        [Serializable]sealed class ArmProfile { public string branch;public WaterSample[] samples; }
        [Serializable]sealed class WaterSample { public float[] xz;public float water; }
        [Serializable]sealed class CrossingPlan { public Crossing[] crossings; }
        [Serializable]sealed class Crossing { public string road;public float[] xz; }
        [Serializable]sealed class Receipt { public bool success;public string error,utc;public int arms,bridges,cells,changedChunks,reanchoredPlants;public float maxWaterIntrusion,seconds; }
        static readonly List<Vector3> vertices=new List<Vector3>();
        static readonly List<Vector2> uvs=new List<Vector2>();
        static readonly List<int> triangles=new List<int>();
        static void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});uvs.AddRange(new[]{new Vector2(a.x,a.z)/2.4f,new Vector2(b.x,b.z)/2.4f,new Vector2(c.x,c.z)/2.4f,new Vector2(d.x,d.z)/2.4f});triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
        static float Original(VeldrathRegionalTerrainGrid grid,Vector2 p)
        {
            var g=(p-grid.Origin)/grid.Step;int x=Mathf.Clamp(Mathf.FloorToInt(g.x),0,grid.CellsX-1),z=Mathf.Clamp(Mathf.FloorToInt(g.y),0,grid.CellsZ-1);float u=g.x-x,v=g.y-z;
            float a=grid.Height(x,z),b=grid.Height(x,z+1),c=grid.Height(x+1,z+1),d=grid.Height(x+1,z);
            return v>=u?(1-v)*a+(v-u)*b+u*c:(1-u)*a+v*c+(u-v)*d;
        }
        static void FreshMesh(Mesh mesh)
        {vertices.Clear();uvs.Clear();triangles.Clear();}
        public static void Build()
        {
            var result=new Receipt{utc=DateTime.UtcNow.ToString("O")};float began=Time.realtimeSinceStartup;
            Directory.CreateDirectory(Evidence);
            try{BuildContent(result);result.success=true;}
            catch(Exception ex){result.error=ex.ToString();Debug.LogException(ex);}
            result.seconds=Time.realtimeSinceStartup-began;
            File.WriteAllText(Evidence+"/WaterAuthor01.json",JsonUtility.ToJson(result,true));
            if(Application.isBatchMode)EditorApplication.Exit(result.success?0:1);
        }
        public static void RepairBridgeLandings()
        {
            var receipt=new Receipt{utc=DateTime.UtcNow.ToString("O")};
            try
            {
                var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);
                var ground=Object.FindAnyObjectByType<VeldrathGround>();var net=ground.RegionalSurface.RiverTerrain;
                Folder="Assets/Game/Data/Phase9Veldrath/BridgeLandings_v002";if(Directory.Exists(Folder))throw new IOException("Fresh landing repair output required.");Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
                var geometry=scene.GetRootGameObjects().Single(g=>g.name=="VeldrathGeometry");
                // These are this task's six unapproved bridge candidates, backed up
                // with the scene before repair. No preserved F7 object is removed.
                for(int i=1;i<=6;i++){var old=GameObject.Find("VeldrathBridge_"+i);if(old==null)throw new InvalidOperationException("Bridge candidate missing.");Object.DestroyImmediate(old);}
                BuildBridges(net,Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads"),geometry.transform);
                Physics.SyncTransforms();var nav=geometry.GetComponent<NavMeshSurface>();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/BridgeNavigation.asset");net.Validate();EditorUtility.SetDirty(net);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);receipt.success=true;receipt.bridges=6;
            }
            catch(Exception ex){receipt.error=ex.ToString();Debug.LogException(ex);}
            File.WriteAllText(Evidence+"/BridgeLandingRepair02.json",JsonUtility.ToJson(receipt,true));if(Application.isBatchMode)EditorApplication.Exit(receipt.success?0:1);
        }
        static void BuildContent(Receipt receipt)
        {
            if(Directory.Exists(Folder))throw new IOException("Preserve existing water author output; do not rebuild over it.");
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);
            var geometry=scene.GetRootGameObjects().Single(g=>g.name=="VeldrathGeometry");
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var original=ground.RegionalSurface;
            if(original==null||original.RiverTerrain!=null)throw new InvalidOperationException("An unmodified regional surface is required.");
            var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");roads.Validate();
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var net=ScriptableObject.CreateInstance<VeldrathRiverNetwork>();net.OriginalGrid=original;
            var plan=JsonUtility.FromJson<Profile>(File.ReadAllText("Docs/Phase9/Evidence/RegionalRiverProfilePlan_20261120_01.json"));
            net.Arms=plan.profiles.Select(a=>new VeldrathRiverNetwork.Arm{Id=a.branch,Points=a.samples.Select(p=>new Vector3(p.xz[0],p.water,p.xz[1])).ToArray()}).ToArray();
            var patches=new List<VeldrathRiverNetwork.TerrainCell>();
            for(int z=0;z<original.CellsZ;z++)for(int x=0;x<original.CellsX;x++)
            {
                if(!original.IsLand(x,z)||original.LegacyCell(x,z)||original.SeamCell(x,z))continue;
                var centre=original.VertexXZ(x,z)+Vector2.one*2;
                if(!net.Nearest(centre,out var water,out float distance)||distance>38)continue;
                var values=new float[25];bool changed=false;
                for(int iz=0;iz<5;iz++)for(int ix=0;ix<5;ix++)
                {var p=original.VertexXZ(x,z)+new Vector2(ix,iz);float before=Original(original,p);float after=net.CarvedHeight(p,before);values[iz*5+ix]=after;changed|=after<before-.0001f;}
                if(changed)patches.Add(new VeldrathRiverNetwork.TerrainCell{X=x,Z=z,Heights=values});
            }
            net.TerrainCells=patches.ToArray();net.Invalidate();
            AssetDatabase.CreateAsset(net,Folder+"/RiverNetwork.asset");
            var grid=Object.Instantiate(original);grid.name="RegionalRiverTerrainGrid";grid.RiverTerrain=net;
            grid.Heights=(float[])original.Heights.Clone();
            for(int z=0;z<=grid.CellsZ;z++)for(int x=0;x<=grid.CellsX;x++)
            {var p=grid.VertexXZ(x,z);grid.Heights[z*(grid.CellsX+1)+x]=net.CarvedHeight(p,original.Height(x,z));}
            AssetDatabase.CreateAsset(grid,Folder+"/RegionalRiverTerrainGrid.asset");ground.RegionalSurface=grid;EditorUtility.SetDirty(ground);
            var patchLookup=patches.ToDictionary(c=>c.Z*grid.CellsX+c.X);
            foreach(var filter in geometry.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.StartsWith("RegionalSurface_outer_")))
            {
                var source=filter.sharedMesh;var old=source.vertices;var indices=source.GetTriangles(0);bool touches=false;
                for(int i=0;i<indices.Length;i+=6){var p=VeldrathRiverNetwork.XZ(old[indices[i]]);int x=Mathf.RoundToInt((p.x-grid.Origin.x)/grid.Step),z=Mathf.RoundToInt((p.y-grid.Origin.y)/grid.Step);if(patchLookup.ContainsKey(z*grid.CellsX+x)){touches=true;break;}}
                if(!touches)continue;FreshMesh(source);
                for(int i=0;i<indices.Length;i+=6)
                {
                    var a=old[indices[i]];var b=old[indices[i+1]];var c=old[indices[i+2]];var d=old[indices[i+5]];
                    int x=Mathf.RoundToInt((a.x-grid.Origin.x)/grid.Step),z=Mathf.RoundToInt((a.z-grid.Origin.y)/grid.Step);
                    if(patchLookup.TryGetValue(z*grid.CellsX+x,out var patch))
                    {
                        Vector3 P(int ix,int iz)=>new Vector3(a.x+ix,patch.Heights[iz*5+ix],a.z+iz);
                        for(int iz=0;iz<4;iz++)for(int ix=0;ix<4;ix++)Quad(P(ix,iz),P(ix,iz+1),P(ix+1,iz+1),P(ix+1,iz));
                    }
                    else Quad(a,b,c,d);
                }
                var floors=triangles.ToArray();triangles.Clear();var cliffIndices=source.GetTriangles(1);
                for(int i=0;i<cliffIndices.Length;i+=3)
                {
                    var a=old[cliffIndices[i]];var b=old[cliffIndices[i+1]];var c=old[cliffIndices[i+2]];var mid=(a+b+c)/3;
                    if(net.Nearest(VeldrathRiverNetwork.XZ(mid),out _,out float gap)&&gap<net.WaterHalfWidth+1)continue;
                    int n=vertices.Count;foreach(var v in new[]{a,b,c}){float delta=net.CarvedHeight(VeldrathRiverNetwork.XZ(v),Original(original,VeldrathRiverNetwork.XZ(v)))-Original(original,VeldrathRiverNetwork.XZ(v));vertices.Add(v+Vector3.up*delta);uvs.Add(VeldrathRiverNetwork.XZ(v)/2.4f);}triangles.AddRange(new[]{n,n+1,n+2});
                }
                var mesh=new Mesh{name=source.name+"_River",indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.subMeshCount=2;mesh.SetTriangles(floors,0);mesh.SetTriangles(triangles,1);mesh.RecalculateNormals();mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,Folder+"/"+mesh.name+".asset");filter.sharedMesh=mesh;filter.GetComponent<MeshCollider>().sharedMesh=mesh;receipt.changedChunks++;
            }
            BuildBridges(net,roads,geometry.transform);
            BuildWater(net,geometry.transform);
            // Preserve all families and X/Z. Only replace vertical positions where the new bank actually cuts ground.
            var forest=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");
            foreach(var p in forest.Placements)if(grid.TrySample(VeldrathRiverNetwork.XZ(p.Position),out float height)&&Mathf.Abs(height-p.Position.y)>.001f){p.Position.y=height;receipt.reanchoredPlants++;}
            EditorUtility.SetDirty(forest);
            foreach(var t in geometry.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Trunk_")))if(grid.TrySample(VeldrathRiverNetwork.XZ(t.position),out float h))t.position=new Vector3(t.position.x,h,t.position.z);
            foreach(var batcher in geometry.GetComponentsInChildren<VeldrathGrassBatch>(true).Where(b=>b.name=="TreeInstances"||b.name=="UndergrowthInstances"))
            {foreach(var batch in batcher.Batches){var bounds=batch.Bounds;for(int i=0;i<batch.Matrices.Length;i++){var m=batch.Matrices[i];var p=new Vector2(m.m03,m.m23);if(grid.TrySample(p,out float h)){m.m13=h;batch.Matrices[i]=m;bounds.Encapsulate(new Vector3(p.x,h,p.y));}}batch.Bounds=bounds;}EditorUtility.SetDirty(batcher);}
            net.Validate();
            // A new bake sees bank and deck colliders; old navigation asset is retained.
            Physics.SyncTransforms();var nav=geometry.GetComponent<NavMeshSurface>();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();
            if(nav.navMeshData==null)throw new InvalidOperationException("River navigation bake failed.");AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/RiverNavigation.asset");
            receipt.arms=net.Arms.Length;receipt.bridges=net.Bridges.Length;receipt.cells=net.TerrainCells.Length;
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        static Vector3 Along(VeldrathRegionalRoadNetwork.Route road,float at)
        {
            float cursor=0;for(int i=1;i<road.Points.Length;i++){float d=Vector3.Distance(road.Points[i-1],road.Points[i]);if(cursor+d>=at)return Vector3.Lerp(road.Points[i-1],road.Points[i],Mathf.Clamp01((at-cursor)/d));cursor+=d;}return road.Points.Last();
        }
        static Material Mat(string name,Color color)
        {var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.08f);AssetDatabase.CreateAsset(m,Folder+"/"+name+".mat");return m;}
        static void Beam(Transform parent,string name,Vector3 a,Vector3 b,float width,Material material,bool collide=false)
        {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.position=(a+b)*.5f;go.transform.rotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);go.transform.localScale=new Vector3(width,Vector3.Distance(a,b),width);go.GetComponent<Renderer>().sharedMaterial=material;if(!collide)Object.DestroyImmediate(go.GetComponent<Collider>());go.isStatic=true;}
        static void BuildBridges(VeldrathRiverNetwork net,VeldrathRegionalRoadNetwork roads,Transform geometry)
        {
            var plan=JsonUtility.FromJson<CrossingPlan>(File.ReadAllText("Docs/Phase9/Evidence/RegionalWaterPlan_20261120_01.json"));if(plan.crossings.Length!=6)throw new InvalidDataException("Six approved crossings required.");
            var wood=Mat("WeatheredBridgeTimber",new Color(.19f,.145f,.105f));var stone=Mat("BridgeFoundationStone",new Color(.19f,.225f,.21f));var all=new List<VeldrathRiverNetwork.Bridge>();
            for(int index=0;index<6;index++)
            {
                var crossing=plan.crossings[index];var road=roads.Routes.Single(r=>r.Id==crossing.road);var centre=new Vector2(crossing.xz[0],crossing.xz[1]);float at=0,best=float.MaxValue,cursor=0;
                for(int i=1;i<road.Points.Length;i++){var a=road.Points[i-1];var b=road.Points[i];var d=VeldrathRiverNetwork.XZ(b-a);float t=Mathf.Clamp01(Vector2.Dot(centre-VeldrathRiverNetwork.XZ(a),d)/d.sqrMagnitude);float gap=Vector2.Distance(centre,VeldrathRiverNetwork.XZ(Vector3.Lerp(a,b,t)));if(gap<best){best=gap;at=cursor+Vector3.Distance(a,b)*t;}cursor+=Vector3.Distance(a,b);}
                Vector3 PhysicalRoad(float distance){var p=Along(road,distance);p.y=Original(net.OriginalGrid,VeldrathRiverNetwork.XZ(p));return p;}
                bool Cut(float distance){var p=PhysicalRoad(distance);return net.CarvedHeight(VeldrathRiverNetwork.XZ(p),p.y)<p.y-.01f;}
                float start=at,end=at;while(start>0&&Cut(start))start-=.5f;while(end<road.Length&&Cut(end))end+=.5f;start=Mathf.Max(0,start-4);end=Mathf.Min(road.Length,end+4);
                var left=new List<Vector3>();var right=new List<Vector3>();
                int sections=Mathf.CeilToInt((end-start)/.5f);
                for(int section=0;section<=sections;section++){float d=Mathf.Lerp(start,end,section/(float)sections);var p=PhysicalRoad(d);var dir=(Along(road,Mathf.Min(road.Length,d+.15f))-Along(road,Mathf.Max(0,d-.15f))).normalized;var side=new Vector3(-dir.z,0,dir.x).normalized;left.Add(p+side*3+Vector3.up*.055f);right.Add(p-side*3+Vector3.up*.055f);}
                var bridge=new VeldrathRiverNetwork.Bridge{Id="veldrath.bridge."+(index+1),RoadId=road.Id,CentreXZ=centre,Width=6,Length=end-start,Left=left.ToArray(),Right=right.ToArray()};all.Add(bridge);
                var root=new GameObject("VeldrathBridge_"+(index+1));root.transform.SetParent(geometry,false);FreshMesh(null);
                for(int i=1;i<left.Count;i++)Quad(left[i-1],left[i],right[i],right[i-1]);
                var mesh=new Mesh{name=root.name+"_Deck"};mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/"+mesh.name+".asset");root.AddComponent<MeshFilter>().sharedMesh=mesh;root.AddComponent<MeshRenderer>().sharedMaterial=wood;root.AddComponent<MeshCollider>().sharedMesh=mesh;root.isStatic=true;
                // Rails stand outside the six-metre deck. Cross-ties, uprights and foundations give depth without blocking movement.
                for(int i=0;i<left.Count;i+=4)
                {
                    foreach(var p in new[]{left[i],right[i]}){Beam(root.transform,"RailUpright",p,p+Vector3.up*.95f,.14f,wood);float bed=net.CarvedHeight(VeldrathRiverNetwork.XZ(p),Original(net.OriginalGrid,VeldrathRiverNetwork.XZ(p)));if(p.y-bed>.3f)Beam(root.transform,"Foundation",new Vector3(p.x,bed-.2f,p.z),p-Vector3.up*.1f,.36f,stone);}
                    Beam(root.transform,"DeckCrossTie",left[i]-Vector3.up*.12f,right[i]-Vector3.up*.12f,.15f,wood);
                    int j=Mathf.Min(i+4,left.Count-1);if(j>i)foreach(var pair in new[]{(left[i],left[j]),(right[i],right[j])})Beam(root.transform,"TimberRail",pair.Item1+Vector3.up*.8f,pair.Item2+Vector3.up*.8f,.13f,wood,true);
                }
                CombineDetails(root.transform,wood);CombineDetails(root.transform,stone);
            }
            net.Bridges=all.ToArray();EditorUtility.SetDirty(net);
        }
        static void CombineDetails(Transform root,Material material)
        {
            var parts=root.GetComponentsInChildren<MeshFilter>().Where(f=>f.transform!=root&&f.GetComponent<MeshRenderer>()!=null&&f.GetComponent<MeshRenderer>().sharedMaterial==material).ToArray();if(parts.Length==0)return;
            var combined=new Mesh{name=root.name+"_"+material.name,indexFormat=IndexFormat.UInt32};combined.CombineMeshes(parts.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=root.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray());
            AssetDatabase.CreateAsset(combined,Folder+"/"+combined.name+".asset");var go=new GameObject(material.name+"Details");go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=combined;go.AddComponent<MeshRenderer>().sharedMaterial=material;go.isStatic=true;
            foreach(var part in parts){Object.DestroyImmediate(part.GetComponent<MeshRenderer>());Object.DestroyImmediate(part);}
        }
        static void BuildWater(VeldrathRiverNetwork net,Transform geometry)
        {
            var shader=Shader.Find("Edrath/VeldrathRiverWater");if(shader==null)throw new InvalidDataException("Original free URP river shader failed to import.");var material=new Material(shader){name="VeldrathColdRiver"};AssetDatabase.CreateAsset(material,Folder+"/VeldrathColdRiver.mat");
            foreach(var arm in net.Arms)
            {
                FreshMesh(null);float length=0;
                for(int i=1;i<arm.Points.Length;i++)
                {
                    var a=arm.Points[i-1];var b=arm.Points[i];var dir=VeldrathRiverNetwork.XZ(b-a).normalized;var side=new Vector3(-dir.y,0,dir.x)*net.WaterHalfWidth;int n=vertices.Count;
                    vertices.AddRange(new[]{a+side,b+side,b-side,a-side});float next=length+Vector3.Distance(a,b);uvs.AddRange(new[]{new Vector2(length,0),new Vector2(next,0),new Vector2(next,1),new Vector2(length,1)});triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});length=next;
                }
                var mesh=new Mesh{name="River_"+arm.Id,indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/"+mesh.name+".asset");var root=new GameObject(mesh.name);root.transform.SetParent(geometry,false);root.layer=4;root.AddComponent<MeshFilter>().sharedMesh=mesh;root.AddComponent<MeshRenderer>().sharedMaterial=material;root.isStatic=true;
            }
        }
    }
}
