using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    // One locally authored kit for all four approved silhouettes. Render detail never owns traversal.
    public sealed partial class NivoriaLandscape
    {
        Material entranceBrass,entranceGlow,entranceStoneTex,entranceWoodTex,entranceMetalTex,entranceClothTex;
        public const float DungeonEntranceScale=1.3f;
        void EnsureEntranceMaterials()
        {
            if(entranceStoneTex!=null)return;
            var shader=Resources.Load<Shader>("Nivoria/Entrances/EntranceSurface");var atlas=Resources.Load<Texture2D>("Nivoria/Entrances/SurfaceAtlas");if(shader==null||atlas==null)throw new InvalidOperationException("Own entrance atlas/shader missing");
            entranceStoneTex=ETexture(shader,atlas,0,new Color(.83f,.86f,.9f),.24f);entranceWoodTex=ETexture(shader,atlas,1,Color.white,.33f);entranceMetalTex=ETexture(shader,atlas,2,new Color(.8f,.77f,.68f),.45f);entranceClothTex=ETexture(shader,atlas,3,Color.white,.4f);
            entranceBrass=Mat("EntranceAgedBrass",new Color(.36f,.26f,.12f));
            entranceGlow=new Material(Ember){name="EntranceColdLight",color=new Color(.19f,.65f,.9f)};entranceGlow.SetColor("_EmissionColor",new Color(.15f,.75f,1.3f));materials.Add(entranceGlow);
        }
        public void EntranceArt()
        {
            EnsureEntranceMaterials();
            EntranceAssembly("NaufragosFrozenShipEntrance",Edrath.Exploration.NivoriaAtlasLayout.Entrance(0),Edrath.Exploration.NivoriaAtlasLayout.EntranceYaw(0),ShipEntrance);
            EntranceAssembly("QuietSkyObservatoryEntrance",Edrath.Exploration.NivoriaAtlasLayout.Entrance(1),Edrath.Exploration.NivoriaAtlasLayout.EntranceYaw(1),ObservatoryEntrance);
            EntranceAssembly("PermafrostExpeditionThreshold",Edrath.Exploration.NivoriaAtlasLayout.Entrance(2),Edrath.Exploration.NivoriaAtlasLayout.EntranceYaw(2),ExpeditionThreshold);
            EntranceAssembly("AncientBearerCryptEntrance",Edrath.Exploration.NivoriaAtlasLayout.Entrance(3),Edrath.Exploration.NivoriaAtlasLayout.EntranceYaw(3),CryptEntrance);
        }
        void EntranceAssembly(string label,Vector3 p,float yaw,Action<Vector3> build)
        {
            var root=new GameObject(label);root.transform.SetParent(transform,false);root.transform.localPosition=p;int first=transform.childCount;build(p);
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(root.transform,true);root.transform.localRotation=Quaternion.Euler(0,yaw,0);EApplyTexture(root.transform);EHeroEntrance(root.transform);DressEntrance(root.transform);
            // Grow around the approach anchor, keeping stairs from advancing into the road.
            int id=label=="NaufragosFrozenShipEntrance"?0:label=="QuietSkyObservatoryEntrance"?1:label=="PermafrostExpeditionThreshold"?2:3;
            var pivot=root.transform.InverseTransformPoint(transform.TransformPoint(Edrath.Exploration.NivoriaAtlasLayout.Dungeon(id)-Vector3.up*.05f));
            var shift=pivot*(1/DungeonEntranceScale-1);
            foreach(Transform child in root.transform)child.localPosition+=shift;
            // Visible architecture and collision proxies share the same uniform transform.
            root.transform.localScale=Vector3.one*DungeonEntranceScale;
            EntranceRearScenery(root.transform,id);
        }
        Material ETexture(Shader shader,Texture2D atlas,int cell,Color tint,float scale)
        {
            var material=new Material(shader){name="OwnEntranceAtlasCell_"+cell};material.SetTexture("_Atlas",atlas);material.SetColor("_BaseColor",tint);material.SetFloat("_Cell",cell);material.SetFloat("_Scale",scale);material.SetFloat("_Cull",0);materials.Add(material);return material;
        }
        void EApplyTexture(Transform root)
        {
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true)){var material=renderer.sharedMaterial;if(material==null)continue;if(material==Wood||material.name.StartsWith("Nivoria_WreckTimber",StringComparison.Ordinal))renderer.sharedMaterial=entranceWoodTex;else if(material==Rock||material==Masonry)renderer.sharedMaterial=entranceStoneTex;else if(material==Metal||material==entranceBrass)renderer.sharedMaterial=entranceMetalTex;else if(material==Cloth)renderer.sharedMaterial=entranceClothTex;}
        }
        void EGlacierWall(Vector3 p,Vector3 size,int seed)
        {
            const int levels=8,sides=24;var v=new List<Vector3>();var t=new List<int>();for(int row=0;row<=levels;row++)for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides,u=row/(float)levels,c=Mathf.Cos(a),z=Mathf.Sin(a),taper=1-u*.18f;v.Add(new Vector3(Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.45f)*size.x*.5f*taper+Mathf.Sin(row+i+seed)*.16f,(u-.5f)*size.y,Mathf.Sign(z)*Mathf.Pow(Mathf.Abs(z),.45f)*size.z*.5f*taper));if(row<levels){int n=row*sides+i,k=row*sides+(i+1)%sides;t.AddRange(new[]{n,n+sides,k,k,n+sides,k+sides});}}
            for(int end=0;end<2;end++){int center=v.Count;v.Add(Vector3.up*(end==0?-.5f:.5f)*size.y);for(int i=0;i<sides;i++){int a=end*levels*sides+i,b=end*levels*sides+(i+1)%sides;t.AddRange(end==0?new[]{center,a,b}:new[]{center,b,a});}}
            Geometry("FacetedGlacierWall",p,v.ToArray(),t.ToArray(),Ice,true);
        }
        void EFuneraryWing(Vector3 p)
        {
            var v=new[]{new Vector3(-3,0,-4),new Vector3(3,0,-4),new Vector3(-3,0,4),new Vector3(3,0,4),new Vector3(-2.4f,8,-3.5f),new Vector3(2.4f,8,-3.5f),new Vector3(-2.4f,8,3.5f),new Vector3(2.4f,8,3.5f)};
            Geometry("TaperedFuneraryMonolith",p,v,new[]{0,4,1,1,4,5,2,3,6,3,7,6,0,2,4,2,6,4,1,5,3,3,5,7,4,6,5,5,6,7,0,1,2,1,3,2},Masonry,true);
        }
        void ECrag(string label,Vector3 p,Vector3 size,Material material,int seed,bool solid=false)
        {
            const int rings=12,sides=24;var v=new List<Vector3>();var t=new List<int>();
            for(int r=0;r<=rings;r++)for(int s=0;s<sides;s++)
            {
                float a=s*Mathf.PI*2/sides,lat=r*Mathf.PI/rings;float noise=1+.065f*Mathf.Sin(s*1.7f+r*2.1f+seed)+.045f*Mathf.Cos(s*.7f-r+seed);
                v.Add(Vector3.Scale(new Vector3(Mathf.Sin(lat)*Mathf.Cos(a)*noise,Mathf.Cos(lat),Mathf.Sin(lat)*Mathf.Sin(a)*noise),size)*.5f);
                if(r<rings){int n=r*sides+s,k=r*sides+(s+1)%sides;t.AddRange(new[]{n,k,n+sides,k,k+sides,n+sides});}
            }
            Geometry(label,p,v.ToArray(),t.ToArray(),material,solid);
        }
        void ELamp(Vector3 p)
        {
            Box("EntranceLanternPost",p+Vector3.up*1.25f,new Vector3(.14f,2.5f,.14f),Wood,false);
            Bevel("EntranceLanternFoot",p+Vector3.up*2.3f,new Vector3(.45f,.12f,.45f),Metal,false);
            Box("ShelteredAmberLantern",p+Vector3.up*2.6f,new Vector3(.25f,.45f,.25f),Ember,false);
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})Strut("LanternCage",p+new Vector3(x*.2f,2.4f,z*.2f),p+new Vector3(x*.2f,2.9f,z*.2f),.04f,Metal);
            Bevel("LanternPitchedCap",p+Vector3.up*2.9f,new Vector3(.55f,.18f,.55f),Snow,false);
            var lamp=new GameObject("EntranceWarmPool");lamp.transform.SetParent(transform,false);lamp.transform.localPosition=p+Vector3.up*2.5f;var l=lamp.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.62f,.28f);l.intensity=5;l.range=8;l.shadows=UnityEngine.LightShadows.None;
        }
        void EStairs(Vector3 a,Vector3 b,float width,int count)
        {
            EWalkSurface("EntranceStairCollisionRamp",a,b,width,Rock);
            for(int i=0;i<count;i++){float k=(i+.5f)/count;var p=Vector3.Lerp(a,b,k);Bevel("WornSnowboundStairTread",p+Vector3.down*.08f,new Vector3(width,.08f,Vector3.ProjectOnPlane(b-a,Vector3.up).magnitude/count*.94f),Masonry,false);}
        }
        public GameObject EWalkSurface(string name,Vector3 a,Vector3 b,float width,Material material)
        {
            var d=Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;var s=Vector3.Cross(Vector3.up,d)*width*.5f;var v=new[]{a-s,a+s,b-s,b+s,a-s-Vector3.up*.35f,a+s-Vector3.up*.35f,b-s-Vector3.up*.35f,b+s-Vector3.up*.35f};
            return Geometry(name,Vector3.zero,v,new[]{0,2,1,1,2,3,4,5,6,5,7,6,0,4,2,2,4,6,1,3,5,3,7,5,0,1,4,1,5,4,2,6,3,3,6,7},material,true);
        }
        void ShipEntrance(Vector3 p)
        {
            foreach(int side in new[]{-1,1}){EGlacierWall(p+new Vector3(side*7,6,5),new Vector3(8,15,17),side+24);ECrag("NaufragosGlacierSnow",p+new Vector3(side*7,12.5f,5),new Vector3(9,2.4f,17),Snow,side+24);}
            ECrag("GlacierAboveBrokenHull",p+new Vector3(0,12,12),new Vector3(15,6,10),Ice,71);Box("NaufragosCaveDarkClosure",p+new Vector3(0,4,13),new Vector3(12,9,.5f),Dark,false);
            EWalkSurface("NaufragosDryLanding",p+new Vector3(0,0,-7),p+new Vector3(0,0,8),5,Wood);
            // Curved wooden strakes retain a large opening BELOW the embedded ship.
            const int steps=28;for(int plank=0;plank<7;plank++)foreach(int side in new[]{-1,1})
            {
                var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<=steps;i++)for(int edge=0;edge<2;edge++)
                {float u=i/(float)steps,z=-11+u*20,w=1+5*Mathf.Sin(u*Mathf.PI);float h=plank*.5f+edge*.46f;v.Add(p+new Vector3(side*(w-h*.18f),9.2f+h,z));if(i<steps&&edge==0){int n=i*2;t.AddRange(side==1?new[]{n,n+1,n+2,n+1,n+3,n+2}:new[]{n,n+2,n+1,n+1,n+2,n+3});}}
                Geometry("FrozenShipCurvedHullPlank",Vector3.zero,v.ToArray(),t.ToArray(),entranceWoodTex,false);
            }
            for(int i=0;i<10;i++)foreach(int side in new[]{-1,1}){float u=(i+1)/11f,w=1+5*Mathf.Sin(u*Mathf.PI),z=-11+u*20;Strut("ExposedShipRib",p+new Vector3(side*w,9,z),p+new Vector3(side*(w-.6f),12.6f,z),.18f,Wood);if(i%2==0)ECrag("SnowOnHullGunwale",p+new Vector3(side*(w-.6f),12.7f,z),new Vector3(1,.35f,2),Snow,i);}
            Strut("FrozenBrokenMast",p+new Vector3(-2,10,0),p+new Vector3(-4,19,4),.38f,Wood);Strut("ShipSpar",p+new Vector3(-7,15,1),p+new Vector3(3,16,2),.17f,Wood);
            Strut("FrozenShipBowsprit",p+new Vector3(0,11,-10),p+new Vector3(0,13,-17),.25f,Wood);
            var sail=new Material(Cloth);sail.SetFloat("_Cull",0);materials.Add(sail);var sailObject=Geometry("TornFrozenShipSail",p,new[]{new Vector3(-6,15,0),new Vector3(2,16,1),new Vector3(1,10.5f,.5f),new Vector3(-1,12,0),new Vector3(-3,10,0),new Vector3(-5,11,0)},new[]{0,1,3,1,2,3,0,3,5,3,4,5},sail,false);sailObject.GetComponent<MeshRenderer>().sharedMaterial=entranceClothTex;
            foreach(int side in new[]{-1,1}){Strut("FrozenShipRigging",p+new Vector3(-4,16,9),p+new Vector3(side*5,7,0),.055f,Metal);ELamp(p+new Vector3(side*3,.1f,-4));for(int i=0;i<6;i++)Crystal("ShipIcePendant",p+new Vector3(side*(3+i*.35f),7.1f-i*.12f,-3+i*.55f),.6f,Ice);}
            Drain(p+new Vector3(6,0,-3));var anchor=p+new Vector3(-6,0,-4);Strut("ShipAnchorShank",anchor,anchor+new Vector3(.8f,3.4f,0),.24f,Metal);Strut("ShipAnchorStock",anchor+new Vector3(-.7f,2.5f,0),anchor+new Vector3(1.9f,2.5f,0),.22f,Metal);foreach(int side in new[]{-1,1})Strut("ShipAnchorFluke",anchor+Vector3.up*.3f,anchor+new Vector3(side*1.5f,1.1f,0),.25f,Metal);
        }
        void ObservatoryEntrance(Vector3 p)
        {
            const int sectors=40;const float radius=7;for(int row=0;row<17;row++)for(int i=0;i<sectors;i++)
            {
                float a=(i+(row%2)*.5f)*Mathf.PI*2/sectors;float front=Mathf.Abs(Mathf.DeltaAngle(a*Mathf.Rad2Deg,270));if(row<6&&front<22)continue;
                var block=Bevel("AstralMasonryCourse",p+new Vector3(Mathf.Cos(a)*radius,.5f+row*.72f,Mathf.Sin(a)*radius),new Vector3(1.08f,.68f,.5f),Masonry,false);block.transform.localRotation=Quaternion.Euler(0,90-a*Mathf.Rad2Deg,0);
            }
            for(int i=0;i<sectors;i++){float a=i*Mathf.PI*2/sectors,front=Mathf.Abs(Mathf.DeltaAngle(a*Mathf.Rad2Deg,270));float bottom=front<22?5:0,height=12.8f-bottom;var wall=Box("ObservatoryWallCollision",p+new Vector3(Mathf.Cos(a)*7,bottom+height*.5f,Mathf.Sin(a)*7),new Vector3(1.25f,height,.65f),Masonry);wall.transform.localRotation=Quaternion.Euler(0,90-a*Mathf.Rad2Deg,0);wall.GetComponent<MeshRenderer>().enabled=false;var cornice=Bevel("ObservatoryCopperCornice",p+new Vector3(Mathf.Cos(a)*7.1f,12.5f,Mathf.Sin(a)*7.1f),new Vector3(1.2f,.45f,.6f),entranceBrass,false);cornice.transform.localRotation=wall.transform.localRotation;}
            foreach(int side in new[]{-1,1})Bevel("ObservatoryDoorFrame",p+new Vector3(side*3,0,-6.8f),new Vector3(.6f,4.6f,.65f),Masonry,false);
            Box("ObservatoryDeepDoorway",p+new Vector3(0,2.6f,-5.8f),new Vector3(4.8f,4.8f,.35f),Dark,false);Arch(p+new Vector3(0,3.8f,-6.8f),4.8f,.6f);
            foreach(int side in new[]{-1,1}){Box("ObservatoryCopperDoor",p+new Vector3(side*1.05f,2.1f,-6),new Vector3(2,3.8f,.12f),Wood,false);for(int i=0;i<3;i++)Box("CopperDoorAstralStrap",p+new Vector3(side*1.05f,1+i*1.1f,-6.1f),new Vector3(1.85f,.08f,.05f),entranceBrass,false);ELamp(p+new Vector3(side*3.4f,0,-8));}
            EStairs(p+new Vector3(0,.02f,-9),p+new Vector3(0,.55f,-7),6.2f,8);
            var v=new List<Vector3>();var t=new List<int>();for(int ring=0;ring<=10;ring++)for(int i=0;i<=48;i++){float a=i*Mathf.PI*2/48,lat=ring*Mathf.PI*.5f/10;v.Add(p+new Vector3(Mathf.Cos(a)*7.3f*Mathf.Cos(lat),13+4.5f*Mathf.Sin(lat),Mathf.Sin(a)*7.3f*Mathf.Cos(lat)));if(ring<10&&i<48){int n=ring*49+i;t.AddRange(new[]{n,n+49,n+1,n+1,n+49,n+50});}}
            Geometry("ObservatoryCopperDome",Vector3.zero,v.ToArray(),t.ToArray(),Roof,false);
            for(int i=0;i<12;i++)for(int j=0;j<8;j++){float a=i*Mathf.PI/6,u=j*Mathf.PI/16,w=(j+1)*Mathf.PI/16;Strut("DomeCopperMeridian",p+new Vector3(Mathf.Cos(a)*7.4f*Mathf.Cos(u),13+4.55f*Mathf.Sin(u),Mathf.Sin(a)*7.4f*Mathf.Cos(u)),p+new Vector3(Mathf.Cos(a)*7.4f*Mathf.Cos(w),13+4.55f*Mathf.Sin(w),Mathf.Sin(a)*7.4f*Mathf.Cos(w)),.09f,entranceBrass);}
            for(int i=0;i<7;i++){float a=(i+.5f)*Mathf.PI*2/7;var window=Box("AstralRecessedWindow",p+new Vector3(Mathf.Cos(a)*7.26f,8.5f,Mathf.Sin(a)*7.26f),new Vector3(.9f,2.6f,.14f),Dark,false);window.transform.localRotation=Quaternion.Euler(0,90-a*Mathf.Rad2Deg,0);var slit=Box("AstralWindowLight",window.transform.localPosition,new Vector3(.12f,2.2f,.16f),entranceGlow,false);slit.transform.localRotation=window.transform.localRotation;}
            var armillary=Ring("BrassArmillary",p+new Vector3(1,19.2f,0),2.8f,entranceBrass,40);armillary.transform.localRotation=Quaternion.Euler(15,25,28);var other=Ring("ArmillaryCrossRing",p+new Vector3(1,19.2f,0),2.6f,entranceBrass,36);other.transform.localRotation=Quaternion.Euler(45,100,-20);Strut("ArmillaryAxis",p+new Vector3(1,16.5f,0),p+new Vector3(1,22,0),.13f,entranceBrass);
            ECrag("ObservatoryBuriedSnow",p+new Vector3(7,1.6f,3),new Vector3(10,5,14),Snow,32);Instrument(p+new Vector3(-8,0,-7));var mirror=Box("TerraceIceMirror",p+new Vector3(8,2,-5),new Vector3(2,3,.25f),Ice,false);mirror.transform.localRotation=Quaternion.Euler(-20,-25,0);
        }
        void CryptEntrance(Vector3 p)
        {
            foreach(int side in new[]{-1,1})
            {
                EFuneraryWing(p+new Vector3(side*6,0,4));
                var buttress=Bevel("CryptSlantedButtress",p+new Vector3(side*8.5f,0,1.5f),new Vector3(1.7f,7.5f,3),Rock,false);buttress.transform.localRotation=Quaternion.Euler(0,0,-side*9);
                for(int row=0;row<9;row++)Box("FuneraryStoneCourse",p+new Vector3(side*6,.5f+row*.8f,-.08f),new Vector3(5.8f,.055f,.04f),Dark,false);
                Bevel("PortadorCarvedTablet",p+new Vector3(side*5.4f,1, -.25f),new Vector3(2,5.3f,.3f),Rock,false);ECrag("PortadorReliefHead",p+new Vector3(side*5.4f,5.2f,-.46f),new Vector3(.55f,.8f,.22f),Masonry,side);Geometry("PortadorReliefMantle",p+new Vector3(side*5.4f,1.8f,-.5f),new[]{new Vector3(-.85f,0,0),new Vector3(.85f,0,0),new Vector3(.25f,2.8f,0),new Vector3(-.25f,2.8f,0)},new[]{0,2,1,0,3,2},Masonry,false);
                foreach(float z in new[]{-8f,1f,7f})Sarcophagus(p+new Vector3(side*11,0,z),.72f);Brazier(p+new Vector3(side*4,0,-2));ECrag("CryptRoofSnow",p+new Vector3(side*5,8.2f,4),new Vector3(8,1.2f,10),Snow,side+7);
            }
            Bevel("CryptMassiveLintel",p+new Vector3(0,5.5f,2),new Vector3(18,1.6f,6),Masonry,false);Bevel("CryptUpperPediment",p+new Vector3(0,7.1f,3),new Vector3(15,1.3f,5),Rock,false);ECrag("SnowOnFuneraryLintel",p+new Vector3(0,8.4f,4),new Vector3(16,1,7),Snow,75);
            var coldLight=new GameObject("FunerarySealRecessLight");coldLight.transform.SetParent(transform,false);coldLight.transform.localPosition=p+new Vector3(0,3,2);var cold=coldLight.AddComponent<Light>();cold.type=LightType.Point;cold.color=new Color(.3f,.6f,1);cold.intensity=6;cold.range=7;cold.shadows=LightShadows.None;
            Box("CryptRecessedShadow",p+new Vector3(0,2.8f,5),new Vector3(6,6,.3f),Dark,false);foreach(int side in new[]{-1,1}){Box("AncientTombDoor",p+new Vector3(side*1.35f,2.7f,4),new Vector3(2.6f,5.3f,.35f),Rock,false);Strut("TombDoorBearerEtching",p+new Vector3(side*2,1.2f,3.8f),p+new Vector3(side*.4f,4.3f,3.8f),.09f,entranceGlow);}
            var seal=Ring("ThreefoldFrostSeal",p+new Vector3(0,3,3.75f),1.05f,entranceGlow,30);seal.transform.localRotation=Quaternion.Euler(0,90,0);for(int i=0;i<3;i++){float a=i*Mathf.PI*2/3;Strut("SealRadialEtching",p+new Vector3(0,3,3.75f),p+new Vector3(Mathf.Sin(a)*1.7f,3+Mathf.Cos(a)*1.7f,3.75f),.07f,entranceGlow);}
            EStairs(p+new Vector3(0,.02f,-3),p+new Vector3(0,.5f,1),7,9);Box("CryptBackClosure",p+new Vector3(0,4,9),new Vector3(20,10,1),Rock);
        }
        void ExpeditionThreshold(Vector3 p)
        {
            foreach(int side in new[]{-1,1}){Bevel("ExpeditionBridgeAnchor",p+new Vector3(side*2.6f,0,0),new Vector3(.65f,1.5f,.65f),Masonry,false);ELamp(p+new Vector3(side*3,0,-1));Strut("ExpeditionBridgeChain",p+new Vector3(side*2.6f,1.4f,0),p+new Vector3(side*2.6f,1.4f,7),.06f,Metal);}
            Bevel("BridgeDepartureLanding",p+new Vector3(0,-.15f,-1),new Vector3(5.5f,.15f,4),Wood,false);
        }
    }
}
