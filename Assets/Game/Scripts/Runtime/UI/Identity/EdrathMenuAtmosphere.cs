using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    // One bounded decorative mesh, one default UI material. No ParticleSystem/camera/post-process.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EdrathMenuAtmosphere : MaskableGraphic
    {
        float clock;int tick;
        protected override void Awake(){base.Awake();raycastTarget=false;}
        void Update(){if(EdrathUiTheme.ReducedMotion)return;clock+=Time.unscaledDeltaTime;if(++tick%2==0)SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            // The painting owns soft mist; only bounded motes animate here. Procedural
            // ribbons were rejected during image review because they introduced bands.
            Vector2 pointer=Vector2.positiveInfinity;
            var mouse=UnityEngine.InputSystem.Mouse.current;
            if(mouse!=null&&!EdrathUiTheme.ReducedMotion)
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,mouse.position.ReadValue(),canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out pointer);
            for(int i=0;i<34;i++)
            {
                float phase=i*2.39996f;float x=r.xMin+r.width*Mathf.Repeat(i*.61803f+Mathf.Sin(clock*.07f+phase)*.009f,1);
                float y=r.yMin+r.height*Mathf.Repeat(i*.38197f+clock*(.002f+i%3*.001f),1);float sz=1.2f+i%3;
                var delta=new Vector2(x,y)-pointer;
                float glow=Mathf.Clamp01(1-delta.magnitude/155);
                if(glow>0){var away=delta.normalized*glow*glow*36;x+=away.x;y+=away.y;sz+=glow*2;}
                var c=i%9==0?EdrathUiTheme.Curse:EdrathUiTheme.Sap;c.a=.12f+glow*.48f+.18f*Mathf.Pow(Mathf.Sin(clock*.3f+phase),2);int n=vh.currentVertCount;
                vh.AddVert(new Vector2(x-sz,y),c,Vector2.zero);vh.AddVert(new Vector2(x,y+sz),c,Vector2.zero);vh.AddVert(new Vector2(x+sz,y),c,Vector2.zero);vh.AddVert(new Vector2(x,y-sz),c,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
