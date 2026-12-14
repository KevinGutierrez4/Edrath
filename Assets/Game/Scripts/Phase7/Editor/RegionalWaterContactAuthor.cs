using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVisualCorrectionAuthor
    {
        public static void WaterContact()
        {
            Saved();string folder=Folder+"/WaterContact";if(Directory.Exists(folder))throw new IOException("Preserve water contact revision.");var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);var ground=All<VeldrathGround>(scene).Single();var net=ground.RegionalSurface.RiverTerrain;Directory.CreateDirectory(folder);AssetDatabase.Refresh();
                var water=All<MeshRenderer>(scene).Where(r=>r.gameObject.activeInHierarchy&&r.name.StartsWith("River_")).ToArray();if(water.Length!=4)throw new InvalidDataException("Preserve four river arms.");foreach(var r in water)r.shadowCastingMode=ShadowCastingMode.Off;
                var v=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
                float Field(Vector2 p){if(!net.Nearest(p,out _,out float gap))return 10;return gap-(5.5f+.35f*Mathf.PerlinNoise(p.x*.05f,p.y*.05f));}
                void Emit(Vector2 a,Vector2 b,Vector2 c)
                {
                    if(!ground.RegionalSurface.TrySample(a,out _)||!ground.RegionalSurface.TrySample(b,out _)||!ground.RegionalSurface.TrySample(c,out _))return;
                    var input=new[]{a,b,c};var values=input.Select(Field).ToArray();var polygon=new List<Vector2>();var previous=input[2];float pv=values[2];
                    for(int i=0;i<3;i++){var current=input[i];float cv=values[i];if((cv<0)!=(pv<0))polygon.Add(Vector2.LerpUnclamped(previous,current,pv/(pv-cv)));if(cv<0)polygon.Add(current);previous=current;pv=cv;}
                    if(polygon.Count<3)return;int n=v.Count;foreach(var p in polygon){if(!ground.RegionalSurface.TrySample(p,out float h))throw new InvalidDataException("Sediment cannot leave existing land.");v.Add(new Vector3(p.x,h+.006f,p.y));uv.Add(p/2.8f);}for(int i=1;i<polygon.Count-1;i++){float area=Cross(polygon[i]-polygon[0],polygon[i+1]-polygon[0]);if(Mathf.Abs(area)<.00001f)continue;if(area>0)triangles.AddRange(new[]{n,n+i+1,n+i});else triangles.AddRange(new[]{n,n+i,n+i+1});}
                }
                foreach(var cell in net.TerrainCells)
                {
                    var origin=net.OriginalGrid.VertexXZ(cell.X,cell.Z);
                    for(int z=0;z<4;z++)for(int x=0;x<4;x++){var a=origin+new Vector2(x,z);Emit(a,a+Vector2.up,a+Vector2.one);Emit(a,a+Vector2.one,a+Vector2.right);}
                }
                var mesh=new Mesh{name="RiverBedAndWetBank",indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,folder+"/RiverBedAndWetBank.asset");
                var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase9Veldrath/UrbanRevision_v002/CityLanesStone.mat")){name="DampRiverSediment"};material.SetColor("_BaseColor",new Color(.31f,.30f,.24f));AssetDatabase.CreateAsset(material,folder+"/DampRiverSediment.mat");var go=new GameObject("RiverBedAndWetBank");go.transform.SetParent(All<Unity.AI.Navigation.NavMeshSurface>(scene).Single().transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;go.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;go.isStatic=true;
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/WaterContact.json","{\"success\":true,\"waterArms\":4,\"sedimentTriangles\":"+triangles.Count/3+",\"scope\":\"Removed opaque water-cast shadow proven by below-surface controls; original one-sided shader and water meshes retained. Sediment follows real ground, no collider or movement change.\"}");
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
