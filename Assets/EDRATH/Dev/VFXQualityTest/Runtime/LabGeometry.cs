using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Dev.VFX
{
    // One retained dynamic mesh per effect: no GameObject/material per segment.
    public sealed class LabGeometry
    {
        readonly List<Vector3> vertices=new List<Vector3>(24000);
        readonly List<Color> colors=new List<Color>(24000);
        readonly List<Vector2> uvs=new List<Vector2>(24000);
        readonly List<int> triangles=new List<int>(48000);
        public readonly Mesh Mesh;
        public int VertexCount=>vertices.Count;
        public LabGeometry(){Mesh=new Mesh{name="VFX laboratory retained geometry",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};Mesh.MarkDynamic();}
        public void Clear(){vertices.Clear();colors.Clear();uvs.Clear();triangles.Clear();}
        void Vertex(Vector3 p,Color c,Vector2 uv){vertices.Add(p);colors.Add(c);uvs.Add(uv);}
        public void Triangle(Vector3 a,Vector3 b,Vector3 c,Color color)
        {int n=vertices.Count;Vertex(a,color,new Vector2(0,0));Vertex(b,color,new Vector2(.5f,.5f));Vertex(c,color,new Vector2(1,1));triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);}
        public void Tube(Vector3 a,Vector3 b,float radius,Color color,int sides=6)
        {
            var d=b-a;if(d.sqrMagnitude<.00001f||radius<.0001f)return;var axis=d.normalized;var x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.85f?Vector3.right:Vector3.up).normalized;var y=Vector3.Cross(axis,x);int n=vertices.Count;
            for(int i=0;i<=sides;i++){float q=i/(float)sides,angle=q*Mathf.PI*2;var offset=(x*Mathf.Cos(angle)+y*Mathf.Sin(angle))*radius;Vertex(a+offset,color,new Vector2(0,q));Vertex(b+offset,color,new Vector2(1,q));}
            for(int i=0;i<sides;i++){int j=n+i*2;triangles.Add(j);triangles.Add(j+1);triangles.Add(j+2);triangles.Add(j+2);triangles.Add(j+1);triangles.Add(j+3);}
        }
        public void Shard(Vector3 center,Vector3 direction,float length,float width,Color color)
        {
            var axis=direction.normalized;var x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.forward:Vector3.up).normalized*width;var y=Vector3.Cross(axis,x).normalized*width;
            var tip=center+axis*length*.7f;var tail=center-axis*length*.3f;
            Triangle(center+x,center+y,tip,color);Triangle(center+y,center-x,tip,color);Triangle(center-x,center-y,tip,color);Triangle(center-y,center+x,tip,color);
            Triangle(center+y,center+x,tail,color*.7f);Triangle(center-x,center+y,tail,color*.7f);Triangle(center-y,center-x,tail,color*.7f);Triangle(center+x,center-y,tail,color*.7f);
        }
        public void Arc(Vector3 center,float radius,float width,float from,float span,Quaternion rotation,Color color,int segments=56)
        {
            int n=vertices.Count;for(int i=0;i<=segments;i++){float u=i/(float)segments,a=(from+span*u)*Mathf.Deg2Rad;var r=rotation*new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));float taper=Mathf.Sin(u*Mathf.PI);var c=color;c.a*=Mathf.Clamp01(taper*5);Vertex(center+r*(radius-width*.5f),c,new Vector2(u,0));Vertex(center+r*(radius+width*.5f),c,new Vector2(u,1));}
            for(int i=0;i<segments;i++){int j=n+i*2;triangles.Add(j);triangles.Add(j+1);triangles.Add(j+2);triangles.Add(j+1);triangles.Add(j+3);triangles.Add(j+2);}
        }
        // Auxiliary soft halo, spatial core remains mesh geometry. Reserved UV x=2..3.
        public void Halo(Vector3 center,float radius,Color color)
        {
            var normal=new Vector3(7,6,-11).normalized;var x=Vector3.Cross(normal,Vector3.up).normalized;var y=Vector3.Cross(normal,x);int n=vertices.Count;
            Vertex(center,color,new Vector2(2.5f,.5f));
            for(int i=0;i<=32;i++){float a=i*Mathf.PI*2/32;Vertex(center+(x*Mathf.Cos(a)+y*Mathf.Sin(a))*radius,color,new Vector2(2.5f+.5f*Mathf.Cos(a),.5f+.5f*Mathf.Sin(a)));}
            for(int i=0;i<32;i++){triangles.Add(n);triangles.Add(n+i+1);triangles.Add(n+i+2);}
        }
        public void Apply(){Mesh.Clear(false);Mesh.SetVertices(vertices);Mesh.SetColors(colors);Mesh.SetUVs(0,uvs);Mesh.SetTriangles(triangles,0,false);Mesh.RecalculateBounds();}
        public void Dispose(){Object.Destroy(Mesh);}
    }
}
