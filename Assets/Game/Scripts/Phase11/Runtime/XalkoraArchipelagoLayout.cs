using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Xalkora
{
    public static class XalkoraArchipelagoLayout
    {
        public static bool Enabled=>Environment.GetEnvironmentVariable("EDRATH_F11_ARCHIPELAGO")!="0";
        public static readonly Vector3[] Centers={new Vector3(0,0,0),new Vector3(-302,0,370),new Vector3(341,0,566),new Vector3(361,0,88),new Vector3(-29,0,848)};
        public static readonly Vector2[] Radii={new Vector2(112,107),new Vector2(156,173),new Vector2(153,160),new Vector2(163,145),new Vector2(173,162)};
        static readonly Vector3[][] trails=new Vector3[5][];
        static readonly Vector3[][][] loops=new Vector3[5][][];
        public static Vector3 Dock(int id){float a=-Mathf.PI*.5f,rim=1+Mathf.Sin(a*3+id)*.10f+Mathf.Sin(a*7+id*.7f)*.045f;return Centers[id]+new Vector3(0,2,-Radii[id].y*rim-2);}
        public static Vector3 Landing(int id)=>Dock(id)+Vector3.forward*12;
        public static Vector3 Launch(int id)=>Dock(id)+new Vector3(0,-1.1f,-16);
        public static Vector3 Mouth(int dungeon){int id=dungeon+1;var p=Centers[id]+Vector3.forward*(Radii[id].y*.38f);p.y=TrailHeight(id,p);return p;}
        public static float Coast(int id,Vector3 p)
        {
            var d=p-Centers[id];float angle=Mathf.Atan2(d.z/Radii[id].y,d.x/Radii[id].x);float rim=1+Mathf.Sin(angle*3+id)*.10f+Mathf.Sin(angle*7+id*.7f)*.045f;return Mathf.Sqrt(d.x*d.x/(Radii[id].x*Radii[id].x)+d.z*d.z/(Radii[id].y*Radii[id].y))/rim;
        }
        static float Segment(Vector3 p,Vector3 a,Vector3 b){p.y=a.y=b.y=0;var d=b-a;return Vector3.Distance(p,a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.01f,d.sqrMagnitude)));}
        public static float PathDistance(int id,Vector3 p)
        {
            var points=Trail(id);float distance=999;for(int i=1;i<points.Length;i++)distance=Mathf.Min(distance,Segment(p,points[i-1],points[i]));foreach(var branch in ExplorationLoops(id))for(int i=1;i<branch.Length;i++)distance=Mathf.Min(distance,Segment(p,branch[i-1],branch[i]));foreach(var branch in ExplorationLoops(id)){distance=Mathf.Min(distance,Segment(p,branch[2],branch[4]));int side=branch==ExplorationLoops(id)[0]?0:1;distance=Mathf.Min(distance,Segment(p,branch[4],SpurEnd(id,side)));}return distance;
        }
        public static Vector3[] Trail(int id)
        {
            if(trails[id]!=null)return trails[id];var c=Centers[id];var points=new[]{Dock(id),Landing(id),c+new Vector3(-12,0,-55),c+new Vector3(-12,0,-20),c+new Vector3(8,0,2),id==0?c+new Vector3(-6,2,12):Mouth(id-1)};for(int i=0;i<points.Length;i++)points[i].y=TrailHeight(id,points[i]);return trails[id]=points;
        }
        // Two returning side circuits per island; each joins the protected main trail at both ends.
        public static Vector3[][] ExplorationLoops(int id)
        {
            if(loops[id]!=null)return loops[id];var c=Centers[id];var r=Radii[id];var result=new Vector3[2][];for(int side=0;side<2;side++){float sign=side==0?-1:1;result[side]=new[]{c+new Vector3(-12,0,-55),c+new Vector3(sign*r.x*.36f,0,-r.y*.37f),c+new Vector3(sign*r.x*.63f,0,-r.y*.12f),c+new Vector3(sign*r.x*.58f,0,r.y*.26f),c+new Vector3(sign*r.x*.3f,0,r.y*.36f),c+new Vector3(8,0,2)};for(int j=0;j<result[side].Length;j++)result[side][j].y=TrailHeight(id,result[side][j]);}return loops[id]=result;
        }
        public static Vector3 SpurEnd(int id,int side){var p=ExplorationLoops(id)[side][4]+new Vector3((side==0?-1:1)*(16+id*2),0,8-id);p.y=TrailHeight(id,p);return p;}
        public static float TrailHeight(int id,Vector3 p)=>id==0?2:2+Mathf.SmoothStep(0,1,Mathf.InverseLerp(Centers[id].z-45,Centers[id].z+Radii[id].y*.38f,p.z))*(id==4?14:9);
        public static float Height(int id,Vector3 p)
        {
            float coast=Coast(id,p);if(coast>1.12f)return -5;
            float shore=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.08f,.78f,coast));var d=p-Centers[id];
            float hill=(Mathf.PerlinNoise(d.x*.018f+id*9+31,d.z*.019f+17)*(id==0?8:32)+Mathf.PerlinNoise(d.x*.045f+11,d.z*.045f+id*7)*(id==0?3:9))*shore;
            float distance=PathDistance(id,p);float preserve=Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,28,distance));
            if(id==0&&new Vector2(d.x,d.z).magnitude<36)preserve*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(24,36,new Vector2(d.x,d.z).magnitude));
            float mouth=Radii[id].y*.38f;if(id==4&&Mathf.Abs(d.x)<52&&d.z>=mouth-32&&d.z<mouth+80)preserve=0;float ground=Mathf.Lerp(-3,TrailHeight(id,p),shore)+hill*preserve;if(distance<5&&coast<1.04f)ground=TrailHeight(id,p);
            // Eroded shoulders and broad shallow depressions; protected trails/temple stay exact.
            float detailMask=Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,22,distance))*shore;
            if(id==0)detailMask=0;if(id==4&&Mathf.Abs(d.x)<58&&d.z>=mouth-65&&d.z<mouth+100)detailMask=0;
            float erosion=Mathf.PerlinNoise(d.x*.12f+14,d.z*.11f+id*13)-.5f;
            float hummock=Mathf.PerlinNoise(d.x*.055f+41,d.z*.067f+id*9)-.38f;
            ground+=(erosion*2.2f+hummock*3.4f)*detailMask;return ground;
        }
        public static bool Navigable(Vector3 p,float clearance=0)
        {
            // The outer 1.08–1.10 ring is seabed at -3 m, not dry shore. Keep that
            // distinction as islands grow so a harbour is not enclosed by a false land mask.
            for(int i=0;i<5;i++)if(Coast(i,p)<1.075f+clearance/Mathf.Min(Radii[i].x,Radii[i].y))return false;return p.x> -600&&p.x<690&&p.z> -240&&p.z<1120;
        }
        // Sea-only A*: no invisible bridge and no line cutting across an island.
        public static Vector3[] SeaRoute(int from,int to)
        {
            if(from<0||from>4||to<0||to>4||from==to)throw new ArgumentException("Two distinct docks required");
            const float cell=6;const int width=216,height=228;Vector3 basePoint=new Vector3(-600,.9f,-240);
            int Index(Vector3 p){int x=Mathf.Clamp(Mathf.RoundToInt((p.x-basePoint.x)/cell),0,width-1),z=Mathf.Clamp(Mathf.RoundToInt((p.z-basePoint.z)/cell),0,height-1);return z*width+x;}
            Vector3 Point(int n)=>basePoint+new Vector3(n%width*cell,0,n/width*cell);
            int start=Index(Launch(from)),goal=Index(Launch(to));var cost=new Dictionary<int,float>{{start,0}};var came=new Dictionary<int,int>();var open=new List<int>{start};var closed=new HashSet<int>();
            int tries=0;while(open.Count>0&&tries++<width*height){int best=0;for(int k=1;k<open.Count;k++)if(cost[open[k]]+Vector3.Distance(Point(open[k]),Point(goal))<cost[open[best]]+Vector3.Distance(Point(open[best]),Point(goal)))best=k;int n=open[best];open.RemoveAt(best);if(n==goal){var points=new List<Vector3>{Launch(to)};for(int current=goal;current!=start;current=came[current])points.Add(Point(current));points.Add(Launch(from));points.Reverse();return points.ToArray();}if(!closed.Add(n))continue;int x=n%width,z=n/width;foreach(var step in new[]{new Vector2Int(1,0),new Vector2Int(-1,0),new Vector2Int(0,1),new Vector2Int(0,-1)}){int nx=x+step.x,nz=z+step.y;if(nx<0||nx>=width||nz<0||nz>=height)continue;int next=nz*width+nx;if(closed.Contains(next)||next!=goal&&!Navigable(Point(next),2))continue;float value=cost[n]+cell;if(!cost.ContainsKey(next)||value<cost[next]){cost[next]=value;came[next]=n;if(!open.Contains(next))open.Add(next);}}}
            throw new InvalidOperationException("No safe boat route between docks "+from+"/"+to);
        }
    }
}
