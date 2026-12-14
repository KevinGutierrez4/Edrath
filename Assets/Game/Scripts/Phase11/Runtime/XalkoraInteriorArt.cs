using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Xalkora
{
    public sealed partial class XalkoraMapArt
    {
        readonly Material[] interiorStone=new Material[4],interiorGlow=new Material[4];
        readonly GameObject[] interiorRoots=new GameObject[4];int climateRoom=-2;
        public int RichInteriors{get;private set;}
        public int InteriorHeroAssemblies{get;private set;}
        static readonly Color[] RoomAccents={new Color(.24f,.63f,.28f),new Color(.29f,.88f,.48f),new Color(.57f,.25f,.85f),new Color(.55f,.74f,.26f)};
        Material InteriorMaterial(int id,bool glow)
        {
            var cache=glow?interiorGlow:interiorStone;if(cache[id]!=null)return cache[id];
            var m=Custom("Edrath/Xalkora/Interior",(glow?"LivingInteriorVeins_":"AuthoredInteriorSurface_")+id);m.SetTexture("_BaseMap",Resources.Load<Texture2D>(id==0?"Phase11/BarkDetail":"Phase11/TempleStone"));
            m.SetColor("_BaseColor",id==0?new Color(.27f,.20f,.12f):id==1?new Color(.055f,.14f,.11f):id==2?new Color(.105f,.075f,.14f):new Color(.16f,.15f,.09f));m.SetColor("_Accent",RoomAccents[id]);m.SetFloat("_Kind",id);m.SetFloat("_Glow",glow?(id==1?.25f:.18f):.002f);m.SetFloat("_Wetness",id==1?.22f:.3f);cache[id]=m;return m;
        }
        static Vector2 InteriorProfile(int id,float angle,float rough)
        {
            float sine=Mathf.Max(0,Mathf.Sin(angle));
            if(id==0)return new Vector2(Mathf.Cos(angle)*(10.5f+rough+Mathf.Sin(angle*5)*.45f),sine*(14+rough));
            if(id==1)return new Vector2(Mathf.Cos(angle)*(10+rough*.5f),Mathf.Min(sine*13,10.4f)+sine*rough*.3f);
            if(id==2)return new Vector2(Mathf.Cos(angle)*(11.4f+rough),sine*(8.8f+rough)+Mathf.Sin(angle*2)*.7f);
            return new Vector2(Mathf.Cos(angle)*10.2f,Mathf.Pow(sine,.65f)*(14+rough*.35f));
        }
        GameObject InteriorBlob(string name,Vector3 p,Vector3 size,Material mat)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name=name;go.transform.SetParent(transform,false);go.transform.localPosition=p;go.transform.localScale=size;go.GetComponent<Collider>().enabled=false;go.GetComponent<Renderer>().sharedMaterial=mat;return go;
        }
        void InteriorKit(string name,Vector3 p,float height,float yaw)
        {
            var kit=Resources.Load<XalkoraVisualLibrary>("Phase11/TempleCollection/Library");var go=Instantiate(kit.Find(name),transform);go.name="InteriorCarved_"+name;go.transform.localPosition=p;go.transform.localRotation=Quaternion.Euler(0,yaw,0);var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);go.transform.localScale*=height/b.size.y;b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);go.transform.position+=Vector3.up*(transform.TransformPoint(p).y-b.min.y);Models++;
        }
        void FinishDungeonInterior(int id,Vector3 origin)
        {
            var prior=random;random=new System.Random(812260+id*71);int first=transform.childCount;var stone=InteriorMaterial(id,false);var glow=InteriorMaterial(id,true);
            try{
                OuterCaveLining(id,origin,stone);Block("LandmarkAlcoveGround_Backfill_"+id,origin+new Vector3(0,-.3f,45),new Vector3(130,.3f,id==0?245:210),caveFloor,true);var path=XalkoraRoutes.Paths[id];for(int segment=1;segment<path.Length;segment++){
                    var a=origin+path[segment-1];var b=origin+path[segment];var f=(b-a).normalized;var side=Vector3.Cross(Vector3.up,f);int bays=Mathf.Max(2,Mathf.CeilToInt(Vector3.Distance(a,b)/5.5f));
                    for(int bay=0;bay<bays;bay++){
                        var c=Vector3.Lerp(a,b,(bay+.5f)/bays);if(Vector3.Distance(c,XalkoraRoutes.Guardian(id)-XalkoraRoutes.Origin)<19)continue;float heading=Quaternion.LookRotation(f).eulerAngles.y;
                        for(int sign=-1;sign<=1;sign+=2){var q=c+side*(sign*(7.6f+(float)random.NextDouble()*1.1f))+f*((float)random.NextDouble()-.5f)*1.2f;if(Clearance(q-origin,id)<5.8f)continue;
                            if(id==0){
                                var root=new Vector3[13];for(int n=0;n<13;n++){float t=n/12f;root[n]=q+side*sign*(t*1.2f)+f*Mathf.Sin(t*3+bay)*.6f+Vector3.up*(t*7.5f);}
                                RootStrand("LivingMandibleButtress",root,.65f,stone);for(int r=0;r<3;r++)RootStrand("LowFeedingRoot",new[]{q+Vector3.up*.45f,q+f*(r-1)*1.1f-side*sign*.4f+Vector3.up*.2f,q+f*(r-1)*2.2f-side*sign*.7f+Vector3.up*.03f},.2f,stone);
                                Canopy(q+Vector3.up*.18f,25,1.7f,.6f,leaf);if(bay%2==0)Fit("StumpCluster",q-Vector3.up*.15f,2.2f,bay*53);
                            }else if(id==1){
                                Fit("RockCluster",q-Vector3.up*.3f,3.3f,bay*31);for(int cell=0;cell<2;cell++){
                                    var hex=new Vector3[7];var center=q+Vector3.up*(2.7f+cell*2.2f)+f*(cell%2*.8f);
                                    for(int n=0;n<7;n++){float t=n*Mathf.PI/3;hex[n]=center+f*Mathf.Cos(t)*1.25f+Vector3.up*Mathf.Sin(t)*1.25f;}
                                    RootStrand("CrystalHiveCell",hex,.22f,stone);
                                }Crystal(q+Vector3.up*.4f,2.6f,bay+sign);RootStrand("FlowingResinVein",new[]{q+Vector3.up*7.8f,q+f*.6f+Vector3.up*4,q+f*1.4f+Vector3.up*.3f},.27f,glow);
                            }else if(id==2){
                                Mushroom(q,2.4f+bay%3,sign<0?cap:capBlue);for(int n=0;n<4;n++)Mushroom(q+f*(n-1.5f)*.65f,.3f+n*.2f,cap);
                                var top=q+Vector3.up*6.5f;InteriorBlob("HangingSporePod",top,new Vector3(1.1f,1.8f,1.1f),glow);RootStrand("MycelialCeilingTether",new[]{top+Vector3.up*2,top+Vector3.up*.7f,top},.12f,stone);
                                RootStrand("SurfaceMycelium",new[]{q+f*2+Vector3.up*.04f,q-side*sign*.5f+Vector3.up*.08f,q-f*2+Vector3.up*.03f},.12f,glow);
                            }else{
                                InteriorKit("Column",q-Vector3.up*.08f,9,heading-22);if(bay%2==0&&Vector3.Distance(c,a)>7&&Vector3.Distance(c,b)>7)InteriorKit("Wall",q+side*sign*2.8f,6,heading+sign*90);
                                RootStrand("LivingTempleWallGrowth",new[]{q+Vector3.up*10,q+f+Vector3.up*4,q-f*.5f+Vector3.up*.06f},.4f,stone);
                                if(sign==1)Block("TempleCofferedCrossbeam",c+Vector3.up*11.8f,new Vector3(16,.55f,1.2f),stone,false,Quaternion.LookRotation(f));
                            }
                            if(bay%2==0){LightAt(q-side*sign*1.3f+Vector3.up*3.7f,RoomAccents[id],id==3?3.2f:2.8f,13);InteriorMotes(q+Vector3.up*2.8f,id,bay+segment*11+sign);}
                        }
                        if(id==0||id==3){var arch=new Vector3[25];for(int n=0;n<25;n++){float t=n*Mathf.PI/24;var profile=InteriorProfile(id,t,0);arch[n]=c+side*profile.x*(.86f+Mathf.Sin(bay*7+segment)*.04f)+Vector3.up*profile.y*(.88f+Mathf.Cos(bay*3)*.04f)+f*Mathf.Sin(t*3+bay)*.45f;}RootStrand(id==0?"InterlockedLivingRootRib":"TempleVaultRaisedRib",arch,id==0?.65f:.23f,stone);}
                        if(id==3)Block("WornTempleFlagstone",c+Vector3.up*.014f,new Vector3(6.6f,.025f,4.8f),stone,false,Quaternion.LookRotation(f));
                    }
                }
                var boss=XalkoraRoutes.Guardian(id)-XalkoraRoutes.Origin;
                GuardianSkirt(id,boss,origin,stone);
                var ring=new Vector3[97];for(int n=0;n<97;n++){float a=n*Mathf.PI*2/96;ring[n]=boss+new Vector3(Mathf.Sin(a)*11.7f,.035f,Mathf.Cos(a)*11.7f);}RootStrand("GuardianChamberInlaidBoundary",ring,.10f,glow);
                for(int n=0;n<10;n++){
                    if(n==0||n==1||n==9)continue;float angle=n*Mathf.PI*2/10;var q=boss+new Vector3(Mathf.Sin(angle)*14.8f,0,Mathf.Cos(angle)*14.8f);
                    if(id==0){LivingTrunk(q,10+n%3,n);Canopy(q+Vector3.up*8,90,2.4f,2,leaf);RootStrand("ArenaRootCrown",new[]{q+Vector3.up*9,Vector3.Lerp(q,boss,.35f)+Vector3.up*11,boss+Vector3.up*12},.35f,stone);}
                    else if(id==1){Crystal(q,4+n%3,n);for(int j=0;j<3;j++)InteriorBlob("ResinDepositedOrb",q+new Vector3(j*.45f,.35f,j*.4f),Vector3.one*(.6f+j*.2f),glow);}
                    else if(id==2){Mushroom(q,5+n%3,n%2==0?cap:capBlue);InteriorBlob("DreamSporeCore",q+Vector3.up*3,Vector3.one*.55f,glow);}
                    else{InteriorKit("Column",q,11,n*36);if(n%2==0)InteriorKit("Wall",q+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*1.5f,7,n*36);}
                    if(n%2==0){LightAt(q+Vector3.up*5,RoomAccents[id],3.2f,19);InteriorMotes(q+Vector3.up*3,id,n+100);}
                }
                for(int m=0;m<3;m++){var q=XalkoraRoutes.Mechanism(id,m)-XalkoraRoutes.Origin;LightAt(q+new Vector3(1,3,-1),new Color(.9f,.75f,.43f),4,10);InteriorMotes(q+Vector3.up*1.8f,id,m+200);}
                PlaceInteriorHero(id,origin,boss);RichInteriors++;
            }finally{random=prior;}
            int last=transform.childCount;var group=new GameObject("AuthoredDungeonInterior_"+id);group.transform.SetParent(transform,false);for(int n=last-1;n>=first;n--){var child=transform.GetChild(n);if(!child.name.StartsWith("LandmarkAlcoveGround_",StringComparison.Ordinal))child.SetParent(group.transform,true);}interiorRoots[id]=group;
        }
        void OuterCaveLining(int id,Vector3 origin,Material material)
        {
            const int rings=18,sides=80;var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
            for(int row=0;row<=rings;row++)for(int n=0;n<=sides;n++){
                float h=row*Mathf.PI*.5f/rings,a=n*Mathf.PI*2/sides;float rough=1+Mathf.PerlinNoise(n*.22f+id*7,row*.4f)*.06f;
                v.Add(origin+new Vector3(Mathf.Sin(a)*Mathf.Cos(h)*55*rough,Mathf.Sin(h)*32-.3f,45+Mathf.Cos(a)*Mathf.Cos(h)*(id==0?110:90)*rough));uv.Add(new Vector2(n*.15f,row*.2f));
                if(row<rings&&n<sides){int k=row*(sides+1)+n,m=k+sides+1;t.AddRange(new[]{k,m,k+1,k+1,m,m+1});}
            }
            MeshObject("DistantCaveLining",v.ToArray(),t.ToArray(),uv.ToArray(),null,material).SetActive(false);
        }
        void GuardianSkirt(int id,Vector3 boss,Vector3 origin,Material stone)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();const int count=96;
            for(int n=0;n<=count;n++){float a=n*Mathf.PI*2/count;var radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*16.95f;v.Add(boss+radial-Vector3.up*.15f);v.Add(boss+radial+Vector3.up*8.2f);uv.Add(new Vector2(n*.5f,0));uv.Add(new Vector2(n*.5f,1));if(n<count){var point=boss+radial-origin;if(Clearance(point,id)<4.6f)continue;if(id>0&&Vector3.Distance(boss,XalkoraRoutes.Guardian(id)-XalkoraRoutes.Origin)<1&&Mathf.Cos(a)>.66913f)continue;int k=n*2;t.AddRange(new[]{k,k+1,k+2,k+2,k+1,k+3});}}
            MeshObject("GuardianChamberOrganicSkirt_"+id,v.ToArray(),t.ToArray(),uv.ToArray(),null,stone);
        }
        void PlaceInteriorHero(int id,Vector3 origin,Vector3 boss)
        {
            var kit=Resources.Load<XalkoraVisualLibrary>("Phase11/InteriorCollection/Library");if(kit==null)return;string[] names={"RootArch","ResinHive","FungalGrotto","LivingAltar"};
            void Place(Vector3 p,float height,float yaw){var go=Instantiate(kit.Find(names[id]),transform);go.name="InteriorHero_"+names[id];go.transform.localPosition=p;go.transform.localRotation=Quaternion.Euler(0,yaw,0);var rs=go.GetComponentsInChildren<Renderer>();var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);go.transform.localScale*=height/bounds.size.y;bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);go.transform.position+=Vector3.up*(transform.TransformPoint(p).y-bounds.min.y-.35f);Models++;LightAt(p+new Vector3(-height*.18f,height*.6f,-height*.55f),new Color(.85f,.72f,.49f),10,Mathf.Max(17,height*1.65f));}
            if(id==0){Place(origin+new Vector3(0,0,11),12.5f,0);var toward=(boss-(origin+XalkoraRoutes.Paths[0][4])).normalized;Place(boss-toward*14,14,Quaternion.LookRotation(toward).eulerAngles.y);}else{float[] rear={0,32,31,34};float[] height={0,18,17,19};Place(boss+Vector3.forward*rear[id],height[id],0);Block("LandmarkAlcoveGround_"+id,boss+new Vector3(0,-.19f,22),new Vector3(46,.3f,40),caveFloor,true);}InteriorHeroAssemblies++;
        }
        void InteriorMotes(Vector3 p,int id,int seed)
        {
            var go=new GameObject("InteriorVolumetricMotes_"+id);go.transform.SetParent(transform,false);go.transform.localPosition=p;var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.loop=true;main.startLifetime=7;main.startSpeed=new ParticleSystem.MinMaxCurve(.08f,.25f);main.startSize=new ParticleSystem.MinMaxCurve(.06f,.17f);main.maxParticles=100;main.simulationSpace=ParticleSystemSimulationSpace.Local;ps.useAutoRandomSeed=false;ps.randomSeed=(uint)(seed+1000+id*700);var emission=ps.emission;emission.rateOverTime=5;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(3,3,3);var noise=ps.noise;noise.enabled=true;noise.strength=.17f;noise.frequency=.35f;var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=Resources.Load<Mesh>("EnemyAbilities/Debris3D");renderer.sharedMaterial=InteriorMaterial(id,true);renderer.shadowCastingMode=ShadowCastingMode.Off;ps.Play();
        }
        public void ApplyInteriorPresentation(int id)
        {
            if(regionSun==null||!XalkoraArchipelagoLayout.Enabled)return;for(int n=0;n<4;n++){var lining=interiorRoots[n]!=null?interiorRoots[n].transform.Find("DistantCaveLining"):null;if(lining!=null)lining.gameObject.SetActive(n==id);}
            regionSun.intensity=id<0?1.12f:.075f;RenderSettings.ambientLight=id<0?new Color(.13f,.18f,.145f):new Color(.28f,.30f,.27f);RenderSettings.fogColor=id<0?new Color(.16f,.28f,.27f):id==2?new Color(.065f,.035f,.09f):new Color(.025f,.055f,.045f);RenderSettings.fogDensity=id<0?.0028f:.018f;
        }
        void UpdateInteriorPresentation()
        {
            if(player==null||!climate||!XalkoraArchipelagoLayout.Enabled)return;var p=transform.InverseTransformPoint(player.position);int id=-1;
            for(int n=0;n<4;n++){var local=p-(XalkoraRoutes.RoomOrigin(n)-XalkoraRoutes.Origin);if(Mathf.Abs(local.x)<65&&local.z> -25&&local.z<125){id=n;break;}}
            if(id==climateRoom)return;climateRoom=id;ApplyInteriorPresentation(id);for(int n=0;n<4;n++)if(interiorRoots[n]!=null)foreach(var ps in interiorRoots[n].GetComponentsInChildren<ParticleSystem>()){if(n==id){ps.Play();ps.Emit(10);}else ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
        }
    }
}
