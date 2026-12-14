using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Edrath.UI
{
    // Use each screen's real Back/Close button, retaining its own cleanup and
    // modal lease. Never routes Cancel to Exit or confirms a destructive action.
    public sealed class EdrathMenuCancelRelay:MonoBehaviour,ICancelHandler
    {
        static readonly string[] Priority={"CancelDiscard","CancelName","Cancel","BackEntry","CloseQuestContext","CloseStation","CloseInventory","CloseAtlas","CloseArsenal","CloseGuide","CloseOptions","WorldRestClose","CloseRest","Back","Close"};
        public void OnCancel(BaseEventData data)
        {
            if(GetComponent<Edrath.Learning.GuideCancelRelay>()!=null)return;
            var canvas=GetComponentInParent<Canvas>();if(canvas==null)return;
            // Options already owns cancellation and interactive rebinding. A cancel
            // button may itself be the new binding being captured in that screen.
            if(canvas.GetComponent<EdrathOptionsView>()!=null)return;
            foreach(string id in Priority)foreach(var button in canvas.GetComponentsInChildren<Button>())
                if(button.name==id&&button.IsActive()&&button.IsInteractable()){button.onClick.Invoke();data.Use();return;}
        }
    }
}
