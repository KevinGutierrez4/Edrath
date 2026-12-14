using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    // Authored campaign geometry. Interaction IDs and save flags are independent of room positions.
    public static class NivoriaDungeonLayouts
    {
        public static Vector3 WingRoom(int id,int room){if(room<0||room>2)throw new ArgumentOutOfRangeException(nameof(room));return NivoriaSpatialPlans.Get(id).wing[room].position;}
        public static int WingWidth(int id,int room)=>Mathf.RoundToInt(NivoriaSpatialPlans.Get(id).wing[room].radiusX*2);
        public static Vector3[] WingConnection(int id,int room){
            var plan=NivoriaSpatialPlans.Get(id);var a=plan.wing[room];var b=plan.wing[room+1];var direction=Vector3.ProjectOnPlane(b.position-a.position,Vector3.up).normalized;
            var from=a.position+direction*(NivoriaSpatialPlans.BoundaryDistance(a,direction)-.7f);var to=b.position-direction*(NivoriaSpatialPlans.BoundaryDistance(b,-direction)-.7f);return new[]{from,Vector3.Lerp(from,to,1f/3),Vector3.Lerp(from,to,2f/3),to};
        }
        public static Vector3[] WingApproach(int id,int room)=>NivoriaSpatialRoutes.LocalRoute(id,room==0?NivoriaSpatialPlans.Entry(id):WingRoom(id,room-1)+Vector3.back*2,WingRoom(id,room)+Vector3.back*2);
        public static Vector3[] WingReturn(int id)=>NivoriaSpatialRoutes.LocalRoute(id,WingRoom(id,2)+Vector3.forward*6.3f,NivoriaSpatialPlans.Entry(id));
    }
    public sealed partial class NivoriaLandscape
    {
        void LayoutWalkSurface(string name,Vector3 a,Vector3 b,float width,Material material,Vector3 from,Vector3 to){
            // Every overlapping corner samples one common ramp plane, including the lateral vertices.
            // Independent segment heights create a hidden step where a north/south leg meets an east/west leg.
            float HeightAt(float z)=>Mathf.Lerp(from.y,to.y,Mathf.InverseLerp(from.z,to.z,z));
            var direction=Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;var side=Vector3.Cross(Vector3.up,direction)*width*.5f;
            var top=new[]{a-side,a+side,b-side,b+side};var v=new Vector3[8];for(int i=0;i<4;i++){top[i].y=HeightAt(top[i].z);v[i]=top[i];v[i+4]=top[i]-Vector3.up*.35f;}
            Geometry(name,Vector3.zero,v,new[]{0,2,1,1,2,3,4,5,6,5,7,6,0,4,2,2,4,6,1,3,5,3,7,5,0,1,4,1,5,4,2,6,3,3,6,7},material,true);
        }
        public GameObject FrozenCrossing(Vector3 off,int index){
            var root=new GameObject("FreezableIcePlatform");root.AddComponent<NivoriaDynamicGeometry>();root.transform.SetParent(transform,false);int first=transform.childCount;
            float x=index==1?4.5f:-4.5f,z=22+index*14;
            Box("FragileOffsetIceShelf",off+new Vector3(x,-.08f,z),new Vector3(7,.16f,index==2?22.2f:14.2f),Ice);
            if(index<2)EWalkSurface("DiagonalFractureCrossing",off+new Vector3(x,0,z+5),off+new Vector3(-x,0,z+9),6,Ice);
            else EWalkSurface("LastAnchorBossApproach",off+new Vector3(x,0,58),off+new Vector3(0,0,64),7,Ice);
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(root.transform,true);return root;
        }
        void DistributedChamberFloors(Vector3 off,int kind){
            void Slab(string name,float x,float z,float width,float depth)=>Box(name,off+new Vector3(x,-.3f,z),new Vector3(width,.6f,depth),kind==1?Masonry:Rock);
            if(kind==1){
                Slab("ObservatoryEntranceVestibule",0,7,28,28);
                var v=new List<Vector3>{off+new Vector3(0,0,35)};var t=new List<int>();
                for(int i=0;i<=64;i++){float a=i*Mathf.PI/32;v.Add(off+new Vector3(Mathf.Cos(a)*15,0,35+Mathf.Sin(a)*15));if(i<64)t.AddRange(new[]{0,i+2,i+1});}
                Geometry("ObservatoryCentralRotundaFloor",Vector3.zero,v.ToArray(),t.ToArray(),Masonry,true);
                foreach(int side in new[]{-1,1}){Slab("ObservatoryRadialGallery",side*8,52,8,24);Slab("ObservatoryMirrorLanding",side*6,19,10,12);}
                foreach(int side in new[]{-1,1})Slab("ObservatoryArchiveAlcoveFloor",side*13,53,4,12);
                Slab("ObservatorySanctumFloor",0,76,30,30);
                // Occupied central instrument drum makes the rotunda a circulation ring rather than a straight hall.
                Bevel("PlanetariumCentralDrum",off+new Vector3(0,0,35),new Vector3(8,2.2f,8),Masonry);
                Ring("PlanetariumDrumMeridian",off+new Vector3(0,2.3f,35),3.5f,Metal).transform.localRotation=Quaternion.Euler(0,0,90);
            }else{
                Slab("CryptAntechamberFloor",0,11,28,26);Slab("CryptCrossingChamberFloor",0,40,28,26);Slab("CryptRoyalSepulchreFloor",0,76,30,30);
                foreach(int side in new[]{-1,1}){Slab("CryptParallelBurialPassage",side*8,25,7,12);Slab("CryptFuneraryTransept",side*7,55,8,16);Slab("CryptSideMemorialChapel",side*12,57,6,12);}
            }
        }
        void RegionalCirculation(Vector3 off,int kind){
            int first=transform.childCount;var root=new GameObject("DungeonPlan_"+kind);root.transform.SetParent(transform,false);
            if(kind==1){
                // Curved enclosing walls make this a real rotunda. Omit only the authored entrances/side galleries.
                for(int n=0;n<64;n++){
                    float a=(n+.5f)*Mathf.PI/32,x=Mathf.Cos(a)*15.2f,z=35+Mathf.Sin(a)*15.2f;
                    bool entrance=z<25&&Mathf.Abs(x)<11.5f;
                    bool radial=z>40&&Mathf.Abs(x)>3.5f&&Mathf.Abs(x)<12.5f;
                    bool archive=z>46&&Mathf.Abs(x)>10.5f;
                    if(entrance||radial||archive)continue;
                    var wall=Box("ObservatoryRotundaCurvedWall",off+new Vector3(x,4,z),new Vector3(1.6f,8,1.2f),Masonry);
                    wall.transform.localRotation=Quaternion.LookRotation(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));
                }
                Box("ObservatoryRearInstrumentMass",off+new Vector3(0,3,55),new Vector3(6,6,12),Masonry);
                // West/east radial doors frame the central dome; low walls retain views of the instruments.
                foreach(int side in new[]{-1,1}){
                    Box("RotundaRadialPartition",off+new Vector3(side*3.5f,3,54),new Vector3(1,6,11),Masonry);
                    for(int n=0;n<6;n++){float a=(30+n*24)*Mathf.Deg2Rad;var p=off+new Vector3(side*Mathf.Sin(a)*13,0,35+Mathf.Cos(a)*13);Bevel("RotundaPerimeterPier",p,new Vector3(.8f,7,.8f),Masonry);}
                }
            }else if(kind==3){
                // A central memorial wall splits the crossing into two funerary aisles and rejoins before the boss gate.
                Box("CryptMemorialSpine",off+new Vector3(0,4,39),new Vector3(2,8,23),Masonry);
                Box("CryptMemorialEntryScreen",off+new Vector3(0,4,25.8f),new Vector3(7,8,3.8f),Masonry);
                Box("CryptMemorialRearScreen",off+new Vector3(0,4,55),new Vector3(5,8,11),Masonry);
                foreach(int side in new[]{-1,1}){
                    Box("CryptCrossingShoulder",off+new Vector3(side*12,4,26),new Vector3(6,8,4),Masonry);
                    Box("CryptTranseptShoulder",off+new Vector3(side*12,4,54),new Vector3(6,8,4),Masonry);
                    for(int n=0;n<3;n++)Box("CryptBurialNicheDivider",off+new Vector3(side*12,2.5f,31+n*8),new Vector3(5,5,.65f),Masonry);
                }
                Box("CryptCentralMemorialTablet",off+new Vector3(0,4,26.8f),new Vector3(1.5f,3,.15f),Metal,false);
            }
            for(int i=transform.childCount-1;i>=first;i--){var child=transform.GetChild(i);if(child!=root.transform)child.SetParent(root.transform,true);}
        }
    }
}
