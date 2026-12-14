using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    // Presentation only: callers supply the same selected interaction/quest target
    // their existing systems use. This view never queries or activates objects.
    public sealed class WorldMarkerView : MonoBehaviour
    {
        RectTransform canvasRect,holder,iconRect;CanvasGroup group;
        TextMeshProUGUI glyph,caption;WorldMarkerGraphic icon;bool objective,compact;
        UnityEngine.UI.Button interaction;
        public bool Visible=>group!=null&&group.alpha>.5f;
        public string Caption=>caption!=null?caption.text:"";
        public Vector2 MarkerPosition=>holder.anchoredPosition;
        public static WorldMarkerView Create(Canvas canvas,string name,bool quest,bool compact=false)
        {
            var r=EdrathUiTheme.Rect(canvas.transform,name,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,Vector2.zero);
            var view=r.gameObject.AddComponent<WorldMarkerView>();view.objective=quest;view.compact=compact;view.canvasRect=(RectTransform)canvas.transform;view.holder=r;
            view.group=r.gameObject.AddComponent<CanvasGroup>();view.group.alpha=0;view.group.blocksRaycasts=false;view.group.interactable=false;
            view.iconRect=EdrathUiTheme.Rect(r,"Pointer",Vector2.one*.5f,Vector2.one*.5f,new Vector2(-24,-24),new Vector2(24,24));
            view.icon=view.iconRect.gameObject.AddComponent<WorldMarkerGraphic>();view.icon.Quest=quest;view.icon.color=quest?EdrathUiTheme.Brass:EdrathUiTheme.Ivory;view.icon.raycastTarget=false;
            view.glyph=EdrathUiTheme.Text(view.iconRect,"Binding","",22,EdrathUiTheme.Ink);view.glyph.alignment=TextAlignmentOptions.Center;
            var text=EdrathUiTheme.Rect(r,"Caption",Vector2.one*.5f,Vector2.one*.5f,quest?new Vector2(-150,-83):new Vector2(-120,31),quest?new Vector2(150,-34):new Vector2(120,67));
            EdrathUiTheme.Frame(text,EdrathUiTheme.Hex(0x0C1314,.9f),EdrathUiTheme.Hex(0xB8A071,.35f));
            view.caption=EdrathUiTheme.Text(text,"Text","",18,EdrathUiTheme.Ivory);view.caption.alignment=TextAlignmentOptions.Center;view.caption.margin=new Vector4(10,2,10,2);
            if(compact)
            {
                float radius=quest?14:17;view.iconRect.offsetMin=Vector2.one*-radius;view.iconRect.offsetMax=Vector2.one*radius;view.glyph.fontSize=16;
                text.offsetMin=quest?new Vector2(-40,-48):new Vector2(-105,24);text.offsetMax=quest?new Vector2(40,-23):new Vector2(105,54);
                view.caption.fontSize=14;view.caption.margin=new Vector4(6,1,6,1);view.caption.enableWordWrapping=false;view.caption.overflowMode=TextOverflowModes.Ellipsis;
            }
            if(!quest){
                text.offsetMin=new Vector2(-137,-25);text.offsetMax=new Vector2(137,25);
                view.iconRect.SetAsLastSibling();view.iconRect.sizeDelta=Vector2.one*44;
                view.iconRect.anchoredPosition=new Vector2(-109,0);
                view.caption.margin=new Vector4(52,1,6,1);view.caption.fontSize=17;
                view.caption.enableWordWrapping=true;view.caption.enableAutoSizing=true;
                view.caption.fontSizeMin=13;view.caption.fontSizeMax=17;
                view.icon.enabled=false;
                var key=EdrathUiTheme.Fill(view.iconRect,"Tecla").gameObject.AddComponent<Image>();key.transform.SetAsFirstSibling();key.color=new Color32(235,229,213,248);
                view.glyph.fontSize=22;view.glyph.enableAutoSizing=true;view.glyph.fontSizeMin=10;view.glyph.fontSizeMax=22;
                PadPrompt.Attach(view.iconRect,"Interact");
            }
            return view;
        }
        public void Hide(){if(group!=null){group.alpha=0;group.blocksRaycasts=false;group.interactable=false;}}
        public void BindInteraction(UnityEngine.Events.UnityAction action)
        {
            var button=iconRect.gameObject.AddComponent<UnityEngine.UI.Button>();interaction=button;button.targetGraphic=iconRect.GetComponentInChildren<Image>();button.onClick.AddListener(action);icon.raycastTarget=true;
            var navigation=button.navigation;navigation.mode=UnityEngine.UI.Navigation.Mode.None;button.navigation=navigation;
            group.interactable=true;group.blocksRaycasts=true;
        }
        public void Present(Camera camera,Vector3 target,Transform actor,string label,string control,bool available)
        {
            if(!available||camera==null||actor==null||string.IsNullOrEmpty(label)||Time.timeScale<=0){Hide();return;}
            var viewport=camera.WorldToViewportPoint(target);var direction=new Vector2(viewport.x-.5f,viewport.y-.5f);bool behind=viewport.z<=0;
            if(behind)direction=-direction;
            bool outside=behind||viewport.x<.12f||viewport.x>.88f||viewport.y<.18f||viewport.y>.84f;
            
            float halfW=canvasRect.rect.width*.5f,halfH=canvasRect.rect.height*.5f;
            Vector2 point;
            if(outside)
            {
                if(direction.sqrMagnitude<.0001f)direction=Vector2.down;
                var scaled=new Vector2(direction.x*halfW,direction.y*halfH);
                float factor=Mathf.Max(Mathf.Abs(scaled.x)/Mathf.Max(1,halfW-205),Mathf.Abs(scaled.y)/Mathf.Max(1,halfH-145));point=scaled/Mathf.Max(.001f,factor);
            }
            else point=new Vector2((viewport.x-.5f)*canvasRect.rect.width,(viewport.y-.5f)*canvasRect.rect.height);
            if(!objective){
                if(outside)point=new Vector2(0,-halfH*.44f);
                point.x=Mathf.Clamp(point.x,-halfW+145,halfW-145);
                point.y=Mathf.Clamp(point.y+38,-halfH+78,halfH-68);
            }
            holder.anchoredPosition=new Vector2(Mathf.Round(point.x),Mathf.Round(point.y));
            iconRect.localRotation=Quaternion.Euler(0,0,objective&&outside?Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg+90:0);
            glyph.text=objective||Edrath.InputSystem.EdrathDeviceUsage.IsGamepad?"":control;string distance=Mathf.CeilToInt(Vector3.ProjectOnPlane(target-actor.position,Vector3.up).magnitude)+" m";caption.text=objective?(compact?distance:label+"\n"+distance):"Interactuar\n"+label;
            group.alpha=1;group.blocksRaycasts=interaction!=null;group.interactable=interaction!=null;
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WorldMarkerGraphic : MaskableGraphic
    {
        public bool Quest;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=GetPixelAdjustedRect();float radius=Mathf.Min(r.width,r.height)*.38f;var center=r.center;
            if(!Quest)
            {
                int start=vh.currentVertCount;vh.AddVert(center,color,Vector2.zero);
                for(int i=0;i<=40;i++){float a=i*Mathf.PI/20;vh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,color,Vector2.zero);if(i>0)vh.AddTriangle(start,start+i,start+i+1);}
            }
            else for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f,b=a+Mathf.PI*.5f;EdrathFrame.Line(vh,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,2,color);}
            EdrathFrame.Line(vh,center+new Vector2(-7,-radius-5),center+new Vector2(0,-radius-13),2,color);
            EdrathFrame.Line(vh,center+new Vector2(0,-radius-13),center+new Vector2(7,-radius-5),2,color);
        }
    }
}
