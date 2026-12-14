using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Authored river geometry and collision samples, shared by rendering, ground and tests.
    // No player movement, damage or persistence is owned here.
    public sealed class VeldrathRiverNetwork : ScriptableObject
    {
        [Serializable] public sealed class Arm { public string Id; public Vector3[] Points; }
        [Serializable] public sealed class TerrainCell { public int X,Z; public float[] Heights; }
        [Serializable] public sealed class Bridge
        {
            public string Id,RoadId;
            public Vector3[] Left,Right;
            public Vector2 CentreXZ;
            public float Width=6,Length;
            public bool TryHeight(Vector2 p,out float y)
            {
                y=0;if(Left==null||Right==null||Left.Length!=Right.Length)return false;
                for(int i=1;i<Left.Length;i++)
                    if(Triangle(p,Left[i-1],Left[i],Right[i],out y)||Triangle(p,Left[i-1],Right[i],Right[i-1],out y))return true;
                return false;
            }
        }
        public Arm[] Arms=Array.Empty<Arm>();
        public TerrainCell[] TerrainCells=Array.Empty<TerrainCell>();
        public Bridge[] Bridges=Array.Empty<Bridge>();
        public VeldrathRegionalTerrainGrid OriginalGrid;
        public float WaterHalfWidth=4,MinimumCover=.35f,BedDepth=.45f,BankSlope=25;
        Dictionary<int,TerrainCell> cells;
        Dictionary<Vector2Int,List<(Vector3 a,Vector3 b)>> segments;
        public static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        public static bool Triangle(Vector2 p,Vector3 a,Vector3 b,Vector3 c,out float y)
        {
            var u=XZ(b-a);var v=XZ(c-a);var q=p-XZ(a);float d=u.x*v.y-u.y*v.x;y=0;
            if(Mathf.Abs(d)<.0000001f)return false;
            float s=(q.x*v.y-q.y*v.x)/d,t=(u.x*q.y-u.y*q.x)/d;
            if(s<-.0001f||t<-.0001f||s+t>1.0001f)return false;
            y=a.y+s*(b.y-a.y)+t*(c.y-a.y);return true;
        }
        void OnEnable(){cells=null;segments=null;}
        public void Invalidate(){cells=null;segments=null;}
        void Index()
        {
            if(cells!=null)return;cells=new Dictionary<int,TerrainCell>();segments=new Dictionary<Vector2Int,List<(Vector3,Vector3)>>();
            if(OriginalGrid==null)return;
            foreach(var cell in TerrainCells)cells.Add(cell.Z*OriginalGrid.CellsX+cell.X,cell);
            foreach(var arm in Arms)for(int i=1;i<arm.Points.Length;i++)
            {
                var a=arm.Points[i-1];var b=arm.Points[i];
                int x0=Mathf.FloorToInt((Mathf.Min(a.x,b.x)-40)/16),x1=Mathf.FloorToInt((Mathf.Max(a.x,b.x)+40)/16);
                int z0=Mathf.FloorToInt((Mathf.Min(a.z,b.z)-40)/16),z1=Mathf.FloorToInt((Mathf.Max(a.z,b.z)+40)/16);
                for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)
                {var key=new Vector2Int(x,z);if(!segments.TryGetValue(key,out var list))segments[key]=list=new List<(Vector3,Vector3)>();list.Add((a,b));}
            }
        }
        public bool Nearest(Vector2 p,out Vector3 water,out float distance)
        {
            Index();water=default;distance=float.PositiveInfinity;
            if(!segments.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x/16),Mathf.FloorToInt(p.y/16)),out var list))return false;
            foreach(var s in list)
            {var d=XZ(s.b-s.a);float t=Mathf.Clamp01(Vector2.Dot(p-XZ(s.a),d)/Mathf.Max(.000001f,d.sqrMagnitude));var q=Vector3.Lerp(s.a,s.b,t);float gap=(p-XZ(q)).sqrMagnitude;if(gap<distance){distance=gap;water=q;}}
            distance=Mathf.Sqrt(distance);return true;
        }
        public float CarvedHeight(Vector2 p,float original)
        {
            if(VeldrathRegionalTerrainGrid.InLegacy(p)||!Nearest(p,out var water,out float gap))return original;
            float bank=water.y-BedDepth+Mathf.Max(0,gap-WaterHalfWidth)*Mathf.Tan(BankSlope*Mathf.Deg2Rad);
            return Mathf.Min(original,bank);
        }
        public bool TryTerrain(Vector2 p,out float height)
        {
            height=0;if(OriginalGrid==null)return false;Index();var g=(p-OriginalGrid.Origin)/OriginalGrid.Step;int x=Mathf.FloorToInt(g.x),z=Mathf.FloorToInt(g.y);
            if(!cells.TryGetValue(z*OriginalGrid.CellsX+x,out var cell))return false;
            int divisions=4;float u=(g.x-x)*divisions,v=(g.y-z)*divisions;int ix=Mathf.Clamp(Mathf.FloorToInt(u),0,3),iz=Mathf.Clamp(Mathf.FloorToInt(v),0,3);u-=ix;v-=iz;
            var h=cell.Heights;float a=h[iz*5+ix],b=h[(iz+1)*5+ix],c=h[(iz+1)*5+ix+1],d=h[iz*5+ix+1];
            height=v>=u?(1-v)*a+(v-u)*b+u*c:(1-u)*a+v*c+(u-v)*d;return true;
        }
        public bool TrySupport(Vector2 p,out float height)
        {
            foreach(var bridge in Bridges)if((p-bridge.CentreXZ).sqrMagnitude<Mathf.Pow(bridge.Length+bridge.Width,2)&&bridge.TryHeight(p,out height))return true;
            return TryTerrain(p,out height);
        }
        public void Validate()
        {
            if(OriginalGrid==null||Arms==null||Arms.Length!=4||Bridges==null||Bridges.Length!=6||TerrainCells==null||TerrainCells.Length==0||WaterHalfWidth<=0||BedDepth<=0)throw new ArgumentException("Incomplete regional river network.");
            foreach(var arm in Arms)
            {if(arm.Points==null||arm.Points.Length<2)throw new ArgumentException("River arm requires a profile.");for(int i=0;i<arm.Points.Length;i++)if(!float.IsFinite(arm.Points[i].y)||i>0&&arm.Points[i].y>arm.Points[i-1].y+.001f)throw new ArgumentException("Water must descend from the shared source.");}
            foreach(var bridge in Bridges)if(bridge.Width<4||bridge.Left==null||bridge.Right==null||bridge.Left.Length<2||bridge.Left.Length!=bridge.Right.Length)throw new ArgumentException("Incomplete physical bridge.");
            foreach(var cell in TerrainCells)if(cell.Heights==null||cell.Heights.Length!=25)throw new ArgumentException("Terrain patch requires its collision-aligned samples.");
        }
    }
}
