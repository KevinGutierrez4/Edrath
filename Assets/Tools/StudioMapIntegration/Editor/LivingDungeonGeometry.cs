using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor
{
 public static partial class LivingDungeonAuthor
 {
  sealed class Shape
  {
   readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> t=new List<int>();
   public void Tri(Vector3 a,Vector3 b,Vector3 c){int n=v.Count;v.AddRange(new[]{a,b,c});uv.AddRange(new[]{new Vector2(a.x,a.z),new Vector2(b.x,b.z),new Vector2(c.x,c.z)});t.AddRange(new[]{n,n+1,n+2});}
   public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){Tri(a,b,c);Tri(a,c,d);}
   public void Disc(Vector3 p,float radius,Func<Vector3,float> elevation=null,int steps=40)
   {Vector3 At(float a){var q=p+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);q.y=elevation==null?p.y:elevation(q);return q;}var center=p;center.y=elevation==null?p.y:elevation(center);for(int i=0;i<steps;i++)Tri(center,At((i+1)*Mathf.PI*2/steps),At(i*Mathf.PI*2/steps));}
   public GameObject Save(string name,Transform parent,Material mat,bool collision=false)
   {
    if(v.Count==0||v.Count>180000||t.Count>450000)throw new IOException("Procedural mesh budget exceeded "+name);
    var mesh=new Mesh{name=name,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
    AssetDatabase.CreateAsset(mesh,Art+"/Meshes/"+name+".asset");var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;if(collision)go.AddComponent<MeshCollider>().sharedMesh=mesh;return go;
   }
  }
  static Dictionary<int,ModelRow> catalogue;
  static List<LivingDungeonAmbience.Sway> movement;
  static List<AudioSource> audio;
  static int instances;
  static float Noise(float x,float z)=>Mathf.Repeat(Mathf.Sin(x*12.91f+z*78.23f)*43758.54f,1);
  static Material Surface(string name,string source,Color tint,float smoothness=.15f)
  {
   var original=AssetDatabase.LoadAssetAtPath<Material>(source);var mat=original!=null?new Material(original):new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name=name;mat.SetColor("_BaseColor",tint);mat.SetFloat("_Smoothness",smoothness);mat.SetFloat("_Cull",0);mat.enableInstancing=true;AssetDatabase.CreateAsset(mat,Art+"/Materials/"+name+".mat");return mat;
  }
  static GameObject Prop(Transform parent,int n,Vector3 p,float size,float yaw=0,bool height=false,bool sway=false)
  {
   var row=catalogue[n];var wrapper=new GameObject("Env_"+row.id);wrapper.transform.SetParent(parent,false);wrapper.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(row.prefab);var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent.gameObject.scene);model.transform.SetParent(wrapper.transform,false);model.transform.localScale=Vector3.one*(size/(height?row.size.y:row.size.x));
   var lod=wrapper.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.018f,model.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();
   if(sway)movement.Add(new LivingDungeonAmbience.Sway{Target=wrapper.transform,Degrees=.65f,Phase=p.x*.3f+p.z*.13f});instances++;return wrapper;
  }
  static void Lamp(Transform parent,string name,Vector3 p,Color color,float power,float range,bool spot=false)
  {
   var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=p;var l=go.AddComponent<Light>();l.type=spot?LightType.Spot:LightType.Point;l.lightmapBakeType=LightmapBakeType.Realtime;l.color=color;l.intensity=power;l.range=range;l.shadows=LightShadows.None;l.renderMode=LightRenderMode.Auto;
   if(spot){l.spotAngle=66;l.innerSpotAngle=34;go.transform.rotation=Quaternion.Euler(72,0,0);}
  }
  static void Sound(Transform parent,Vector3 p,string clip,float volume)
  {
   var asset=AssetDatabase.LoadAssetAtPath<AudioClip>(clip);if(asset==null||asset.channels!=1)throw new IOException("Existing mono ambience clip required: "+clip);
   var g=new GameObject("Localized_"+asset.name);g.transform.SetParent(parent,false);g.transform.position=p;var a=g.AddComponent<AudioSource>();a.clip=asset;a.loop=true;a.playOnAwake=false;a.spatialBlend=1;a.dopplerLevel=0;a.minDistance=2;a.maxDistance=14;a.rolloffMode=AudioRolloffMode.Logarithmic;a.volume=volume;a.priority=180;audio.Add(a);
  }
  static ParticleSystem Particles(Transform parent,string name,Vector3 p,Material mat,Color color,Vector3 area,float rate,float speed,int cap=96)
  {
   var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.position=p;var ps=g.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.loop=true;main.duration=12;main.startLifetime=new ParticleSystem.MinMaxCurve(5,10);main.startSpeed=speed;main.startSize=new ParticleSystem.MinMaxCurve(.025f,.065f);main.startColor=color;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=cap;main.playOnAwake=true;main.cullingMode=ParticleSystemCullingMode.PauseAndCatchup;
   var emission=ps.emission;emission.rateOverTime=rate;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=area;
   var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=.035f;velocity.y=.015f;velocity.z=.025f;
   var fade=ps.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.6f,.18f),new GradientAlphaKey(.45f,.8f),new GradientAlphaKey(0,1)});fade.color=gradient;
   var r=g.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return ps;
  }
  static Material ParticleMaterial()
  {
   var dot=new Texture2D(32,32,TextureFormat.RGBA32,false);var pixels=new Color32[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(16,16))/16;pixels[y*32+x]=new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d),2));}dot.SetPixels32(pixels);dot.Apply();
   string file=Art+"/Materials/DustFalloff.png";File.WriteAllBytes(file,dot.EncodeToPNG());UnityEngine.Object.DestroyImmediate(dot);AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
   var ti=(TextureImporter)AssetImporter.GetAtPath(file);ti.alphaIsTransparency=true;ti.mipmapEnabled=true;ti.isReadable=false;ti.SaveAndReimport();
   var mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")){name="SoftDust",renderQueue=3000};mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(file));mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);mat.SetFloat("_ZWrite",0);mat.SetFloat("_Cull",0);mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");AssetDatabase.CreateAsset(mat,Art+"/Materials/SoftDust.mat");return mat;
  }
  static void Fern(Shape mesh,Vector3 p,float size,float yaw)
  {
   for(int stem=0;stem<6;stem++)
   {var direction=Quaternion.Euler(0,yaw+stem*60,0)*Vector3.forward;var across=Vector3.Cross(Vector3.up,direction);for(int leaf=0;leaf<5;leaf++)for(int side=-1;side<=1;side+=2){float f=(leaf+1)/6f;var a=p+direction*f*size*.65f+Vector3.up*(Mathf.Sin(f*Mathf.PI*.7f)*size);mesh.Tri(a,a+across*(side*(1-f)*size*.36f)+direction*size*.1f,a+direction*size*.12f);}}
  }
  static GameObject Cloth(Transform parent,Vector3 p,float yaw,Material mat,int id)
  {
   var holder=new GameObject("AirflowTapestry"+id);holder.transform.SetParent(parent,false);holder.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));var mesh=new Shape();
   for(int y=0;y<9;y++)for(int x=0;x<3;x++)
   {Vector3 At(int a,int b){float f=b/9f;return new Vector3((a/3f-.5f)*.8f,-f*1.8f,.16f*Mathf.Sin(f*3.6f));}if(y==8&&x==1)continue;mesh.Quad(At(x,y),At(x+1,y),At(x+1,y+1),At(x,y+1));}
   var cloth=mesh.Save("ClothMesh_D3_"+id,holder.transform,mat);movement.Add(new LivingDungeonAmbience.Sway{Target=cloth.transform,Degrees=4,Phase=id});return holder;
  }
 }
}
