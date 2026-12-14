using System;
using System.Collections.Generic;
using System.Linq;
using Edrath.Veldrath;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Xalkora
{
    // Owns only the new region's art instances, materials, meshes and reversible atmosphere.
    public sealed class XalkoraMapArt:MonoBehaviour
    {
        readonly List<Mesh> meshes=new List<Mesh>();readonly List<Material> materials=new List<Material>();
        readonly List<Vector3> treeFeet=new List<Vector3>();System.Random random;XalkoraVisualLibrary library;Transform player;
        Material soil,leaf,leafLight,bark,stem,cap,capBlue,resin,water,mist,shaft,sky;Light regionSun,oldSun;Light[] previousDirectionals;bool[] previousLightStates;Material oldSky;bool built,climate;bool oldFog;Color oldFogColor,oldAmbient;float oldFogDensity;FogMode oldFogMode;AmbientMode oldAmbientMode;
        public int Models{get;private set;}public int LeafBlades{get;private set;}
        float Range(float lo,float hi)=>lo+(float)random.NextDouble()*(hi-lo);
        public void Build(Transform actor)
        {
            if(built)throw new InvalidOperationException("Build jungle art once");player=actor;random=new System.Random(11072026);library=Resources.Load<XalkoraVisualLibrary>("Phase11/XalkoraVisualLibrary");if(library==null)throw new InvalidOperationException("Prepare the owned jungle visual library before presentation");
            foreach(var renderer in GetComponentsInChildren<MeshRenderer>())renderer.enabled=false;var exterior=transform.Find("Exterior");if(exterior!=null)exterior.GetComponent<Collider>().enabled=false;
            soil=Surface("WetSoil",new Color(.10f,.20f,.065f),new Color(.25f,.35f,.11f),0);leaf=Surface("DeepJungleLeaves",new Color(.045f,.22f,.06f),new Color(.24f,.49f,.09f),1);leafLight=Surface("SunlitJungleLeaves",new Color(.09f,.31f,.06f),new Color(.39f,.59f,.12f),1);
            bark=Surface("LivingJungleBark",new Color(.095f,.068f,.035f),new Color(.23f,.21f,.09f),3);stem=Surface("MushroomStem",new Color(.27f,.22f,.18f),new Color(.51f,.46f,.34f),4);cap=Surface("VioletBioluminescence",new Color(.19f,.055f,.29f),new Color(.69f,.24f,.91f),2,.7f);capBlue=Surface("JadeBioluminescence",new Color(.035f,.23f,.21f),new Color(.20f,.72f,.46f),2,.55f);sky=Custom("Edrath/Xalkora/Sky","ForestSky");
            resin=Surface("CrystallisedJadeResin",new Color(.09f,.25f,.055f),new Color(.35f,.8f,.17f),4,.25f);water=Custom("Edrath/Xalkora/Water","JungleRiver");mist=Custom("Edrath/Xalkora/Mist","LowLivingMist");shaft=Custom("Edrath/Xalkora/Mist","WarmCanopyShaft");shaft.SetColor("_BaseColor",new Color(.83f,.85f,.43f,.085f));
            Terrain(Vector3.zero,144,236,true,-10);
            River();
            for(int i=0;i<190;i++)
            {
                var p=new Vector3(Range(-64,64),0,Range(2,222));if(Clearance(p,-1)<6.2f||Mathf.Abs(p.x-RiverX(p.z))<9||Vector3.Distance(p,XalkoraRoutes.ExteriorEntry-XalkoraRoutes.Origin)<11||Vector3.Distance(p,XalkoraRoutes.Refuge-XalkoraRoutes.Origin)<11)continue;p.y=Height(p,-1);Tree(p,Range(12,19),i);
            }
            for(int i=0;i<520;i++)
            {
                var p=new Vector3(Range(-65,65),0,Range(0,224));if(Clearance(p,-1)<2.6f||Mathf.Abs(p.x-RiverX(p.z))<6)continue;p.y=Height(p,-1);Undergrowth(p,Range(.65f,1.45f),i);
            }
            for(int id=0;id<4;id++)
            {
                var offset=XalkoraRoutes.RoomOrigin(id)-XalkoraRoutes.Origin;Terrain(offset,106,120,false,-14,id);
                DressRoom(id,offset);DressEntrance(id);
            }
            Fit("RitualRuins",XalkoraRoutes.Refuge-XalkoraRoutes.Origin+new Vector3(-5,0,4),4.6f,24);
            Fit("RuinStairs",XalkoraRoutes.Refuge-XalkoraRoutes.Origin+new Vector3(-4,-.12f,1),.65f,180);
            for(int i=0;i<8;i++){var p=XalkoraRoutes.Refuge-XalkoraRoutes.Origin+new Vector3(Mathf.Cos(i)*10,0,Mathf.Sin(i)*10);if(Clearance(p,-1)>3)Undergrowth(p,1.4f,i);}
            var sunlight=new GameObject("XalkoraFilteredSun");sunlight.transform.SetParent(transform,false);sunlight.transform.localRotation=Quaternion.Euler(49,-32,0);var sun=sunlight.AddComponent<Light>();regionSun=sun;sun.type=LightType.Directional;sun.color=new Color(1,.89f,.64f);sun.intensity=1.45f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.9f;sun.shadowBias=.035f;sun.shadowNormalBias=.18f;
            for(int i=0;i<12;i++)LightAt(new Vector3(Range(-35,35),3,25+i*15),i%3==0?new Color(.58f,.23f,.9f):new Color(.36f,.74f,.36f),2.3f,11);
            Atmosphere();built=true;ApplyClimate();
        }
        Material Surface(string name,Color baseColor,Color accent,float kind,float glow=0)
        {
            var m=Custom("Edrath/Xalkora/Surface",name);m.SetColor("_BaseColor",baseColor);m.SetColor("_Accent",accent);m.SetFloat("_Kind",kind);m.SetFloat("_Emission",glow);return m;
        }
        Material Custom(string shaderName,string name){var shader=Shader.Find(shaderName);if(shader==null||!shader.isSupported)throw new InvalidOperationException("Jungle shader missing/unsupported: "+shaderName);var m=new Material(shader){name=name};materials.Add(m);return m;}
        static float Distance(Vector3 p,Vector3 a,Vector3 b){var delta=b-a;float t=Mathf.Clamp01(Vector3.Dot(p-a,delta)/Mathf.Max(.001f,delta.sqrMagnitude));return Vector3.ProjectOnPlane(p-(a+delta*t),Vector3.up).magnitude;}
        static float RiverX(float z)=>-49+Mathf.Sin(z*.036f)*7;
        public static float Clearance(Vector3 p,int room)
        {
            float closest=float.PositiveInfinity;
            if(room<0)
            {
                var points=new[]{XalkoraRoutes.ExteriorEntry-XalkoraRoutes.Origin,XalkoraRoutes.Entrance(0)-XalkoraRoutes.Origin,XalkoraRoutes.Entrance(1)-XalkoraRoutes.Origin,XalkoraRoutes.Entrance(2)-XalkoraRoutes.Origin,XalkoraRoutes.Entrance(3)-XalkoraRoutes.Origin,XalkoraRoutes.Refuge-XalkoraRoutes.Origin};
                for(int i=1;i<points.Length;i++)closest=Mathf.Min(closest,Distance(p,points[i-1],points[i]));closest=Mathf.Min(closest,Distance(p,points[0],points[5]));
            }
            else
            {
                var points=XalkoraRoutes.Paths[room];for(int i=1;i<points.Length;i++)closest=Mathf.Min(closest,Distance(p,points[i-1],points[i]));var guardian=XalkoraRoutes.Guardian(room)-XalkoraRoutes.RoomOrigin(room);closest=Mathf.Min(closest,Vector3.ProjectOnPlane(p-guardian,Vector3.up).magnitude-10);
                if(room>0){closest=Mathf.Min(closest,Distance(p,points[2],guardian));closest=Mathf.Min(closest,Distance(p,points[4],guardian));}
            }
            return closest;
        }
        static float Height(Vector3 p,int room)
        {
            float flatten=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.5f,10,Clearance(p,room)));float relief=(.5f+.5f*Mathf.Sin(p.x*.13f)*Mathf.Cos(p.z*.08f))*2.6f*flatten;
            if(room<0){float river=Mathf.Abs(p.x-RiverX(p.z));if(river<7)relief=Mathf.Lerp(-1.3f,.2f,Mathf.SmoothStep(0,1,river/7));}
            return relief;
        }
        void Terrain(Vector3 origin,float width,float depth,bool exterior,float minZ,int room=-1)
        {
            int columns=Mathf.CeilToInt(width/2),rows=Mathf.CeilToInt(depth/2);var v=new Vector3[(columns+1)*(rows+1)];var uv=new Vector2[v.Length];var colors=new Color[v.Length];var t=new List<int>(columns*rows*6);
            for(int z=0;z<=rows;z++)for(int x=0;x<=columns;x++)
            {
                int i=z*(columns+1)+x;var p=new Vector3(-width/2+width*x/columns,0,minZ+depth*z/rows);p.y=Height(p,room);v[i]=origin+p;uv[i]=new Vector2(p.x,p.z);colors[i]=new Color(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.8f,4.7f,Clearance(p,room))),0,0,1);
                if(x<columns&&z<rows){int n=i+columns+1;t.AddRange(new[]{i,n,i+1,i+1,n,n+1});}
            }
            MeshObject(exterior?"XalkoraSculptedExterior":"SculptedDungeon_"+room,v,t.ToArray(),uv,colors,soil,true);
        }
        GameObject MeshObject(string label,Vector3[] vertices,int[] triangles,Vector2[] uv,Color[] colors,Material material,bool collision=false)
        {
            if(Array.Exists(vertices,p=>!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(p.z)))throw new InvalidOperationException("Non-finite jungle geometry: "+label);var mesh=new Mesh{name=label};mesh.vertices=vertices;mesh.triangles=triangles;if(uv!=null)mesh.uv=uv;if(colors!=null)mesh.colors=colors;mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);var go=new GameObject(label);go.transform.SetParent(transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;if(collision)go.AddComponent<MeshCollider>().sharedMesh=mesh;return go;
        }
        GameObject Fit(string suffix,Vector3 at,float height,float yaw)
        {
            var entry=library.entries.FirstOrDefault(e=>e.id.EndsWith(suffix,StringComparison.Ordinal));if(entry?.prefab==null)throw new InvalidOperationException("Existing kit piece missing: "+suffix);
            var go=Instantiate(entry.prefab,transform);go.name="Xalkora_"+suffix;go.transform.localPosition=at;go.transform.localRotation=Quaternion.Euler(0,yaw,0);foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;foreach(var b in go.GetComponentsInChildren<MonoBehaviour>())b.enabled=false;
            var renderers=go.GetComponentsInChildren<Renderer>();if(renderers.Length==0)throw new InvalidOperationException("Visual kit piece has no renderer");var bounds=renderers[0].bounds;foreach(var r in renderers){bounds.Encapsulate(r.bounds);r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;}go.transform.localScale*=height/Mathf.Max(.01f,bounds.size.y);bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);go.transform.position+=Vector3.up*(transform.TransformPoint(at).y-bounds.min.y-.09f);Models++;return go;
        }
        void Tree(Vector3 foot,float height,int seed)
        {
            if(seed%7==0)Fit("TreeBroad",foot,height,Range(0,360));else LivingTrunk(foot,height,seed);treeFeet.Add(foot);
            if(seed%4==0){Canopy(foot+Vector3.up*height*.87f,22,4.1f,.55f,leafLight);Canopy(foot+Vector3.up*height*.68f,80,1.5f,2.9f,leaf);}
            else{Canopy(foot+Vector3.up*height*.83f,150,1.5f,3.7f,seed%3==0?leafLight:leaf);Canopy(foot+Vector3.up*height*.65f,95,1.35f,2.8f,leaf);}
            Fit("RootLow",foot+new Vector3(1,0,0),Range(.35f,.7f),Range(0,360));
            var proxy=new GameObject("TreeCollisionProxy");proxy.transform.SetParent(transform,false);proxy.transform.localPosition=foot+Vector3.up*height*.35f;var box=proxy.AddComponent<BoxCollider>();box.size=new Vector3(1.25f,height*.7f,1.25f);
            for(int i=0;i<3;i++){float angle=Range(0,6.283f);var p=foot+new Vector3(Mathf.Sin(angle)*Range(1.5f,3),0,Mathf.Cos(angle)*Range(1.5f,3));if(Clearance(p,-1)>3)Undergrowth(p,Range(.8f,1.5f),seed+i);}
        }
        void LivingTrunk(Vector3 foot,float height,int seed)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            void Tube(Vector3 from,Vector3 to,float a,float b)
            {
                var axis=(to-from).normalized;var side=Vector3.Cross(axis,Vector3.forward).normalized;if(side.sqrMagnitude<.1f)side=Vector3.right;var cross=Vector3.Cross(axis,side);const int sides=9;
                for(int j=0;j<sides;j++){float p=j*Mathf.PI*2/sides,q=(j+1)*Mathf.PI*2/sides;var u=side*Mathf.Cos(p)+cross*Mathf.Sin(p);var v=side*Mathf.Cos(q)+cross*Mathf.Sin(q);int n=vertices.Count;vertices.Add(from+u*a);vertices.Add(to+u*b);vertices.Add(to+v*b);vertices.Add(from+v*a);uv.Add(new Vector2(j/(float)sides,0));uv.Add(new Vector2(j/(float)sides,1));uv.Add(new Vector2((j+1)/(float)sides,1));uv.Add(new Vector2((j+1)/(float)sides,0));triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
            }
            var prior=foot;for(int i=1;i<=8;i++){float t=i/8f;var next=foot+new Vector3(Mathf.Sin(t*2+seed)*t*.8f,height*t,Mathf.Cos(t*2+seed)*t*.65f);Tube(prior,next,Mathf.Lerp(.7f,.09f,(i-1)/8f),Mathf.Lerp(.7f,.09f,t));prior=next;}
            for(int i=0;i<5;i++){float angle=i*Mathf.PI*.4f+seed;var dir=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));var root=foot+dir*Range(2,3.4f);root.y=Height(root,-1)+.035f;Tube(foot+Vector3.up*.65f,root,.38f,.045f);var branch=foot+Vector3.up*height*(.6f+i*.035f);Tube(branch,branch+dir*Range(2.2f,3.4f)+Vector3.up*height*.15f,.19f,.04f);}
            MeshObject("AuthoredTaperedLivingTree",vertices.ToArray(),triangles.ToArray(),uv.ToArray(),null,bark);
        }
        void Canopy(Vector3 center,int count,float length,float spread,Material material)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int leafIndex=0;leafIndex<count;leafIndex++)
            {
                float angle=leafIndex*2.399963f+Range(-.18f,.18f);float l=length*Range(.7f,1.2f),w=l*Range(.13f,.23f);var forward=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));var side=Vector3.Cross(Vector3.up,forward);var root=center+forward*Range(0,spread)+Vector3.up*Range(-spread*.4f,spread*.4f);int first=v.Count;
                for(int k=0;k<=7;k++)
                {
                    float f=k/7f,width=Mathf.Pow(Mathf.Max(0,Mathf.Sin(f*Mathf.PI)),.7f)*w;var spine=root+forward*l*f+Vector3.up*(Mathf.Sin(f*Mathf.PI)*l*.24f-f*f*l*.22f);
                    v.Add(spine-side*width);v.Add(spine+Vector3.up*.045f);v.Add(spine+side*width);uv.Add(new Vector2(0,f));uv.Add(new Vector2(.5f,f));uv.Add(new Vector2(1,f));
                    if(k<7)for(int j=0;j<2;j++){int a=first+k*3+j;t.AddRange(new[]{a,a+3,a+1,a+1,a+3,a+4});}
                }
                LeafBlades++;
            }
            MeshObject("AuthoredBroadleafCanopy",v.ToArray(),t.ToArray(),uv.ToArray(),null,material);
        }
        void Undergrowth(Vector3 at,float scale,int seed)
        {
            if(seed%4==0)Fit("MossRock",at,scale*.6f,Range(0,360));else if(seed%4==1)Fit("VioletGrowth",at,scale*.65f,Range(0,360));else Canopy(at+Vector3.up*.12f,7,scale,.12f,seed%2==0?leafLight:leaf);
            if(seed%5==0)for(int i=0;i<3;i++)Mushroom(at+new Vector3(Range(-.7f,.7f),0,Range(-.7f,.7f)),scale*Range(.3f,.7f),seed%2==0?cap:capBlue);
        }
        void Mushroom(Vector3 at,float height,Material material)
        {
            var stalk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);stalk.name="FungalStem";stalk.transform.SetParent(transform,false);stalk.transform.localPosition=at+Vector3.up*height*.45f;stalk.transform.localScale=new Vector3(height*.18f,height*.45f,height*.18f);stalk.GetComponent<Collider>().enabled=false;stalk.GetComponent<Renderer>().sharedMaterial=stem;
            const int sides=20,rings=6;var v=new Vector3[(rings+1)*(sides+1)];var uv=new Vector2[v.Length];var triangles=new List<int>();
            for(int y=0;y<=rings;y++)for(int x=0;x<=sides;x++){float a=x*Mathf.PI*2/sides,f=y/(float)rings,r=Mathf.Sin(f*Mathf.PI*.5f)*height*.8f;int i=y*(sides+1)+x;v[i]=at+new Vector3(Mathf.Sin(a)*r,height*(.8f+.48f*Mathf.Cos(f*Mathf.PI*.5f)),Mathf.Cos(a)*r);uv[i]=new Vector2(x/(float)sides,f);if(y<rings&&x<sides){int n=i+sides+1;triangles.AddRange(new[]{i,n,i+1,i+1,n,n+1});}}
            MeshObject("LuminousFungalCap",v,triangles.ToArray(),uv,null,material);
        }
        void River()
        {
            const int steps=110;var v=new Vector3[(steps+1)*2];var uv=new Vector2[v.Length];var t=new List<int>();for(int i=0;i<=steps;i++){float z=i*2,x=RiverX(z);v[i*2]=new Vector3(x-6,-.28f,z);v[i*2+1]=new Vector3(x+6,-.28f,z);uv[i*2]=new Vector2(0,i/10f);uv[i*2+1]=new Vector2(1,i/10f);if(i<steps){int n=i*2;t.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3});}}
            MeshObject("LivingJadeRiver",v,t.ToArray(),uv,null,water);
            for(int i=0;i<55;i++){float z=i*4,x=RiverX(z),side=i%2==0?-1:1;var p=new Vector3(x+side*7,0,z);p.y=Height(p,-1);Fit(i%3==0?"RockCluster":"MossRock",p,Range(.8f,2.8f),Range(0,360));if(i%3==0)Canopy(p+Vector3.up*.1f,9,2,.2f,leafLight);}
            // A real falling ribbon behind the river bend, with an upper rock/root crown.
            float wx=RiverX(207);var fall=new[]{new Vector3(wx-2,10,213),new Vector3(wx+2,10,213),new Vector3(wx-2,-.25f,205),new Vector3(wx+2,-.25f,205)};MeshObject("CanopyWaterfall",fall,new[]{0,2,1,1,2,3},new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one},null,water);var cliff=Fit("RockCluster",new Vector3(wx,0,223),11,0);cliff.transform.localScale=new Vector3(cliff.transform.localScale.x,cliff.transform.localScale.y,cliff.transform.localScale.z*.35f);Fit("RockCluster",new Vector3(wx-10,0,216),5,10);Fit("RockCluster",new Vector3(wx+10,0,216),5,-10);Fit("TreeBroad",new Vector3(wx+15,0,223),17,35);
        }
        void DressEntrance(int id)
        {
            var p=XalkoraRoutes.Entrance(id)-XalkoraRoutes.Origin;Fit(id==0||id==3?"RootArch":id==2?"RootLoop":"StoneArch",p+Vector3.forward*3,id==3?7.5f:5.5f,id%2==0?25:-25);Fit("BrokenPillar",p+Vector3.left*5,4.2f,Range(0,360));Fit("RootLow",p+Vector3.right*4,.8f,Range(0,360));for(int i=0;i<9;i++)Undergrowth(p+new Vector3(i%2==0?-6:6,0,(i-4)*1.3f),1.25f,i+id);
            if(id==1)for(int side=-1;side<=1;side+=2)for(int j=0;j<4;j++)Crystal(p+new Vector3(side*(4.5f+j*.45f),0,j-1),Range(1.6f,3.2f),j*.7f);
            if(id==2){Mushroom(p+Vector3.left*6,3.2f,cap);Mushroom(p+Vector3.right*6,3.8f,capBlue);}
            LightAt(p+Vector3.up*3,id==2?new Color(.61f,.22f,.9f):new Color(.5f,.79f,.24f),3,10);
        }
        void Crystal(Vector3 at,float height,float seed)
        {
            const int sides=6;var v=new Vector3[sides*2+2];var uv=new Vector2[v.Length];var t=new List<int>();v[sides*2]=at+new Vector3(.15f,height,0);v[sides*2+1]=at;
            for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides+seed;var dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));v[i]=at+dir*height*.10f;v[i+sides]=at+dir*height*.18f+Vector3.up*height*.7f;uv[i]=new Vector2(i/(float)sides,0);uv[i+sides]=new Vector2(i/(float)sides,.7f);int j=(i+1)%sides;t.AddRange(new[]{i,i+sides,j,i+sides,j+sides,j,i+sides,sides*2,j+sides,sides*2+1,i,j});}
            uv[sides*2]=Vector2.up;MeshObject("AuthoredResinCrystal",v,t.ToArray(),uv,null,resin);
        }
        void DressRoom(int id,Vector3 offset)
        {
            for(int i=0;i<42;i++)
            {
                var p=new Vector3(Range(-44,44),0,Range(-7,98));if(Clearance(p,id)<5.5f)continue;p.y=Height(p,id);p+=offset;
                if(id==0){Fit(i%3==0?"TreeBroad":"TreeSlender",p,Range(10,17),Range(0,360));Canopy(p+Vector3.up*10,18,5,.8f,leaf);}
                else if(id==1){Fit("RockCluster",p,Range(4,10),Range(0,360));if(i%2==0)for(int j=0;j<3;j++)Crystal(p+new Vector3(j*.6f,0,0),Range(1.5f,4),j);}
                else if(id==2){Mushroom(p,Range(1.8f,4.5f),i%2==0?cap:capBlue);Canopy(p,6,2,.1f,leaf);}
                else {Fit(i%3==0?"RuinedPillars":"TreeSlender",p,Range(7,13),Range(0,360));Fit("RootLow",p,1.5f,Range(0,360));}
            }
            var guardian=XalkoraRoutes.Guardian(id)-XalkoraRoutes.Origin;Fit(id==3?"AltarRuins":"RitualRuins",guardian+Vector3.forward*8,id==3?7:4,180);
            for(int i=0;i<3;i++){var p=XalkoraRoutes.Mechanism(id,i)-XalkoraRoutes.Origin;Fit("Runestone",p+Vector3.right*3,2,Range(-15,15));Undergrowth(p+Vector3.left*4,1.6f,i+id);LightAt(p+Vector3.up*2,id%2==0?new Color(.55f,.18f,.95f):new Color(.3f,.8f,.4f),3.5f,9);}
        }
        void LightAt(Vector3 local,Color color,float intensity,float range){var root=new GameObject("BioluminescentFill");root.transform.SetParent(transform,false);root.transform.localPosition=local;var light=root.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;}
        void Atmosphere()
        {
            for(int i=0;i<18;i++)
            {
                var p=new Vector3(Range(-45,45),Range(.4f,1.3f),i*12);float width=Range(6,13);var vertices=new[]{p+new Vector3(-width,0,-3),p+new Vector3(-width,0,3),p+new Vector3(width,0,3),p+new Vector3(width,0,-3)};MeshObject("DriftingLowMist",vertices,new[]{0,1,2,0,2,3},new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},null,mist);
            }
            for(int i=0;i<7;i++)
            {
                var at=new Vector3(Range(-30,30),0,20+i*28);const int sides=12;var v=new Vector3[(sides+1)*2];var uv=new Vector2[v.Length];var t=new List<int>();for(int j=0;j<=sides;j++){float a=j*Mathf.PI*2/sides;var radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));v[j*2]=at+radial*4;v[j*2+1]=at+new Vector3(5,17,-3)+radial*.35f;uv[j*2]=new Vector2(j/(float)sides,.02f);uv[j*2+1]=new Vector2(j/(float)sides,.98f);if(j<sides){int n=j*2;t.AddRange(new[]{n,n+1,n+2,n+2,n+1,n+3});}}MeshObject("FilteredCanopyRay",v,t.ToArray(),uv,null,shaft);
            }
            var root=new GameObject("LivingJungleFireflies");root.transform.SetParent(transform,false);root.transform.localPosition=new Vector3(0,3,110);var particles=root.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=particles.main;main.loop=true;main.startLifetime=8;main.startSpeed=.12f;main.startSize=new ParticleSystem.MinMaxCurve(.035f,.09f);main.maxParticles=300;main.simulationSpace=ParticleSystemSimulationSpace.Local;var emission=particles.emission;emission.rateOverTime=30;var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(100,7,210);var r=particles.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Mesh;r.mesh=Resources.Load<Mesh>("EnemyAbilities/Debris3D");r.sharedMaterial=capBlue;r.shadowCastingMode=ShadowCastingMode.Off;particles.Play();
        }
        void ApplyClimate()
        {
            if(!built||climate)return;oldFog=RenderSettings.fog;oldFogColor=RenderSettings.fogColor;oldFogDensity=RenderSettings.fogDensity;oldFogMode=RenderSettings.fogMode;oldAmbient=RenderSettings.ambientLight;oldAmbientMode=RenderSettings.ambientMode;oldSky=RenderSettings.skybox;oldSun=RenderSettings.sun;
            previousDirectionals=FindObjectsByType<Light>().Where(l=>l.type==LightType.Directional&&l!=regionSun).ToArray();previousLightStates=previousDirectionals.Select(l=>l.enabled).ToArray();foreach(var l in previousDirectionals)l.enabled=false;RenderSettings.sun=regionSun;RenderSettings.skybox=sky;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.10f,.20f,.15f);RenderSettings.fogDensity=.009f;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.24f,.34f,.24f);climate=true;
        }
        void RestoreClimate()
        {
            if(!climate)return;RenderSettings.fog=oldFog;RenderSettings.fogColor=oldFogColor;RenderSettings.fogDensity=oldFogDensity;RenderSettings.fogMode=oldFogMode;RenderSettings.ambientMode=oldAmbientMode;RenderSettings.ambientLight=oldAmbient;RenderSettings.skybox=oldSky;RenderSettings.sun=oldSun;
            for(int i=0;i<previousDirectionals.Length;i++)if(previousDirectionals[i]!=null)previousDirectionals[i].enabled=previousLightStates[i];climate=false;
        }
        void LateUpdate(){if(player!=null)Shader.SetGlobalVector("_XalkoraPlayer",player.position);}
        void OnEnable(){ApplyClimate();}void OnDisable()=>RestoreClimate();
        void OnDestroy(){RestoreClimate();foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);foreach(var m in materials)if(m!=null)Destroy(m);}
    }
}




