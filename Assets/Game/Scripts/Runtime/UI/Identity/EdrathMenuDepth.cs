using UnityEngine;

namespace Edrath.UI
{
    // Three independently translated image planes. The original painting remains untouched.
    public sealed class EdrathMenuDepth : MonoBehaviour
    {
        RectTransform far, canopy, ground;
        Vector2 canopyOrigin, groundOrigin, drift;
        public RectTransform CanopyRect => canopy;
        public RectTransform GroundRect => ground;
        public void Initialize(RectTransform painting)
        {
            far=painting;
            canopy=Layer("NearCanopy","UIIdentity/VeldrathCanopy_v001",.82f);
            ground=Layer("ForegroundFerns","UIIdentity/VeldrathFerns_v001",.90f);
        }
        RectTransform Layer(string label,string resource,float opacity)
        {
            var rect=EdrathUiTheme.Fill(transform,label);
            rect.SetSiblingIndex(far.GetSiblingIndex()+(label=="NearCanopy"?1:2));
            var image=rect.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            image.texture=Resources.Load<Texture2D>(resource);image.color=new Color(1,1,1,opacity);image.raycastTarget=false;
            return rect;
        }
        public void Resize(Vector2 size)
        {
            foreach(var rect in new[]{canopy,ground})
            {
                var texture=rect.GetComponent<UnityEngine.UI.RawImage>().texture;
                float ratio=texture!=null?texture.width/(float)texture.height:16f/9f;
                rect.sizeDelta=new Vector2(size.x+96,(size.x+96)/ratio);rect.pivot=Vector2.one*.5f;
            }
            canopy.anchorMin=canopy.anchorMax=new Vector2(.5f,1);
            ground.anchorMin=ground.anchorMax=new Vector2(.5f,0);
            canopyOrigin=new Vector2(0,-canopy.sizeDelta.y*.5f+32);
            groundOrigin=new Vector2(0,ground.sizeDelta.y*.5f-32);
            Draw();
        }
        public void Step(Vector2 normalizedPointer,float delta,bool reduced)
        {
            var target=reduced?Vector2.zero:new Vector2(Mathf.Clamp(normalizedPointer.x,-.5f,.5f),Mathf.Clamp(normalizedPointer.y,-.5f,.5f));
            // Reduced motion is immediate, including when toggled while timeScale is zero.
            drift=reduced?Vector2.zero:Vector2.Lerp(drift,target,1-Mathf.Exp(-3*Mathf.Max(0,delta)));
            Draw();
        }
        void Draw()
        {
            if(far==null)return;
            far.anchoredPosition=new Vector2(-12*drift.x,-8*drift.y);
            canopy.anchoredPosition=canopyOrigin+new Vector2(-36*drift.x,-18*drift.y);
            ground.anchoredPosition=groundOrigin+new Vector2(-56*drift.x,-24*drift.y);
        }
    }
}
