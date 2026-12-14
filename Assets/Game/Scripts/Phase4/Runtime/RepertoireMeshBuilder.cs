using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Enemies
{
    // One bounded mesh per active actor, not hundreds of primitive GameObjects per attack.
    public sealed partial class RepertoireMeshBuilder
    {
        public const int VertexLimit=48000;
        readonly List<Vector3> vertices=new List<Vector3>(VertexLimit),normals=new List<Vector3>(VertexLimit);
        readonly List<Color> colors=new List<Color>(VertexLimit);
        readonly List<int> triangles=new List<int>(VertexLimit);
        public bool Overflowed{get;private set;}
        public int Count=>vertices.Count;
        public void Clear(){vertices.Clear();normals.Clear();colors.Clear();triangles.Clear();Overflowed=false;}
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            if(vertices.Count+3>VertexLimit){Overflowed=true;return;}int n=vertices.Count;var normal=Vector3.Cross(b-a,c-a).normalized;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);for(int i=0;i<3;i++){normals.Add(normal);colors.Add(color);triangles.Add(n+i);}
        }
        public void Add(EnemyRepertoireChoreography.Piece p,Matrix4x4 frame)
        {
            var transform=frame*Matrix4x4.TRS(p.transform.position,p.transform.rotation,p.transform.localScale);
            Vector3 V(float x,float y,float z)=>transform.MultiplyPoint3x4(new Vector3(x,y,z));
            void T(Vector3 a,Vector3 b,Vector3 c)=>Tri(a,b,c,p.color);
            void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d){T(a,b,c);T(a,c,d);}
            if(p.shard)
            {var tip=V(0,1,0);var a=V(-.5f,0,-.5f);var b=V(.5f,0,-.5f);var c=V(.5f,0,.5f);var d=V(-.5f,0,.5f);T(a,tip,b);T(b,tip,c);T(c,tip,d);T(d,tip,a);Q(a,b,c,d);return;}
            if(p.kind==PrimitiveType.Cube)
            {
                var a=V(-.5f,-.5f,-.5f);var b=V(.5f,-.5f,-.5f);var c=V(.5f,.5f,-.5f);var d=V(-.5f,.5f,-.5f);var e=V(-.5f,-.5f,.5f);var f=V(.5f,-.5f,.5f);var g=V(.5f,.5f,.5f);var h=V(-.5f,.5f,.5f);
                Q(d,c,b,a);Q(f,g,h,e);Q(a,e,h,d);Q(c,g,f,b);Q(d,h,g,c);Q(b,f,e,a);return;
            }
            if(p.kind==PrimitiveType.Cylinder)
            {
                for(int i=0;i<6;i++){float a=i*Mathf.PI/3,b=(i+1)*Mathf.PI/3;var x=V(Mathf.Sin(a)*.5f,-1,Mathf.Cos(a)*.5f);var y=V(Mathf.Sin(b)*.5f,-1,Mathf.Cos(b)*.5f);var z=V(Mathf.Sin(b)*.5f,1,Mathf.Cos(b)*.5f);var w=V(Mathf.Sin(a)*.5f,1,Mathf.Cos(a)*.5f);Q(x,w,z,y);T(V(0,-1,0),x,y);T(V(0,1,0),z,w);}return;
            }
            // Three rings / eight sides make rounded 3D projectiles, with closed end caps.
            for(int row=0;row<3;row++)for(int i=0;i<8;i++)
            {
                Vector3 P(int ring,int side){float v=-Mathf.PI*.5f+Mathf.PI*ring/3,u=Mathf.PI*side/4;return V(Mathf.Cos(v)*Mathf.Sin(u)*.5f,Mathf.Sin(v)*.5f,Mathf.Cos(v)*Mathf.Cos(u)*.5f);}
                Q(P(row,i),P(row+1,i),P(row+1,i+1),P(row,i+1));
            }
        }
        public void Apply(Mesh mesh){mesh.Clear();mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();}
    }
}

