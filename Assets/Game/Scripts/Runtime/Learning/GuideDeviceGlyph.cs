using UnityEngine;

namespace Edrath.Learning
{
    // Small vector glyphs: no downloaded fonts, console logos or missing Unicode symbols.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GuideDeviceGlyph:UnityEngine.UI.MaskableGraphic
    {
        bool pad;
        public bool Gamepad{get=>pad;set{if(pad==value)return;pad=value;SetVerticesDirty();}}
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper helper)
        {
            helper.Clear();var r=GetPixelAdjustedRect();
            void Box(float x,float y,float w,float h,Color tint)
            {
                int at=helper.currentVertCount;helper.AddVert(new Vector3(r.x+x*r.width,r.y+y*r.height),tint,Vector2.zero);helper.AddVert(new Vector3(r.x+x*r.width,r.y+(y+h)*r.height),tint,Vector2.zero);helper.AddVert(new Vector3(r.x+(x+w)*r.width,r.y+(y+h)*r.height),tint,Vector2.zero);helper.AddVert(new Vector3(r.x+(x+w)*r.width,r.y+y*r.height),tint,Vector2.zero);helper.AddTriangle(at,at+1,at+2);helper.AddTriangle(at,at+2,at+3);
            }
            Color ink=new Color32(18,25,26,255),brass=new Color32(188,169,112,255);
            if(pad){Box(.02f,.18f,.96f,.6f,brass);Box(.14f,.29f,.72f,.38f,ink);Box(.21f,.37f,.26f,.07f,brass);Box(.30f,.28f,.08f,.26f,brass);Box(.69f,.45f,.1f,.12f,brass);Box(.79f,.32f,.1f,.12f,brass);}
            else{Box(.03f,.15f,.94f,.68f,brass);Box(.08f,.22f,.84f,.54f,ink);for(int y=0;y<2;y++)for(int x=0;x<5;x++)Box(.13f+x*.15f,.48f-y*.17f,.1f,.1f,brass);Box(.28f,.27f,.4f,.07f,brass);}
        }
    }
}
