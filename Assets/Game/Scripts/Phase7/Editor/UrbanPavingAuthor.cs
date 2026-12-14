using Edrath.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    // Presentation only. The existing ground colliders and baked navigation remain authoritative.
    public static class UrbanPavingAuthor
    {
        public const string Folder="Assets/Game/Data/Phase9Veldrath/UrbanPaving_v001";
        public const string Evidence="Docs/Phase9/Evidence/UrbanPaving_20261122_01";
        public static readonly Vector2 Centre=new Vector2(249.6f,21.6f);
        public const float Radius=54;
        static readonly Vector2[] Gardens={new Vector2(-10,-9),new Vector2(-8,-16),new Vector2(10,9),new Vector2(17,9),new Vector2(29,12),new Vector2(8,-27)};
        static void RequireSavedScenes()
        {for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved Editor scenes before authoring paving.");}
        public static void Build()
        {
            RequireSavedScenes();if(Directory.Exists(Folder))throw new IOException("Preserve the existing paving version.");
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);var ground=Object.FindAnyObjectByType<VeldrathGround>();
                var parent=GameObject.Find("F9CityQualitySlice");var stone=AssetDatabase.LoadAssetAtPath<Material>(CitySliceAuthor.Folder+"/WornPlazaStone.mat");
                if(ground==null||parent==null||stone==null)throw new InvalidDataException("Existing city and stone surface are required.");
                var rivers=ground.RegionalSurface.RiverTerrain;var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
                // Shared grid vertices keep the existing terrain triangles continuous without overlapping layers.
                const float step=.75f;int count=Mathf.CeilToInt(Radius*2/step);var grid=new Dictionary<Vector2Int,int>();
                Vector2 Point(int x,int z)=>Centre+new Vector2(-Radius+x*step,-Radius+z*step);
                bool Allowed(Vector2 p)
                {
                    if(Vector2.Distance(p,Centre)>Radius)return false;
                    if(Gardens.Any(g=>Vector2.Distance(p,Centre+g)<1.85f))return false;
                    if(rivers.Nearest(p,out _,out float gap)&&gap<rivers.WaterHalfWidth+.65f)return false;
                    foreach(var bridge in rivers.Bridges)if(bridge.TryHeight(p,out _))return false;
                    return true;
                }
                int Vertex(int x,int z)
                {
                    var key=new Vector2Int(x,z);if(grid.TryGetValue(key,out int existing))return existing;
                    var p=Point(x,z);int index=vertices.Count;vertices.Add(ground.At(p)+Vector3.up*.044f);uv.Add(p*.7f);grid.Add(key,index);return index;
                }
                for(int z=0;z<count;z++)for(int x=0;x<count;x++)
                {
                    if(!Allowed(Point(x,z))||!Allowed(Point(x+1,z))||!Allowed(Point(x,z+1))||!Allowed(Point(x+1,z+1)))continue;
                    int a=Vertex(x,z),b=Vertex(x+1,z),c=Vertex(x+1,z+1),d=Vertex(x,z+1);indices.AddRange(new[]{a,c,b,a,d,c});
                }
                if(indices.Count<30000)throw new InvalidDataException("Unexpectedly incomplete city paving.");
                Directory.CreateDirectory(Folder);AssetDatabase.Refresh();var mesh=new Mesh{name="FirstCityContinuousStone",indexFormat=IndexFormat.UInt32};
                mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/FirstCityContinuousStone.asset");
                var floor=new GameObject("FirstCityContinuousStone");SceneManager.MoveGameObjectToScene(floor,scene);floor.transform.SetParent(parent.transform,false);floor.AddComponent<MeshFilter>().sharedMesh=mesh;floor.AddComponent<MeshRenderer>().sharedMaterial=stone;floor.isStatic=true;
                // Preserve all old objects/assets while avoiding z-fighting and redundant overdraw.
                var names=new[]{"CityStreetNetwork0","PlazaMossMortarBorder","PlazaIrregularStone","MarketLane_SoftShoulder","MarketLane_Stone","WorkshopLane_SoftShoulder","WorkshopLane_Stone"};
                foreach(string name in names){var previous=GameObject.Find(name);if(previous==null)throw new InvalidDataException("Missing preserved floor: "+name);previous.GetComponent<MeshRenderer>().enabled=false;}
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Directory.CreateDirectory(Evidence);
                File.WriteAllText(Evidence+"/AuthorGeometry.json",JsonUtility.ToJson(new Geometry{vertices=vertices.Count,triangles=indices.Count/3,radius=Radius,step=step,gardenPockets=Gardens.Length,collidersAdded=0,navigationRebaked=false},true));
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        [Serializable]sealed class Geometry{public int vertices,triangles,gardenPockets,collidersAdded;public float radius,step;public bool navigationRebaked;}
        public static void Capture()
        {
            RequireSavedScenes();var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);var ground=Object.FindAnyObjectByType<VeldrathGround>();
                var go=new GameObject("Transient paving inspection camera");SceneManager.MoveGameObjectToScene(go,scene);var camera=go.AddComponent<Camera>();camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;camera.fieldOfView=52;camera.aspect=16f/9;camera.nearClipPlane=.1f;camera.farClipPlane=210;
                int attempt=Directory.GetFiles(Evidence,"Paving-overview*.png").Length+1;var centre=ground.At(Centre);
                camera.transform.position=centre+new Vector3(23,22,-29);camera.transform.LookAt(centre+Vector3.up);VeldrathCapture.Render(camera,Evidence+"/Paving-overview"+attempt.ToString("00")+".png",1600,900);
                camera.transform.position=centre+new Vector3(0,66,-24);camera.transform.LookAt(centre);VeldrathCapture.Render(camera,Evidence+"/Paving-boundary"+attempt.ToString("00")+".png",1600,900);
                File.WriteAllText(Evidence+"/DiagnosticCaptureScope.txt","Temporary offscreen camera; unchanged production fog, lighting and camera. Ground-authoring views only. Campaign residents and interactive service visuals are verified separately in Play/native. No diagnostic object is saved.");
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
