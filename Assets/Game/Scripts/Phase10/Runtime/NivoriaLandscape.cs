using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Nivoria
{
    // Owned geometry only: does not collect or rebake the mainland, trees or camera.
    public sealed partial class NivoriaLandscape : MonoBehaviour
    {
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<Material> materials=new List<Material>();
        NavMeshData navigation; NavMeshDataInstance navigationInstance;
        public Material Snow,Ice,Rock,Wood,Dark,Water,Ember,Roof,Metal,Cloth,Masonry;
        public Transform Root=>transform;
        public static float Height(float x,float z)=>Edrath.Exploration.NivoriaAtlasLayout.Height(new Vector3(x,0,z)+authoringHeightOffset);
        public void Initialise()
        {
            Snow=Mat("Snow",new Color(.72f,.81f,.84f)); Ice=Mat("BlueIce",new Color(.22f,.45f,.57f));
            Rock=Mat("FrozenSlate",new Color(.19f,.27f,.31f)); Wood=Mat("WreckTimber",new Color(.23f,.16f,.12f));
            Dark=Mat("DeepCrevasse",new Color(.035f,.09f,.13f));Water=Mat("MeltWater",new Color(.08f,.30f,.39f));
            Roof=Mat("RoofSlate",new Color(.23f,.3f,.35f));Metal=Mat("OldIron",new Color(.3f,.24f,.18f));Cloth=Mat("BlueCloth",new Color(.25f,.35f,.45f));
            Masonry=Mat("Masonry",new Color(.2f,.27f,.3f));
            Ember=Mat("Fire",new Color(1,.42f,.05f));Ember.EnableKeyword("_EMISSION");Ember.SetColor("_EmissionColor",new Color(3,.65f,.04f));
        }
        Material Mat(string name,Color color)=>RegionalMaterial(name,color);
        public GameObject Box(string name,Vector3 p,Vector3 size,Material m,bool solid=true)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(transform,false);g.transform.localPosition=p;g.transform.localScale=size;g.GetComponent<MeshFilter>().sharedMesh=ReadableBox;g.GetComponent<Renderer>().sharedMaterial=m;
            if(!solid){var c=g.GetComponent<Collider>();c.enabled=false;Destroy(c);}return g;
        }
        public GameObject Boulder(string name,Vector3 p,Vector3 size,Material m,int seed)
        {
            // Low resolution latitude rings; asymmetry is deterministic and shared by collision.
            const int rings=5,sides=9;var v=new Vector3[(rings+1)*sides];var t=new List<int>();
            for(int r=0;r<=rings;r++)for(int s=0;s<sides;s++){
                float a=s*Mathf.PI*2/sides,lat=r*Mathf.PI/rings,noise=1+.14f*Mathf.Sin(s*2.7f+r*1.9f+seed);
                v[r*sides+s]=Vector3.Scale(new Vector3(Mathf.Sin(lat)*Mathf.Cos(a)*noise,Mathf.Cos(lat),Mathf.Sin(lat)*Mathf.Sin(a)*noise),size)*.5f;
                if(r<rings){int n=(s+1)%sides,i=r*sides+s,j=r*sides+n;t.AddRange(new[]{i,j,i+sides,j,j+sides,i+sides});}}
            return Geometry(name,p,v,t.ToArray(),m,true);
        }
        GameObject Geometry(string name,Vector3 p,Vector3[] v,int[] t,Material m,bool solid)
        {
            var mesh=new Mesh{name=name};mesh.vertices=v;mesh.triangles=t;mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            var g=new GameObject(name);g.transform.SetParent(transform,false);g.transform.localPosition=p;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=m;if(solid)g.AddComponent<MeshCollider>().sharedMesh=mesh;return g;
        }
        public void Terrain()=>AtlasTerrain();
        void Ribbon(string name,Vector3 from,Vector3 to,float width,Material material)
        {
            if(name=="WindScouredTrack"||name=="BranchTrack")return; // The terrain shader blends these tracks without overlay seams.
            int sections=Mathf.CeilToInt(Vector3.Distance(from,to)/3);var vertices=new Vector3[(sections+1)*2];var triangles=new List<int>();var side=Vector3.Cross((to-from).normalized,Vector3.up);
            for(int i=0;i<=sections;i++){
                float u=i/(float)sections;var centre=Vector3.Lerp(from,to,u);centre+=side*(Mathf.Sin(u*Mathf.PI)*Mathf.Sin(u*Mathf.PI*3)*1.4f);float half=width*.5f+.35f*Mathf.Sin(i*1.7f);
                for(int s=0;s<2;s++){var p=centre+side*(s==0?-half:half);p.y=Height(p.x,p.z)+.035f;vertices[i*2+s]=p;}
                if(i<sections){int n=i*2;triangles.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}}
            Geometry(name,Vector3.zero,vertices,triangles.ToArray(),material,false);
        }
        public void Shelter(Vector3 p)
        {
            for(int side=-1;side<=1;side+=2){Boulder("WindBreak",p+new Vector3(side*7,2,1),new Vector3(3,5,15),Rock,side+9);
                var roof=Box("ShelterTimberRoof",p+new Vector3(side*3.5f,4.2f,0),new Vector3(8,.3f,14),Wood);roof.transform.localRotation=Quaternion.Euler(0,0,side*12);}
            foreach(int side in new[]{-1,1})Box("ShelterBackWall",p+new Vector3(side*5.6f,2,6.3f),new Vector3(3,4,.7f),Wood);
            for(int i=0;i<5;i++)Box("RoofSnow",p+new Vector3(-5+i*2.5f,4.9f-Mathf.Abs(i-2)*.25f,0),new Vector3(2.6f,.25f,14),Snow,false);
            Boulder("Hearth",p+new Vector3(3,.35f,0),new Vector3(2,.7f,2),Rock,7);
            for(int i=0;i<4;i++){var log=Box("Firewood",p+new Vector3(3,.65f,0),new Vector3(1.4f,.18f,.25f),Wood,false);log.transform.localRotation=Quaternion.Euler(0,i*45,0);}
            var fire=Box("Embers",p+new Vector3(3,.66f,0),new Vector3(.65f,.08f,.65f),Ember,false);
            var light=fire.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.63f,.28f);light.intensity=5;light.range=16;light.shadows=LightShadows.None;
            var fill=new GameObject("ShelterWarmFill");fill.transform.SetParent(transform,false);fill.transform.localPosition=p+new Vector3(0,2.8f,-3);var l=fill.AddComponent<Light>();l.type=LightType.Point;l.range=16;l.intensity=3;l.color=new Color(1,.8f,.58f);l.shadows=LightShadows.None;
        }
        public void Wreck(Vector3 p,float scale=1)=>ShipHull(p,scale);
        public void Landmarks()=>AtlasLandmarks();
        public void Arch(Vector3 p,float width,float height)
        {
            for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++)Box("FuneraryPillar",p+new Vector3(side*(width*.5f+1),i*height/5+height/10,0),new Vector3(2,height/5-.07f,2.5f),Masonry);
            int segments=Mathf.CeilToInt(Mathf.PI*(width*.5f+1)/1.6f);float chord=2*(width*.5f+1)*Mathf.Sin(Mathf.PI/(2*segments));for(int i=0;i<=segments;i++){float a=i*Mathf.PI/segments;var b=Box("ArchVoussoir",p+new Vector3(Mathf.Cos(a)*(width*.5f+1),height+Mathf.Sin(a)*(width*.5f+1),0),new Vector3(chord+.06f,1.7f,2.5f),Masonry);b.transform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);}
        }
        public void Bake()
        {
            Physics.SyncTransforms();var sources=new List<NavMeshBuildSource>();
            foreach(var c in GetComponentsInChildren<Collider>()){
                if(!c.enabled||c.isTrigger||c.GetComponentInParent<NivoriaSpatialGate>()!=null)continue;
                if(c is MeshCollider mc&&mc.sharedMesh!=null)sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,sourceObject=mc.sharedMesh,transform=mc.transform.localToWorldMatrix,area=0});
                else if(c is BoxCollider b)sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=b.size,transform=b.transform.localToWorldMatrix*Matrix4x4.Translate(b.center),area=0});
            }
            var settings=NavMesh.GetSettingsByIndex(0);navigation=NavMeshBuilder.BuildNavMeshData(settings,sources,AtlasNavigationBounds(),Vector3.zero,Quaternion.identity);
            if(navigation==null)throw new System.InvalidOperationException("Nivoria navigation bake returned no data");navigationInstance=NavMesh.AddNavMeshData(navigation);
        }
        void OnDestroy(){if(navigationInstance.valid)navigationInstance.Remove();if(navigation!=null)Destroy(navigation);foreach(var m in meshes)if(m!=null)Destroy(m);foreach(var m in materials)if(m!=null)Destroy(m);}
    }
}
