using System;
using UnityEngine;
using UnityEngine.EventSystems;
namespace Edrath.UI
{
    // Focus changes only the inspected entry. Applying/equipping still requires confirmation.
    [DisallowMultipleComponent]
    public sealed class EdrathFocusPreview:MonoBehaviour,ISelectHandler,IPointerEnterHandler,IPointerMoveHandler
    {
        public Action Preview;bool invoking;
        public void OnSelect(BaseEventData e)=>Inspect();
        public void OnPointerEnter(PointerEventData e)=>Pointer();
        public void OnPointerMove(PointerEventData e)=>Pointer();
        void Pointer(){var mouse=UnityEngine.InputSystem.Mouse.current;if(mouse!=null&&(mouse.delta.ReadValue().sqrMagnitude>.2f||mouse.leftButton.wasPressedThisFrame))Inspect();}
        void Inspect(){var b=GetComponent<UnityEngine.UI.Selectable>();if(invoking||b==null||!b.IsInteractable()||!isActiveAndEnabled)return;try{invoking=true;Preview?.Invoke();}finally{invoking=false;}}
    }
}
