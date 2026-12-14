using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Edrath.UI
{
    public sealed class EdrathButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
    {
        Button button; EdrathFrame frame; bool selected, pressed;
        TMPro.TextMeshProUGUI identityLabel;
        public void Initialize(Button owner,EdrathFrame graphic){if(button!=null)button.onClick.RemoveListener(Confirm);button=owner;frame=graphic;button.onClick.AddListener(Confirm);}
        public void OnPointerEnter(PointerEventData e)
        {
            if(button==null||!button.IsActive()||!button.IsInteractable())return;
            // Layout/arrival motion may move a button under a stationary cursor.
            // Only a real pointer gesture may take focus away from keyboard/gamepad.
            var mouse=UnityEngine.InputSystem.Mouse.current;
            if(mouse!=null&&mouse.delta.ReadValue().sqrMagnitude<1f&&!mouse.leftButton.wasPressedThisFrame)return;
            // Pointer and navigation share one focus. Entering another option must
            // deselect the old one, including when it was chosen with the keyboard.
            if(EventSystem.current!=null)
            {
                if(EventSystem.current.currentSelectedGameObject!=button.gameObject)
                    EventSystem.current.SetSelectedGameObject(button.gameObject,e);
            }
            else CinematicMenuAudio.PlayFeedback(false);
        }
        public void OnPointerExit(PointerEventData e){pressed=false;}
        public void OnPointerMove(PointerEventData e)=>OnPointerEnter(e);
        public void OnSelect(BaseEventData e){selected=true;if(button!=null&&button.IsInteractable())CinematicMenuAudio.PlayFeedback(false);}
        public void OnDeselect(BaseEventData e){selected=false;pressed=false;}
        public void OnPointerDown(PointerEventData e)=>pressed=true;
        public void OnPointerUp(PointerEventData e)=>pressed=false;
        void Confirm(){CinematicMenuAudio.PlayFeedback(true);}
        void OnDestroy(){if(button!=null)button.onClick.RemoveListener(Confirm);}
        void OnDisable(){selected=false;pressed=false;}
        public bool HasFocus=>button!=null&&EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject==button.gameObject;
        void LateUpdate()
        {
            if(button==null||frame==null)return;
            // EventSystem owns focus; cached callbacks may be missed while disabled
            // or after another screen restores selection.
            selected=HasFocus;
            if(!selected)pressed=false;
            bool available=button.IsInteractable();float target=available?(pressed?.3f:selected?1:0):0;
            frame.Emphasis=EdrathUiTheme.ReducedMotion?target:Mathf.MoveTowards(frame.Emphasis,target,Time.unscaledDeltaTime*7);
            frame.color=available?Color.white:new Color(.65f,.68f,.66f,.65f);
            if(frame.OrnateNavigation)
            {
                if(identityLabel==null)identityLabel=button.transform.Find("IdentityLabel")?.GetComponent<TMPro.TextMeshProUGUI>();
                if(identityLabel!=null)identityLabel.color=!available?EdrathUiTheme.Hex(0x858189):selected?EdrathUiTheme.Hex(0xFFE0A2):EdrathUiTheme.Ivory;
            }
        }
    }
}
