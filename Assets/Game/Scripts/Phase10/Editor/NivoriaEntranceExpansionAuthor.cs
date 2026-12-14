using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    public static class NivoriaEntranceExpansionAuthor
    {
        [Serializable]class Row{public string name;public int triangles,vertices;public Vector3 size;}
        [Serializable]class Report{public bool success;public Row[] pieces;public string source,note;}
        public static void Create()
        {
            const string folder="Assets/Game/Resources/Nivoria/EntranceExpansion/",source="Assets/Game/Resources/Nivoria/Entrances/Models/Ship.prefab";
            AssetDatabase.Refresh();var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(source);var filter=prefab.GetComponentInChildren<MeshFilter>();var original=filter.sharedMesh;var matrix=prefab.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;var rows=new List<Row>();
            foreach(int side in new[]{-1,1})
            {
                string name=side<0?"GlacierLeft":"GlacierRight",path=folder+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing!=null){Directory.CreateDirectory("Docs/Phase10/EntranceExpansion_20261207/Stage");File.Copy(path,"Docs/Phase10/EntranceExpansion_20261207/Stage/"+name+"-raw-coordinates.asset",false);}
                var vertices=original.vertices;var normals=original.normals;var uv=original.uv;var tangents=original.tangents;for(int i=0;i<vertices.Length;i++){vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);normals[i]=normalMatrix.MultiplyVector(normals[i]).normalized;if(tangents.Length==vertices.Length){var t=matrix.MultiplyVector(new Vector3(tangents[i].x,tangents[i].y,tangents[i].z)).normalized;tangents[i]=new Vector4(t.x,t.y,t.z,tangents[i].w);}}var src=original.triangles;var map=new Dictionary<int,int>();var v=new List<Vector3>();var n=new List<Vector3>();var u=new List<Vector2>();var tan=new List<Vector4>();var triangles=new List<int>();
                for(int i=0;i<src.Length;i+=3)
                {
                    var center=(vertices[src[i]]+vertices[src[i+1]]+vertices[src[i+2]])/3;if(center.x*side<6.8f||center.y>7.2f)continue;
                    for(int j=0;j<3;j++){int index=src[i+j];if(!map.TryGetValue(index,out int next)){next=v.Count;map.Add(index,next);v.Add(vertices[index]);n.Add(normals[index]);u.Add(uv[index]);tan.Add(tangents.Length==vertices.Length?tangents[index]:new Vector4(1,0,0,1));}triangles.Add(next);}
                }
                if(matrix.determinant<0){for(int i=0;i<triangles.Count;i+=3){int tmp=triangles[i+1];triangles[i+1]=triangles[i+2];triangles[i+2]=tmp;}for(int i=0;i<tan.Count;i++){var t=tan[i];t.w=-t.w;tan[i]=t;}}
                if(triangles.Count<900||v.Count<300)throw new IOException("Insufficient volumetric glacier surface");
                var min=new Vector3(v.Min(p=>p.x),v.Min(p=>p.y),v.Min(p=>p.z));var max=new Vector3(v.Max(p=>p.x),v.Max(p=>p.y),v.Max(p=>p.z));var pivot=new Vector3((min.x+max.x)*.5f,min.y,(min.z+max.z)*.5f);for(int i=0;i<v.Count;i++)v[i]-=pivot;
                var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,u);mesh.SetTangents(tan);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();var size=mesh.bounds.size;if(existing==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);}rows.Add(new Row{name=name,triangles=triangles.Count/3,vertices=v.Count,size=size});
            }
            AssetDatabase.SaveAssets();var report=new Report{success=rows.Count==2,pieces=rows.ToArray(),source=source,note="Derived subsets of the existing owned Tripo ship glacier. Original geometry/maps untouched; UVs/normals retained. Open cut boundaries embedded into rock/snow scenery; render-only, independent collision proxies. No remote generation."};Directory.CreateDirectory("Docs/Phase10/EntranceExpansion_20261207");File.WriteAllText("Docs/Phase10/EntranceExpansion_20261207/AuthorResult.json",JsonUtility.ToJson(report,true));
        }
    }
}
