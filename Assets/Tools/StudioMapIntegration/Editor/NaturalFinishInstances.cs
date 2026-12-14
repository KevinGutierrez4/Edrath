using System;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.StudioMap.Editor
{
    public static partial class NaturalFinishAuthor
    {
        static VeldrathGrassBatch.Batch[] Pack(Mesh mesh,Material mat,IEnumerable<Matrix4x4> transforms)
        {
            return transforms.GroupBy(m=>new Vector2Int(Mathf.FloorToInt(m.m03/24),Mathf.FloorToInt(m.m23/24))).SelectMany(g=>g.Select((m,i)=>new{m,i}).GroupBy(v=>v.i/800).Select(part=>{var matrices=part.Select(v=>v.m).ToArray();var bounds=new Bounds((Vector3)matrices[0].GetColumn(3),Vector3.one*4);foreach(var m in matrices)bounds.Encapsulate((Vector3)m.GetColumn(3));bounds.Expand(8);return new VeldrathGrassBatch.Batch{Mesh=mesh,Material=mat,Bounds=bounds,Matrices=matrices};})).ToArray();
        }
        static void BakeInstances()
        {
            // Small chipped stones: authored low-poly geometry, not repeated high-poly kit meshes.
            var v=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();
            var ring=Enumerable.Range(0,7).Select(i=>new Vector3(Mathf.Cos(i*Mathf.PI*2/7)*( .8f+Hash(i,0,12)*.25f),0,Mathf.Sin(i*Mathf.PI*2/7)*(.8f+Hash(i,0,31)*.25f))).ToArray();
            for(int i=0;i<7;i++){int j=(i+1)%7;var top=new Vector3(.06f,.75f,-.08f);foreach(var p in new[]{ring[i],top,ring[j]}){v.Add(p);uv.Add(new Vector2(p.x,p.z)*.7f);}int k=v.Count-3;triangles.AddRange(new[]{k,k+1,k+2});foreach(var p in new[]{ring[i],ring[j],Vector3.down*.15f}){v.Add(p);uv.Add(new Vector2(p.x,p.z)*.7f);}k=v.Count-3;triangles.AddRange(new[]{k,k+1,k+2});}
            var mesh=new Mesh{name="SharedChippedStone"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/SharedChippedStone.asset");
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="MossedSmallStone",enableInstancing=true};mat.SetColor("_BaseColor",new Color(.34f,.38f,.28f));mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/Phase9FirstLamentConceptTarget_v001/Stone.png"));mat.SetFloat("_Smoothness",.17f);AssetDatabase.CreateAsset(mat,Art+"/MossedSmallStone.mat");
            var rubble=new GameObject("BatchedSmallRubble");rubble.transform.SetParent(root,false);var draw=rubble.AddComponent<VeldrathGrassBatch>();draw.RenderDistance=65;draw.Shadows=ShadowCastingMode.Off;draw.Batches=Pack(mesh,mat,rocks);state.RubbleInstances=rocks.Count;
            var vegetation=new GameObject("Batched2DBankVegetation");vegetation.transform.SetParent(root,false);draw=vegetation.AddComponent<VeldrathGrassBatch>();draw.RenderDistance=48;draw.Shadows=ShadowCastingMode.Off;var batches=new List<VeldrathGrassBatch.Batch>();var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");
            foreach(var group in plants.GroupBy(p=>p.family))
            {
                var e=library.Find(group.Key);var s=e.Sprite;float l=-s.pivot.x/s.pixelsPerUnit,b=-s.pivot.y/s.pixelsPerUnit,w=s.rect.width/s.pixelsPerUnit,h=s.rect.height/s.pixelsPerUnit;
                var quad=new Mesh{name=group.Key+"_BankQuad"};quad.vertices=new[]{new Vector3(l,b,0),new Vector3(l+w,b,0),new Vector3(l,b+h,0),new Vector3(l+w,b+h,0)};quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};quad.triangles=new[]{0,2,1,2,3,1};quad.normals=Enumerable.Repeat(Vector3.back,4).ToArray();quad.colors=Enumerable.Repeat(Color.white,4).ToArray();quad.RecalculateBounds();AssetDatabase.CreateAsset(quad,Art+"/"+quad.name+".asset");
                var m=new Material(e.Prefab.GetComponentInChildren<SpriteRenderer>().sharedMaterial){name=group.Key+"_Bank",enableInstancing=true};m.SetTexture("_MainTex",s.texture);m.SetFloat("_GpuBillboard",e.Ground?0:1);AssetDatabase.CreateAsset(m,Art+"/"+m.name+".mat");
                batches.AddRange(Pack(quad,m,group.Select(p=>Matrix4x4.TRS(p.p,e.Ground?Quaternion.Euler(90,0,0):Quaternion.identity,Vector3.one*p.size))));
            }
            draw.Batches=batches.ToArray();state.BankPlantInstances=plants.Count;
        }
    }
}
