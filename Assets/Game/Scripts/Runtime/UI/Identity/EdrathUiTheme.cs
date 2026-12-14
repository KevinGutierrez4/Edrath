using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    // Presentation tokens only. No game state, combat or persistence rules live here.
    public static class EdrathUiTheme
    {
        public static readonly Color Ink = Hex(0x0C0D10), Stone = Hex(0x17171C), Ivory = Hex(0xE8E0CA), Brass = Hex(0xB8A071), Sap = Hex(0xC6BDA8), Muted = Hex(0xA5A1A4), Curse = Hex(0xAD83C5);
        static Font bodyFont;
        static TMP_FontAsset bodySdf, titleSdf;
        public static Color Hex(uint h, float alpha = 1) => new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, (byte)(alpha * 255));
        public static Font BodyFont => bodyFont != null ? bodyFont : bodyFont = Resources.Load<Font>("UIIdentity/Inter-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        public static bool ReducedMotion { get => PlayerPrefs.GetInt("Edrath.UI.ReducedMotion", 0) == 1; set { PlayerPrefs.SetInt("Edrath.UI.ReducedMotion", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static TMP_FontAsset Sdf(bool title)
        {
            if (title && titleSdf != null) return titleSdf;
            if (!title && bodySdf != null) return bodySdf;
            // System fonts require the family/style API, which keeps DynamicOS population.
            var sdf = title ? TMP_FontAsset.CreateFontAsset("Georgia", "Regular", 90) : TMP_FontAsset.CreateFontAsset(BodyFont);
            if (sdf == null && title) sdf = TMP_FontAsset.CreateFontAsset("Times New Roman", "Regular", 90);
            if (sdf == null) sdf = TMP_FontAsset.CreateFontAsset(BodyFont);
            if (sdf == null) throw new System.InvalidOperationException("UI font source is unavailable");
            sdf.name = title ? "Edrath Serif Runtime SDF" : "Edrath Inter Runtime SDF";
            if (title) titleSdf = sdf; else bodySdf = sdf;
            return sdf;
        }
        public static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max, Vector2 low, Vector2 high)
            => PrototypeUiFactory.Rect(name, parent, min, max, low, high);
        public static RectTransform Fill(Transform parent, string name) => Rect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        public static TextMeshProUGUI Text(Transform parent, string name, string value, float size, Color color, bool title = false)
        {
            var r = Fill(parent, name); var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Sdf(title); t.text = value; t.fontSize = size; t.color = color; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow;
            t.alignment = TextAlignmentOptions.Left; t.enableAutoSizing = false; return t;
        }
        public static EdrathFrame Frame(RectTransform r, Color fill, Color edge, bool ruleOnly = false)
        {
            var f = r.gameObject.AddComponent<EdrathFrame>(); f.Fill = fill; f.Edge = edge; f.RuleOnly = ruleOnly; f.raycastTarget = false; return f;
        }
        public static void StyleButton(Button b)
        {
            if (b == null || b.GetComponent<EdrathButtonFeedback>() != null) return;
            var original = b.GetComponent<Image>(); if (original != null) { original.color = Color.clear; original.raycastTarget = false; }
            var face = Fill(b.transform,"CarvedButtonFace");face.SetAsFirstSibling();
            var frame = face.gameObject.AddComponent<EdrathFrame>(); frame.Fill = Hex(0x15151B, .60f); frame.Edge = Hex(0x9F8B65, .72f); frame.RuleOnly = true; frame.raycastTarget = true;
            b.targetGraphic = frame; b.transition = Selectable.Transition.None;
            var text = b.GetComponentInChildren<UnityEngine.UI.Text>();
            if (text != null) { text.font = BodyFont; text.color = Ivory; }
            b.gameObject.AddComponent<EdrathButtonFeedback>().Initialize(b, frame);
        }
    }
}
