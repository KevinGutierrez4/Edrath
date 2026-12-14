using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Veldrath
{
    public static class BlackPollenLayout
    {
        public static readonly Vector3[] Valves={new Vector3(-16,0,32),new Vector3(16,0,60),new Vector3(-16,0,88)};
        public static readonly Vector3 ThresholdRest=new Vector3(0,0,101);
        public static readonly Bounds[] Rooms={new Bounds(new Vector3(0,1.5f,31),new Vector3(18,4,18)),new Bounds(new Vector3(0,1.5f,60),new Vector3(18,4,22)),new Bounds(new Vector3(0,1.5f,88),new Vector3(18,4,18))};
        public static readonly Vector3 ArenaCenter=new Vector3(0,0,124);
        public static HashSet<Vector2Int> Cells()
        {
            var cells=new HashSet<Vector2Int>();
            void Rect(int x0,int x1,int z0,int z1){for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)cells.Add(new Vector2Int(x,z));}
            Rect(-2,2,-1,3);Rect(-1,1,4,4);Rect(-2,2,5,10);Rect(-4,-3,7,9);
            Rect(-1,1,11,11);Rect(-2,2,12,18);Rect(3,4,14,16);
            Rect(-1,1,19,19);Rect(-2,2,20,25);Rect(-4,-3,21,23);
            Rect(-1,1,26,27);Rect(-3,3,28,34);return cells;
        }
    }
}
