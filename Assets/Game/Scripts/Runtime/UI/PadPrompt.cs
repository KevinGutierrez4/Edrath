using UnityEngine.InputSystem;
using Edrath.InputSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    // Decorative child only. The existing Button keeps focus, layout and click ownership.
    [RequireComponent(typeof(CanvasRenderer)), DefaultExecutionOrder(400)]
    public sealed class PadPrompt : MaskableGraphic
    {
        string action, title, lastPath, layout, keyboard;
        Text label;
        TextMeshProUGUI legend;
        GameplayInputReader reader;
        float inset;
        bool marker;
        public string Path => lastPath;
        public static PadPrompt Attach(Transform target,string action,string title=null)
        {
            var r=EdrathUiTheme.Rect(target,"Pad_"+action,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,Vector2.zero);
            var p=r.gameObject.AddComponent<PadPrompt>();
            p.raycastTarget=false;p.action=action;p.title=title;p.marker=title==null;
            p.label=target.GetComponent<Text>();
            // Exploration shortcuts have their own actions. UI Submit must never
            // forward the same Cross press to a previously focused HUD shortcut.
            if(!p.marker && target.GetComponentInParent<Button>() is Button button)
            {
                var nav=button.navigation;
                nav.mode=Navigation.Mode.None;
                button.navigation=nav;
            }
            p.legend=EdrathUiTheme.Text(r,"Key","",14,Color.white);
            p.legend.alignment=TextAlignmentOptions.Center;
            p.legend.textWrappingMode=TextWrappingModes.NoWrap;
            p.legend.enableAutoSizing=true;p.legend.fontSizeMin=8;p.legend.fontSizeMax=15;
            if(p.label!=null)p.inset=p.label.rectTransform.offsetMin.x;
            return p;
        }
        void LateUpdate()
        {
            if(reader==null)reader=Object.FindAnyObjectByType<GameplayInputReader>();
            var a=reader?.RuntimeActions?.FindActionMap(GameplayInputReader.MapName)?.FindAction(action);
            bool pad=EdrathDeviceUsage.IsGamepad;
            string path="";
            if(a!=null)for(int i=0;i<a.bindings.Count;i++)
            {
                var b=a.bindings[i];
                if(!EdrathControlPreferences.IsDevice(b,pad)||string.IsNullOrEmpty(b.effectivePath))continue;
                path=b.effectivePath;
                if(!pad&&path!=lastPath)keyboard=a.GetBindingDisplayString(i);
                break;
            }
            if(path!=lastPath||layout!=EdrathDeviceUsage.Layout)
            {
                lastPath=path;layout=EdrathDeviceUsage.Layout;
                Configure(pad&&path.Length>0);
            }
            if(label==null)return;
            var events=UnityEngine.EventSystems.EventSystem.current;
            if(pad && events!=null && events.currentSelectedGameObject==label.transform.parent.gameObject)
                events.SetSelectedGameObject(null);
            if(action=="Interact")
            {
                int sep=label.text.IndexOf(" · ",System.StringComparison.Ordinal);
                if(enabledIcon&&sep>=0)label.text=label.text.Substring(sep+3);
            }
            else if(enabledIcon||path.Length==0)label.text=title;
            else if(label.text!=keyboardLabel)label.text=keyboardLabel;
        }
        bool enabledIcon;
        string symbol,keyboardLabel;
        void Configure(bool show)
        {
            enabledIcon=show;
            keyboardLabel=keyboard+" · "+title;
            symbol=show?lastPath.Substring(lastPath.LastIndexOf('/')+1).ToLowerInvariant():"";
            bool shape=EdrathDeviceUsage.Sony&&symbol.StartsWith("button")||lastPath.ToLowerInvariant().Contains("/dpad/");
            string text=!show||shape?"":EdrathDeviceUsage.PadButton(lastPath)??symbol;
            legend.text=text;
            float width=text.Length>2?Mathf.Clamp(18+8*text.Length,44,72):26;
            float height=marker?26:Mathf.Clamp(((RectTransform)transform.parent).rect.height-3,20,26);
            if(marker)width=Mathf.Max(width,height);
            rectTransform.sizeDelta=new Vector2(width,height);
            if(label!=null)
            {
                var r=label.rectTransform;
                r.offsetMin=new Vector2(inset+(show?width+6:0),r.offsetMin.y);
                rectTransform.anchorMin=rectTransform.anchorMax=new Vector2(0,.5f);
                rectTransform.anchoredPosition=new Vector2(-width*.5f-2,0);
            }
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!enabledIcon)return;
            float s=rectTransform.rect.height/26f;
            Color32 edge=new Color32(236,230,209,255),ink=new Color32(12,19,26,255);
            void Line(Vector2 a,Vector2 b,float w,Color32 c)
            {
                Vector2 n=Vector2.Perpendicular(b-a).normalized*w*.5f;
                int i=vh.currentVertCount;
                vh.AddVert(a-n,c,Vector2.zero);vh.AddVert(a+n,c,Vector2.zero);
                vh.AddVert(b+n,c,Vector2.zero);vh.AddVert(b-n,c,Vector2.zero);
                vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
            }
            void Disc(float radius,Color32 c)
            {
                float dx=Mathf.Max(0,(rectTransform.rect.width-rectTransform.rect.height)*.5f);
                int index=vh.currentVertCount;vh.AddVert(Vector3.zero,c,Vector2.zero);
                for(int j=0;j<=32;j++){
                    float a=j*Mathf.PI/16;
                    vh.AddVert(new Vector2(Mathf.Cos(a)*radius*s+(j>8&&j<=24?-dx:dx),Mathf.Sin(a)*radius*s),c,Vector2.zero);
                    if(j>0)vh.AddTriangle(index,index+j+1,index+j);
                }
            }
            Disc(13,edge);Disc(11.5f,ink);
            if(legend.text.Length>0)return;
            if(symbol=="buttoneast"){Disc(7,new Color32(255,122,112,255));Disc(4.8f,ink);return;}
            if(symbol=="buttonsouth"){
                Color32 blue=new Color32(135,202,255,255);
                Line(new Vector2(-6,-6)*s,new Vector2(6,6)*s,2.6f*s,blue);
                Line(new Vector2(-6,6)*s,new Vector2(6,-6)*s,2.6f*s,blue);return;}
            if(symbol=="buttonwest"||symbol=="buttonnorth"){
                int count=symbol=="buttonwest"?4:3;
                Vector2 Corner(int i){float a=(i*2f/count+(count==4?.25f:0))*Mathf.PI;return new Vector2(Mathf.Sin(a),Mathf.Cos(a))*8*s;}
                for(int i=0;i<count;i++)Line(Corner(i),Corner(i+1),2*s,count==4?new Color32(255,161,211,255):new Color32(136,255,205,255));
                return;
            }
            Vector2 dir=symbol=="left"?Vector2.left:symbol=="right"?Vector2.right:symbol=="down"?Vector2.down:Vector2.up;
            Vector2 side=Vector2.Perpendicular(dir);
            Color32 dim=new Color32(116,129,141,255);
            Line(-side*9*s,side*9*s,5*s,dim);Line(-dir*9*s,dir*s,5*s,dim);
            Line(dir*s,dir*7*s,4*s,edge);
            for(int k=-1;k<=1;k+=2)Line(dir*9*s,(dir*4+side*5*k)*s,2*s,edge);
        }
    }
}
