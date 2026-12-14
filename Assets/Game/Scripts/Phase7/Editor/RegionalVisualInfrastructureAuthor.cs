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
        static Vector2 Xz(Vector3 p)=>new Vector2(p.x,p.z);
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static List<Vector2> HalfPlane(List<Vector2> polygon,Vector2 a,Vector2 b,bool inside)
        {
            var result=new List<Vector2>();if(polygon.Count<3)return result;
            var previous=polygon[polygon.Count-1];float dp=Cross(b-a,previous-a)*(inside?1:-1);bool ip=dp>=0;
            foreach(var current in polygon)
            {
                float dc=Cross(b-a,current-a)*(inside?1:-1);bool ic=dc>=0;
                if(ic!=ip)result.Add(Vector2.LerpUnclamped(previous,current,dp/(dp-dc)));
                if(ic)result.Add(current);previous=current;dp=dc;ip=ic;
            }
            return result;
        }
        static Vector2[] CounterClockwise(params Vector2[] v)
        {float area=0;for(int i=0;i<v.Length;i++)area+=Cross(v[i],v[(i+1)%v.Length]);if(area<0)Array.Reverse(v);return v;}
        static Vector2[] Expand(Vector2[] polygon,float margin)
        {
            var result=new Vector2[polygon.Length];
            for(int i=0;i<polygon.Length;i++)
            {var before=(polygon[i]-polygon[(i+polygon.Length-1)%polygon.Length]).normalized;var after=(polygon[(i+1)%polygon.Length]-polygon[i]).normalized;var a=new Vector2(before.y,-before.x);var b=new Vector2(after.y,-after.x);var normal=(a+b).normalized;result[i]=polygon[i]+normal*(margin/Mathf.Max(.1f,Vector2.Dot(normal,a)));}
            return result;
        }
        static List<Vector2> Intersection(List<Vector2> polygon,Vector2[] convex)
        {for(int i=0;i<convex.Length&&polygon.Count>=3;i++)polygon=HalfPlane(polygon,convex[i],convex[(i+1)%convex.Length],true);return polygon;}
        static List<List<Vector2>> Subtract(List<Vector2> polygon,Vector2[] convex)
        {
            var pieces=new List<List<Vector2>>();var remaining=polygon;
            for(int i=0;i<convex.Length&&remaining.Count>=3;i++)
            {var outside=HalfPlane(remaining,convex[i],convex[(i+1)%convex.Length],false);if(outside.Count>=3)pieces.Add(outside);remaining=HalfPlane(remaining,convex[i],convex[(i+1)%convex.Length],true);}
            return pieces;
        }
        static bool MayTouch(List<Vector2> a,Vector2[] b)
        {return a.Max(p=>p.x)>=b.Min(p=>p.x)&&a.Min(p=>p.x)<=b.Max(p=>p.x)&&a.Max(p=>p.y)>=b.Min(p=>p.y)&&a.Min(p=>p.y)<=b.Max(p=>p.y);}
        static Mesh RoadWithoutBridge(Mesh source,VeldrathGround ground)
        {
            var river=ground.RegionalSurface.RiverTerrain;
            // Three millimetres below the rail/deck edge absorb single-precision clipping
            // and the ground-support barycentric tolerance; no playable gap or new collider.
            var quads=river.Bridges.SelectMany(b=>Enumerable.Range(1,b.Left.Length-1).Select(i=>Expand(CounterClockwise(Xz(b.Left[i-1]),Xz(b.Left[i]),Xz(b.Right[i]),Xz(b.Right[i-1])),.003f))).ToArray();
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
            void Emit(List<Vector2> p)
            {
                if(p.Count<3)return;int start=vertices.Count;foreach(var q in p){vertices.Add(ground.At(q)+Vector3.up*.025f);uv.Add(q/2.8f);}
                for(int i=1;i<p.Count-1;i++)
                    {float area=Cross(p[i]-p[0],p[i+1]-p[0]);if(Mathf.Abs(area)<.00002f)continue;if(area>0)indices.AddRange(new[]{start,start+i+1,start+i});else indices.AddRange(new[]{start,start+i,start+i+1});}
            }
            void Conform(List<Vector2> p)
            {
                var mid=p.Aggregate(Vector2.zero,(a,b)=>a+b)/p.Count;
                if(!river.Nearest(mid,out _,out float gap)||gap>40){Emit(p);return;}
                // Match every one-metre bank triangle, not an interpolated four-metre chord.
                int x0=Mathf.FloorToInt(p.Min(q=>q.x)),x1=Mathf.CeilToInt(p.Max(q=>q.x));int z0=Mathf.FloorToInt(p.Min(q=>q.y)),z1=Mathf.CeilToInt(p.Max(q=>q.y));
                for(int z=z0;z<z1;z++)for(int x=x0;x<x1;x++)
                {
                    var a=new Vector2(x,z);var b=a+Vector2.up;var c=a+Vector2.one;var d=a+Vector2.right;
                    Emit(Intersection(new List<Vector2>(p),CounterClockwise(a,b,c)));Emit(Intersection(new List<Vector2>(p),CounterClockwise(a,c,d)));
                }
            }
            var v=source.vertices;var t=source.triangles;
            for(int n=0;n<t.Length;n+=3)
            {
                var polygon=new List<Vector2>{Xz(v[t[n]]),Xz(v[t[n+1]]),Xz(v[t[n+2]])};var pieces=new List<List<Vector2>>{polygon};
                foreach(var quad in quads)
                {if(!MayTouch(polygon,quad))continue;pieces=pieces.SelectMany(p=>MayTouch(p,quad)?Subtract(p,quad):new List<List<Vector2>>{p}).ToList();if(pieces.Count==0)break;}
                foreach(var piece in pieces)Conform(piece);
            }
            var mesh=new Mesh{name=source.name+"_BridgeClipped",indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        [Serializable]sealed class InfrastructureReceipt{public string utc,scope;public int roads,barrelLods,sourceTriangles,resultTriangles;}
        public static void Infrastructure(bool amended=false)
        {
            Saved();string folder=Folder+(amended?"/Infrastructure_v002":"/Infrastructure");if(Directory.Exists(folder))throw new IOException("Preserve infrastructure revision.");var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);var ground=All<VeldrathGround>(scene).Single();Directory.CreateDirectory(folder);AssetDatabase.Refresh();
                var receipt=new InfrastructureReceipt{utc=DateTime.UtcNow.ToString("O"),scope="Exact road/bridge subtraction, collision-conforming one-metre riverbank overlays, local barrel LOD instance overrides. All previous mesh assets and physical bridge/motor/river data preserved."};
                foreach(var f in All<MeshFilter>(scene).Where(f=>f.gameObject.activeInHierarchy&&f.name.StartsWith("RegionalRoad_")))
                {
                    var source=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Data/Phase9Veldrath/ExteriorRoads_v001/Road_"+f.name.Substring("RegionalRoad_".Length)+".asset");receipt.sourceTriangles+=source.triangles.Length/3;var mesh=RoadWithoutBridge(source,ground);AssetDatabase.CreateAsset(mesh,folder+"/"+f.name+".asset");f.sharedMesh=mesh;receipt.resultTriangles+=mesh.triangles.Length/3;receipt.roads++;
                }
                var timber=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase9Veldrath/Settlements_v001/OldTimber.mat");
                foreach(var f in All<MeshFilter>(scene).Where(f=>f.name.StartsWith("VeldrathBridge_")&&f.GetComponent<MeshCollider>()!=null))f.GetComponent<MeshRenderer>().sharedMaterial=timber;
                foreach(var group in All<LODGroup>(scene).Where(g=>g.gameObject.activeInHierarchy&&PathOf(g.transform).Contains("Barrel")))
                {
                    var lods=group.GetLODs();for(int i=0;i<lods.Length;i++)lods[i].screenRelativeTransitionHeight=i==lods.Length-1?.002f:i==0?.18f:.065f;group.SetLODs(lods);group.RecalculateBounds();receipt.barrelLods++;
                }
                EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Infrastructure save failed.");AssetDatabase.SaveAssets();File.WriteAllText(Evidence+(amended?"/Infrastructure02.json":"/Infrastructure.json"),JsonUtility.ToJson(receipt,true));
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
