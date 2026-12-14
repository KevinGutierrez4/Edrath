using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Xalkora
{
    public sealed partial class XalkoraMapArt
    {
        Material masonry,timber,brass,roof,caveFloor;readonly List<Vector3> houses=new List<Vector3>();
        public int Houses{get;private set;}public int CoveredRooms{get;private set;}
        void BuildArchipelago()
        {
            masonry=Surface("ErodedTempleStone",new Color(.12f,.17f,.115f),new Color(.35f,.37f,.22f),5);timber=new Material(bark){name="MaritimeWeatheredWood"};materials.Add(timber);brass=Surface("LanternAmber",new Color(.4f,.2f,.04f),new Color(1,.55f,.15f),4,1.7f);roof=Surface("CaveVault",new Color(.07f,.11f,.08f),new Color(.24f,.25f,.15f),6);
            soil.SetFloat("_IslandBeach",1);caveFloor=new Material(soil){name="DampCavernEarth"};caveFloor.SetFloat("_IslandBeach",0);materials.Add(caveFloor);masonry.SetTexture("_SurfaceMap",Resources.Load<Texture2D>("Phase11/TempleStone"));roof.SetTexture("_SurfaceMap",Resources.Load<Texture2D>("Phase11/TempleStone"));
            cap.SetColor("_Accent",new Color(.36f,.20f,.43f));cap.SetFloat("_Emission",.16f);capBlue.SetColor("_Accent",new Color(.22f,.43f,.30f));capBlue.SetFloat("_Emission",.12f);
            water.SetColor("_BaseColor",new Color(.035f,.22f,.21f,.94f));water.SetColor("_Accent",new Color(.14f,.43f,.40f));
            if(Edrath.Core.CampaignRegions.Includes(gameObject.scene.path,3,-1)){MeshObject("ArchipelagoSea",new[]{new Vector3(-2500,0,-2500),new Vector3(-2500,0,2500),new Vector3(900,0,2500),new Vector3(900,0,-2500)},new[]{0,1,2,0,2,3},new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},null,water);
            var native=Resources.Load<XalkoraVisualLibrary>("Phase11/Architecture/Library");if(native==null)throw new InvalidOperationException("Prepare native architecture before dressing archipelago");
            for(int id=0;id<5;id++){IslandMesh(id);Harbor(id);Settlement(id,native);IslandEcology(id);ExplorationDressing(id);if(id>0)FinishedExterior(id-1);}
            FinishIslandEnvironments();}
            for(int d=0;d<4;d++)if(Edrath.Core.CampaignRegions.Includes(gameObject.scene.path,3,d))Cavern(d);
            var sunlight=new GameObject("ArchipelagoLateAfternoonSun");sunlight.transform.SetParent(transform,false);sunlight.transform.localRotation=Quaternion.Euler(38,-27,0);regionSun=sunlight.AddComponent<Light>();regionSun.type=LightType.Directional;regionSun.color=new Color(1,.88f,.67f);regionSun.intensity=1.12f;regionSun.shadows=LightShadows.Soft;regionSun.shadowStrength=.92f;regionSun.shadowBias=.025f;regionSun.shadowNormalBias=.16f;
            if(Edrath.Core.CampaignRegions.Includes(gameObject.scene.path,3,-1))foreach(var center in XalkoraArchipelagoLayout.Centers){LightAt(center+new Vector3(0,9,0),new Color(.38f,.52f,.43f),.22f,44);MistVeil(center+Vector3.up*2.5f,34,11);}
            built=true;ApplyClimate();RenderSettings.fogDensity=.0028f;RenderSettings.fogColor=new Color(.16f,.28f,.27f);RenderSettings.ambientLight=new Color(.13f,.18f,.145f);
        }
        void IslandMesh(int id)
        {
            var c=XalkoraArchipelagoLayout.Centers[id];var radii=XalkoraArchipelagoLayout.Radii[id];int nx=Mathf.CeilToInt(radii.x*2.6f/2),nz=Mathf.CeilToInt(radii.y*2.6f/2);var v=new Vector3[(nx+1)*(nz+1)];var uv=new Vector2[v.Length];var colors=new Color[v.Length];var triangles=new List<int>();
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++){int n=z*(nx+1)+x;var p=c+new Vector3((x/(float)nx-.5f)*radii.x*2.6f,0,(z/(float)nz-.5f)*radii.y*2.6f);p.y=XalkoraArchipelagoLayout.Height(id,p);v[n]=p;uv[n]=new Vector2(p.x,p.z);colors[n]=new Color(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,7,XalkoraArchipelagoLayout.PathDistance(id,p))),0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1.05f,XalkoraArchipelagoLayout.Coast(id,p))),1);if(x<nx&&z<nz){var next=c+new Vector3(((x+.5f)/nx-.5f)*radii.x*2.6f,0,((z+.5f)/nz-.5f)*radii.y*2.6f);if(XalkoraArchipelagoLayout.Coast(id,next)<1.10f&&!EntranceGroundCut(id,next)){int row=n+nx+1;triangles.AddRange(new[]{n,row,n+1,n+1,row,row+1});}}}
            MeshObject("SculptedIsland_"+id,v,triangles.ToArray(),uv,colors,soil,true);
        }
        GameObject Block(string label,Vector3 center,Vector3 size,Material mat,bool collider=false,Quaternion? rotation=null)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=label;go.transform.SetParent(transform,false);go.transform.localPosition=center;go.transform.localScale=size;go.transform.localRotation=rotation??Quaternion.identity;go.GetComponent<Renderer>().sharedMaterial=mat;go.GetComponent<Collider>().enabled=collider;return go;
        }
        void Beam(string label,Vector3 a,Vector3 b,float thickness,Material mat){Block(label,(a+b)*.5f,new Vector3(thickness,thickness,Vector3.Distance(a,b)),mat,false,Quaternion.LookRotation(b-a));}
        void Platform(Vector3 p,float width,float depth)
        {
            Block("WalkableTimberDeck",p-Vector3.up*.12f,new Vector3(width,.24f,depth),timber,true);
            for(float x=-width*.5f;x<width*.5f;x+=.36f)Block("IndividualWeatheredPlank",p+new Vector3(x,.025f,0),new Vector3(.32f,.06f,depth),timber);
            foreach(float x in new[]{-width*.45f,width*.45f})foreach(float z in new[]{-depth*.43f,depth*.43f}){var foot=p+new Vector3(x,0,z);int island=0;float best=float.MaxValue;for(int id=0;id<5;id++){float distance=XalkoraArchipelagoLayout.Coast(id,foot);if(distance<best){island=id;best=distance;}}float ground=XalkoraArchipelagoLayout.Height(island,foot)-.25f,top=p.y+.5f;Block("DockPile",new Vector3(foot.x,(top+ground)*.5f,foot.z),new Vector3(.28f,Mathf.Max(.5f,top-ground),.28f),bark);}
        }
        void Harbor(int id)
        {
            var dock=XalkoraArchipelagoLayout.Dock(id);Platform(dock+Vector3.forward*2,5.5f,28);Platform(dock-Vector3.forward*9,11,4);
            for(int side=-1;side<=1;side+=2){Lantern(dock+new Vector3(side*3.2f,1,-10));Beam("MooringRail",dock+new Vector3(side*2.7f,1.05f,-7),dock+new Vector3(side*2.7f,1.05f,12),.13f,timber);}
            for(int k=0;k<4;k++)Fit(k%2==0?"Barrels":"WoodCrate",dock+new Vector3(k%2==0?-4:4,0,14+k*2),.7f,k*33);
        }
        void Lantern(Vector3 p){Block("LanternPost",p+Vector3.up*.8f,new Vector3(.15f,1.6f,.15f),timber);Block("LanternHousing",p+Vector3.up*1.65f,new Vector3(.32f,.48f,.32f),brass);LightAt(p+Vector3.up*1.65f,new Color(1,.58f,.21f),2.4f,8);}
        void Settlement(int id,XalkoraVisualLibrary native)
        {
            if(id==4)return;int count=id==0?14:id==1?6:id==2?4:5;var c=XalkoraArchipelagoLayout.Centers[id];
            for(int h=0;h<count;h++){
                Vector3 p;if(id==0){float a=h*Mathf.PI*2/count;p=c+new Vector3(Mathf.Cos(a)*(23+h%3*3),0,Mathf.Sin(a)*23);if(Mathf.Abs(p.x)<10&&p.z<0)p.x+=18;}
                else{p=c+new Vector3(h%2==0?-22:22,0,-XalkoraArchipelagoLayout.Radii[id].y*.40f+(h/2)*13);}
                for(int attempt=0;attempt<12&&XalkoraArchipelagoLayout.PathDistance(id,p)<12;attempt++)p.x+=(p.x<c.x?-1:1)*12;
                if(XalkoraArchipelagoLayout.PathDistance(id,p)<12||XalkoraArchipelagoLayout.Coast(id,p)>.92f)throw new InvalidOperationException("Settlement footprint must leave exploration circuits open: "+id+"/"+h);
                p.y=XalkoraArchipelagoLayout.Height(id,p)+.3f;houses.Add(p);Platform(p,8.5f,8);var home=Instantiate(native.Find("House"+(h%3)),transform);home.name="XalkoraSettlement_"+id+"_House"+h;home.transform.localPosition=p;home.transform.localRotation=Quaternion.Euler(0,h%2==0?90:-90,0);Houses++;Models++;
                Lantern(p+new Vector3(-4,0,-4));for(int plant=0;plant<3;plant++)Canopy(p+new Vector3(plant-1,6.3f,0),8,2,.2f,leaf);
                Fit("Barrels",p+new Vector3(4,0,3),.7f,h*21);Fit("WoodCrate",p+new Vector3(4,0,1),.7f,h*14);
                // A grounded stoop instead of houses visually floating above the slope.
                for(int step=0;step<3;step++)Block("HouseStoop",p+new Vector3(0,-.1f-step*.12f,-4.3f-step*.45f),new Vector3(2,.22f,.55f),masonry,true);
            }
            var square=c+new Vector3(-4,2,0);if(id==0){Fit("RitualRuins",square+new Vector3(-7,0,4),2.3f,20);Platform(square+new Vector3(10,0,4),7,5);for(int i=0;i<4;i++){var p=square+new Vector3(7+i%2*6,0,2+i/2*4);Block("MarketUpright",p+Vector3.up*1.5f,new Vector3(.15f,3,.15f),timber);}Block("MarketCanopy",square+new Vector3(10,3,4),new Vector3(7,.15f,5),leaf);}
        }
        void IslandEcology(int id)
        {
            var c=XalkoraArchipelagoLayout.Centers[id];var r=XalkoraArchipelagoLayout.Radii[id];
            for(int n=0;n<520;n++){
                var p=c+new Vector3(Range(-r.x,r.x),0,Range(-r.y,r.y));float coast=XalkoraArchipelagoLayout.Coast(id,p);if(id==4&&Mathf.Abs(p.x-c.x)<55&&p.z-c.z>XalkoraArchipelagoLayout.Radii[4].y*.38f-65&&p.z-c.z<XalkoraArchipelagoLayout.Radii[4].y*.38f+90)continue;if(EntranceGroundCut(id,p)||coast>.9f||XalkoraArchipelagoLayout.PathDistance(id,p)<10||houses.Exists(h=>new Vector2(h.x-p.x,h.z-p.z).sqrMagnitude<110))continue;p.y=XalkoraArchipelagoLayout.Height(id,p);
                if(id==2){if(n%3==0){Fit("RockCluster",p,Range(3,7),Range(0,360));if(n%6==0)Crystal(p+Vector3.right,Range(1,3),n);}continue;}
                if(id==3&&n%3==0){Mushroom(p,Range(.6f,2.8f),n%2==0?cap:capBlue);if(n%15==0)Mushroom(p+Vector3.forward,Range(5,8),cap);continue;}
                float height=Range(13,24);LivingTrunk(p,height,n);Canopy(p+Vector3.up*height*.78f,180,Range(2,3.5f),Range(3.5f,5.5f),n%4==0?leafLight:leaf);Canopy(p+new Vector3(2,height*.61f,1),95,2.2f,3.5f,leaf);if(n%3==0)Vine(p+new Vector3(2,height*.7f,1),height*.5f,n);
            }
            for(int n=0;n<2100;n++){
                var p=c+new Vector3(Range(-r.x,r.x),0,Range(-r.y,r.y));if(EntranceGroundCut(id,p)||XalkoraArchipelagoLayout.Coast(id,p)>.98f||XalkoraArchipelagoLayout.PathDistance(id,p)<3||houses.Exists(h=>Vector3.ProjectOnPlane(h-p,Vector3.up).sqrMagnitude<40))continue;p.y=XalkoraArchipelagoLayout.Height(id,p);Canopy(p+Vector3.up*.08f,7,Range(.5f,1.5f),.15f,n%3==0?leafLight:leaf);if(n%17==0)Fit("MossRock",p,Range(.4f,1.3f),n*23);if(id==3&&n%11==0)for(int m=0;m<4;m++)Mushroom(p+new Vector3(Range(-1,1),0,Range(-1,1)),Range(.25f,.75f),m%2==0?cap:capBlue);
            }
            // Broken, varied shoreline outcrops follow erosion rather than an evenly spaced wall.
            for(int n=0;n<65;n++){float a=Range(0,Mathf.PI*2);var p=c+new Vector3(Mathf.Sin(a)*r.x,0,Mathf.Cos(a)*r.y);if(XalkoraArchipelagoLayout.PathDistance(id,p)<8)continue;p.y=XalkoraArchipelagoLayout.Height(id,p);if(p.y<-.3f)continue;Fit(n%3==0?"RockCluster":"MossRock",p,Range(1,4.5f),Range(0,360));}
        }
        void ExteriorApproach(int d)
        {
            var p=XalkoraArchipelagoLayout.Mouth(d);if(d==3){TempleFront(p);return;}
            // An actual recessed, roofed threshold; masonry/earth continues behind the opening.
            PortalVault(p,9,d==0?bark:masonry);for(int side=-1;side<=1;side+=2)for(int j=0;j<5;j++){var at=p+new Vector3(side*(8+j*2.4f),0,5+Mathf.Sin(j)*2);at.y=XalkoraArchipelagoLayout.Height(d+1,at);Fit(d==0?"TreeBroad":"RockCluster",at,Range(5,10),j*23+side*10);}
            if(d==0){Canopy(p+Vector3.up*8,220,3,7,leaf);for(int i=0;i<4;i++)Vine(p+new Vector3(i*2-3,8,0),4,i);}
            if(d==1)for(int i=0;i<7;i++)Crystal(p+new Vector3(i%2==0?-6:6,1,i-2),Range(1,2.6f),i);
            if(d==2){for(int n=0;n<18;n++){float side=n%2==0?-1:1;Mushroom(p+new Vector3(side*Range(5,10),0,Range(-8,9)),Range(.5f,2.3f),n%3==0?capBlue:cap);}MistVeil(p+Vector3.up*.8f,9,5);}
            LightAt(p+new Vector3(0,4,5),d==2?new Color(.55f,.25f,.6f):new Color(.85f,.57f,.25f),3,14);
        }
        void TempleFront(Vector3 p)
        {
            for(int tier=0;tier<4;tier++){float y=p.y+tier*3.5f;float wing=(60-tier*8-16)*.5f;foreach(int side in new[]{-1,1})Block("TempleTerraceWing",new Vector3(p.x+side*(8+wing*.5f),p.y+(y+2-p.y)*.5f,p.z+14+tier*10),new Vector3(wing,y+2-p.y,24),masonry);for(int side=-1;side<=1;side+=2)for(int bay=0;bay<4;bay++)Fit("Column",new Vector3(p.x+side*(24-tier*3),y+2,p.z+7+tier*10+bay*4),5.5f,side*5);}
            PortalVault(p+new Vector3(0,0,2),13,masonry);
            for(int stone=0;stone<=20;stone++){float angle=stone*Mathf.PI/20;var at=p+new Vector3(Mathf.Cos(angle)*7,Mathf.Sin(angle)*13,1.5f);var tangent=new Vector3(-7*Mathf.Sin(angle),13*Mathf.Cos(angle),0).normalized;Block("CarvedEntranceVoussoir",at,new Vector3(1.8f,1.5f,3.5f),masonry,false,Quaternion.FromToRotation(Vector3.right,tangent));}
            Block("TempleSanctumBackWall",p+new Vector3(0,11,56),new Vector3(48,22,4),masonry);Block("RaisedSanctumRoof",p+new Vector3(0,24,46),new Vector3(48,2,28),masonry);Block("TempleRoofMass",p+new Vector3(0,13,22),new Vector3(26,2,34),masonry);for(int j=0;j<8;j++){var at=p+new Vector3(j%2==0?-18:18,3,j*5);Canopy(at+Vector3.up*5,24,2,.7f,leaf);Vine(at+Vector3.up*8,6,j);}
            for(int i=0;i<3;i++)Fit("Runestone",p+new Vector3((i-1)*4,0,-5),2.8f,0);
            for(int stair=0;stair<14;stair++){var at=p+new Vector3(0,0,-3-stair*1.4f);at.y=XalkoraArchipelagoLayout.Height(4,at)+.035f;Block("CeremonialApproachStone",at,new Vector3(13,.08f,1.2f),masonry);}
        }
        void PortalVault(Vector3 p,float height,Material material)
        {
            const int rings=14,sides=20;var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int z=0;z<=rings;z++)for(int a=0;a<=sides;a++){float angle=a*Mathf.PI/sides;v.Add(p+new Vector3(Mathf.Cos(angle)*7,height*Mathf.Sin(angle),z*.85f));uv.Add(new Vector2(a/(float)sides*5,z*.3f));if(z<rings&&a<sides){int n=z*(sides+1)+a,m=n+sides+1;t.AddRange(new[]{n,m,n+1,n+1,m,m+1});}}
            MeshObject("RecessedVaultedDungeonMouth",v.ToArray(),t.ToArray(),uv.ToArray(),null,material);CoveredRooms++;
        }
        void Cavern(int id)
        {
            var origin=XalkoraRoutes.RoomOrigin(id)-XalkoraRoutes.Origin;
            // Existing proven collision floors remain. The vault follows each bend, with local chamber bulges.
            var points=XalkoraRoutes.Paths[id];for(int segment=1;segment<points.Length;segment++){
                var a=origin+points[segment-1];var b=origin+points[segment];var forward=(b-a).normalized;var side=Vector3.Cross(Vector3.up,forward);float distance=Vector3.Distance(a,b);int sections=Mathf.CeilToInt(distance/2);const int arc=18;var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
                for(int z=0;z<=sections;z++)for(int j=0;j<=arc;j++){float angle=j*Mathf.PI/arc;float rough=Mathf.PerlinNoise(j*.5f+id*4,z*.4f+segment)*.8f;var p=Vector3.Lerp(a,b,z/(float)sections)+side*Mathf.Cos(angle)*(8+rough)+Vector3.up*Mathf.Sin(angle)*(id==3?13:9+rough);v.Add(p);uv.Add(new Vector2(j/(float)arc*4,z*.25f));if(z<sections&&j<arc){int n=z*(arc+1)+j,m=n+arc+1;t.AddRange(new[]{n,m,n+1,n+1,m,m+1});}}
                // One continuous vault below replaces overlapping segment walls at bends.
                CoveredRooms++;
                // Traversable side pockets and coherent textured floors under the complete vault.
                Block("CavernFloor",(a+b)*.5f-Vector3.up*.16f,new Vector3(22,.3f,distance+8),caveFloor,true,Quaternion.LookRotation(forward));
                for(int k=0;k<6;k++){var p=Vector3.Lerp(a,b,(k+.5f)/6)+side*(k%2==0?-7.5f:7.5f);if(Vector3.Distance(p,XalkoraRoutes.Guardian(id)-XalkoraRoutes.Origin)<19||Clearance(p-origin,id)<5.8f)continue;if(id==2){if(k%2==0)Fit("StumpCluster",p,.7f,k*17);Mushroom(p,Range(.45f,1.8f),k%2==0?cap:capBlue);for(int m=0;m<4;m++)Mushroom(p+new Vector3(Range(-1,1),0,Range(-1,1)),Range(.2f,.55f),cap);}else if(id==1){Fit("RockCluster",p,Range(1.5f,3),k*27);Crystal(p+Vector3.up*.5f,Range(1,2.5f),k);}else if(id==3)Fit("Column",p,7,k%2*180);else{Canopy(p,14,1.7f,.3f,leaf);Vine(p+Vector3.up*7,5,k);}}
                LightAt((a+b)*.5f+Vector3.up*3,id==2?new Color(.38f,.29f,.52f):id==1?new Color(.45f,.65f,.30f):new Color(.64f,.52f,.29f),3.5f,25);if(id==2){MistVeil((a+b)*.5f+Vector3.up*.45f,7,4);var trap=new GameObject("SporeTrap_"+segment);trap.transform.SetParent(transform,false);trap.transform.localPosition=(a+b)*.5f+side*4.5f;Mushroom(trap.transform.localPosition,.65f,cap);trap.AddComponent<XalkoraSporeTrap>().Initialize(cap);}
            }
            ContinuousVault(id,origin);var boss=XalkoraRoutes.Guardian(id)-XalkoraRoutes.Origin;Block("GuardianChamberFloor",boss-Vector3.up*.2f,new Vector3(38,.3f,38),caveFloor,true);ChamberDome(boss,InteriorMaterial(id,false),id);if(Resources.Load<XalkoraVisualLibrary>("Phase11/InteriorCollection/Library")==null)Fit(id==3?"AltarRuins":"RitualRuins",boss+Vector3.forward*7,3.8f,180);for(int m=0;m<3;m++){var p=XalkoraRoutes.Mechanism(id,m)-XalkoraRoutes.Origin;Fit("Runestone",p+Vector3.right*4,1.8f,m*13);}
            ChamberDome(origin,InteriorMaterial(id,false));GuardianSkirt(id,origin,origin,InteriorMaterial(id,false));FinishDungeonInterior(id,origin);
        }
        void ContinuousVault(int id,Vector3 origin)
        {
            var path=XalkoraRoutes.Paths[id];var centers=new List<Vector3>();var directions=new List<Vector3>();
            for(int segment=1;segment<path.Length;segment++){int count=Mathf.CeilToInt(Vector3.Distance(path[segment-1],path[segment])/1.5f);var prior=segment>1?(path[segment-1]-path[segment-2]).normalized:(path[segment]-path[segment-1]).normalized;var next=segment<path.Length-1?(path[segment+1]-path[segment]).normalized:(path[segment]-path[segment-1]).normalized;var forward=(path[segment]-path[segment-1]).normalized;for(int j=0;j<count;j++){float f=j/(float)count;centers.Add(origin+Vector3.Lerp(path[segment-1],path[segment],f));directions.Add(f<.5f?Vector3.Slerp((prior+forward).normalized,forward,f*2):Vector3.Slerp(forward,(forward+next).normalized,(f-.5f)*2));}}
            centers.Add(origin+path[path.Length-1]);directions.Add((path[path.Length-1]-path[path.Length-2]).normalized);const int arc=22;var v=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();var collisionIndices=new List<int>();
            for(int z=0;z<centers.Count;z++)for(int a=0;a<=arc;a++){float angle=a*Mathf.PI/arc;var side=Vector3.Cross(Vector3.up,directions[z]).normalized;float rough=Mathf.PerlinNoise(z*.12f+id*8,a*.25f)*.9f;var profile=InteriorProfile(id,angle,rough);v.Add(centers[z]+side*profile.x+Vector3.up*profile.y);uv.Add(new Vector2(a/(float)arc*5,z*.14f));if(z<centers.Count-1&&a<arc){int n=z*(arc+1)+a,m=n+arc+1;var mid=Vector3.Lerp(centers[z],centers[z+1],.5f)+side*profile.x+Vector3.up*profile.y;var chamber=XalkoraRoutes.Guardian(id)-XalkoraRoutes.Origin;if(Vector3.ProjectOnPlane(mid-chamber,Vector3.up).magnitude<16.6f)continue;float lane=Clearance(mid-origin,id);if(lane<5.5f&&mid.y<8*Mathf.Sqrt(Mathf.Max(0,1-lane*lane/30.25f)))continue;var face=new[]{n,m,n+1,n+1,m,m+1};collisionIndices.AddRange(face);var rear=mid-chamber;if(id>0&&rear.z>0&&Mathf.Abs(rear.x)<rear.z*1.1106f)continue;indices.AddRange(face);}}
            var go=MeshObject("ContinuousOrganicCaveVault_"+id,v.ToArray(),collisionIndices.ToArray(),uv.ToArray(),null,InteriorMaterial(id,false),true);var visible=new Mesh{name="RecessedContinuousVault_"+id};visible.vertices=v.ToArray();visible.triangles=indices.ToArray();visible.uv=uv.ToArray();visible.RecalculateNormals();visible.RecalculateBounds();meshes.Add(visible);go.GetComponent<MeshFilter>().sharedMesh=visible;
        }
        void ChamberDome(Vector3 center,Material material,int room=-1)
        {
            const int bands=10,sides=40;var v=new List<Vector3>();var uv=new List<Vector2>();var full=new List<int>();var visible=new List<int>();
            for(int row=0;row<=bands;row++)for(int side=0;side<=sides;side++){
                float y=row/(float)bands,angle=side*Mathf.PI*2/sides,radius=17*Mathf.Cos(y*Mathf.PI*.48f);
                v.Add(center+new Vector3(Mathf.Sin(angle)*radius,8+Mathf.Sin(y*Mathf.PI*.5f)*7,Mathf.Cos(angle)*radius));uv.Add(new Vector2(side/(float)sides*8,y*4));
                if(row<bands&&side<sides){int n=row*(sides+1)+side,m=n+sides+1;var face=new[]{n,m,n+1,n+1,m,m+1};full.AddRange(face);if(room<1||Mathf.Cos(angle)<=.66913f)visible.AddRange(face);}
            }
            var go=MeshObject("GuardianChamberVault",v.ToArray(),full.ToArray(),uv.ToArray(),null,material,true);
            if(room>0){var mesh=new Mesh{name="RecessedLandmarkVault_"+room};mesh.vertices=v.ToArray();mesh.triangles=visible.ToArray();mesh.uv=uv.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);go.GetComponent<MeshFilter>().sharedMesh=mesh;}
        }
        void MistVeil(Vector3 p,float width,float depth){MeshObject("MoistLocalizedMist",new[]{p+new Vector3(-width,0,-depth),p+new Vector3(-width,0,depth),p+new Vector3(width,0,depth),p+new Vector3(width,0,-depth)},new[]{0,1,2,0,2,3},new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},null,mist);}
    }
}
