using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        public void Settlement()
        {
            var kit=Resources.Load<NivoriaSettlementKit>("Nivoria/Settlement/Kit");
            if(kit==null||kit.Buildings==null||kit.Buildings.Length<3)throw new System.InvalidOperationException("Authored winter settlement kit missing");
            // Reuse the original windbreak rocks at the village perimeter, opening the courtyard.
            foreach(Transform child in transform)if(child.name=="WindBreak"&&Mathf.Abs(child.localPosition.z-33)<.1f){var p=child.localPosition;p.x=Mathf.Sign(p.x)*34;child.localPosition=p;}
            // Preserve the old canopy as a sheltered supply depot, freeing the communal fire plaza.
            foreach(Transform child in transform)if((child.name=="ShelterTimberRoof"||child.name=="RoofSnow"||child.name=="ShelterBackWall")&&Mathf.Abs(child.localPosition.z-32)<8&&Mathf.Abs(child.localPosition.x)<10)child.localPosition+=new Vector3(-37,0,-15);
            foreach(float x in new[]{-43f,-31f})foreach(float z in new[]{11f,23f})Box("DepotTimberSupport",new Vector3(x,2,z),new Vector3(.25f,4,.25f),Wood);
            var places=new[]{new Vector3(-23,0,18),new Vector3(23,0,18),new Vector3(-24,0,35),new Vector3(24,0,35),new Vector3(-22,0,52),new Vector3(22,0,52),new Vector3(-39,0,34)};
            for(int i=0;i<places.Length;i++)
            {
                var p=places[i];float low=float.MaxValue,high=float.MinValue;foreach(float x in new[]{-5f,0,5f})foreach(float z in new[]{-5f,0,5f}){float h=Height(p.x+x,p.z+z);low=Mathf.Min(low,h);high=Mathf.Max(high,h);}p.y=high+.03f;var house=Instantiate(kit.Buildings[i%kit.Buildings.Length],transform);house.name="NivoriaInhabitedHouse_"+i;house.transform.localPosition=p;house.transform.localRotation=Quaternion.Euler(0,p.x<0?-75:75,0);
                Bevel("HouseStoneFoundation",new Vector3(p.x,low-.2f,p.z),new Vector3(10.4f,p.y-low+.2f,10.4f),Masonry,false);
                SettlementTrail(new Vector3(Mathf.Sign(p.x)*5,0,p.z),p,4.8f);
                for(int j=0;j<3;j++){var drift=SettlementGround(p+new Vector3(-3+j*3,0,4),.15f);Boulder("HouseFootSnowDrift",drift,new Vector3(3.5f,.8f,2.2f),Snow,i*9+j);}
                Lantern(p+new Vector3(p.x<0?4.4f:-4.4f,0,-3),i%2==0);
                for(int j=0;j<3;j++)
                {
                    var prop=Instantiate(j==1?kit.Barrel:kit.Crate,transform);prop.name="SettlementSupplies";prop.transform.localPosition=SettlementGround(p+new Vector3(-3+j*1.25f,0,-5.8f));prop.transform.localRotation=Quaternion.Euler(0,i*17+j*31,0);
                }
            }
            // Irregular, terrain-following paving; no new collision step across the snow route.
            var vertices=new List<Vector3>();var triangles=new List<int>();const int sides=56,rings=6;
            for(int r=0;r<=rings;r++)for(int i=0;i<=sides;i++)
            {float a=i*Mathf.PI*2/sides,k=r/(float)rings,edge=1+.035f*Mathf.Sin(a*5)+.025f*Mathf.Sin(a*9);float x=Mathf.Sin(a)*11*k*edge,z=32+Mathf.Cos(a)*10*k*edge;vertices.Add(new Vector3(x,Height(x,z)+.025f,z));if(r<rings&&i<sides){int n=r*(sides+1)+i;triangles.AddRange(new[]{n,n+sides+1,n+1,n+1,n+sides+1,n+sides+2});}}
            var colors=new List<Color>();for(int r=0;r<=rings;r++)for(int i=0;i<=sides;i++)colors.Add(new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,1,r/(float)rings))));
            SettlementOverlay("SettlementWornStoneCourt",vertices,triangles,colors,true);
            foreach(int side in new[]{-1,1})
            {
                for(int i=0;i<5;i++){float z=13+i*10;Box("VillageBoundaryPost",new Vector3(side*34,1.3f,z),new Vector3(.3f,2.6f,.3f),Wood);if(i<4){Strut("VillageRope",new Vector3(side*34,1.6f,z),new Vector3(side*34,1.4f,z+10),.065f,Wood);}}
                foreach(float z in new[]{10f,57f}){Box("SettlementGatewayPier",new Vector3(side*5,1.8f,z),new Vector3(.5f,3.6f,.5f),Wood);Lantern(new Vector3(side*5,0,z),false);}
            }
            // Market, smith and preparation counters leave the central road and NPC approaches clear.
            for(int i=0;i<3;i++)
            {
                var p=NivoriaSettlement.LegacyServiceLocal(i);var table=Instantiate(kit.Table,transform);table.name="SettlementServiceCounter_"+i;table.transform.localPosition=p+new Vector3(0,0,1.5f);
                for(int j=0;j<3;j++)Box("CounterStock",p+new Vector3(-.6f+j*.55f,.88f,1.5f),new Vector3(.38f,.22f,.3f),i==1?Metal:i==0?Cloth:Wood,false);
                Lantern(p+new Vector3(-2.5f,0,1.2f),true);
                foreach(int side in new[]{-1,1})Box("MarketAwningPost",p+new Vector3(side*2.2f,1.5f,2),new Vector3(.16f,3,.16f),Wood,false);
                SettlementCanopy(p,i);
            }
            SettlementDressing();
        }
        void Lantern(Vector3 p,bool lit)
        {
            float h=Height(p.x,p.z);Box("SettlementLanternPost",new Vector3(p.x,h+1.5f,p.z),new Vector3(.14f,3,.14f),Wood,false);
            var lamp=Box("SettlementLantern",new Vector3(p.x,h+3,p.z),new Vector3(.3f,.45f,.3f),Ember,false);
            Box("LanternSnowCap",new Vector3(p.x,h+3.28f,p.z),new Vector3(.46f,.12f,.46f),Snow,false);
            if(lit){var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.66f,.33f);light.range=9;light.intensity=2.5f;light.shadows=LightShadows.None;}
        }
    }
}
