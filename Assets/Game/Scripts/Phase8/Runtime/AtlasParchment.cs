using UnityEngine;
using UnityEngine.UI;
namespace Edrath.Atlas
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AtlasParchment:Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;const int columns=36,rows=5;
            for(int y=0;y<rows;y++)for(int x=0;x<columns;x++){
                int n=vh.currentVertCount;void Add(float u,float v){float edge=Mathf.Min(Mathf.Min(u,1-u)*15,Mathf.Min(v,1-v)*5);float noise=Mathf.PerlinNoise(u*50,v*12);var c=Color.Lerp(new Color32(128,104,68,255),new Color32(213,195,153,255),Mathf.Clamp01(edge*.7f+.25f+noise*.12f));float xx=r.xMin+r.width*u,yy=r.yMin+r.height*v;if(v==0||v==1)yy+=(noise-.5f)*3;vh.AddVert(new Vector2(xx,yy),c,Vector2.zero);}
                Add(x/(float)columns,y/(float)rows);Add(x/(float)columns,(y+1f)/rows);Add((x+1f)/columns,(y+1f)/rows);Add((x+1f)/columns,y/(float)rows);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
