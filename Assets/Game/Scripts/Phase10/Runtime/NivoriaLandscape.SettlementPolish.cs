using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        Vector3 SettlementGround(Vector3 p,float lift=0){p.y=Height(p.x,p.z)+lift;return p;}
        Material SettlementGroundMaterial(bool stone)
        {
            var shader=Resources.Load<Shader>("Nivoria/SettlementPolish/Ground");
            if(shader==null)throw new System.InvalidOperationException("Settlement ground shader missing");
            var m=new Material(shader);m.name=stone?"FeatheredCourtyard":"FeatheredSnowTrail";
            m.SetColor("_BaseColor",stone?new Color(.38f,.39f,.36f):new Color(.63f,.69f,.71f));m.SetFloat("_Stone",stone?1:0);materials.Add(m);return m;
        }
        void SettlementTrail(Vector3 a,Vector3 b,float width)
        {
            var v=new List<Vector3>();var t=new List<int>();var colors=new List<Color>();const int steps=20,across=6;
            var direction=(b-a);direction.y=0;var side=Vector3.Cross(Vector3.up,direction.normalized);
            for(int i=0;i<=steps;i++)for(int j=0;j<across;j++)
            {
                float k=i/(float)steps,u=j/(float)(across-1);var p=Vector3.Lerp(a,b,k)+side*(Mathf.Sin(k*Mathf.PI)*.65f+(u-.5f)*width*(1+.13f*Mathf.Sin(k*17)));
                v.Add(SettlementGround(p,.055f));float alpha=(j==0||j==across-1)?0:1;alpha*=Mathf.Clamp01(Mathf.Min(k,1-k)*10);colors.Add(new Color(1,1,1,alpha));
                if(i<steps&&j<across-1){int n=i*across+j;t.AddRange(new[]{n,n+across,n+1,n+1,n+across,n+across+1});}
            }
            SettlementOverlay("SettlementFootpath",v,t,colors,false);
        }
        void SettlementOverlay(string label,List<Vector3> v,List<int> t,List<Color> colors,bool stone)
        {
            Geometry(label,Vector3.zero,v.ToArray(),t.ToArray(),SettlementGroundMaterial(stone),false);
            var go=transform.GetChild(transform.childCount-1);go.GetComponent<MeshFilter>().sharedMesh.SetColors(colors);go.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        void SettlementCanopy(Vector3 p,int index)
        {
            var cloth=Mat("MarketDyedCloth"+index,index==0?new Color(.42f,.16f,.09f):index==1?new Color(.12f,.24f,.29f):new Color(.38f,.29f,.15f));
            if(cloth.HasProperty("_Cull"))cloth.SetFloat("_Cull",0);if(cloth.HasProperty("_PaintBlend"))cloth.SetFloat("_PaintBlend",.2f);
            var v=new List<Vector3>();var t=new List<int>();
            for(int i=0;i<=12;i++)for(int j=0;j<2;j++){float x=-2.4f+i*.4f;v.Add(p+new Vector3(x,3.15f-.38f*(1-x*x/5.76f)+j*.2f,.65f+j*2.9f));if(i<12&&j==0){int n=i*2;t.AddRange(new[]{n,n+1,n+2,n+2,n+1,n+3});}}
            Geometry("CurvedMarketCanvas",Vector3.zero,v.ToArray(),t.ToArray(),cloth,false);
            foreach(int side in new[]{-1,1}){Strut("AwningRidge",p+new Vector3(side*2.4f,3.15f,.65f),p+new Vector3(side*2.4f,3.35f,3.55f),.08f,Wood);Strut("AwningGuyRope",p+new Vector3(side*2.4f,3.2f,1),SettlementGround(p+new Vector3(side*3.2f,0,2)),.035f,Wood);}
        }
        void SettlementBench(Vector3 p)
        {
            p=SettlementGround(p);Bevel("CommunityBenchSeat",p+Vector3.up*.6f,new Vector3(2.8f,.18f,.75f),Wood,false);
            foreach(int side in new[]{-1,1})Box("BenchLeg",p+new Vector3(side, .3f,0),new Vector3(.22f,.6f,.65f),Wood,false);
            Box("BenchBack",p+new Vector3(0,1.05f,.36f),new Vector3(2.8f,.45f,.12f),Wood,false);
        }
        void SettlementWarmLight(Vector3 p,float range,float intensity)
        {
            var go=new GameObject("SettlementWarmFill");go.transform.SetParent(transform,false);go.transform.localPosition=SettlementGround(p,p.y);var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.60f,.27f);l.range=range;l.intensity=intensity;l.shadows=LightShadows.None;
        }
        void SettlementDressing()
        {
            var dressing=Resources.Load<NivoriaSettlementDressing>("Nivoria/SettlementPolish/Dressing");if(dressing==null)throw new System.InvalidOperationException("Settlement dressing missing");
            SettlementWarmLight(new Vector3(2,3,32),18,12);
            foreach(float x in new[]{-10f,10f})SettlementBench(new Vector3(x,0,39));
            for(int i=0;i<5;i++)for(int j=0;j<3;j++)Strut("SeasonedRoundFirewood",SettlementGround(new Vector3(-15+j*.27f,0,23+i*3),.2f),SettlementGround(new Vector3(-15+j*.27f,0,24.3f+i*3),.2f),.16f,Wood);
            foreach(int side in new[]{-1,1})for(int i=0;i<4;i++){SettlementProp(dressing.Fence,new Vector3(side*17,0,16+i*10),3.5f,90,"VillageKitchenGardenFence");SettlementProp(dressing.Basket,new Vector3(side*18,0,19+i*10),1.3f,i*35,"HouseholdSupplies");}
            foreach(float z in new[]{10f,57f}){Strut("VillageEntranceLintel",new Vector3(-5,3.4f,z),new Vector3(5,3.4f,z),.22f,Wood);Box("VillageEntranceSnow",new Vector3(0,3.58f,z),new Vector3(10.2f,.14f,.35f),Snow,false);}
            SettlementProp(dressing.Basket,new Vector3(-15,0,29),1.5f,20,"MarketBasket");SettlementProp(dressing.Cauldron,new Vector3(4,0,34),1.25f,0,"CommunalCookingPot");
        }
        public void RefugeDressing()
        {
            var dressing=Resources.Load<NivoriaSettlementDressing>("Nivoria/SettlementPolish/Dressing");
            foreach(int refuge in new[]{2,3})
            {
                var center=NivoriaFrontier.SecondaryHearth(refuge)-NivoriaFrontier.Origin;
                foreach(Transform child in transform)if((child.name=="ShelterTimberRoof"||child.name=="RoofSnow")&&Mathf.Abs(child.localPosition.z-center.z)<7&&Mathf.Abs(child.localPosition.x-center.x)<9){child.localPosition+=Vector3.forward*7;if(child.name=="RoofSnow")child.GetComponent<MeshRenderer>().enabled=false;else child.localRotation=Quaternion.Euler(0,0,-Mathf.Sign(child.localPosition.x-center.x)*12);}
                foreach(Transform child in transform)if(child.name=="WindBreak"&&Mathf.Abs(child.localPosition.z-center.z-1)<.1f&&Mathf.Abs(child.localPosition.x-center.x)<9)child.GetComponent<MeshRenderer>().sharedMaterial=Snow;
                foreach(int side in new[]{-1,1}){var cap=Box("ContinuousRefugeSnowRoof",center+new Vector3(side*3.5f,4.40f,7),new Vector3(8.2f,.15f,14.4f),Snow,false);cap.transform.localRotation=Quaternion.Euler(0,0,-side*12);foreach(float z in new[]{.5f,12f}){Box("RefugeRoofSupport",SettlementGround(center+new Vector3(side*6.8f,0,z),1.65f),new Vector3(.25f,3.3f,.25f),Wood,false);Strut("RefugePitchedRoofBeam",center+new Vector3(side*7,3.5f,z),center+new Vector3(0,5,z),.18f,Wood);}}
                foreach(int side in new[]{-1,1})Box("RefugeRearRoofSupport",SettlementGround(center+new Vector3(side*6,0,12),2),new Vector3(.25f,4,.25f),Wood,false);
                SettlementTrail(center+Vector3.back*8,center+Vector3.forward*6,5);
                SettlementBench(center+new Vector3(-3,0,5));Lantern(center+new Vector3(-4,0,-4),true);
                SettlementProp(dressing.Cauldron,center+new Vector3(3,0,1.6f),1.2f,0,"RefugeCookingPot");
                SettlementProp(dressing.Basket,center+new Vector3(-4,0,4),1.4f,refuge*32,"RefugeExpeditionSupplies");
                for(int i=0;i<3;i++)SettlementProp(dressing.Fence,center+new Vector3((refuge==2?1:-1)*8,0,-2+i*3),3,90,"RefugeSnowFence");
                if(refuge==3)for(int i=0;i<3;i++)Bevel("ExpeditionMemorialStone",SettlementGround(center+new Vector3(6+i*1.2f,0,8)),new Vector3(.7f,1+i*.25f,.45f),Masonry,false);
            }
        }
        void SettlementProp(GameObject prefab,Vector3 p,float width,float yaw,string label)
        {
            var root=new GameObject(label);root.transform.SetParent(transform,false);var model=Instantiate(prefab,root.transform);model.transform.localPosition=Vector3.zero;
            var renderers=model.GetComponentsInChildren<MeshRenderer>();if(renderers.Length==0){Destroy(root);return;}var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);float scale=width/Mathf.Max(.01f,Mathf.Max(bounds.size.x,bounds.size.z));model.transform.localScale*=scale;var center=root.transform.InverseTransformPoint(bounds.center);float bottom=root.transform.InverseTransformPoint(bounds.min).y;model.transform.localPosition=-new Vector3(center.x,bottom,center.z)*scale;
            var material=Resources.Load<Material>("Nivoria/Settlement/Material_0");foreach(var r in renderers){var list=r.sharedMaterials;for(int i=0;i<list.Length;i++)list[i]=material;r.sharedMaterials=list;}foreach(var collider in model.GetComponentsInChildren<Collider>())collider.enabled=false;
            root.transform.localPosition=SettlementGround(p);root.transform.localRotation=Quaternion.Euler(0,yaw,0);
        }
    }
}
