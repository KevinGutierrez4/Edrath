using System;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Edrath.UI
{
    public static class EdrathMenuInputHints
    {
        public static bool UsesGamepad{get{Edrath.InputSystem.EdrathDeviceUsage.Poll();return Edrath.InputSystem.EdrathDeviceUsage.IsGamepad;}}
        public static string Current { get { Edrath.InputSystem.EdrathDeviceUsage.Poll();return UsesGamepad?ForGamepadLayout(Edrath.InputSystem.EdrathDeviceUsage.Layout):Edrath.InputSystem.EdrathDeviceUsage.Device is Mouse?MouseHint:KeyboardHint; } }
        public const string KeyboardHint="↑ ↓  ELEGIR     ·     INTRO  CONFIRMAR";
        public const string MouseHint="MOUSE  ELEGIR     ·     CLIC IZQUIERDO  CONFIRMAR";
        public static string ForGamepadLayout(string layout)
        {
            bool sony=layout!=null&&(layout.IndexOf("Dual",StringComparison.OrdinalIgnoreCase)>=0||layout.IndexOf("PlayStation",StringComparison.OrdinalIgnoreCase)>=0);
            // Written button names remain readable when the font has no console glyphs.
            if(layout!=null&&layout.IndexOf("Switch",StringComparison.OrdinalIgnoreCase)>=0)return "CRUCETA  ELEGIR   ·   B  ACEPTAR   ·   A  VOLVER";
            return sony?"CRUCETA  ELEGIR   ·   EQUIS  ACEPTAR   ·   CÍRCULO  VOLVER":"CRUCETA  ELEGIR   ·   A  ACEPTAR   ·   B  VOLVER";
        }
        public static bool GamepadUsedThisFrame(Gamepad pad)=>pad!=null&&(pad.dpad.ReadValue().sqrMagnitude>.1f||pad.leftStick.ReadValue().sqrMagnitude>.16f||pad.rightStick.ReadValue().sqrMagnitude>.16f||pad.leftTrigger.wasPressedThisFrame||pad.rightTrigger.wasPressedThisFrame||pad.buttonSouth.wasPressedThisFrame||pad.buttonEast.wasPressedThisFrame||pad.buttonWest.wasPressedThisFrame||pad.buttonNorth.wasPressedThisFrame||pad.startButton.wasPressedThisFrame||pad.selectButton.wasPressedThisFrame||pad.leftShoulder.wasPressedThisFrame||pad.rightShoulder.wasPressedThisFrame);
        public static bool KeyboardMouseUsedThisFrame()=>Keyboard.current?.anyKey.wasPressedThisFrame==true||Mouse.current?.leftButton.wasPressedThisFrame==true||(Mouse.current?.delta.ReadValue().sqrMagnitude??0)>=36;
        static bool MouseUsedThisFrame()=>Mouse.current?.leftButton.wasPressedThisFrame==true||Mouse.current?.rightButton.wasPressedThisFrame==true||(Mouse.current?.delta.ReadValue().sqrMagnitude??0)>.2f;
    }
    // Visual arrival only: input is available immediately, even while it fades in.
    public sealed class MenuScreenReveal : MonoBehaviour
    {
        CanvasGroup group;float elapsed;
        public bool Complete=>elapsed>=.36f||EdrathUiTheme.ReducedMotion;
        void Awake(){group=GetComponent<CanvasGroup>();if(group==null)group=gameObject.AddComponent<CanvasGroup>();group.alpha=EdrathUiTheme.ReducedMotion?1:.12f;}
        void Update(){elapsed+=Time.unscaledDeltaTime;group.alpha=EdrathUiTheme.ReducedMotion?1:Mathf.SmoothStep(.12f,1,elapsed/.36f);}
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CreatorAttentionGraphic : UnityEngine.UI.MaskableGraphic
    {
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear();var r=GetPixelAdjustedRect();Glow(vh,r.center+Vector2.up*r.height*.09f,new Vector2(r.width*.47f,r.height*.58f),EdrathUiTheme.Hex(0xB8A071,.11f));
            Glow(vh,new Vector2(r.center.x,r.yMin+r.height*.11f),new Vector2(r.width*.39f,r.height*.07f),EdrathUiTheme.Hex(0xB8A071,.20f));
        }
        static void Glow(UnityEngine.UI.VertexHelper vh,Vector2 center,Vector2 radius,Color c)
        {
            int n=vh.currentVertCount;vh.AddVert(center,c,Vector2.zero);var edge=c;edge.a=0;
            for(int i=0;i<=64;i++){float a=i*Mathf.PI/32;vh.AddVert(center+new Vector2(Mathf.Cos(a)*radius.x,Mathf.Sin(a)*radius.y),edge,Vector2.zero);if(i>0)vh.AddTriangle(n,n+i,n+i+1);}
        }
    }
}
