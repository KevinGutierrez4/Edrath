using UnityEngine;

namespace Edrath.Veldrath
{
    // Reversible reference-map metrics, not canonical dimensions of the region.
    public static class VeldrathLayout
    {
        public const string ScenePath=Edrath.Core.PhaseSevenScenes.Reference;
        public static readonly Vector3 Origin=new Vector3(-48,0,-12);
        public static readonly Vector3 Size=new Vector3(96,12,112);
        public static readonly Vector2[] Main={new Vector2(0,-8),new Vector2(-3,8),new Vector2(8,24),new Vector2(-5,43),new Vector2(5,62),new Vector2(0,80),new Vector2(8,91)};
        public static readonly Vector2[] West={new Vector2(-3,8),new Vector2(-20,16),new Vector2(-28,34),new Vector2(-5,43)};
        public static readonly Vector2[] East={new Vector2(8,24),new Vector2(27,30),new Vector2(29,50),new Vector2(18,66),new Vector2(5,62)};
        public static Vector2[][] Routes=>new[]{Main,West,East};
        public static float RouteDistance(Vector2 p,Vector2[] route)
        {
            float distance=float.PositiveInfinity;
            for(int i=1;i<route.Length;i++)
            {var a=route[i-1];var v=route[i]-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude);distance=Mathf.Min(distance,Vector2.Distance(p,a+v*t));}
            return distance;
        }
        public static float NearestRoute(Vector2 p)=>Mathf.Min(RouteDistance(p,Main),Mathf.Min(RouteDistance(p,West),RouteDistance(p,East)));
        public static float Height(float x,float z)
        {
            float distance=NearestRoute(new Vector2(x,z));
            float path=1.6f+.032f*(z+8)+.12f*Mathf.Sin(z*.11f);
            float natural=2.7f+.025f*(z+8)+.85f*Mathf.Sin(x*.12f+z*.037f)+.6f*Mathf.Cos(z*.16f-x*.055f);
            natural+=2.5f*Mathf.Exp(-((x+27)*(x+27)/110+(z-74)*(z-74)/160));
            natural-=1.65f*Mathf.Exp(-((x-17)*(x-17)/100+(z-45)*(z-45)/140));
            float edge=Mathf.Max(Mathf.Abs(x)/48,Mathf.Abs(z-44)/56);
            natural+=3*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.79f,1,edge));
            return Mathf.Clamp(Mathf.Lerp(path,natural,Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.4f,10.5f,distance))),.45f,10.8f);
        }
        public static Vector3 Point(Vector2 p)=>new Vector3(p.x,Height(p.x,p.y),p.y);
        public static Vector3 Entry=>Point(Main[0])+Vector3.up*.035f;
    }
}
