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
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVeldrathAuthor
    {
        const string SurfaceFolder=Folder+"/ExteriorSurface_v002";
        [Serializable]sealed class SurfaceReceipt
        {public string scope;public bool passed;public int cells,chunks,triangles,anchors;public float maxSeamError,maxSampleSlope,bakeSeconds;}
        static bool InCoast(Vector2[] coast,Vector2 p)
        {
            bool inside=false;
            for(int i=0,j=coast.Length-1;i<coast.Length;j=i++)
                if((coast[i].y>p.y)!=(coast[j].y>p.y)&&p.x<(coast[j].x-coast[i].x)*(p.y-coast[i].y)/(coast[j].y-coast[i].y)+coast[i].x)inside=!inside;
            return inside;
        }
        static Vector2 RegionUV(Vector2 p)=>AtlasCatalogue.ReferenceToUV(p);
        public static Vector2 Physical(Vector2 uv)=>new Vector2((uv.x-.24f)*960,44+(uv.y-.36f)*1120);
        static float RegionalHeight(Vector2 p,Terrain original)
        {
            var uv=RegionUV(p);float Peak(float x,float y,float spread)=>Mathf.Exp(-(uv-new Vector2(x,y)).sqrMagnitude/(spread*spread));
            float rim=Mathf.SmoothStep(0,1,Mathf.Clamp01((.49f-Vector2.Distance(uv,Vector2.one*.5f))*12));
            // G2's two Veldrath ridges; physical altitude is a technical metric, no narrative km.
            float regional=(.8f+rim*(.6f+Peak(.64f,.72f,.13f)*7+Peak(.36f,.71f,.1f)*4+Mathf.PerlinNoise(uv.x*13,uv.y*13)*1.5f))*2;
            var nearest=new Vector2(Mathf.Clamp(p.x,-48,48),Mathf.Clamp(p.y,-12,100));float distance=Vector2.Distance(p,nearest);
            float preserved=original.SampleHeight(new Vector3(nearest.x,0,nearest.y))+original.transform.position.y;
            return Mathf.Lerp(preserved,regional,Mathf.SmoothStep(0,1,Mathf.Clamp01(distance/36)));
        }
        static void BuildRegionalSurface(Receipt receipt)
        {
            if(Directory.Exists(SurfaceFolder))throw new IOException("Regional surface already exists; preserve and inspect.");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scenes first.");
            var scene=SceneManager.GetSceneByPath(PhaseSevenScenes.Reference);bool opened=!scene.isLoaded;
            if(opened)scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var ground=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VeldrathGround>(true)).Single();
                if(ground.RegionalSurface!=null)throw new InvalidOperationException("Do not duplicate existing physical extension.");
                var geometry=scene.GetRootGameObjects().Single(g=>g.name=="VeldrathGeometry");var surface=geometry.GetComponent<NavMeshSurface>();
                if(surface==null||ground.Ground==null)throw new InvalidOperationException("Preserved terrain/navigation required.");
                var original=ground.Ground;var catalogue=AtlasCatalogue.Load();var region=catalogue.Region("veldrath");
                Directory.CreateDirectory(SurfaceFolder);Directory.CreateDirectory(SurfaceFolder+"/Chunks");AssetDatabase.Refresh();
                var grid=ScriptableObject.CreateInstance<VeldrathRegionalTerrainGrid>();
                grid.Heights=new float[(grid.CellsX+1)*(grid.CellsZ+1)];grid.Land=new bool[grid.CellsX*grid.CellsZ];
                for(int z=0;z<=grid.CellsZ;z++)for(int x=0;x<=grid.CellsX;x++)grid.Heights[z*(grid.CellsX+1)+x]=RegionalHeight(grid.VertexXZ(x,z),original);
                for(int z=0;z<grid.CellsZ;z++)for(int x=0;x<grid.CellsX;x++)
                {var p=grid.VertexXZ(x,z)+Vector2.one*(grid.Step*.5f);grid.Land[z*grid.CellsX+x]=VeldrathRegionalTerrainGrid.InLegacy(p)||InCoast(region.coast,RegionUV(p));}
                var seam=new float[(grid.SeamCellsX+1)*(grid.SeamCellsZ+1)];
                for(int z=0;z<=grid.SeamCellsZ;z++)for(int x=0;x<=grid.SeamCellsX;x++)
                {
                    var p=grid.SeamVertexXZ(x,z);if(!grid.TrySample(p,out float coarse))throw new InvalidDataException("Dense seam outside land.");
                    var nearest=new Vector2(Mathf.Clamp(p.x,-48,48),Mathf.Clamp(p.y,-12,100));float weight=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(Vector2.Distance(p,nearest)/8));
                    seam[z*(grid.SeamCellsX+1)+x]=Mathf.Lerp(coarse,RegionalHeight(p,original),weight);
                }
                grid.SeamHeights=seam;grid.Validate();AssetDatabase.CreateAsset(grid,SurfaceFolder+"/RegionalTerrainGrid.asset");
                var report=new SurfaceReceipt{scope="Initial physical exterior in existing Reference, G2 coastline approximated at4m cells with central terrain hole. Shared original terrain/camera/motor. New navigation asset, original navigation retained. Roads/river/vegetation/POI interactions/doors/discovery/finish/full journeys pending."};
                for(int edge=0;edge<4;edge++)for(int i=0;i<=448;i++)
                {
                    float t=i/448f;var p=edge==0?new Vector2(-48,Mathf.Lerp(-12,100,t)):edge==1?new Vector2(48,Mathf.Lerp(-12,100,t)):edge==2?new Vector2(Mathf.Lerp(-48,48,t),-12):new Vector2(Mathf.Lerp(-48,48,t),100);
                    var outside=p+(edge==0?Vector2.left:edge==1?Vector2.right:edge==2?Vector2.down:Vector2.up)*.01f;
                    if(!grid.TrySample(outside,out float y))throw new InvalidDataException("Unconnected F7 border: "+p);
                    float actual=original.SampleHeight(new Vector3(p.x,0,p.y))+original.transform.position.y;report.maxSeamError=Mathf.Max(report.maxSeamError,Mathf.Abs(actual-y));
                }
                if(report.maxSeamError>.12f)throw new InvalidDataException("Regional seam exceeds motor-safe step budget: "+report.maxSeamError);
                var root=new GameObject("VeldrathRegionalSurface");root.transform.SetParent(geometry.transform,false);
                var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)throw new InvalidOperationException("Existing URP Lit required.");
                var soil=new Material(shader){name="RegionalForestFloor"};soil.SetTexture("_BaseMap",original.terrainData.terrainLayers[0].diffuseTexture);soil.SetFloat("_Smoothness",0);soil.SetColor("_BaseColor",Color.white);
                AssetDatabase.CreateAsset(soil,SurfaceFolder+"/RegionalForestFloor.mat");
                var cliff=new Material(shader){name="RegionalCoastCliff"};cliff.SetColor("_BaseColor",new Color(.24f,.27f,.25f));cliff.SetFloat("_Smoothness",0);AssetDatabase.CreateAsset(cliff,SurfaceFolder+"/RegionalCoastCliff.mat");
                void BuildChunks(int cellsX,int cellsZ,Func<int,int,Vector3> V,Func<int,int,bool> floorCell,bool coastline,string prefix)
                {
                for(int cz=0;cz<cellsZ;cz+=16)for(int cx=0;cx<cellsX;cx+=16)
                {
                    var vertices=new List<Vector3>();var uvs=new List<Vector2>();var floors=new List<int>();var cliffs=new List<int>();
                    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,List<int> into,bool doubleSided=false)
                    {
                        int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});uvs.AddRange(new[]{new Vector2(a.x,a.z)/2.4f,new Vector2(b.x,b.z)/2.4f,new Vector2(c.x,c.z)/2.4f,new Vector2(d.x,d.z)/2.4f});
                        into.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                        if(doubleSided)
                        {
                            int back=vertices.Count;vertices.AddRange(new[]{d,c,b,a});uvs.AddRange(new[]{new Vector2(d.x,d.z)/2.4f,new Vector2(c.x,c.z)/2.4f,new Vector2(b.x,b.z)/2.4f,new Vector2(a.x,a.z)/2.4f});
                            into.AddRange(new[]{back,back+1,back+2,back,back+2,back+3});
                        }
                    }
                    for(int z=cz;z<Mathf.Min(cz+16,cellsZ);z++)for(int x=cx;x<Mathf.Min(cx+16,cellsX);x++)
                    {
                        if(!floorCell(x,z))continue;
                        var a=V(x,z);var b=V(x,z+1);var c=V(x+1,z+1);var d=V(x+1,z);Quad(a,b,c,d,floors);report.cells++;
                        float step=coastline?grid.Step:grid.SeamStep;
                        report.maxSampleSlope=Mathf.Max(report.maxSampleSlope,Mathf.Atan(Mathf.Max(Mathf.Abs(a.y-b.y),Mathf.Abs(a.y-d.y))/step)*Mathf.Rad2Deg);
                        void Coast(Vector3 start,Vector3 end){Quad(start-Vector3.up*4,end-Vector3.up*4,end+Vector3.up*.8f,start+Vector3.up*.8f,cliffs,true);}
                        if(coastline){if(!grid.IsLand(x-1,z))Coast(a,b);if(!grid.IsLand(x+1,z))Coast(c,d);if(!grid.IsLand(x,z-1))Coast(d,a);if(!grid.IsLand(x,z+1))Coast(b,c);}
                    }
                    if(floors.Count==0)continue;
                    var mesh=new Mesh{name="RegionalSurface_"+prefix+"_"+cx+"_"+cz};mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.subMeshCount=2;mesh.SetTriangles(floors,0);mesh.SetTriangles(cliffs,1);mesh.RecalculateNormals();mesh.RecalculateBounds();
                    AssetDatabase.CreateAsset(mesh,SurfaceFolder+"/Chunks/"+mesh.name+".asset");
                    var chunk=new GameObject(mesh.name);chunk.transform.SetParent(root.transform,false);chunk.isStatic=true;chunk.AddComponent<MeshFilter>().sharedMesh=mesh;
                    chunk.AddComponent<MeshRenderer>().sharedMaterials=new[]{soil,cliff};chunk.AddComponent<MeshCollider>().sharedMesh=mesh;report.chunks++;report.triangles+=(floors.Count+cliffs.Count)/3;
                }
                }
                BuildChunks(grid.CellsX,grid.CellsZ,(x,z)=>{var p=grid.VertexXZ(x,z);return new Vector3(p.x,grid.Height(x,z),p.y);},(x,z)=>grid.IsLand(x,z)&&!grid.LegacyCell(x,z)&&!grid.SeamCell(x,z),true,"outer");
                BuildChunks(grid.SeamCellsX,grid.SeamCellsZ,(x,z)=>{var p=grid.SeamVertexXZ(x,z);return new Vector3(p.x,grid.SeamHeights[z*(grid.SeamCellsX+1)+x],p.y);},(x,z)=>!VeldrathRegionalTerrainGrid.InLegacy(grid.SeamVertexXZ(x,z)+Vector2.one*(grid.SeamStep*.5f)),false,"seam");
                foreach(var site in region.sites.Where(s=>s.kind==AtlasSiteKind.Dungeon||s.kind==AtlasSiteKind.City))
                {
                    var p=Physical(site.uv);if(!grid.TrySample(p,out float y))throw new InvalidDataException("Approved G2 site outside physical land: "+site.id);
                    var anchor=new GameObject("RegionalSite_"+site.id);anchor.transform.SetParent(root.transform,false);anchor.transform.position=new Vector3(p.x,y,p.y);report.anchors++;
                }
                ground.RegionalSurface=grid;EditorUtility.SetDirty(ground);
                float started=Time.realtimeSinceStartup;surface.RemoveData();surface.navMeshData=null;surface.BuildNavMesh();
                if(surface.navMeshData==null)throw new InvalidDataException("Regional navigation failed.");AssetDatabase.CreateAsset(surface.navMeshData,SurfaceFolder+"/RegionalNavigation.asset");report.bakeSeconds=Time.realtimeSinceStartup-started;
                EditorUtility.SetDirty(grid);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                report.passed=true;receipt.floorCells=report.cells;
                File.WriteAllText(Evidence+"/RegionalSurfaceAuthor.json",JsonUtility.ToJson(report,true));
            }
            finally{if(opened&&scene.isLoaded)EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
