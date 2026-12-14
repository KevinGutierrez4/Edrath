using Edrath.Exploration;
using UnityEngine;
using UnityEngine.UI;
namespace Edrath.Atlas
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AtlasExplorationOverlay:MaskableGraphic
    {
        public AtlasPanel Owner;[System.NonSerialized]public ExplorationSession Knowledge;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(Owner==null||Owner.Rig==null||Owner.Rig.RegionIndex<0||Knowledge==null)return;int region=Owner.Rig.RegionIndex;var r=AtlasCatalogue.Load().regions[region];var rect=rectTransform.rect;
            Vector2 P(Vector2 uv){var p=Owner.Rig.Project(region,uv);return new Vector2(rect.xMin+p.x*rect.width,rect.yMin+p.y*rect.height);}
            for(int y=0;y<8;y++)for(int x=0;x<8;x++){
                var a=new Vector2(x/8f,y/8f);var b=a+Vector2.one/8;var mid=(a+b)*.5f;if(!AtlasRelief.Inside(r,mid)||!AtlasRelief.Inside(r,a)||!AtlasRelief.Inside(r,b)||!AtlasRelief.Inside(r,new Vector2(a.x,b.y))||!AtlasRelief.Inside(r,new Vector2(b.x,a.y))||Knowledge.Explored(r.id,x,y))continue;
                var p=P(a);var q=P(new Vector2(a.x,b.y));var s=P(b);var t=P(new Vector2(b.x,a.y));int n=vh.currentVertCount;var tint=new Color(.02f,.035f,.045f,.12f);vh.AddVert(p,tint,Vector2.zero);vh.AddVert(q,tint,Vector2.zero);vh.AddVert(s,tint,Vector2.zero);vh.AddVert(t,tint,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
                // Thin inset border makes unexplored cells legible without replacing the G2 geography.
                var edge=new Color(.65f,.72f,.68f,.08f);for(int i=0;i<4;i++){Vector2 c=i==0?p:i==1?q:i==2?s:t,d=i==0?q:i==1?s:i==2?t:p;var normal=new Vector2(-(d-c).y,(d-c).x).normalized*.65f;n=vh.currentVertCount;vh.AddVert(c,edge,Vector2.zero);vh.AddVert(c+normal,edge,Vector2.zero);vh.AddVert(d+normal,edge,Vector2.zero);vh.AddVert(d,edge,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
            }
        }
    }
}
