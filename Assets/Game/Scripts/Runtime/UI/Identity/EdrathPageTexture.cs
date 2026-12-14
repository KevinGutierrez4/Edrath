using UnityEngine;
using UnityEngine.UI;
namespace Edrath.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EdrathPageTexture:MaskableGraphic
    {
        public bool Spine;public static EdrathPageTexture Attach(RectTransform parent,bool spine=false)
        {var r=EdrathUiTheme.Fill(parent,"PressedPaperGrain");r.SetAsFirstSibling();var g=r.gameObject.AddComponent<EdrathPageTexture>();g.Spine=spine;g.raycastTarget=false;return g;}
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();var r=GetPixelAdjustedRect();uint seed=112126;for(int i=0;i<270;i++){seed=seed*1664525+1013904223;float x=r.xMin+(seed&65535)/65535f*r.width;seed=seed*1664525+1013904223;float y=r.yMin+(seed&65535)/65535f*r.height;float width=2+(seed%13);EdrathFrame.Line(v,new Vector2(x,y),new Vector2(Mathf.Min(r.xMax,x+width),y+.35f),.45f,new Color(.75f,.69f,.48f,.048f));}
            if(!Spine)return;
            for(int i=0;i<20;i++){float x=r.xMin+24+i*.6f;EdrathFrame.Line(v,new Vector2(x,r.yMin+14),new Vector2(x,r.yMax-14),1,new Color(.57f,.43f,.22f,i<10?.08f:.025f));}
            for(int y=0;y<5;y++){float at=Mathf.Lerp(r.yMin+35,r.yMax-35,y/4f);EdrathFrame.Line(v,new Vector2(r.xMin+18,at-4),new Vector2(r.xMin+38,at+4),1,new Color(.70f,.55f,.33f,.5f));}
        }
    }
}
