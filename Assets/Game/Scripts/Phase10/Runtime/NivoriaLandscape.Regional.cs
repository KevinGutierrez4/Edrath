using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        public GameObject Ring(string name,Vector3 p,float radius,Material material,int sides=20)
        {
            var root=new GameObject(name);root.transform.SetParent(transform,false);root.transform.localPosition=p;
            for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;var b=Box(name+"Segment",p+new Vector3(0,Mathf.Cos(a)*radius,Mathf.Sin(a)*radius),new Vector3(.18f,.22f,radius*7/sides),material,false);b.transform.localRotation=Quaternion.Euler(-a*Mathf.Rad2Deg,0,0);b.transform.SetParent(root.transform,true);}return root;
        }
        public void Brazier(Vector3 p)
        {
            Boulder("BrazierFoot",p+Vector3.up*.18f,new Vector3(1.5f,.35f,1.5f),Rock,12);
            Box("CarvedBrazierPedestal",p+Vector3.up*.65f,new Vector3(.7f,1,.7f),Rock);
            var bowl=GameObject.CreatePrimitive(PrimitiveType.Sphere);bowl.name="IronBrazierBowl";bowl.transform.SetParent(transform,false);bowl.transform.localPosition=p+Vector3.up*1.15f;bowl.transform.localScale=new Vector3(1.3f,.5f,1.3f);bowl.GetComponent<Renderer>().sharedMaterial=Metal;var c=bowl.GetComponent<Collider>();c.enabled=false;Destroy(c);
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;Box("BrazierIronProng",p+new Vector3(Mathf.Cos(a)*.5f,1.4f,Mathf.Sin(a)*.5f),new Vector3(.09f,.6f,.09f),Metal,false);}
            Boulder("BrazierCoals",p+Vector3.up*1.4f,new Vector3(.8f,.18f,.8f),Ember,71);
            var lamp=new GameObject("BrazierWarmth");lamp.transform.SetParent(transform,false);lamp.transform.localPosition=p+Vector3.up*2;var l=lamp.AddComponent<Light>();l.type=LightType.Point;l.range=8;l.intensity=2;l.color=new Color(1,.57f,.25f);l.shadows=LightShadows.None;
        }
        public void Drain(Vector3 p)
        {
            Box("DrainStoneBase",p+Vector3.up*.4f,new Vector3(1.7f,.8f,1.7f),Rock);
            var wheel=Ring("DrainIronWheel",p+Vector3.up*1.3f,.7f,Metal);
            for(int i=0;i<3;i++){var spoke=Box("DrainSpoke",p+Vector3.up*1.3f,new Vector3(.18f,1.3f,.12f),Metal,false);spoke.transform.localRotation=Quaternion.Euler(i*60,0,0);}
            for(int i=0;i<5;i++)Box("DrainGrate",p+new Vector3(-.1f,.83f,-.65f+i*.3f),new Vector3(1.4f,.12f,.08f),Wood,false);
        }
        void Tower(Vector3 centre)
        {
            const int sides=32;const float radius=7,height=13;var v=new List<Vector3>();var t=new List<int>();
            for(int i=0;i<sides;i++){
                if(i>=22&&i<=25)continue;float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;int n=v.Count;
                v.Add(centre+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));v.Add(centre+new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius));v.Add(centre+new Vector3(Mathf.Cos(a)*radius,height,Mathf.Sin(a)*radius));v.Add(centre+new Vector3(Mathf.Cos(b)*radius,height,Mathf.Sin(b)*radius));t.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3});
                if(i%4==0)Box("TowerButtress",centre+new Vector3(Mathf.Cos(a)*(radius+.4f),5,Mathf.Sin(a)*(radius+.4f)),new Vector3(1.2f,10,1.2f),Masonry);
                if(i%4==2){var window=Box("RecessedTowerWindow",centre+new Vector3(Mathf.Cos(a)*(radius+.03f),8,Mathf.Sin(a)*(radius+.03f)),new Vector3(1.1f,2.7f,.08f),Dark,false);window.transform.localRotation=Quaternion.Euler(0,90-a*Mathf.Rad2Deg,0);}
            }
            Geometry("ObservatoryMasonryShell",Vector3.zero,v.ToArray(),t.ToArray(),Masonry,true);
            ContinuousDome(centre+Vector3.up*13);
            Arch(centre+Vector3.back*7,5,4);Boulder("TowerWindSnow",centre+new Vector3(6,1.2f,1),new Vector3(9,3.2f,13),Snow,19);
        }
        public void RegionalArchitecture()
        {
            Tower(new Vector3(25,0,82));
            var p=new Vector3(25,0,154);Arch(p,6,6);
            foreach(int side in new[]{-1,1}){
                Box("CryptFacadeWing",p+new Vector3(side*7,4,1),new Vector3(5,8,3),Masonry);
                Box("CryptFlyingButtress",p+new Vector3(side*10,3,3),new Vector3(1.5f,6,6),Masonry);
                for(int i=0;i<3;i++)Box("CryptRelief",p+new Vector3(side*(5+i),4.5f, -.65f),new Vector3(.15f,3,.2f),Ice,false);
                Boulder("CryptDrift",p+new Vector3(side*8,.7f,-1),new Vector3(7,2,6),Snow,side+66);}
            // Angular glacial fins interrupt the repeated rounded boundary silhouette.
            foreach(int side in new[]{-1,1})for(int i=0;i<9;i++){
                float z=8+i*20;var fin=Box("FracturedGlacierFin",new Vector3(side*(61+i%2),5+i%3,z),new Vector3(3+i%2,12+i%4,9),Ice);fin.transform.localRotation=Quaternion.Euler(0,i*23,side*(12+i%3*7));
            }
            foreach(var pnt in new[]{new Vector3(-14,0,18),new Vector3(17,0,104),new Vector3(-16,0,166)}){var grounded=pnt+Vector3.up*Height(pnt.x,pnt.z);Boulder("ExplorerCacheCairn",grounded,new Vector3(2,.6f,2),Rock,42);Box("FieldNotesCase",grounded+Vector3.up*.7f,new Vector3(.7f,.4f,.5f),Wood);}
        }
        public void RegionalRoom(Vector3 offset,int kind)
        {
            if(kind!=2)ChamberFloors(offset,kind);
            else {
                Box("PermafrostEntryShelf",offset+new Vector3(0,-.3f,5),new Vector3(30,.6f,20),Ice);
                Box("PermafrostBossShelf",offset+new Vector3(0,-.3f,76),new Vector3(30,.6f,30),Ice);
                Box("PermafrostAbyss",offset+new Vector3(0,-9,38),new Vector3(30,1,46),Dark);
                // Isolated anchor ledges require the frozen central crossing, rather than an invisible full floor.
                for(int i=0;i<3;i++){var anchor=new Vector3(i%2==0?-6:6,-.3f,18+i*16);Box("PermafrostAnchorLedge",offset+anchor,new Vector3(7,.6f,6),Ice);}
            }
            foreach(int side in new[]{-1,1}){
                if(side>0){var proxy=Box("RegionalCollisionWall",offset+new Vector3(side*16,4,43),new Vector3(2,8,94),Rock);proxy.GetComponent<Renderer>().enabled=false;}
                else{Box("ExpeditionPortalBackWall",offset+new Vector3(-16,4,-2),new Vector3(2,8,2),Rock);Box("ExpeditionPortalFrontWall",offset+new Vector3(-16,4,49),new Vector3(2,8,82),Rock);Box("ExpeditionPortalLintel",offset+new Vector3(-16,7,3),new Vector3(3,3,10),Rock);}
                for(int i=0;i<11;i++){if(side<0&&i<2)continue;Boulder("RegionalFrozenWall",offset+new Vector3(side*17,4,i*9),new Vector3(7,11,12),kind==2?Ice:Rock,i*11+kind);}}
            // Keep the original pier footprints; roof geometry is unique to each dungeon.
            for(int i=0;i<4;i++)foreach(int side in new[]{-1,1})Box("VaultRibPier",offset+new Vector3(side*14.5f,4,i*27),new Vector3(1.8f,8,2.5f),kind==2?Ice:Masonry);
            foreach(float z in new[]{-10f,91f})Box("RegionalEndWall",offset+new Vector3(0,4,z),new Vector3(34,8,2),Rock);
            for(int i=0;i<6;i++){var go=new GameObject("RegionalBounceLight");go.transform.SetParent(transform,false);go.transform.localPosition=offset+new Vector3(0,5,5+i*15);var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=kind==3?new Color(.65f,.6f,1):new Color(.6f,.8f,1);light.range=22;light.intensity=3;light.shadows=LightShadows.None;}
            Brazier(offset+new Vector3(-8,0,5));
            RegionalIdentity(offset,kind);
            RegionalCirculation(offset,kind);
        }
        public void Signpost(Vector3 p)
        {
            Box("CarvedRoutePost",p+Vector3.up,new Vector3(.2f,2,.2f),Wood);
            Box("CarvedRouteBoard",p+new Vector3(0,1.8f,0),new Vector3(2.5f,.65f,.18f),Wood,false);
            Box("SnowOnRouteBoard",p+new Vector3(0,2.15f,0),new Vector3(2.6f,.12f,.25f),Snow,false);
        }
    }
}
