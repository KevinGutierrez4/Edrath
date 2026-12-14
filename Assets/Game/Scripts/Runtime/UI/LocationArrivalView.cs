using UnityEngine;

namespace Edrath.UI
{
    // Presentation clock only. Objectives and combat state never restart the location title.
    [DisallowMultipleComponent,RequireComponent(typeof(CanvasGroup))]
    public sealed class LocationArrivalView:MonoBehaviour
    {
        public const float Duration=4f;
        CanvasGroup group;UnityEngine.UI.Text label;RectTransform panel;string place;float elapsed;
        public bool Visible=>group!=null&&group.alpha>.01f;
        public string Place=>place;
        public static LocationArrivalView Attach(UnityEngine.UI.Text text)
        {
            var view=text.transform.parent.GetComponent<LocationArrivalView>();if(view==null)view=text.transform.parent.gameObject.AddComponent<LocationArrivalView>();view.label=text;view.panel=(RectTransform)text.transform.parent;
            view.group=view.gameObject.GetComponent<CanvasGroup>();if(view.group==null)view.group=view.gameObject.AddComponent<CanvasGroup>();view.group.alpha=0;view.group.interactable=false;view.group.blocksRaycasts=false;
            text.fontSize=19;text.raycastTarget=false;return view;
        }
        public void Present(string location,bool unobstructed)
        {
            if(place!=location){place=location;elapsed=0;}
            label.text=location??"";panel.offsetMin=new Vector2(-210,-74);panel.offsetMax=new Vector2(210,-22);
            if(!unobstructed||string.IsNullOrEmpty(place)){group.alpha=0;return;}
            elapsed=Mathf.Min(Duration,elapsed+Time.unscaledDeltaTime);
            group.alpha=Mathf.Clamp01(elapsed/.3f)*Mathf.Clamp01((Duration-elapsed)/.7f);
        }
    }
}
