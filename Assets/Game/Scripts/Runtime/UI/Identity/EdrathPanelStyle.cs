using UnityEngine;
namespace Edrath.UI
{
    // Scoped dressing for existing inventory, service and atlas controls.
    // Reuses the established palette/frame/focus feedback; owns no input or game state.
    public static class EdrathPanelStyle
    {
        public static void Place(RectTransform r,float x,float y,float width,float height)
        {r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(width,height);}
        public static RectTransform Plate(Transform parent,string name,float x,float y,float width,float height,Color? fill=null)
        {
            var r=EdrathUiTheme.Fill(parent,name);Place(r,x,y,width,height);r.SetAsFirstSibling();
            EdrathUiTheme.Frame(r,fill??EdrathUiTheme.Hex(0x12171A,.98f),EdrathUiTheme.Hex(0x807052,.50f));return r;
        }
        public static void Text(UnityEngine.UI.Text t,int size=0,Color? color=null)
        {if(t==null)return;t.font=EdrathUiTheme.BodyFont;t.color=color??EdrathUiTheme.Ivory;t.raycastTarget=false;if(size>0)t.fontSize=size;EdrathPanelGlyphs.Attach(t);}
        public static void Button(UnityEngine.UI.Button b,bool chosen=false,Color? accent=null,bool primary=false)
        {
            if(b==null)return;var image=b.GetComponent<UnityEngine.UI.Image>();if(image!=null){image.color=Color.clear;image.raycastTarget=false;}
            var frame=b.targetGraphic as EdrathFrame;if(frame==null)return;
            frame.RuleOnly=false;frame.Fill=chosen?EdrathUiTheme.Hex(0x3B3528):primary?EdrathUiTheme.Hex(0x2B3630):EdrathUiTheme.Hex(0x1C2326);
            frame.Edge=chosen?EdrathUiTheme.Brass:accent??EdrathUiTheme.Hex(0x6F6B5A,.65f);frame.SetVerticesDirty();
            Text(b.GetComponentInChildren<UnityEngine.UI.Text>(true));
        }
        public static void Heading(Transform parent,string name,string value,float x,float y,float width,float height,int size=28)
        {var r=EdrathUiTheme.Fill(parent,name);Place(r,x,y,width,height);EdrathUiTheme.Text(r,"Title",value,size,EdrathUiTheme.Ivory,true);}
    }
}
