using UnityEngine;
using UnityEngine.UI;
namespace Edrath.Atlas
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AtlasOrnament:Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;var gold=new Color32(185,157,103,255);
            void Triangle(Vector2 a,Vector2 b,Vector2 c){int n=vh.currentVertCount;vh.AddVert(a,gold,Vector2.zero);vh.AddVert(b,gold,Vector2.zero);vh.AddVert(c,gold,Vector2.zero);vh.AddTriangle(n,n+1,n+2);}
            foreach(float sx in new[]{-1f,1f})foreach(float sy in new[]{-1f,1f}){var p=new Vector2(sx<0?r.xMin:r.xMax,sy<0?r.yMin:r.yMax);Vector2 P(float x,float y)=>p-new Vector2(x*sx,y*sy);Triangle(P(0,0),P(35,0),P(0,35));Triangle(P(7,8),P(50,7),P(7,11));Triangle(P(8,7),P(7,50),P(11,7));}
        }
    }
}
