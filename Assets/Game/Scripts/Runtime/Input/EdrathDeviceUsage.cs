using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace Edrath.InputSystem
{
    // One last-used device authority for gameplay AND code-built menus. Connection
    // is not use; pointer position and sub-threshold drift never change the family.
    public static class EdrathDeviceUsage
    {
        static InputDevice device;static bool listening;static int mouseFrame=-1;
        public static event Action Changed;
        public static InputDevice Device=>device;
        public static bool IsGamepad=>device is Gamepad;
        public static string Layout=>device?.layout??"Keyboard";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){if(listening){UnityEngine.InputSystem.InputSystem.onActionChange-=ActionChanged;UnityEngine.InputSystem.InputSystem.onEvent-=InputEvent;}listening=false;device=null;mouseFrame=-1;Changed=null;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Start(){Listen();var host=new GameObject("EdrathDeviceUsage");UnityEngine.Object.DontDestroyOnLoad(host);host.AddComponent<EdrathDeviceUsageDriver>();host.AddComponent<Edrath.UI.EdrathNavigationFocus>();}
        static void Listen()
        {if(listening)return;listening=true;UnityEngine.InputSystem.InputSystem.onEvent+=InputEvent;UnityEngine.InputSystem.InputSystem.onActionChange+=ActionChanged;}
        static void InputEvent(InputEventPtr data,InputDevice input)
        {
            if(data.type!=StateEvent.Type&&data.type!=DeltaStateEvent.Type)return;
            if(!(input is Keyboard)&&!(input is Mouse)&&!(input is Gamepad))return;
            // onEvent runs before live state is applied: enumerate actuated event
            // controls rather than reading button.isPressed from the previous state.
            foreach(var control in data.EnumerateChangedControls(input,input is Gamepad?.25f:.5f))
                if(input is Gamepad||control is ButtonControl){Set(input);break;}
        }
        static void ActionChanged(object subject,InputActionChange change)
        {if(change==InputActionChange.ActionPerformed&&subject is InputAction action)Observe(action.activeControl);}
        public static void Observe(InputControl control)
        {
            if(control==null)return;var input=control.device;
            if(input is Keyboard){if(!(control is ButtonControl b)||!b.isPressed)return;}
            else if(input is Mouse){if(!(control is ButtonControl b)||!b.isPressed)return;}
            else if(input is Gamepad){if(control is ButtonControl b){if(!b.isPressed)return;}else if(control.EvaluateMagnitude()<.25f)return;}
            else return;
            Set(input);
        }
        static void Set(InputDevice value){if(device==value)return;device=value;Changed?.Invoke();}
        public static void Poll()
        {
            Listen();if(mouseFrame==Time.frameCount)return;mouseFrame=Time.frameCount;
            if(device!=null&&!device.added)Set(null);
            var mouse=Mouse.current;if(mouse!=null&&(mouse.leftButton.wasPressedThisFrame||mouse.rightButton.wasPressedThisFrame||mouse.middleButton.wasPressedThisFrame||mouse.scroll.ReadValue().sqrMagnitude>1||mouse.delta.ReadValue().sqrMagnitude>=36))Set(mouse);
        }
        public static bool Sony=>IsLayout("DualShockGamepad")||IsLayout("DualSenseGamepad")||Layout.IndexOf("Dual",StringComparison.OrdinalIgnoreCase)>=0||Layout.IndexOf("PlayStation",StringComparison.OrdinalIgnoreCase)>=0;
        public static bool Nintendo=>Layout.IndexOf("Switch",StringComparison.OrdinalIgnoreCase)>=0;
        static bool IsLayout(string baseLayout)=>UnityEngine.InputSystem.InputSystem.IsFirstLayoutBasedOnSecond(Layout,baseLayout);
        public static string PadButton(string path)
        {
            string name=path.Substring(path.LastIndexOf('/')+1).ToLowerInvariant();
            switch(name){case "buttonsouth":return Sony?"Equis":Nintendo?"B":"A";case "buttoneast":return Sony?"Círculo":Nintendo?"A":"B";case "buttonwest":return Sony?"Cuadrado":Nintendo?"Y":"X";case "buttonnorth":return Sony?"Triángulo":Nintendo?"X":"Y";case "leftshoulder":return Sony?"L1":"LB";case "rightshoulder":return Sony?"R1":"RB";case "lefttrigger":return Sony?"L2":"LT";case "righttrigger":return Sony?"R2":"RT";case "start":return Sony?"Options":"Start";case "select":return Sony?(Layout.IndexOf("DualSense",StringComparison.OrdinalIgnoreCase)>=0?"CREATE":"SHARE"):Nintendo?"−":"View";case "leftstick":return "Stick izquierdo";case "rightstick":return "Stick derecho";case "up":return "Cruceta arriba";case "down":return "Cruceta abajo";case "left":return "Cruceta izquierda";case "right":return "Cruceta derecha";default:return null;}
        }
    }
    public sealed class EdrathDeviceUsageDriver:MonoBehaviour
    {void Update()=>EdrathDeviceUsage.Poll();}
}
