using System.Collections.Generic;
using Edrath.Exploration;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
namespace Edrath.Ignaroth
{
    public sealed partial class IgnarothLandscape:MonoBehaviour
    {
        readonly List<Mesh> meshes=new List<Mesh>();readonly List<Material> materials=new List<Material>();readonly List<TextMesh> labels=new List<TextMesh>();
        Material rock,ash,iron,lava,crystal;NavMeshData nav;NavMeshDataInstance navInstance;float clock;
        public float Clock=>clock;
        Material Surface(string name,Color color,float hot=0){var shader=Resources.Load<Shader>("Ignaroth/VolcanicSurface");if(shader==null)throw new System.InvalidOperationException("Volcanic surface shader missing");var m=new Material(shader){name=name};m.SetColor("_BaseColor",color);m.SetFloat("_Heat",hot);materials.Add(m);return m;}
        GameObject Box(string name,Vector3 p,Vector3 size,Material mat,bool solid=true){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(transform,false);g.transform.localPosition=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;if(!solid){var c=g.GetComponent<Collider>();c.enabled=false;Destroy(c);}return g;}
        void Shard(string name,Vector3 p,Vector3 size,Material mat,int seed){
            // Three irregular rings give basalt a broken silhouette without smooth ellipsoids.
            const int sides=9;var v=new Vector3[sides*3+2];var triangles=new List<int>();
            for(int r=0;r<3;r++)for(int j=0;j<sides;j++){float angle=j*Mathf.PI*2/sides;float radius=(r==1?.52f:.35f)*(1+.16f*Mathf.Sin(seed*13+j*7+r*3));v[r*sides+j]=new Vector3(Mathf.Cos(angle)*radius,(r-1)*.35f+.035f*Mathf.Sin(j*3+seed),Mathf.Sin(angle)*radius);}
            v[27]=Vector3.down*.4f;v[28]=Vector3.up*.47f;
            for(int j=0;j<sides;j++){int k=(j+1)%sides;triangles.AddRange(new[]{27,j,k,28,18+k,18+j});for(int r=0;r<2;r++){int a=r*sides+j,b=r*sides+k;triangles.AddRange(new[]{a,a+sides,b,b,a+sides,b+sides});}}
            var g=MeshObject(name,v,triangles.ToArray(),mat,false);g.transform.localPosition=p;g.transform.localScale=size;g.transform.localRotation=Quaternion.Euler(0,seed*37,0);
        }
        GameObject MeshObject(string name,Vector3[] v,int[] t,Material mat,bool solid){var m=new Mesh{name=name,indexFormat=v.Length>65000?IndexFormat.UInt32:IndexFormat.UInt16};m.vertices=v;m.triangles=t;m.RecalculateNormals();m.RecalculateBounds();meshes.Add(m);var g=new GameObject(name);g.transform.SetParent(transform,false);g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterial=mat;if(solid)g.AddComponent<MeshCollider>().sharedMesh=m;return g;}
        public void Label(string value,Vector3 p){var g=new GameObject("IgnarothWorldLabel");g.transform.SetParent(transform,false);g.transform.localPosition=p;var t=g.AddComponent<TextMesh>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.GetComponent<Renderer>().sharedMaterial=t.font.material;t.text=value;t.fontSize=40;t.characterSize=.05f;t.anchor=TextAnchor.MiddleCenter;g.AddComponent<Edrath.Nivoria.NivoriaRouteLabel>();labels.Add(t);}
        static bool Inside(Vector2 q){var poly=AtlasCatalogue.Load().Region("ignaroth").coast;bool inside=false;for(int i=0,j=poly.Length-1;i<poly.Length;j=i++)if((poly[i].y>q.y)!=(poly[j].y>q.y)&&q.x<(poly[j].x-poly[i].x)*(q.y-poly[i].y)/(poly[j].y-poly[i].y)+poly[i].x)inside=!inside;return inside;}
        public void Build()
        {
            rock=Surface("IgnarothBasalt",new Color(.085f,.075f,.075f));ash=Surface("IgnarothAsh",new Color(.22f,.19f,.17f));iron=Surface("IgnarothObsidian",new Color(.075f,.065f,.095f));lava=Surface("IgnarothLava",new Color(.5f,.07f,.008f),1);crystal=Surface("IgnarothHotMineral",new Color(.36f,.14f,.035f),.35f);
            const int nx=160,nz=192;var v=new Vector3[(nx+1)*(nz+1)];var t=new List<int>();
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++){var uv=new Vector2(x/(float)nx,z/(float)nz);v[z*(nx+1)+x]=IgnarothLayout.Ground(IgnarothLayout.FromUV(uv))-Vector3.up*.06f;}
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++){if(!Inside(new Vector2((x+.5f)/nx,(z+.5f)/nz)))continue;int a=z*(nx+1)+x;t.AddRange(new[]{a,a+nx+1,a+1,a+1,a+nx+1,a+nx+2});}
            var ground=Surface("IgnarothGround",new Color(.34f,.29f,.24f));ground.SetFloat("_Terrain",1);
            var terrain=MeshObject("IgnarothVolcanicTerrain",v,t.ToArray(),ground,true);
            var colors=new Color[v.Length];
            for(int i=0;i<v.Length;i++)
            {
                float road=IgnarothLayout.RoadDistance(v[i]);
                colors[i]=new Color(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.5f,9,road)),
                    IgnarothLayout.MoltenGround(v[i],road),0,1);
            }
            terrain.GetComponent<MeshFilter>().sharedMesh.colors=colors;
            BuildCoast(v,t);
            ScatterGeology();
            for(int i=0;i<3;i++){var p=IgnarothLayout.Vent(i);Shard("VisibleThermalVent",p-Vector3.up*.2f,new Vector3(14,.8f,14),lava,i);for(int j=0;j<7;j++){float a=j*Mathf.PI*2/7;Shard("VentBasaltLip",p+new Vector3(Mathf.Cos(a)*6,.2f,Mathf.Sin(a)*6),new Vector3(2.5f,1.1f,2),rock,j+i*7);}var l=new GameObject("VentRadiance");l.transform.SetParent(transform,false);l.transform.localPosition=p+Vector3.up*2;var light=l.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.25f,.04f);light.intensity=4;light.range=22;light.shadows=LightShadows.None;Label("Fumarola · calor intenso",p+new Vector3(0,3,0));}
            Refuge();for(int i=0;i<4;i++)Entrance(i); DressRegion();
            BuildVolcanicLandmarks();
            Label("XAL’KORA · regreso",IgnarothLayout.Entry+Vector3.up*2.4f);
            Physics.SyncTransforms();var sources=new List<NavMeshBuildSource>();foreach(var c in GetComponentsInChildren<Collider>()){if(!c.enabled||c.isTrigger)continue;if(c is MeshCollider mesh)sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,sourceObject=mesh.sharedMesh,transform=mesh.transform.localToWorldMatrix,area=0});else if(c is BoxCollider box)sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=box.size,transform=box.transform.localToWorldMatrix*Matrix4x4.Translate(box.center),area=0});}var bounds=new Bounds(transform.position+new Vector3(0,20,200),new Vector3(440,100,540));nav=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),sources,bounds,Vector3.zero,Quaternion.identity);if(nav==null)throw new System.InvalidOperationException("Ignaroth navigation failed");navInstance=NavMesh.AddNavMeshData(nav);
        }
        void Refuge()
        {
            var p=IgnarothLayout.Refuge;
            // Open cooling pavilion, with views through the columns to the streets.
            foreach(int side in new[]{-1,1})
                foreach(float z in new[]{0f,5f,10f})
                {
                    var basePoint=p+new Vector3(side*5.3f,0,z);
                    Lathe("Columna estriada del refugio",basePoint,ash,8,new Vector2(.95f,-.5f),
                        new Vector2(.95f,.4f),new Vector2(.69f,.65f),new Vector2(.55f,4.1f),
                        new Vector2(.83f,4.45f),new Vector2(.87f,4.8f));
                    Beam("Nervio de la bóveda",basePoint+Vector3.up*4.65f,
                        p+new Vector3(0,6.15f,z),.38f,.42f,iron);
                }
            for(int bay=0;bay<3;bay++)
            {
                var pilar=p+Vector3.forward*(bay*5);
                if(bay>0)Vault("Arco transversal",pilar,5.25f,2.4f,1,rock);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var roof=Box("Cubierta de la galería",p+new Vector3(side*2.7f,6.15f,5),
                    new Vector3(5.7f,.3f,11.2f),iron,false);
                roof.transform.localRotation=Quaternion.Euler(0,0,-side*14);
                Box("Banco de enfriamiento",p+new Vector3(side*3.9f,.42f,5),
                    new Vector3(1.15f,.84f,4.3f),rock);
            }
            Label("REFUGIO · descansar y guardar",p+Vector3.up*2.8f);
        }
        void BuildCoast(Vector3[] terrain, List<int> triangles)
        {
            var edges = new HashSet<(int, int)>();
            void Edge(int a, int b)
            {
                if (!edges.Remove((b,a))) edges.Add((a,b));
            }
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Edge(triangles[i], triangles[i+1]);
                Edge(triangles[i+1], triangles[i+2]);
                Edge(triangles[i+2], triangles[i]);
            }
            var vertices = new List<Vector3>();
            var faces = new List<int>();
            foreach (var edge in edges)
            {
                var a = terrain[edge.Item1];
                var b = terrain[edge.Item2];
                int start = vertices.Count;
                vertices.Add(b);
                vertices.Add(a);
                vertices.Add(new Vector3(b.x,-8,b.z));
                vertices.Add(new Vector3(a.x,-8,a.z));
                faces.AddRange(new[]{start,start+1,start+2,start+2,start+1,start+3});
            }
            MeshObject("Coastal basalt escarpment", vertices.ToArray(), faces.ToArray(), rock, false);
            var sea = Surface("Ignaroth offshore water", new Color(.028f,.11f,.13f));
            sea.SetFloat("_Sea",1);
            Box("Ignaroth coastal sea", new Vector3(0,-4,200), new Vector3(920,.3f,1020), sea, false);
        }
        void Entrance(int id)
        {
            var p=IgnarothLayout.Mouth(id);
            var name=AtlasCatalogue.Load().Region("ignaroth").sites[id].name;
            Label(name,p+Vector3.up*3);
        }
        public void Tick(Camera camera,Transform actor,bool active,float dt){TickPlumes(active);if(active)clock+=dt;foreach(var m in materials)m.SetFloat("_Clock",clock);foreach(var label in labels)if(label!=null)label.GetComponent<Edrath.Nivoria.NivoriaRouteLabel>().Tick(camera,actor,active);}
        void OnDestroy(){if(navInstance.valid)navInstance.Remove();if(nav!=null)Destroy(nav);foreach(var m in meshes)if(m!=null)Destroy(m);foreach(var m in materials)if(m!=null)Destroy(m);}
    }
}
