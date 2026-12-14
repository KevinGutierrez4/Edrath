using System;
namespace Edrath.Xalkora
{
    [Serializable]public sealed class XalkoraAtlasMetrics
    {
        public float referencePixels;public Cell[] cells;
        [Serializable]public sealed class Cell{public int x,y,w,h;public float foot;public int edgePixels;}
    }
}
