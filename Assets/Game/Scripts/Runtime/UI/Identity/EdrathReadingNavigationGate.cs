using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
namespace Edrath.UI
{
    // The project's UI Navigate action also includes the right stick. While reading,
    // yield that gesture to the page without editing global action bindings.
    [DefaultExecutionOrder(-10000)]
    public sealed class EdrathReadingNavigationGate:MonoBehaviour
    {
        EventSystem held;bool previous;
        void Update()
        {
            var system=EventSystem.current;var selected=system!=null?system.currentSelectedGameObject:null;
            bool reading=Gamepad.current!=null&&Mathf.Abs(Gamepad.current.rightStick.ReadValue().y)>.2f&&(selected==null||selected.transform.IsChildOf(transform));
            if(held!=null&&(!reading||held!=system))Release();
            if(reading&&system!=null){if(held==null){held=system;previous=held.sendNavigationEvents;}held.sendNavigationEvents=false;}
        }
        void Release(){if(held!=null&&!held.sendNavigationEvents)held.sendNavigationEvents=previous;held=null;}
        void OnDisable()=>Release();
        void OnDestroy()=>Release();
    }
}
