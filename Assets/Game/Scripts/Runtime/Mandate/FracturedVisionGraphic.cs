using UnityEngine;
using UnityEngine.UI;
namespace Edrath.Mandate
{
    // A bounded violet fractured veil, not a second camera or a mutation of URP settings.
    public sealed class FracturedVisionGraphic : UnityEngine.UI.Graphic
    {
        public float Intensity, Clock;
        float renderedIntensity=-1, renderedClock=-1;
        void Update()
        {
            if(Intensity==renderedIntensity&&(Intensity<=0||Clock==renderedClock))return;
            renderedIntensity=Intensity;renderedClock=Clock;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (Intensity <= 0) return; var r = rectTransform.rect;
            var tint = new Color(.33f,.03f,.48f,Mathf.Clamp(Intensity,0,.3f));
            Quad(vh,new Rect(r.xMin,r.yMin,r.width*.16f,r.height),tint);
            Quad(vh,new Rect(r.xMax-r.width*.16f,r.yMin,r.width*.16f,r.height),tint);
            tint.a *= .7f;
            for (int i=0;i<10;i++)
            {
                float y=r.yMin+r.height*(i+.5f)/10;
                float sway=Mathf.Round(Mathf.Sin(Clock*1.5f+i)*5);
                Quad(vh,new Rect(r.xMin,y,r.width*(.12f+(i%3)*.025f)+sway,2),tint);
                Quad(vh,new Rect(r.xMax-r.width*.19f-sway,y+18,r.width*.19f+sway,2),tint);
            }
        }
        static void Quad(VertexHelper vh, Rect r, Color color)
        {
            int start=vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin,r.yMin,0),color,Vector2.zero); vh.AddVert(new Vector3(r.xMin,r.yMax,0),color,Vector2.up);
            vh.AddVert(new Vector3(r.xMax,r.yMax,0),color,Vector2.one); vh.AddVert(new Vector3(r.xMax,r.yMin,0),color,Vector2.right);
            vh.AddTriangle(start,start+1,start+2); vh.AddTriangle(start,start+2,start+3);
        }
    }
}
