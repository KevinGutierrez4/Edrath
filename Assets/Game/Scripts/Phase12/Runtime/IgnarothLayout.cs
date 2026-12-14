using UnityEngine;
using Edrath.Exploration;
namespace Edrath.Ignaroth
{
    public static class IgnarothLayout
    {
        public static readonly Vector3 Origin=new Vector3(10000,0,0);
        public const float Width=400,Depth=480;
        public static Vector3 FromUV(Vector2 p)=>new Vector3((p.x-.5f)*Width,0,(p.y-.08f)*Depth);
        public static Vector2 ToUV(Vector3 p)=>new Vector2(p.x/Width+.5f,p.z/Depth+.08f);
        public static Vector3 Entry=>Ground(FromUV(new Vector2(.48f,.12f)));
        public static Vector3 Refuge=>Ground(FromUV(new Vector2(.47f,.35f)));
        public static Vector3 Mouth(int id)=>Ground(FromUV(AtlasCatalogue.Load().Region("ignaroth").sites[id].uv));
        public static Vector3 Ground(Vector3 p){p.y=Height(p.x,p.z)+.06f;return p;}
        public static readonly Vector2[][] Routes={
            new[]{new Vector2(.48f,.12f),new Vector2(.48f,.23f),new Vector2(.47f,.35f)},
            new[]{new Vector2(.47f,.35f),new Vector2(.36f,.36f),new Vector2(.29f,.29f),new Vector2(.20f,.30f),new Vector2(.13f,.23f)},
            new[]{new Vector2(.47f,.35f),new Vector2(.59f,.33f),new Vector2(.70f,.40f),new Vector2(.79f,.39f),new Vector2(.85f,.46f)},
            new[]{new Vector2(.47f,.35f),new Vector2(.40f,.52f),new Vector2(.28f,.54f),new Vector2(.23f,.63f),new Vector2(.19f,.72f)},
            new[]{new Vector2(.40f,.52f),new Vector2(.52f,.63f),new Vector2(.60f,.72f),new Vector2(.70f,.72f),new Vector2(.74f,.80f),new Vector2(.79f,.83f)},
            new[]{new Vector2(.19f,.72f),new Vector2(.40f,.72f),new Vector2(.52f,.63f)},
            new[]{new Vector2(.85f,.46f),new Vector2(.85f,.65f),new Vector2(.79f,.83f)}};
        public static float RoadDistance(Vector3 p){float best=float.MaxValue;foreach(var path in Routes)for(int i=1;i<path.Length;i++){var a=FromUV(path[i-1]);var b=FromUV(path[i]);var d=b-a;var q=a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude);best=Mathf.Min(best,Vector2.Distance(new Vector2(p.x,p.z),new Vector2(q.x,q.z)));}return best;}
        // A hanging channel on the eastern flank drains towards the lower southern basin.
        public static float ChannelDistance(float x, float z)
        {
            float along = Mathf.Clamp01((z-212f)/148f);
            float axis = 157f + 6f*Mathf.Sin(along*9f) - 24f*along*along*along;
            return new Vector2(x-axis,z-Mathf.Clamp(z,212f,360f)).magnitude;
        }
        static float ForgeRunoff(float x,float z)
        {
            float t=Mathf.Clamp01((z-248)/61f);
            float axis=Mathf.Lerp(-65,-118,t)+8*Mathf.Sin(t*Mathf.PI*2);
            return new Vector2(x-axis,z-Mathf.Clamp(z,248,309)).magnitude;
        }

