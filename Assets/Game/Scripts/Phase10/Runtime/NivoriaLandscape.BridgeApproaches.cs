using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        void BridgeFlare(string name,Vector3 from,Vector3 to,float fromWidth,float toWidth,Material material)
        {
            var side=Vector3.Cross(Vector3.up,(to-from).normalized);var v=new[]{from-side*fromWidth*.5f,from+side*fromWidth*.5f,to-side*toWidth*.5f,to+side*toWidth*.5f,from-side*fromWidth*.5f-Vector3.up*.3f,from+side*fromWidth*.5f-Vector3.up*.3f,to-side*toWidth*.5f-Vector3.up*.3f,to+side*toWidth*.5f-Vector3.up*.3f};
            Geometry(name,Vector3.zero,v,new[]{0,2,1,1,2,3,4,5,6,5,7,6,0,4,2,2,4,6,1,3,5,3,7,5,0,1,4,1,5,4,2,6,3,3,6,7},material,true);
        }
        void PermafrostExteriorBridge(Vector3 gate)
        {
            BridgeFlare("PermafrostWesternBridgeApron",gate+new Vector3(-24,.025f,0),gate+new Vector3(-15,.13f,0),10,6,Masonry);
            EWalkSurface("PermafrostExteriorContinuousDeck",gate+new Vector3(-16,.13f,0),gate+new Vector3(-2,.13f,0),6,Wood);
            BridgeFlare("PermafrostGatewayLanding",gate+new Vector3(-3,.13f,0),gate+new Vector3(1,.035f,0),6,8,Masonry);
            for(int i=0;i<20;i++)Box("PermafrostCoastalBridgePlank",gate+new Vector3(-15.7f+i*.7f,.14f,0),new Vector3(.68f,.04f,6),Wood,false);
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<6;i++){var p=gate+new Vector3(-16+i*2.8f,0,s*3.15f);Box("ExteriorBridgeRopePost",p+Vector3.up*.7f,new Vector3(.22f,1.4f,.22f),Wood,false);if(i<5)Strut("PermafrostCoastalBridgeRope",p+Vector3.up*1.2f,p+new Vector3(2.8f,1.2f,0),.075f,Wood);}
                Bevel("PermafrostBridgeSnowAbutment",gate+new Vector3(-16,-1,s*4.5f),new Vector3(4,1,2.2f),Masonry,false);
                ELamp(gate+new Vector3(-20,0,s*5.7f));
            }
        }
        void PermafrostAscentBridgeApproach(Vector3 offset)
        {
            // A flared supported apron meets the verified 6 m bridge without a square lip.
            BridgeFlare("AscentBridgeEntryApron",offset+new Vector3(0,.025f,-6),offset+new Vector3(0,.045f,2.4f),10,6,Masonry);
            foreach(int s in new[]{-1,1})
            {
                Bevel("AscentEntryStoneAbutment",offset+new Vector3(s*5,-1,-3.5f),new Vector3(2,1,5),Rock,false);
                ELamp(offset+new Vector3(s*5.5f,0,-4));
                Strut("AscentEntryFlaredGuideRope",offset+new Vector3(s*4.8f,1,-5.5f),offset+new Vector3(s*3.2f,1,1),.075f,Wood);
            }
        }
    }
}
