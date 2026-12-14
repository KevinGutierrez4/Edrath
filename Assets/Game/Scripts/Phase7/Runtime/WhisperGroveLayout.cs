using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Three alternating crossings; no bypass around their full-width gates.
    public static class WhisperGroveLayout
    {
        public static readonly Vector3 ThresholdRest=new Vector3(8,0,103);
        public static readonly Vector3[] Gates={new Vector3(16,0,44),new Vector3(12,0,76),new Vector3(12,0,108)};
        public static readonly float[] GateWidths={20,28,12};
        public static readonly Vector3[] Hints={new Vector3(-8,0,36),new Vector3(8,0,36),new Vector3(18,0,68),new Vector3(30,0,68),new Vector3(-8,0,100),new Vector3(8,0,100)};
        public static HashSet<Vector2Int> Cells()
        {
            var cells=new HashSet<Vector2Int>();
            void Rect(int x0,int x1,int z0,int z1){for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)cells.Add(new Vector2Int(x,z));}
            Rect(-2,2,-1,3);Rect(-1,1,4,4);Rect(-3,3,5,10);
            Rect(2,6,11,12);Rect(4,8,13,18);
            Rect(0,6,19,20);Rect(-3,3,21,26);
            Rect(2,4,27,28);Rect(1,7,29,35);
            return cells;
        }
        public static int HiddenCrossing(Vector2Int cell)=>cell.y>=11&&cell.y<=12?0:cell.y>=19&&cell.y<=20?1:cell.y>=27&&cell.y<=28?2:-1;
    }
}
