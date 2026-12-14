using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Atlas
{
    // Separate, batched relief/roads/vegetation/architecture. Nothing has colliders or gameplay ownership.
    public sealed class AtlasGeometry
    {
        readonly List<Vector3> vertices=new List<Vector3>();readonly List<int> triangles=new List<int>();readonly List<Color> colors=new List<Color>();
        public int VertexCount=>vertices.Count;
        public void Triangle(Vector3 a,Vector3 b,Vector3 c,Color color)
        {int n=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);color=color.linear;colors.Add(color);colors.Add(color);colors.Add(color);}
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color){Triangle(a,b,c,color);Triangle(a,c,d,color);}
        public void Box(Vector3 centre,Vector3 size,Color color,float yaw=0)
        {
            var q=Quaternion.Euler(0,yaw,0);Vector3 P(float x,float y,float z)=>centre+q*Vector3.Scale(new Vector3(x,y,z),size);
            var a=P(-.5f,-.5f,-.5f);var b=P(.5f,-.5f,-.5f);var c=P(.5f,-.5f,.5f);var d=P(-.5f,-.5f,.5f);var e=P(-.5f,.5f,-.5f);var f=P(.5f,.5f,-.5f);var g=P(.5f,.5f,.5f);var h=P(-.5f,.5f,.5f);
            Quad(e,h,g,f,color);Quad(a,e,f,b,color);Quad(b,f,g,c,color);Quad(c,g,h,d,color);Quad(d,h,e,a,color);Quad(a,b,c,d,color);
        }
        public void Cone(Vector3 baseCentre,float radius,float height,Color color,int sides=6)
        {for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;Triangle(baseCentre+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius),baseCentre+Vector3.up*height,baseCentre+new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius),color);}}
        public void Roof(Vector3 p,float width,float depth,float height,Color c,float yaw=0)
        {
            var rot=Quaternion.Euler(0,yaw,0);Vector3 P(float x,float y,float z)=>p+rot*new Vector3(x,y,z);
            var a=P(-width/2,0,-depth/2);var b=P(width/2,0,-depth/2);var d=P(-width/2,0,depth/2);var e=P(width/2,0,depth/2);var f=P(0,height,-depth/2);var g=P(0,height,depth/2);
            Quad(a,d,g,f,c);Quad(f,g,e,b,c);Triangle(a,f,b,c);Triangle(d,e,g,c);
        }
        public GameObject Finish(string name,Transform parent,Material material,int layer)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.layer=layer;go.transform.SetParent(parent,false);
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetColors(colors);mesh.RecalculateNormals();mesh.RecalculateBounds();
            go.GetComponent<MeshFilter>().sharedMesh=mesh;var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return go;
        }
    }
}
