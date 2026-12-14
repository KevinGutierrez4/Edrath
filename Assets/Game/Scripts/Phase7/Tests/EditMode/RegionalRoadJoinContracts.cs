using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalRoadJoinContracts
    {
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static bool Covered(Mesh mesh,Vector2 p)
        {
            var vertices=mesh.vertices;var indices=mesh.triangles;
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=XZ(vertices[indices[i]]);var b=XZ(vertices[indices[i+1]]);var c=XZ(vertices[indices[i+2]]);float area=Cross(b-a,c-a);if(Mathf.Abs(area)<.000001f)continue;
                float u=Cross(b-p,c-p)/area,v=Cross(c-p,a-p)/area,w=1-u-v;if(u>=-.00001f&&v>=-.00001f&&w>=-.00001f)return true;
            }
            return false;
        }
        [Test]public void OuterBendsAndEndCapsRemainCoveredBetweenIndependentRoadStrips()
        {
            var routes=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads").Routes;int checkedBends=0;
            for(int r=0;r<routes.Length;r++)
            {
                var route=routes[r];var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Data/Phase9Veldrath/ExteriorRoads_v001/Road_"+r+".asset");Assert.That(mesh,Is.Not.Null);
                for(int i=1;i<route.Points.Length-1;i++)
                {
                    var p=XZ(route.Points[i]);var before=(p-XZ(route.Points[i-1])).normalized;var after=(XZ(route.Points[i+1])-p).normalized;if(Vector2.Angle(before,after)<1)continue;
                    var a=new Vector2(before.y,-before.x)*3;var b=new Vector2(after.y,-after.x)*3;
                    foreach(int side in new[]{-1,1})Assert.That(Covered(mesh,p+side*(a+b)/3),Is.True,"Unfilled outer bend in route "+r+" point "+i);checkedBends++;
                }
                foreach(var p in new[]{XZ(route.Points[0]),XZ(route.Points.Last())})for(int n=0;n<16;n++)
                {float angle=n*Mathf.PI/8;Assert.That(Covered(mesh,p+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*2.7f),Is.True,"Unfilled end cap in route "+r);}
            }
            Assert.That(checkedBends,Is.GreaterThan(3),"Actual directional joins sampled");
        }
    }
}
