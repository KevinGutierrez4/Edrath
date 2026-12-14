using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Edrath.UI
{
    // The existing EventSystem remains the sole navigator. Recover focus only
    // when a screen destroyed/disabled its selected row while changing pages.
    [DefaultExecutionOrder(900)]public sealed class EdrathNavigationFocus:MonoBehaviour
    {
        void LateUpdate()
        {
            var system=EventSystem.current;if(system==null||!system.sendNavigationEvents||!EdrathMenuInputHints.UsesGamepad&&UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame!=true)return;
            var selected=system.currentSelectedGameObject;var current=selected!=null?selected.GetComponent<Selectable>():null;
            if(current!=null&&current.IsActive()&&current.IsInteractable())return;
            Selectable best=null;int order=int.MinValue;
            foreach(var selectable in Selectable.allSelectablesArray)
            {
                if(selectable==null||!selectable.IsActive()||!selectable.IsInteractable()||selectable.navigation.mode==Navigation.Mode.None)continue;
                var canvas=selectable.GetComponentInParent<Canvas>();if(canvas==null||canvas.sortingOrder<order)continue;
                if(canvas.sortingOrder>order||best==null){best=selectable;order=canvas.sortingOrder;}
            }
            if(best!=null)system.SetSelectedGameObject(best.gameObject);
        }
    }
}
