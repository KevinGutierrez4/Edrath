using UnityEngine;
using UnityEngine.InputSystem;
namespace Edrath.UI
{
    // Read-only UI gesture: does not change action bindings or gameplay input state.
    public static class EdrathReadingInput
    {
        public static float Axis()
        {
            float axis=0;var pad=Gamepad.current;if(pad!=null){float value=pad.rightStick.ReadValue().y;if(Mathf.Abs(value)>.2f)axis=value;}
            var keys=Keyboard.current;if(keys!=null){if(keys.pageUpKey.isPressed)axis=1;if(keys.pageDownKey.isPressed)axis=-1;}
            return axis;
        }
    }
}
