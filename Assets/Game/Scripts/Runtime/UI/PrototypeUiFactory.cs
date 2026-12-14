using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    // Reuses the project's uGUI/EventSystem. All interactive elements have navigation and focus.
    public static class PrototypeUiFactory
    {
        public static readonly Color Ink = new Color32(11, 20, 24, 255), Paper = new Color32(232, 224, 202, 255);
        public static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false);
            r.anchorMin = min; r.anchorMax = max; r.offsetMin = offsetMin; r.offsetMax = offsetMax; return r;
        }
        public static Canvas Overlay(string name, int order)
        {
            var r = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = r.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
            var scale = r.GetComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(900, 720); scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            r.AddComponent<EdrathCanvasPresentation>();r.AddComponent<EdrathMenuCancelRelay>(); return canvas;
        }
        public static UnityEngine.UI.Text Label(Transform parent, string name, string value, int size = 20)
        {
            var r = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var t = r.gameObject.AddComponent<UnityEngine.UI.Text>(); t.font = EdrathUiTheme.BodyFont;
            t.text = value; t.fontSize = size; t.color = Paper; t.alignment = TextAnchor.MiddleLeft; t.raycastTarget = false; return t;
        }
        public static UnityEngine.UI.Button Button(Transform parent, string name, string value, UnityEngine.Events.UnityAction click)
        {
            var r = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var image = r.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = new Color32(40, 66, 53, 255);
            var b = r.gameObject.AddComponent<UnityEngine.UI.Button>(); b.targetGraphic = image;
            var t = Label(r, "Label", value); t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.offsetMin = new Vector2(8, 2); t.rectTransform.offsetMax = new Vector2(-8, -2);
            b.onClick.AddListener(click);r.gameObject.AddComponent<EdrathMenuCancelRelay>(); EdrathUiTheme.StyleButton(b); return b;
        }
    }
}
