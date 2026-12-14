using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Four-metre cells, derived from the retained 1.8m x 0.8m motor, with camera clearance.
    public static class FirstLamentLayout
    {
        public const float CellSize=4;
        public static HashSet<Vector2Int> Cells()
        {
            var cells=new HashSet<Vector2Int>();
            void Rect(int x0,int x1,int z0,int z1){for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)cells.Add(new Vector2Int(x,z));}
            Rect(-2,2,-1,3); // Rootbound entry court.
            Rect(-1,1,4,4);
            Rect(-3,3,5,10); // Mural court and three individual totems.
            Rect(-1,1,11,12);
            Rect(-2,2,13,17); // Sap chamber.
            Rect(-1,1,18,20);
            Rect(-3,3,21,26); // Guardian arena.
            Rect(-5,-5,5,10); // Optional return loop, cannot bypass the mechanism gate.
            Rect(-4,-4,5,5);Rect(-4,-4,10,10);
            return cells;
        }
        public static bool Contains(Vector3 p)=>Cells().Contains(new Vector2Int(Mathf.RoundToInt(p.x/CellSize),Mathf.RoundToInt(p.z/CellSize)));
    }
}
