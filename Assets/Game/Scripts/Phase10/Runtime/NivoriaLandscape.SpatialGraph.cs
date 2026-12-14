using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
namespace Edrath.Nivoria
{
    // Exclude these gate colliders from the static bake; the existing NavMesh is carved while closed.
    public sealed class NivoriaSpatialGate:MonoBehaviour
    {
        void Awake(){var box=GetComponent<BoxCollider>();if(box==null)return;var obstacle=gameObject.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=box.center;obstacle.size=box.size;obstacle.carving=true;obstacle.carveOnlyStationary=true;}
    }
    public sealed partial class NivoriaLandscape
    {
        public void SpatialMain(Vector3 off,int id,out GameObject[] gates,out GameObject[] bridges){
            LoadConstructionKit();var plan=NivoriaSpatialPlans.Get(id);gates=new GameObject[3];bridges=new GameObject[3];
            var floor=SpatialFloorMaterial(id);var wall=SpatialWallMaterial(id);
            var roofRoot=new GameObject("MainRoof_"+id);roofRoot.transform.SetParent(transform,false);
            foreach(var n in plan.rooms){var exits=new List<Vector3>();foreach(var edge in plan.links){if(edge.a==n.key)exits.Add(plan.Room(edge.b).position-n.position);if(edge.b==n.key)exits.Add(plan.Room(edge.a).position-n.position);}foreach(var edge in plan.shortcuts){if(edge.a==n.key)exits.Add(plan.Room(edge.b).position-n.position);if(edge.b==n.key)exits.Add(plan.Room(edge.a).position-n.position);}if(id==0&&(n.key==plan.entry||n.key==plan.boss))exits.Add(Vector3.right*60);if(n.key==plan.entry)exits.Add(plan.wing[0].position-n.position);SpatialRoom(off,n,id,exits,floor,wall,roofRoot.transform);}
            foreach(var edge in plan.links){var a=plan.Room(edge.a);var b=plan.Room(edge.b);var root=SpatialPassage(off,a,b,edge.width,floor,wall);
                if(edge.kind=="fragile"){root.name="FreezableIcePlatform";root.AddComponent<NivoriaDynamicGeometry>();bridges[edge.gate]=root;}
                else if(edge.gate>=0){var gate=SpatialGate(off,a,b,edge.width);if(id==0)gates[edge.gate]=gate;else gates[0]=gate;}
            }
            SpatialJunctionGuides(off,id);
            if(id==1)Box("AstralHubInstrumentPlinth",off+plan.Room("hub").position+Vector3.up*1.2f,new Vector3(12,2.4f,12),Masonry);
        }
        GameObject SpatialGate(Vector3 off,NivoriaSpatialPlans.Node a,NivoriaSpatialPlans.Node b,float width){
            var gate=Box("RegionalMechanismGate",off+(a.position+b.position)*.5f+Vector3.up*3,new Vector3(width,6,.8f),Ice);gate.transform.localRotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(b.position-a.position,Vector3.up));gate.AddComponent<NivoriaDynamicGeometry>();gate.AddComponent<NivoriaSpatialGate>();return gate;
        }
        // Polygon walls are cut by actual connecting directions; no solid wall is left across a doorway.
        void SpatialRoom(Vector3 off,NivoriaSpatialPlans.Node node,int id,List<Vector3> exits,Material floor,Material wall,Transform roofParent){
            var p=off+node.position;var polygon=NivoriaSpatialPlans.Polygon(node);var vertices=new List<Vector3>{p};var triangles=new List<int>();
            foreach(var v in polygon)vertices.Add(p+v);for(int i=0;i<polygon.Length;i++)triangles.AddRange(new[]{0,1+(i+1)%polygon.Length,1+i});
            Geometry("SpatialRoomFloor_"+node.key,Vector3.zero,vertices.ToArray(),triangles.ToArray(),floor,true);
            for(int i=0;i<polygon.Length;i++){var a=polygon[i];var b=polygon[(i+1)%polygon.Length];int count=Mathf.CeilToInt(Vector3.Distance(a,b)/.8f);
                for(int s=0;s<count;s++){var u=Vector3.Lerp(a,b,s/(float)count);var v=Vector3.Lerp(a,b,(s+1)/(float)count);var mid=(u+v)*.5f;bool door=false;foreach(var exit in exits){var direction=Vector3.ProjectOnPlane(exit,Vector3.up).normalized;float along=Vector3.Dot(mid,direction);if(along>0&&(mid-direction*along).magnitude<4.5f){door=true;break;}}
                    if(!door){var block=Box("SpatialRoomWall_"+node.key,p+mid+Vector3.up*4,new Vector3(Vector3.Distance(u,v)+.12f,8,1.2f),wall);block.transform.localRotation=Quaternion.LookRotation(new Vector3(-(v-u).z,0,(v-u).x));}
                }
            }
            SpatialRoomRoof(p,node,id,polygon,roofParent,wall);
            GlacialRoomDressing(p,node,id,exits);
            var marker=new GameObject("SpatialRoom_"+id+"_"+node.key);marker.transform.SetParent(transform,false);marker.transform.localPosition=p;
            var light=new GameObject("SpatialRoomPractical_"+node.key);light.transform.SetParent(transform,false);light.transform.localPosition=p+new Vector3(0,5,0);var l=light.AddComponent<Light>();l.type=LightType.Point;l.range=Mathf.Max(node.radiusX,node.radiusZ)*1.6f;l.intensity=3;l.color=id==0?new Color(.56f,.78f,.9f):id==3?new Color(.65f,.6f,.9f):new Color(.55f,.8f,1);l.shadows=LightShadows.None;
        }
        void SpatialRoomRoof(Vector3 p,NivoriaSpatialPlans.Node node,int id,Vector3[] polygon,Transform parent,Material wall){
            int first=transform.childCount;const int rings=12;int sides=polygon.Length;var v=new List<Vector3>();var t=new List<int>();
            float Height(float x,float z){if(id==0)return 8+Mathf.Sqrt(Mathf.Max(0,1-x*x/(node.radiusX*node.radiusX)))*5;return NivoriaRoofProfiles.Height(id,x,z,node.radiusX,true);}
            for(int ring=0;ring<=rings;ring++)for(int side=0;side<sides;side++){var q=polygon[side]*(ring/(float)rings);v.Add(p+new Vector3(q.x,Height(q.x,q.z),q.z));if(ring<rings){int n=ring*sides+side,m=ring*sides+(side+1)%sides;t.AddRange(new[]{n,m,n+sides,m,m+sides,n+sides});}}
            var mat=new Material(wall){name="SpatialClosedRoof_"+id};mat.SetFloat("_Cull",0);materials.Add(mat);Geometry("SpatialRoomRoof_"+node.key,Vector3.zero,v.ToArray(),t.ToArray(),mat,false);
            for(int i=0;i<sides;i++){var a=polygon[i];var b=polygon[(i+1)%sides];Geometry("SpatialRoofEdgeClosure",Vector3.zero,new[]{p+a+Vector3.up*7.25f,p+b+Vector3.up*7.25f,p+a+Vector3.up*Height(a.x,a.z),p+b+Vector3.up*Height(b.x,b.z)},new[]{0,2,1,1,2,3},mat,false);}
            if(id==0)for(int rib=0;rib<4;rib++)for(int segment=0;segment<20;segment++){
                float a=segment*Mathf.PI/20,b=(segment+1)*Mathf.PI/20,z=(-.6f+rib*.4f)*node.radiusZ;
                Strut("SpatialShipHullRib",p+new Vector3(Mathf.Cos(a)*node.radiusX,8+Mathf.Sin(a)*5,z),p+new Vector3(Mathf.Cos(b)*node.radiusX,8+Mathf.Sin(b)*5,z),.3f,GlacialSurface(0,3));
            }
            else if(id==1)AstralRoofRibs(p,node.radiusX,true,mat);else if(id==2)GlacialRoofFissures(p,node.radiusX,-node.radiusZ,node.radiusZ,true,mat);else if(id==3)FuneraryRoofCoffers(p,node.radiusX,-node.radiusZ,node.radiusZ,true,mat);
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(parent,true);
        }
        GameObject SpatialPassage(Vector3 off,NivoriaSpatialPlans.Node from,NivoriaSpatialPlans.Node to,float width,Material floor,Material wall){
            var direction=Vector3.ProjectOnPlane(to.position-from.position,Vector3.up).normalized;
            var a=off+from.position+direction*(NivoriaSpatialPlans.BoundaryDistance(from,direction)-.7f);var b=off+to.position-direction*(NivoriaSpatialPlans.BoundaryDistance(to,-direction)-.7f);
            var root=new GameObject("SpatialPassage_"+from.key+"_"+to.key);root.transform.SetParent(transform,false);int first=transform.childCount;
            if(Vector3.Dot(b-a,direction)>.1f){var side=Vector3.Cross(Vector3.up,direction)*width*.5f;float length=Vector3.ProjectOnPlane(b-a,Vector3.up).magnitude;
                float FloorAt(Vector3 point)=>Mathf.Lerp(a.y,b.y,Mathf.Clamp01(Vector3.Dot(point-a,direction)/length));
                var top=new[]{a-side,a+side,b-side,b+side};var mesh=new Vector3[8];for(int i=0;i<4;i++){top[i].y=FloorAt(top[i]);mesh[i]=top[i];mesh[i+4]=top[i]-Vector3.up*.35f;}
                Geometry("SpatialConnectingFloor",Vector3.zero,mesh,new[]{0,2,1,1,2,3,4,5,6,5,7,6,0,4,2,2,4,6,1,3,5,3,7,5,0,1,4,1,5,4,2,6,3,3,6,7},floor,true);
                var ceiling=new Vector3[8];for(int i=0;i<4;i++)ceiling[i]=ceiling[i+4]=top[i]+Vector3.up*8;
                // Each face owns its vertices so RecalculateNormals cannot cancel opposite windings.
                Geometry("SpatialPassageCeiling",Vector3.zero,ceiling,new[]{0,1,2,1,3,2,6,5,4,6,7,5},wall,false);
                foreach(int sign in new[]{-1,1}){var block=Box("SpatialPassageWall",(a+b)*.5f+side*sign*(1+.4f/(width*.5f))+Vector3.up*4,new Vector3(.8f,8+Mathf.Abs(b.y-a.y),Mathf.Max(.1f,length-1.4f)),wall);block.transform.localRotation=Quaternion.LookRotation(direction);}
            }
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(root.transform,true);return root;
        }
        public NivoriaDungeonPresentation SpatialWing(Vector3 off,int id,Transform parent){
            var plan=NivoriaSpatialPlans.Get(id);var root=new GameObject("NivoriaExpedition_"+id);root.transform.SetParent(parent,false);var view=root.AddComponent<NivoriaDungeonPresentation>();int first=transform.childCount;var floor=SpatialFloorMaterial(id);var wall=SpatialWallMaterial(id);var roofs=new GameObject("SpatialWingRoofs");roofs.transform.SetParent(transform,false);
            for(int i=0;i<3;i++){var n=plan.wing[i];var exits=new List<Vector3>{i==0?plan.Room(plan.entry).position-n.position:plan.wing[i-1].position-n.position};if(i<2)exits.Add(plan.wing[i+1].position-n.position);SpatialRoom(off,n,id,exits,floor,wall,roofs.transform);var p=off+n.position;DungeonStationArt(p,id,i,view);DungeonRitual(p,id,i,view);DungeonParticles(p+Vector3.up*5,new Vector3(n.radiusX*.8f,3,n.radiusZ*.8f),id,i,view);var marker=new GameObject("ExpeditionRoom_"+id+"_"+i);marker.transform.SetParent(transform,false);marker.transform.localPosition=p;}
            SpatialPassage(off,plan.Room(plan.entry),plan.wing[0],8,floor,wall);for(int i=0;i<2;i++)SpatialPassage(off,plan.wing[i],plan.wing[i+1],8,floor,wall);
            var last=off+plan.wing[2].position;view.Reward=Cache(last+Vector3.forward*8);DungeonBatchProp(id*4+3,last+new Vector3(8,0,5));Brazier(off+plan.wing[1].position+new Vector3(-8,0,-4));
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(root.transform,true);return view;
        }
    }
}
