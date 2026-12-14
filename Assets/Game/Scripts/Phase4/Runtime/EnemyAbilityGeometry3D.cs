using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Enemies
{
    // World-space closed solids and curved energy surfaces. No camera-facing vertices or sprite atlas.
    public sealed class EnemyAbilityGeometry3D
    {
        public const int VertexLimit=12000;
        readonly Transform space;
        readonly List<Vector3> positions=new List<Vector3>(VertexLimit),normals=new List<Vector3>(VertexLimit);
        readonly List<Vector2> uv=new List<Vector2>(VertexLimit);
        readonly List<Color> colors=new List<Color>(VertexLimit);
        readonly List<int>[] indices={new List<int>(18000),new List<int>(18000)};
        public int VertexCount=>positions.Count;
        public bool Overflowed{get;private set;}
        public EnemyAbilityGeometry3D(Transform localSpace=null){space=localSpace;}
        public void Clear(){positions.Clear();normals.Clear();uv.Clear();colors.Clear();indices[0].Clear();indices[1].Clear();Overflowed=false;}
        void Vertex(Vector3 p,Vector3 n,Vector2 coord,Color color){positions.Add(space!=null?space.InverseTransformPoint(p):p);normals.Add(space!=null?space.InverseTransformDirection(n).normalized:n);uv.Add(coord);colors.Add(color);}
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,int material=0,float u0=0,float u1=1,float v0=0,float v1=1)
        {
            if(positions.Count+4>VertexLimit){Overflowed=true;return;}int n=positions.Count;var normal=Vector3.Cross(b-a,c-a).normalized;
            Vertex(a,normal,new Vector2(u0,v0),color);Vertex(b,normal,new Vector2(u0,v1),color);Vertex(c,normal,new Vector2(u1,v1),color);Vertex(d,normal,new Vector2(u1,v0),color);
            var ix=indices[material];ix.Add(n);ix.Add(n+1);ix.Add(n+2);ix.Add(n);ix.Add(n+2);ix.Add(n+3);
        }
        void Triangle(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            if(positions.Count+3>VertexLimit){Overflowed=true;return;}int n=positions.Count;var normal=Vector3.Cross(b-a,c-a).normalized;
            Vertex(a,normal,Vector2.zero,color);Vertex(b,normal,Vector2.up,color);Vertex(c,normal,Vector2.one,color);indices[0].Add(n);indices[0].Add(n+1);indices[0].Add(n+2);
        }
        public void Segment(Vector3 from,Vector3 to,float baseRadius,float tipRadius,Color color,int sides=6,int material=0)
        {
            var axis=(to-from).normalized;if(axis.sqrMagnitude<.1f)return;
            var side=Vector3.Cross(axis,Vector3.forward).normalized;if(side.sqrMagnitude<.1f)side=Vector3.right;var cross=Vector3.Cross(axis,side).normalized;
            for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;var u=side*Mathf.Cos(a)+cross*Mathf.Sin(a);var v=side*Mathf.Cos(b)+cross*Mathf.Sin(b);
                Quad(from+u*baseRadius,to+u*tipRadius,to+v*tipRadius,from+v*baseRadius,color,material,i/(float)sides,(i+1)/(float)sides);
                if(material==0){Triangle(from,from+v*baseRadius,from+u*baseRadius,color);Triangle(to,to+u*tipRadius,to+v*tipRadius,color);}
            }
        }
        public void Crystal(Vector3 foot,Vector3 axis,float height,float radius,float twist,Color color)
        {
            axis.Normalize();var right=Vector3.Cross(axis,Vector3.forward).normalized;if(right.sqrMagnitude<.1f)right=Vector3.right;var side=Vector3.Cross(axis,right).normalized;
            var shoulder=foot+axis*height*.64f;var tip=foot+axis*height+right*height*.13f;
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*2/5+twist,b=(i+1)*Mathf.PI*2/5+twist;var u=right*Mathf.Cos(a)+side*Mathf.Sin(a);var v=right*Mathf.Cos(b)+side*Mathf.Sin(b);
                Quad(foot+u*radius*.48f,shoulder+u*radius,shoulder+v*radius,foot+v*radius,color);
                Triangle(shoulder+u*radius,tip,shoulder+v*radius,color);Triangle(foot,foot+v*radius*.48f,foot+u*radius*.48f,color);
            }
        }
        public void Dome(Vector3 center,float radius,float height,Color color,int material=1,int segments=24,int rings=7)
        {
            for(int y=0;y<rings;y++)for(int x=0;x<segments;x++)
            {
                float a=x*Mathf.PI*2/segments,b=(x+1)*Mathf.PI*2/segments,p=y*Mathf.PI*.5f/rings,q=(y+1)*Mathf.PI*.5f/rings;
                Vector3 Point(float v,float u)=>center+new Vector3(Mathf.Sin(u)*Mathf.Sin(v)*radius,Mathf.Cos(v)*height,Mathf.Cos(u)*Mathf.Sin(v)*radius);
                Quad(Point(p,a),Point(q,a),Point(q,b),Point(p,b),color,material,x/(float)segments,(x+1)/(float)segments,y/(float)rings,(y+1)/(float)rings);
            }
        }
        public void Column(Vector3 foot,float radius,float height,Color color,int segments=24)
        {
            for(int y=0;y<4;y++)for(int x=0;x<segments;x++)
            {
                float a=x*Mathf.PI*2/segments,b=(x+1)*Mathf.PI*2/segments;var u=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));var v=new Vector3(Mathf.Sin(b),0,Mathf.Cos(b));
                Quad(foot+u*radius+Vector3.up*height*y/4,foot+u*radius+Vector3.up*height*(y+1)/4,foot+v*radius+Vector3.up*height*(y+1)/4,foot+v*radius+Vector3.up*height*y/4,color,1,x/(float)segments,(x+1)/(float)segments,y/4f,(y+1)/4f);
            }
        }
        public void Apply(Mesh target)
        {
            target.Clear();target.SetVertices(positions);target.SetNormals(normals);target.SetUVs(0,uv);target.SetColors(colors);target.subMeshCount=2;target.SetTriangles(indices[0],0);target.SetTriangles(indices[1],1);target.RecalculateBounds();
        }
        public static Mesh Debris()
        {
            var builder=new EnemyAbilityGeometry3D();builder.Crystal(Vector3.down*.4f,Vector3.up,.8f,.26f,.3f,Color.white);var mesh=new Mesh{name="EnemyAbilityMeshFragment"};builder.Apply(mesh);mesh.subMeshCount=1;return mesh;
        }
    }
}
