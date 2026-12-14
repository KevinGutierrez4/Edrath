using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.StudioMap.Editor
{
 public static partial class DungeonCompositionAuthor
 {
  sealed class Geo
  {
   readonly List<Vector3> vertices=new List<Vector3>();readonly List<int> indices=new List<int>();readonly List<Color> colors=new List<Color>();
   public void Tri(Vector3 a,Vector3 b,Vector3 c,Color color){int n=vertices.Count;vertices.AddRange(new[]{a,b,c});colors.AddRange(new[]{color,color,color});indices.AddRange(new[]{n,n+1,n+2});}
   public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color){Tri(a,b,c,color);Tri(a,c,d,color);}
   public void Box(Vector3 center,Vector3 size,Color color,Quaternion rotation=default)
   {
    if(rotation.Equals(default(Quaternion)))rotation=Quaternion.identity;Vector3 At(int x,int y,int z)=>center+rotation*Vector3.Scale(new Vector3(x,y,z)*.5f,size);
    Quad(At(-1,1,-1),At(-1,1,1),At(1,1,1),At(1,1,-1),color);
    Quad(At(-1,-1,-1),At(1,-1,-1),At(1,-1,1),At(-1,-1,1),color);
    Quad(At(-1,-1,-1),At(-1,1,-1),At(1,1,-1),At(1,-1,-1),color);
    Quad(At(1,-1,1),At(1,1,1),At(-1,1,1),At(-1,-1,1),color);
    Quad(At(-1,-1,1),At(-1,1,1),At(-1,1,-1),At(-1,-1,-1),color);
    Quad(At(1,-1,-1),At(1,1,-1),At(1,1,1),At(1,-1,1),color);
   }
   public void Tube(Vector3[] points,float radius,Color color,int sides=7)
   {
    for(int s=0;s<points.Length-1;s++)
    {
     var axis=(points[Math.Min(s+1,points.Length-1)]-points[Math.Max(0,s-1)]).normalized;var u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;var v=Vector3.Cross(axis,u).normalized;
     for(int i=0;i<sides;i++){Vector3 At(int ring,int n){float a=n*Mathf.PI*2/sides;float r=radius*Mathf.Lerp(1,.12f,ring/(float)(points.Length-1));return points[ring]+(u*Mathf.Cos(a)+v*Mathf.Sin(a))*r;}Quad(At(s,i),At(s,i+1),At(s+1,i+1),At(s+1,i),color);}
    }
   }
   public void Crown(Vector3 center,float radius,float rise,float thickness,float depth)
   {
    for(int i=0;i<15;i++)
    {
     float a=(i+.025f)*Mathf.PI/15,b=(i+.975f)*Mathf.PI/15;
     Vector3 At(float t,bool outer,float side)=>center+new Vector3(Mathf.Cos(t)*(radius+(outer?thickness:0)),Mathf.Sin(t)*(rise+(outer?thickness:0)),side*depth*.5f);
     var c=Color.white*(.86f+.12f*Noise(i,center.z));c.a=1;
     var af=At(a,false,-1);var bf=At(b,false,-1);var cf=At(b,true,-1);var df=At(a,true,-1);var ab=At(a,false,1);var bb=At(b,false,1);var cb=At(b,true,1);var db=At(a,true,1);
     Quad(af,bf,cf,df,c);Quad(ab,db,cb,bb,c);Quad(af,ab,bb,bf,c);Quad(df,cf,cb,db,c);Quad(af,df,db,ab,c);Quad(bf,bb,cb,cf,c);
    }
   }
   public void Leaf(Vector3 p,Vector3 direction,float length,Color color)
   {
    var along=direction.normalized*length;var across=Vector3.Cross(direction.normalized,Vector3.up).normalized*length*.21f;var mid=p+along*.5f+Vector3.up*length*.10f;
    Tri(p,p+along,mid-across,color);Tri(p,mid+across,p+along,color);Tri(mid-across,mid+Vector3.up*.035f,p+along,color*.96f);Tri(mid+across,p+along,mid+Vector3.up*.035f,color*.96f);
   }
   public Mesh Asset(string name)
   {
    if(vertices.Count==0||vertices.Count>90000)throw new IOException("Authored mesh budget "+name);var mesh=new Mesh{name=name,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.SetColors(colors);mesh.SetUVs(0,vertices.Select(p=>new Vector2(p.x,p.z)).ToList());mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/Meshes/"+name+".asset");
    return mesh;
   }
   public GameObject Save(string name,Transform parent,Material material)
   {var mesh=Asset(name);var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;return go;
   }
  }
  static float Noise(float x,float z)=>Mathf.Repeat(Mathf.Sin(x*12.9898f+z*78.233f)*43758.5453f,1);
  static Material Surface(string name,Color tint,float strength=1,float scale=.23f,float wind=0)
  {
   string path=Art+"/Materials/"+name+".mat";var found=AssetDatabase.LoadAssetAtPath<Material>(path);if(found!=null)return found;
   var shader=Shader.Find("Edrath/Veldrath/DungeonWorldSurface");if(shader==null)throw new IOException("Surface shader missing");var mat=new Material(shader){name=name,enableInstancing=true};mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Textures/WornFuneraryStone.png"));mat.SetColor("_BaseColor",tint);mat.SetFloat("_TextureStrength",strength);mat.SetFloat("_WorldScale",scale);mat.SetFloat("_Visibility",1);mat.SetFloat("_Wind",wind);mat.SetFloat("_Cull",0);AssetDatabase.CreateAsset(mat,path);return mat;
  }
  static void FolderSetup()
  {
   foreach(var p in new[]{Art,Art+"/Meshes",Art+"/Materials",Art+"/Textures",Art+"/Navigation"})Directory.CreateDirectory(p);
   AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);string file=Art+"/Textures/WornFuneraryStone.png";if(!File.Exists(file)){File.Copy("ArtDirection/raw/textures/DungeonComposition_v001/WornFuneraryStone.png",file,false);AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);var ti=(TextureImporter)AssetImporter.GetAtPath(file);ti.maxTextureSize=1024;ti.wrapMode=TextureWrapMode.Mirror;ti.mipmapEnabled=true;ti.filterMode=FilterMode.Trilinear;ti.anisoLevel=4;ti.sRGBTexture=true;ti.isReadable=false;ti.SaveAndReimport();}
  }
 }
}
