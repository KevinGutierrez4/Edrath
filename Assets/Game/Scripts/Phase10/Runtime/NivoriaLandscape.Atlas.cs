using System;
using System.Collections.Generic;
using Edrath.Exploration;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        static Vector3 authoringHeightOffset;
        Bounds AtlasNavigationBounds()
        {
            var bounds=new Bounds(transform.position+new Vector3(0,10,184),new Vector3(NivoriaAtlasLayout.Width,60,NivoriaAtlasLayout.Depth));
            foreach(var collider in GetComponentsInChildren<Collider>())if(collider.enabled&&!collider.isTrigger)bounds.Encapsulate(collider.bounds);
            bounds.Expand(new Vector3(12,40,12));return bounds;
        }
        public void PlaceAtlasAssembly(string name,Vector3 legacyCentre,Vector3 destination,Action build)
        {
            int first=transform.childCount;var previous=authoringHeightOffset;var delta=destination-legacyCentre;
            authoringHeightOffset=delta;
            try{build();}finally{authoringHeightOffset=previous;}
            var group=new GameObject(name);group.transform.SetParent(transform,false);
            for(int i=transform.childCount-2;i>=first;i--)transform.GetChild(i).SetParent(group.transform,true);
            group.transform.localPosition=delta;
        }
        public void AtlasTerrain()
        {
            const int nx=80,nz=100;var vertices=new Vector3[(nx+1)*(nz+1)];var colors=new Color[vertices.Length];var triangles=new List<int>();
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++)
            {
                var p=new Vector3(-NivoriaAtlasLayout.HalfWidth+x*4,0,NivoriaAtlasLayout.MinZ+z*4);p.y=Height(p.x,p.z);int n=z*(nx+1)+x;vertices[n]=p;
                float d=NivoriaAtlasLayout.RoadDistance(p);colors[n]=new Color(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,8,d)),0,0,1);
            }
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)
            {
                int n=z*(nx+1)+x;
                bool cellRift=AtlasCrevasse((vertices[n]+vertices[n+nx+2])*.5f);
                void Face(int a,int b,int c){var centre=(vertices[a]+vertices[b]+vertices[c])/3;if(NivoriaAtlasLayout.Inside(NivoriaAtlasLayout.ToUV(centre))&&!cellRift)triangles.AddRange(new[]{a,b,c});}
                Face(n,n+nx+1,n+1);Face(n+1,n+nx+1,n+nx+2);
            }
            var material=new Material(Snow){name="AtlasAlignedTerrainSnow"};material.SetFloat("_TerrainTracks",1);materials.Add(material);
            var terrain=Geometry("AtlasAlignedNivoriaTerrain_320x400",Vector3.zero,vertices,triangles.ToArray(),material,true);terrain.GetComponent<MeshFilter>().sharedMesh.colors=colors;
            Box("NivoriaFrozenSea",new Vector3(0,-4,184),new Vector3(460,.2f,540),Water,false);
            var coast=AtlasCatalogue.Load().Region("nivoria").coast;
            for(int i=0;i<coast.Length;i++)
            {
                var a=NivoriaAtlasLayout.FromUV(coast[i]);var b=NivoriaAtlasLayout.FromUV(coast[(i+1)%coast.Length]);int steps=Mathf.CeilToInt(Vector3.Distance(a,b)/12);
                for(int j=0;j<steps;j++){var p=Vector3.Lerp(a,b,(j+.5f)/steps);p.y=1.5f;Boulder("AtlasCoastalGlacier",p,new Vector3(13,9+(i+j)%5,15),i%4==0?Rock:Ice,i*71+j);}
            }
            var rift=NivoriaAtlasLayout.Dungeon(2);Box("CrevasseDepth",new Vector3((AtlasRiftMinX+AtlasRiftMaxX)*.5f,-11,rift.z),new Vector3(AtlasRiftMaxX-AtlasRiftMinX,1,44),Dark);
            foreach(float x in new[]{AtlasRiftMinX-.2f,AtlasRiftMaxX+.2f})Box("CrevasseIceFace",new Vector3(x,-5,rift.z),new Vector3(.4f,10,44),Ice);
            var fill=new GameObject("NivoriaSkyFill");fill.transform.SetParent(transform,false);fill.transform.localRotation=Quaternion.Euler(45,-35,0);var light=fill.AddComponent<Light>();light.type=LightType.Directional;light.intensity=.7f;light.color=new Color(.78f,.87f,1);light.shadows=LightShadows.None;
            AtlasRoadDressing();
        }
        static float AtlasRiftMinX=>Mathf.Round((NivoriaAtlasLayout.Dungeon(2).x-12)/4)*4;
        static float AtlasRiftMaxX=>Mathf.Round((NivoriaAtlasLayout.Dungeon(2).x-6)/4)*4;
        static bool AtlasCrevasse(Vector3 p){var gate=NivoriaAtlasLayout.Dungeon(2);return p.x>AtlasRiftMinX&&p.x<AtlasRiftMaxX&&Mathf.Abs(p.z-gate.z)<22;}
        void AtlasRoadDressing()
        {
            foreach(var route in NivoriaAtlasLayout.RoutesUV)for(int i=1;i<route.Length;i++)
            {
                var a=NivoriaAtlasLayout.FromUV(route[i-1]);var b=NivoriaAtlasLayout.FromUV(route[i]);var side=Vector3.Cross((b-a).normalized,Vector3.up);int count=Mathf.CeilToInt(Vector3.Distance(a,b)/22);
                for(int j=0;j<count;j++)foreach(int sign in new[]{-1,1}){var p=Vector3.Lerp(a,b,(j+.5f)/count)+side*sign*5.5f;if(NivoriaAtlasLayout.RoadDistance(p)<4.7f)continue;p.y=Height(p.x,p.z);Box("AtlasTrailGuideStake",p+Vector3.up*.65f,new Vector3(.14f,1.3f,.14f),Wood);Box("AtlasTrailGuideSnowCap",p+Vector3.up*1.35f,new Vector3(.3f,.15f,.3f),Snow,false);}
            }
            int seed=0;
            for(float z=18;z<366;z+=19)for(float x=-140;x<145;x+=23)
            {
                var p=new Vector3(x+Mathf.Sin(seed*1.7f)*4,0,z+Mathf.Cos(seed)*3);seed++;
                if(!NivoriaAtlasLayout.Inside(NivoriaAtlasLayout.ToUV(p))||NivoriaAtlasLayout.RoadDistance(p)<14||NearAtlasBuilding(p))continue;
                p.y=Height(p.x,p.z);Boulder("AtlasWindCarvedRidge",p+Vector3.up*2,new Vector3(8+seed%5,5+seed%6,10+seed%4),seed%3==0?Rock:Ice,seed);
                Boulder("AtlasDriftOverRidge",p+Vector3.up*4.2f,new Vector3(9+seed%5,1.2f,11+seed%4),Snow,seed+18);
            }
            foreach(var p in NivoriaAtlasLayout.RoadsideWarmth){Brazier(p);var fire=new GameObject("AtlasRoadsideWarmth3D");fire.transform.SetParent(transform,false);fire.transform.localPosition=p+Vector3.up*.7f;fire.AddComponent<NivoriaSettlementFire>();}
        }
        static bool NearAtlasBuilding(Vector3 p)
        {
            if(Vector3.ProjectOnPlane(p-NivoriaAtlasLayout.Town,Vector3.up).magnitude<64||Vector3.ProjectOnPlane(p-NivoriaAtlasLayout.Outpost,Vector3.up).magnitude<35||Vector3.ProjectOnPlane(p-NivoriaAtlasLayout.NorthernRest,Vector3.up).magnitude<25)return true;
            for(int i=0;i<4;i++)if(Vector3.ProjectOnPlane(p-NivoriaAtlasLayout.Dungeon(i),Vector3.up).magnitude<38)return true;return false;
        }
        public void AtlasLandmarks()
        {
            PlaceAtlasAssembly("NaufragosCoastalSalvage",new Vector3(-25,0,70),NivoriaAtlasLayout.Dungeon(0)-Vector3.up*.05f,()=>{
                Wreck(new Vector3(-29,0,81),.8f);Wreck(new Vector3(-35,.1f,58),.55f);
                for(int i=0;i<5;i++)Boulder("CoastalIce",new Vector3(-35+i*2,.3f,72+i*3),new Vector3(5,2,6),Ice,i+33);
                Ribbon("FrozenCoastalBay",new Vector3(-34,0,50),new Vector3(-34,0,100),14,Ice);
            });
            EntranceArt();
            PlaceAtlasAssembly("CryptFuneraryApproach",new Vector3(25,0,145),NivoriaAtlasLayout.Dungeon(3)-Vector3.up*.05f,()=>{
                for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++){float z=130+i*7+(i>=2?8:0);Box("FrozenTomb",new Vector3(29+side*5,.5f,z),new Vector3(2.1f,1,3),Rock);Boulder("TombSnow",new Vector3(29+side*5,1,z),new Vector3(2.5f,.5f,3.5f),Snow,i);}
            });
        }
        public void AtlasFinishExterior()
        {
            PlaceAtlasAssembly("ObservatoryExpeditionRemains",new Vector3(25,0,70),NivoriaAtlasLayout.Dungeon(1)-Vector3.up*.05f,()=>{Instrument(new Vector3(45,Height(45,101),101));Instrument(new Vector3(27,Height(27,94),94));});
            PlaceAtlasAssembly("CryptAncientSarcophagi",new Vector3(25,0,145),NivoriaAtlasLayout.Dungeon(3)-Vector3.up*.05f,()=>{for(int i=0;i<7;i++)Sarcophagus(new Vector3(25+i%2*6,Height(25+i%2*6,171+i*5),171+i*5),.7f);});
            var gate=NivoriaAtlasLayout.Dungeon(2)-Vector3.up*.05f;
            PermafrostExteriorBridge(gate);
            int firstMountain=transform.childCount;
            MountainPeak(gate+new Vector3(39,-12,34),new Vector3(68,65,74),191);
            MountainPeak(gate+new Vector3(43,-15,-36),new Vector3(64,58,70),192);
            MountainPeak(gate+new Vector3(72,-10,0),new Vector3(78,84,88),193);
            for(int i=firstMountain;i<transform.childCount;i++)foreach(var renderer in transform.GetChild(i).GetComponentsInChildren<MeshRenderer>())renderer.shadowCastingMode=ShadowCastingMode.Off;
            var kit=Resources.Load<NivoriaSettlementKit>("Nivoria/Settlement/Kit");
            for(int i=0;i<3;i++){var p=NivoriaAtlasLayout.Outpost+new Vector3(i==2?-24:i==0?-20:20,0,i==2?18:-14);p.y=Height(p.x,p.z);var house=Instantiate(kit.Buildings[i%kit.Buildings.Length],transform);house.name="AtlasNorthernOutpostHouse_"+i;house.transform.localPosition=p;house.transform.localRotation=Quaternion.Euler(0,i==0?-60:i==1?60:180,0);}
        }
    }
}
