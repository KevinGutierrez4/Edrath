using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Edrath.StudioMap.Editor
{
    public static partial class DungeonInteriorPolishAuthor
    {
        sealed class Geo
        {
            readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> t=new List<int>();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool normalized=false)
            {int n=v.Count;v.AddRange(new[]{a,b,c,d});float w=normalized?1:Vector3.Distance(a,d),h=normalized?1:Vector3.Distance(a,b);uv.AddRange(new[]{Vector2.zero,new Vector2(0,h),new Vector2(w,h),new Vector2(w,0)});t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
            public void Box(Vector3 p,Vector3 s,float yaw=0,float bevel=.045f)
            {
                var q=Quaternion.Euler(0,yaw,0);float x=s.x*.5f,z=s.z*.5f,b=Mathf.Min(bevel,Mathf.Min(x,z)*.35f);
                var ring=new[]{new Vector3(-x+b,0,-z),new Vector3(-x,0,-z+b),new Vector3(-x,0,z-b),new Vector3(-x+b,0,z),new Vector3(x-b,0,z),new Vector3(x,0,z-b),new Vector3(x,0,-z+b),new Vector3(x-b,0,-z)};
                Vector3 At(int i,float y)=>p+q*(ring[i]+Vector3.up*y);
                for(int i=0;i<8;i++){int j=(i+1)%8;Quad(At(i,-s.y*.5f),At(j,-s.y*.5f),At(j,s.y*.5f),At(i,s.y*.5f));}
                for(int i=1;i<7;i++){int n=v.Count;v.AddRange(new[]{At(0,s.y*.5f),At(i,s.y*.5f),At(i+1,s.y*.5f)});uv.AddRange(new[]{new Vector2(ring[0].x,ring[0].z),new Vector2(ring[i].x,ring[i].z),new Vector2(ring[i+1].x,ring[i+1].z)});t.AddRange(new[]{n,n+1,n+2});}
            }
            public void Paver(float x,float z,float size,float rotation=0)
            {Box(new Vector3(x,-.035f,z),new Vector3(size-.014f,.08f,size-.014f),rotation,.025f);}
            public void Mound(Vector3 center,Vector3 size,int seed)
            {
                const int sides=12;for(int row=0;row<4;row++)for(int s=0;s<sides;s++)
                {
                    Vector3 At(int r,int a){float angle=a*Mathf.PI*2/sides,f=r/4f,rad=Mathf.Cos(f*Mathf.PI*.5f)*(1+(Hash(seed+a,seed+r)-.5f)*.2f);return center+new Vector3(Mathf.Cos(angle)*size.x*rad,Mathf.Sin(f*Mathf.PI*.5f)*size.y,Mathf.Sin(angle)*size.z*rad);}
                    Quad(At(row,s),At(row+1,s),At(row+1,s+1),At(row,s+1));
                }
            }
            public void Fern(Vector3 center,float size,float yaw)
            {
                var rot=Quaternion.Euler(0,yaw,0);for(int stem=0;stem<5;stem++)
                {
                    var direction=rot*(Quaternion.Euler(0,stem*72,0)*Vector3.forward);var across=Vector3.Cross(Vector3.up,direction);
                    for(int leaf=0;leaf<6;leaf++)for(int side=-1;side<=1;side+=2)
                    {float t=(leaf+1)/7f;var p=center+direction*(t*size*.7f)+Vector3.up*(Mathf.Sin(t*Mathf.PI*.7f)*size);var tip=p+across*(side*(1-t)*size*.45f)+direction*size*.1f;Quad(p,p+direction*size*.09f,tip,p-direction*size*.06f);}
                }
            }
            public void StoneArch(Vector3 center,float half,float spring,float rise,float thickness)
            {
                for(int j=0;j<20;j++)
                {
                    float a=j*Mathf.PI/20+.006f,b=(j+1)*Mathf.PI/20-.006f;
                    Vector3 At(float angle,bool outer,float z)=>center+new Vector3(Mathf.Cos(angle)*(half+(outer?thickness:0)),spring+Mathf.Sin(angle)*(rise+(outer?thickness:0)),z);
                    Quad(At(a,true,-.35f),At(a,false,-.35f),At(b,false,-.35f),At(b,true,-.35f));
                    Quad(At(a,false,.35f),At(a,true,.35f),At(b,true,.35f),At(b,false,.35f));
                    Quad(At(a,false,-.35f),At(a,false,.35f),At(b,false,.35f),At(b,false,-.35f));
                    Quad(At(a,true,.35f),At(a,true,-.35f),At(b,true,-.35f),At(b,true,.35f));
                }
                for(int side=-1;side<=1;side+=2)Box(center+new Vector3(side*(half+thickness*.5f),spring*.5f,0),new Vector3(thickness,spring,.8f));
            }
            public void Tube(Vector3[] control,float radius,int sides=8,bool taper=true)
            {
                var points=new List<Vector3>();
                for(int k=0;k<control.Length-1;k++)for(int j=0;j<7;j++){float f=j/7f;var a=control[Mathf.Max(0,k-1)];var b=control[k];var c=control[k+1];var d=control[Mathf.Min(control.Length-1,k+2)];points.Add(.5f*(2*b+(-a+c)*f+(2*a-5*b+4*c-d)*f*f+(-a+3*b-3*c+d)*f*f*f));}points.Add(control.Last());
                for(int i=1;i<points.Count;i++)
                {
                    var axis=(points[i]-points[i-1]).normalized;var u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.forward:Vector3.up).normalized;var w=Vector3.Cross(axis,u).normalized;
                    float aRadius=taper?Mathf.Lerp(radius,radius*.08f,(i-1f)/(points.Count-1)):radius,bRadius=taper?Mathf.Lerp(radius,radius*.08f,i/(float)(points.Count-1)):radius;
                    for(int s=0;s<sides;s++){float a=s*Mathf.PI*2/sides,b=(s+1)*Mathf.PI*2/sides;var aa=u*Mathf.Cos(a)+w*Mathf.Sin(a);var bb=u*Mathf.Cos(b)+w*Mathf.Sin(b);Quad(points[i-1]+aa*aRadius,points[i-1]+bb*aRadius,points[i]+bb*bRadius,points[i]+aa*bRadius);}
                }
            }
            public void Arch(Vector3 center,float halfWidth,float spring,float rise,float radius)
            {var p=Enumerable.Range(0,17).Select(i=>{float a=i*Mathf.PI/16;return center+new Vector3(Mathf.Cos(a)*halfWidth,spring+Mathf.Sin(a)*rise,0);}).ToArray();Tube(p,radius,8,false);}
            public void Disc(Vector3 center,float radius,float inner)
            {
                for(int j=0;j<64;j++){float a=j*Mathf.PI/32,b=(j+1)*Mathf.PI/32;Vector3 At(float r,float f)=>center+new Vector3(Mathf.Cos(f)*r,0,Mathf.Sin(f)*r);Quad(At(inner,a),At(inner,b),At(radius,b),At(radius,a));}
            }
            public int Save(string name,Transform parent,Material material)
            {
                if(v.Count>220000||t.Count>450000)throw new InvalidOperationException("Generated mesh exceeded its geometry budget: "+name);
                if(v.Count==0)return 0;var mesh=new Mesh{name=name,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,Art+"/"+name+".asset");var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=name.Contains("Backdrop")?ShadowCastingMode.Off:ShadowCastingMode.On;renderer.receiveShadows=!name.Contains("Backdrop");return t.Count/3;
            }
        }
        sealed class Kit
        {
            readonly Dictionary<string,Geo> pieces=new Dictionary<string,Geo>();readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
            public Geo Get(string name,Material material){if(!pieces.TryGetValue(name,out var g)){g=new Geo();pieces.Add(name,g);materials.Add(name,material);}return g;}
            public int Save(string prefix,Transform parent){int n=0;foreach(var row in pieces)n+=row.Value.Save(prefix+"_"+row.Key,parent,materials[row.Key]);return n;}
        }
        static Material Clone(string name,string source,Color tint,float smoothness=.12f)
        {
            var original=AssetDatabase.LoadAssetAtPath<Material>(source);if(original==null)throw new InvalidOperationException("Existing material required: "+source);
            var m=new Material(original){name=name};if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",tint);if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smoothness);m.enableInstancing=true;AssetDatabase.CreateAsset(m,Art+"/"+name+".mat");return m;
        }
        static Material Glow(string name,Color color)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};m.SetColor("_BaseColor",color*.35f);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*.8f);AssetDatabase.CreateAsset(m,Art+"/"+name+".mat");return m;
        }
        static float Hash(float x,float y)=>Mathf.Repeat(Mathf.Sin(x*127.1f+y*311.7f)*43758.5453f,1);
        static Bounds VisualBounds(GameObject go)
        {var renderers=go.GetComponentsInChildren<Renderer>();if(renderers.Length==0)throw new InvalidOperationException("Visual asset has no renderer");var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b;}
        static GameObject Prop(Transform parent,int number,string kind,Vector3 ground,float height,float yaw)
        {
            string file="Assets/Game/Art/Phase9FirstLamentKit_v001/Prefabs/FLP_"+number.ToString("00")+"_"+kind+".prefab";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(file);if(prefab==null)throw new InvalidOperationException("Reuse source missing: "+file);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent.gameObject.scene);go.name="Reused_"+kind;go.transform.SetParent(parent,false);go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var b=VisualBounds(go);go.transform.localScale*=height/Mathf.Max(.01f,b.size.y);b=VisualBounds(go);go.transform.position+=new Vector3(ground.x-b.center.x,ground.y-b.min.y,ground.z-b.center.z);
            foreach(var collider in go.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(collider);
            return go;
        }
        static void Lamp(Transform parent,string name,Vector3 position,Color color,float intensity,float range)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=position;var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;l.lightmapBakeType=LightmapBakeType.Realtime;}
    }
}
