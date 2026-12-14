using System;
using UnityEngine;
namespace Edrath.Exploration
{
    // The approved atlas is the placement authority. Dimensions are local game metres,
    // not a claim about the size of the continent in kilometres.
    public static class NivoriaAtlasLayout
    {
        public const int Width=320,Depth=400,HalfWidth=160,MinZ=-16,MaxZ=384;
        static AtlasRegion Region=>AtlasCatalogue.Load().Region("nivoria");
        public static Vector3 FromUV(Vector2 uv,float lift=0)=>new Vector3((uv.x-.5f)*Width,lift,MinZ+uv.y*Depth);
        public static Vector2 ToUV(Vector3 p)=>new Vector2(p.x/Width+.5f,(p.z-MinZ)/Depth);
        public static Vector3 Dungeon(int id){if(id<0||id>3)throw new ArgumentOutOfRangeException(nameof(id));return FromUV(Region.sites[id].uv,.05f);}
        public static Vector3 Town=>FromUV(Region.sites[4].uv);
        public static Vector3 Outpost=>FromUV(Region.sites[5].uv);
        public static Vector3 Arrival=>FromUV(new Vector2(.5f,.12f),.05f);
        public static Vector3 NorthernRest=>FromUV(new Vector2(.60f,.68f),.05f);
        public static Vector3 LegacyTown=>new Vector3(0,0,32);
        public static Vector3 TownDelta=>Town-LegacyTown;
        public static Vector3 Hearth(int checkpoint)=>checkpoint==2?Outpost+Vector3.up*.05f:NorthernRest;
        public static Vector3 Entrance(int id)=>Dungeon(id)+new[]{Vector3.left*6,Vector3.forward*10,Vector3.right*2,Vector3.forward*4}[id]-Vector3.up*.05f;
        public static float EntranceYaw(int id)=>id==0?-90:id==2?90:0;
        static Vector2[][] routes;
        public static Vector2[][] RoutesUV=>routes??(routes=BuildRoutes());
        static Vector2[][] BuildRoutes()
        {
            var town=Region.sites[4].uv;var fort=Region.sites[5].uv;
            return new[]{
                new[]{new Vector2(.5f,.12f),new Vector2(.48f,.22f),town},
                new[]{town,new Vector2(.51f,.26f),new Vector2(.36f,.25f),new Vector2(.24f,.24f),Region.sites[0].uv},
                new[]{town,new Vector2(.51f,.45f),new Vector2(.42f,.49f),new Vector2(.31f,.49f),fort},
                new[]{fort,new Vector2(.31f,.595f),new Vector2(.28f,.66f),Region.sites[1].uv},
                new[]{town,new Vector2(.51f,.45f),new Vector2(.65f,.45f),new Vector2(.75f,.47f),new Vector2(.795f,.52f),Region.sites[2].uv},
                new[]{fort,new Vector2(.31f,.595f),new Vector2(.45f,.62f),new Vector2(.60f,.635f),new Vector2(.60f,.68f),new Vector2(.60f,.725f),new Vector2(.70f,.75f),Region.sites[3].uv},
                new[]{Region.sites[2].uv,new Vector2(.85f,.65f),new Vector2(.81f,.74f),Region.sites[3].uv},
                // Keep the already-connected F11 travel threshold reachable at its original anchor.
                new[]{new Vector2(.60f,.68f),new Vector2(.60f,.635f),new Vector2(.54f,.635f),ToUV(new Vector3(0,0,250))}
            };
        }
        public static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b){var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude)));}
        public static float RoadDistance(Vector3 p)
        {
            float distance=float.MaxValue;var q=new Vector2(p.x,p.z);
            foreach(var route in RoutesUV)for(int i=1;i<route.Length;i++){var a=FromUV(route[i-1]);var b=FromUV(route[i]);distance=Mathf.Min(distance,SegmentDistance(q,new Vector2(a.x,a.z),new Vector2(b.x,b.z)));}return distance;
        }
        public static bool Inside(Vector2 uv)
        {
            bool inside=false;var coast=Region.coast;
            for(int i=0,j=coast.Length-1;i<coast.Length;j=i++)if((coast[i].y>uv.y)!=(coast[j].y>uv.y)&&uv.x<(coast[j].x-coast[i].x)*(uv.y-coast[i].y)/(coast[j].y-coast[i].y)+coast[i].x)inside=!inside;
            return inside;
        }
        public static float Height(Vector3 p)
        {
            float clear=RoadDistance(p)-7;
            clear=Mathf.Min(clear,Vector2.Distance(new Vector2(p.x,p.z),new Vector2(Town.x,Town.z))-58);
            clear=Mathf.Min(clear,Vector2.Distance(new Vector2(p.x,p.z),new Vector2(Outpost.x,Outpost.z))-29);
            clear=Mathf.Min(clear,Vector3.ProjectOnPlane(p-NorthernRest,Vector3.up).magnitude-18);
            clear=Mathf.Min(clear,Vector3.ProjectOnPlane(p-new Vector3(0,0,250),Vector3.up).magnitude-12);
            for(int i=0;i<4;i++)clear=Mathf.Min(clear,Vector3.ProjectOnPlane(p-Dungeon(i),Vector3.up).magnitude-(i==1?34:30));
            float rise=Mathf.SmoothStep(0,1,Mathf.Clamp01(clear/18));
            return rise*(.6f+Mathf.PerlinNoise((p.x+400)*.022f,p.z*.018f)*3.5f);
        }
        static readonly Vector3[] roadsideWarmth={FromUV(new Vector2(.36f,.235f)),FromUV(new Vector2(.65f,.465f)),FromUV(new Vector2(.295f,.70f)),FromUV(new Vector2(.835f,.70f))};
        public static Vector3[] RoadsideWarmth=>roadsideWarmth;
        public static string Zone(Vector3 p){var uv=ToUV(p);return uv.x>.72f?"MONTAÑAS DEL PERMAFROST":uv.y>.72f?"SIERRAS DEL CIELO QUIETO":uv.y<.30f?"COSTA DE NIVORIA":"VALLES DE NIVORIA";}
    }
}
