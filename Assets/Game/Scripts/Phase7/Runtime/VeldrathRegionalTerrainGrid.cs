using System;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Authored physical height samples; the player motor remains the only owner of movement.
    public sealed class VeldrathRegionalTerrainGrid:ScriptableObject
    {
        public Vector2 Origin=new Vector2(-232,-360);
        public float Step=4;
        public int CellsX=242,CellsZ=280;
        public float[] Heights;
        public bool[] Land;
        // Optional authored one-metre cells around the river. The original grid asset
        // remains available; this reference belongs only to the new surface version.
        public VeldrathRiverNetwork RiverTerrain;
        // A local dense ring joins the preserved terrain; the continent stays coarse.
        public Vector2 SeamOrigin=new Vector2(-56,-20);
        public float SeamStep=.5f;
        public int SeamCellsX=224,SeamCellsZ=256;
        public float[] SeamHeights;
        public void Validate()
        {
            if(!float.IsFinite(Step)||Step<=0||CellsX<1||CellsZ<1||Heights==null||Heights.Length!=(CellsX+1)*(CellsZ+1)||Land==null||Land.Length!=CellsX*CellsZ)
                throw new ArgumentException("Incomplete regional physical grid.");
            foreach(float h in Heights)if(!float.IsFinite(h)||Mathf.Abs(h)>1000)throw new ArgumentException("Invalid physical height.");
            if(SeamHeights!=null&&SeamHeights.Length>0)
            {
                if(SeamStep<=0||SeamCellsX<1||SeamCellsZ<1||SeamHeights.Length!=(SeamCellsX+1)*(SeamCellsZ+1))throw new ArgumentException("Invalid local terrain seam.");
                foreach(float h in SeamHeights)if(!float.IsFinite(h))throw new ArgumentException("Non-finite seam height.");
            }
        }
        public Vector2 VertexXZ(int x,int z)=>Origin+new Vector2(x,z)*Step;
        public float Height(int x,int z)=>Heights[z*(CellsX+1)+x];
        public bool IsLand(int x,int z)=>x>=0&&z>=0&&x<CellsX&&z<CellsZ&&Land[z*CellsX+x];
        public static bool InLegacy(Vector2 p)=>p.x>=-48&&p.x<=48&&p.y>=-12&&p.y<=100;
        public bool LegacyCell(int x,int z)=>InLegacy(VertexXZ(x,z)+Vector2.one*(Step*.5f));
        public Vector2 SeamVertexXZ(int x,int z)=>SeamOrigin+new Vector2(x,z)*SeamStep;
        public bool InSeam(Vector2 p)=>p.x>=SeamOrigin.x&&p.y>=SeamOrigin.y&&p.x<SeamOrigin.x+SeamCellsX*SeamStep&&p.y<SeamOrigin.y+SeamCellsZ*SeamStep;
        public bool SeamCell(int x,int z)=>InSeam(VertexXZ(x,z)+Vector2.one*(Step*.5f));
        static float Interpolate(float[] values,int stride,int x,int z,float u,float v)
        {
            float a=values[z*stride+x],b=values[(z+1)*stride+x],c=values[(z+1)*stride+x+1],d=values[z*stride+x+1];
            return v>=u?(1-v)*a+(v-u)*b+u*c:(1-u)*a+v*c+(u-v)*d;
        }
        public bool TrySample(Vector2 p,out float height)
        {
            height=0;if(!float.IsFinite(p.x)||!float.IsFinite(p.y))return false;
            var g=(p-Origin)/Step;int x=Mathf.FloorToInt(g.x),z=Mathf.FloorToInt(g.y);if(!IsLand(x,z))return false;
            if(RiverTerrain!=null&&RiverTerrain.TryTerrain(p,out height))return true;
            // Same diagonal and barycentric planes as the actual mesh collider, not bilinear interpolation.
            if(SeamHeights!=null&&SeamHeights.Length>0&&InSeam(p))
            {
                var fine=(p-SeamOrigin)/SeamStep;int sx=Mathf.FloorToInt(fine.x),sz=Mathf.FloorToInt(fine.y);
                height=Interpolate(SeamHeights,SeamCellsX+1,sx,sz,fine.x-sx,fine.y-sz);
            }
            else height=Interpolate(Heights,CellsX+1,x,z,g.x-x,g.y-z);
            return true;
        }
    }
}