        public static float MoltenGround(Vector3 point,float roadDistance)
        {
            float runoff=ForgeRunoff(point.x,point.z);
            float river=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,4,
                Mathf.Min(runoff,ChannelDistance(point.x,point.z))));
            float bowl=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(8,16,
                Vector2.Distance(new Vector2(point.x,point.z),new Vector2(132,390))));
            return Mathf.Max(river,bowl)*Mathf.InverseLerp(10,18,roadDistance);
        }
        public static float Height(float x,float z)
        {
            var p=new Vector3(x,0,z);
            // Keep the seven atlas routes gently graded; the stronger landforms rise outside
            // their walking corridors instead of turning the approaches into accidental walls.
            float shoulder=Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,40,RoadDistance(p)));
            float ridgeAxis=18f+34f*Mathf.Sin((z+28f)*.009f)+17f*Mathf.Sin(z*.021f);
            float centralSpine=15f*Mathf.Exp(-Mathf.Pow((x-ridgeAxis)/29f,2))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(86,150,z))*(1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(335,405,z)));
            float westernWall=17f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(20,115,-x))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(28,74,z))*(1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(360,425,z)));
            float mineBasin=-5.5f*Mathf.Exp(-(((x+145f)*(x+145f))/1700f+((z-72f)*(z-72f))/3000f));
            float bastionShelf=10f*Mathf.Exp(-(((x-142f)*(x-142f))/2100f+((z-191f)*(z-191f))/3600f));
            float forgeTerraces=7f*Mathf.Exp(-(((x+121f)*(x+121f))/2600f+((z-307f)*(z-307f))/2800f))*(.72f+.28f*Mathf.Sin((x+z)*.055f));

            // The primary crater sits behind the north-east atlas entrance, with a broken rim
            // and a lower, visible bowl rather than a smooth cone centred away from the site.
            const float craterX=132f, craterZ=390f;
            float craterRadius=Mathf.Sqrt((x-craterX)*(x-craterX)+(z-craterZ)*(z-craterZ));
            float calderaRim=30f*Mathf.Exp(-Mathf.Pow((craterRadius-34f)/10f,2));
            float calderaBowl=-11f*Mathf.Exp(-Mathf.Pow(craterRadius/20f,2));
            float brokenRim=calderaRim*(.86f+.14f*Mathf.Sin(Mathf.Atan2(z-craterZ,x-craterX)*7f+Mathf.PerlinNoise(x*.018f,z*.018f)*2f));
            float relief=centralSpine+westernWall+mineBasin+bastionShelf+forgeTerraces+brokenRim+calderaBowl;
            float roughness=Mathf.PerlinNoise(x*.010f+17,z*.012f+9)*8f+Mathf.PerlinNoise(x*.037f+32,z*.033f)*2.5f;
            float original=1f+z*.012f+shoulder*(relief+roughness);

            // Reuse the existing south-east lava channel as a real depression in the height
            // field. Its mesh and the animated crust use the same ChannelDistance function.
            float distance=ChannelDistance(x,z);
            float blend=shoulder*(1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,13,distance)));
            float bed=3f+Mathf.Clamp01((z-212f)/148f)*17f+Mathf.Min(distance,9f)*.42f;
            float height = Mathf.Lerp(original,bed,blend);
            float runoff=ForgeRunoff(x,z);
            float incision=shoulder*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,12,runoff)));
            height=Mathf.Lerp(height,4+Mathf.Clamp01((z-248)/61)*5f+Mathf.Min(runoff,8)*.29f,incision);
            var axis = BastionBridgeAxis;
            var offset = p - BastionBridgeCentre;
            float crossing = Mathf.Abs(Vector3.Dot(offset, axis));
            float alongRift = Mathf.Abs(Vector3.Dot(offset, Vector3.Cross(Vector3.up, axis)));
            float cut = (1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,11,crossing))) *
                (1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(15,30,alongRift)));
            return height - 5f*cut;
        }
        public static readonly Vector3 BastionBridgeCentre = FromUV(new Vector2(.82f,.425f));
        public static readonly Vector3 BastionBridgeAxis =
            (FromUV(new Vector2(.85f,.46f))-FromUV(new Vector2(.79f,.39f))).normalized;
        public static readonly Vector2[] VentUV={new Vector2(.61f,.28f),new Vector2(.31f,.61f),new Vector2(.71f,.62f)};
        public static Vector3 Vent(int i)=>Ground(FromUV(VentUV[i]));
        public static float Exposure(Vector3 world){var p=world-Origin;float rate=0;for(int i=0;i<VentUV.Length;i++){var v=Vent(i);float d=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(v.x,v.z));if(d<7&&Mathf.Abs(p.y-v.y)<3)rate=Mathf.Max(rate,12*(1-d/9));}return rate;}
    }
}
