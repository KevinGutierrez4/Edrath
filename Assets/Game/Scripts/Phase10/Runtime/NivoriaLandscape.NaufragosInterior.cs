using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        public NivoriaGalleryPresentation NaufragosInterior(Vector3 offset,GameObject[] seals,GameObject water)
        {
            LoadConstructionKit();var shader=Resources.Load<Shader>("Nivoria/NaufragosSurface");if(shader==null)throw new InvalidOperationException("Naufragos surface missing");
            var ice=new Material(shader){name="NaufragosDeepVeinedIce"};ice.SetColor("_BaseColor",new Color(.75f,.9f,.98f));ice.SetTexture("_Atlas",Resources.Load<Texture2D>("Nivoria/EntranceExpansion/ArcticSurfaceAtlas"));materials.Add(ice);
            var wet=new Material(ice){name="NaufragosFlowingMeltwater"};wet.SetFloat("_Surface",1);materials.Add(wet);
            foreach(Transform child in transform){var renderer=child.GetComponent<MeshRenderer>();if(renderer==null)continue;if(child.name=="GalleryIceVault")renderer.enabled=false;else if(child.name=="GalleryGlacierWall"||child.name=="GalleryEnd")renderer.sharedMaterial=ice;}
            water.GetComponent<MeshRenderer>().sharedMaterial=wet;
            var root=new GameObject("NaufragosInteriorArt");root.transform.SetParent(transform,false);var view=root.AddComponent<NivoriaGalleryPresentation>();view.Surface(water.GetComponent<MeshRenderer>());
            for(int i=0;i<3;i++){seals[i].GetComponent<MeshRenderer>().sharedMaterial=ice;view.Surface(seals[i].GetComponent<MeshRenderer>());}
            int first=transform.childCount;
            // Inward-facing continuous shell closes the old roof gaps without moving collision.
            var vault=new List<Vector3>();var triangles=new List<int>();const int slices=40,depths=36;
            for(int z=0;z<=depths;z++)for(int s=0;s<=slices;s++)
            {
                float a=s*Mathf.PI/slices,depth=-5+z*2.6f,noise=.3f*Mathf.Sin(s*1.2f+z*.6f);
                vault.Add(offset+new Vector3(Mathf.Cos(a)*(15.5f+noise),5+Mathf.Sin(a)*(9.5f+noise),depth));
                if(z<depths&&s<slices){int n=z*(slices+1)+s;triangles.AddRange(new[]{n,n+slices+1,n+1,n+1,n+slices+1,n+slices+2});}
            }
            Geometry("NaufragosContinuousGlacierVault",Vector3.zero,vault.ToArray(),triangles.ToArray(),ice,false);
            foreach(float z in new[]{-5f,88.6f}){var cap=new List<Vector3>{offset+new Vector3(0,0,z)};var faces=new List<int>();for(int i=0;i<=40;i++){float a=i*Mathf.PI/40;cap.Add(offset+new Vector3(Mathf.Cos(a)*15.6f,5+Mathf.Sin(a)*9.7f,z));if(i<40)faces.AddRange(new[]{0,i+1,i+2});}Geometry("NaufragosGlacierEndClosure",Vector3.zero,cap.ToArray(),faces.ToArray(),ice,false);}
            // Nautical ribs mark each space; their lowest beams stay outside the interactive lanes.
            for(int rib=0;rib<12;rib++)
            {
                float z=-2+rib*7.6f;for(int i=0;i<16;i++)
                {
                    float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;
                    Strut("FrozenHullStructuralRib",offset+new Vector3(Mathf.Cos(a)*14.3f,4.7f+Mathf.Sin(a)*7.8f,z),offset+new Vector3(Mathf.Cos(b)*14.3f,4.7f+Mathf.Sin(b)*7.8f,z),.35f,entranceWoodTex);
                }
                foreach(int side in new[]{-1,1}){if(side<0&&z<9)continue;Strut("HullRibBuriedFoot",offset+new Vector3(side*14.3f,-.3f,z),offset+new Vector3(side*14.3f,4.7f,z),.45f,entranceWoodTex);}
            }
            foreach(int side in new[]{-1,1})for(int row=0;row<4;row++)
                Strut("NaufragosLongHullStrake",offset+new Vector3(side*(13.4f-row*.12f),2+row*1.4f,side<0?9:-2),offset+new Vector3(side*(13.4f-row*.12f),2+row*1.4f,87),.2f,entranceWoodTex);
            foreach(var room in new[]{new Vector3(0,0,9),new Vector3(-1,0,34),new Vector3(1,0,56),new Vector3(0,0,79)})
            {
                var marker=new GameObject("NaufragosRoom_"+Mathf.RoundToInt(room.z));marker.transform.SetParent(transform,false);marker.transform.localPosition=offset+room;
                GalleryDeck(offset+room,room.z>70?20:15,room.z>70?17:13);
            }
            // Raised side paths and cargo alcoves create alternate spaces without blocking the old puzzle lanes.
            GalleryRaisedDeck(offset+new Vector3(-9,.65f,38));GalleryRaisedDeck(offset+new Vector3(9,.65f,58));
            NaufragosRoomDetails(offset);
            for(int room=0;room<3;room++)NaufragosBulkhead(offset,room);
            foreach(int side in new[]{-1,1})for(int i=0;i<6;i++)
            {
                var p=offset+new Vector3(side*12.2f,0,14+i*11);var crate=Bevel("NaufragosRopedCargo",p,new Vector3(1.6f,1+i%2*.5f,1.8f),entranceWoodTex,false);crate.transform.localRotation=Quaternion.Euler(0,side*(i*19),0);
                foreach(float dx in new[]{-.5f,.5f})Strut("CargoRopeBinding",p+new Vector3(dx,0,-.92f),p+new Vector3(dx,1.3f,-.92f),.065f,Metal);
                for(int j=0;j<2;j++)Crystal("NaufragosHangingIcicle",offset+new Vector3(side*(11+j),7.5f+i%3,11+i*13),.8f+j*.25f,ice);
            }
            // The existing optional cache remains the reward and decision owner.
            foreach(int s in new[]{-1,1})Strut("CargoSecretAlcoveRib",offset+new Vector3(10+s*2,0,39.5f),offset+new Vector3(10+s*2,4,39.5f),.3f,entranceWoodTex);
            for(int i=0;i<3;i++)
            {
                float z=18+i*22;GalleryVolume(view,offset+new Vector3(-6,1.5f,z),new Vector3(.7f,.8f,.7f),new Color(.4f,.8f,1,.15f),64,new Vector3(.35f,.5f,.35f),4,.35f,.3f,i);
                GalleryVolume(view,offset+new Vector3(6,.6f,z),new Vector3(.7f,.15f,1),new Color(.2f,.7f,1,.4f),40,new Vector3(.12f,.3f,.12f),-1,.65f,.25f,i+3);
                Strut("GalleryWaterGauge",offset+new Vector3(7.1f,0,z),offset+new Vector3(7.1f,1,z),.13f,Metal);
                for(int mark=0;mark<6;mark++)Box("GaugeWaterMark",offset+new Vector3(7.15f,.02f+mark*.09f,z),new Vector3(.45f,.025f,.12f),mark>=4?Ember:Masonry,false);
            }
            GalleryVolume(view,offset+new Vector3(0,4,43),new Vector3(12,2,39),new Color(.18f,.5f,.65f,.075f),180,new Vector3(.5f,.13f,.5f),2,.045f,.8f,-1);
            GalleryVolume(view,offset+new Vector3(0,7,79),new Vector3(8,3,7),new Color(.25f,.7f,1,.4f),90,new Vector3(.09f,.3f,.09f),-5,.15f,.3f,-1);
            // A return-only gallery unlocks from the existing cleared-captain flag, including old saves.
            EWalkSurface("NaufragosReturnBoardingRamp",offset+new Vector3(-12,0,1),offset+new Vector3(-12,1.1f,11),3,entranceWoodTex);
            EWalkSurface("NaufragosReturnUpperWalkway",offset+new Vector3(-12,1.1f,11),offset+new Vector3(-12,1.1f,74),3,entranceWoodTex);
            EWalkSurface("NaufragosReturnCaptainRamp",offset+new Vector3(-12,1.1f,74),offset+new Vector3(-8,0,82),3,entranceWoodTex);
            view.ShortcutGate=Box("NaufragosReturnLockedGate",offset+new Vector3(-12,1.6f,8),new Vector3(3.5f,3.5f,.4f),entranceWoodTex);
            for(int i=0;i<10;i++){var p=offset+new Vector3(-13.6f,1.1f,11+i*7);Strut("NaufragosReturnRailPost",p,p+Vector3.up, .14f,Wood);if(i<9)Strut("NaufragosReturnSafetyRope",p+Vector3.up,p+new Vector3(0,1,7),.06f,Metal);}
            // Four localized lights; existing gameplay lights and all global URP/camera settings remain untouched.
            foreach(var p in new[]{new Vector3(-9,3,9),new Vector3(9,4,34),new Vector3(-9,4,56),new Vector3(0,5,80)})
            {
                var light=new GameObject("NaufragosPracticalLight");light.transform.SetParent(transform,false);light.transform.localPosition=offset+p;var l=light.AddComponent<Light>();l.type=LightType.Point;l.color=p.z<20?new Color(1,.58f,.25f):new Color(.3f,.65f,1);l.range=13;l.intensity=2.3f;l.shadows=LightShadows.None;
            }
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(root.transform,true);return view;
        }
        void GalleryDeck(Vector3 p,float width,float depth)
        {
            int boards=Mathf.CeilToInt(depth/.7f);for(int i=0;i<boards;i++)Box("FrozenNauticalFloorboard",p+new Vector3(0,.015f,-depth*.5f+(i+.5f)*depth/boards),new Vector3(width,.025f,depth/boards*.94f),entranceWoodTex,false);
        }
        void NaufragosRoomDetails(Vector3 offset)
        {
            foreach(int side in new[]{-1,1})foreach(float z in new[]{6f,14f})
            {
                var p=offset+new Vector3(side*9.8f,0,z);Bevel("NaufragosMooringBollard",p,new Vector3(.75f,1.1f,.75f),Metal,false);
                Strut("NaufragosMooringHorn",p+new Vector3(0,.85f,-.7f),p+new Vector3(0,.85f,.7f),.24f,Metal);
                Strut("FrozenMooringLine",p+Vector3.up*.7f,p+new Vector3(side*3,2,3),.09f,Wood);
            }
            var hoist=offset+new Vector3(-9,0,34);
            foreach(int side in new[]{-1,1})Strut("CargoHoistAFrame",hoist+new Vector3(side*2.2f,0,0),hoist+new Vector3(0,6,0),.25f,entranceWoodTex);
            Strut("CargoHoistCrossbeam",hoist+new Vector3(-3,5.7f,0),hoist+new Vector3(3,5.7f,0),.35f,entranceWoodTex);
            Bevel("SuspendedExpeditionCargo",hoist+Vector3.up*3.2f,new Vector3(2.2f,1.3f,1.8f),entranceWoodTex,false);
            foreach(int side in new[]{-1,1})Strut("CargoHoistSuspensionRope",hoist+new Vector3(side*.9f,4.5f,0),hoist+new Vector3(side*.9f,5.7f,0),.07f,Wood);
            var pump=offset+new Vector3(9,0,61);
            Bevel("FrozenBilgePumpBase",pump,new Vector3(3,.5f,2.5f),Masonry,false);
            Strut("BilgePumpCylinder",pump+Vector3.up*.5f,pump+Vector3.up*2.6f,.8f,Metal);
            Strut("BilgeDischargePipe",pump+Vector3.up*2.5f,pump+new Vector3(2.5f,2.5f,0),.35f,Metal);
            Ring("BilgePumpFlywheel",pump+new Vector3(-.5f,1.7f,0),1.1f,Metal,24);
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;Strut("BilgePumpWheelSpoke",pump+new Vector3(-.5f,1.7f,0),pump+new Vector3(-.5f,1.7f+Mathf.Cos(a),Mathf.Sin(a)),.08f,Metal);}
            foreach(int side in new[]{-1,1})
            {
                var p=offset+new Vector3(side*7,3.8f,82);Strut("CaptainHangingAnchorShank",p,p+Vector3.up*3.2f,.3f,Metal);
                Strut("CaptainAnchorStock",p+new Vector3(-1.5f,2.3f,0),p+new Vector3(1.5f,2.3f,0),.27f,entranceWoodTex);
                Strut("CaptainAnchorSuspension",p+Vector3.up*3.2f,p+Vector3.up*7.2f,.095f,Metal);
                foreach(int arm in new[]{-1,1})for(int i=0;i<8;i++){float a=i/8f,b=(i+1)/8f;Strut("CaptainAnchorCurvedFluke",p+new Vector3(arm*a*1.7f,.8f*a*a,0),p+new Vector3(arm*b*1.7f,.8f*b*b,0),.27f,Metal);}
            }
        }
        void NaufragosBulkhead(Vector3 offset,int room)
        {
            var p=offset+new Vector3(room==0?5:room==1?-5:0,0,27+room*22);float left=p.x-3.5f,right=p.x+3.5f;
            // The side return passage stays open at x=-12; the main openings alternate gently.
            float min=offset.x-10.5f,max=offset.x+14;
            Box("NaufragosLeftTimberBulkhead",new Vector3((min+left)*.5f,p.y+3,p.z),new Vector3(left-min,6,.45f),entranceWoodTex);
            Box("NaufragosRightTimberBulkhead",new Vector3((right+max)*.5f,p.y+3,p.z),new Vector3(max-right,6,.45f),entranceWoodTex);
            foreach(float x in new[]{left,right})Bevel("NaufragosBulkheadDoorJamb",new Vector3(x,p.y,p.z),new Vector3(.5f,6.2f,.8f),entranceWoodTex,false);
            for(int i=0;i<16;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;Strut("NaufragosCurvedBulkheadLintel",p+new Vector3(Mathf.Cos(a)*3.5f,6+Mathf.Sin(a)*2,0),p+new Vector3(Mathf.Cos(b)*3.5f,6+Mathf.Sin(b)*2,0),.45f,entranceWoodTex);}
        }
        void GalleryRaisedDeck(Vector3 p)
        {
            Box("NaufragosRaisedSideDeck",p+Vector3.down*.15f,new Vector3(4.5f,.3f,5),entranceWoodTex);
            EWalkSurface("NaufragosSideDeckRamp",p+new Vector3(0,-p.y, -6),p+Vector3.back*2,4,entranceWoodTex);
            EWalkSurface("NaufragosSideDeckReturnRamp",p+Vector3.forward*2,p+new Vector3(0,-p.y,6),4,entranceWoodTex);
        }
        void GalleryVolume(NivoriaGalleryPresentation view,Vector3 p,Vector3 extent,Color color,int count,Vector3 size,float rise,float speed,float spread,int channel)
        {
            bool vapor=channel>=0&&channel<3||channel<0&&count>100;
            var shader=Resources.Load<Shader>(vapor?"Nivoria/NaufragosMist":"Nivoria/EntranceExpansion/ArcticMeshVolume");if(shader==null)throw new InvalidOperationException("3D particle shader missing");
            var mat=new Material(shader){name="Naufragos3DVolume"};mat.SetColor("_Tint",vapor?new Color(.65f,.76f,.8f,channel>=0?.1f:.018f):color);mat.SetFloat("_Power",vapor?1.25f:2);mat.SetFloat("_Rise",rise);mat.SetFloat("_Speed",speed);mat.SetFloat("_Spread",spread);materials.Add(mat);
            var v=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector4>();var t=new List<int>();var shape=new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back};var faces=new[]{0,4,3,0,2,4,0,5,2,0,3,5,1,3,4,1,4,2,1,2,5,1,5,3};
            if(vapor)
            {
                var sphere=new List<Vector3>();var triangles=new List<int>();const int rings=6,sides=12;
                for(int r=0;r<=rings;r++)for(int s=0;s<=sides;s++){float lat=r*Mathf.PI/rings,a=s*Mathf.PI*2/sides;sphere.Add(new Vector3(Mathf.Sin(lat)*Mathf.Cos(a),Mathf.Cos(lat),Mathf.Sin(lat)*Mathf.Sin(a)));if(r<rings&&s<sides){int n=r*(sides+1)+s;triangles.AddRange(new[]{n,n+sides+1,n+1,n+1,n+sides+1,n+sides+2});}}
                shape=sphere.ToArray();faces=triangles.ToArray();
            }
            float Noise(int i)=>Mathf.Repeat(Mathf.Sin(i*127.1f+count*3.7f)*43758.5453f,1);
            for(int i=0;i<count;i++){var center=Vector3.Scale(new Vector3(Noise(i*3)*2-1,Noise(i*3+1)*2-1,Noise(i*3+2)*2-1),extent);int first=v.Count;foreach(var q in shape){v.Add(center+Vector3.Scale(q,size));normals.Add(q);uv.Add(new Vector4(center.x,center.y,center.z,Noise(i+731)));}foreach(int f in faces)t.Add(first+f);}
            var mesh=new Mesh{name="NaufragosVolumetricParticles"};mesh.SetVertices(v);mesh.SetNormals(normals);mesh.SetUVs(1,uv);mesh.SetTriangles(t,0);mesh.RecalculateBounds();var bounds=mesh.bounds;bounds.Expand(new Vector3(spread*3+2,Mathf.Abs(rise)+3,spread*3+2));mesh.bounds=bounds;meshes.Add(mesh);
            var go=new GameObject("NaufragosVolume_"+channel);go.transform.SetParent(transform,false);go.transform.localPosition=p;go.AddComponent<NivoriaDynamicGeometry>();go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;view.Particle(renderer,channel);
        }
    }
}
