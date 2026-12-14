using TMPro;
using UnityEngine;
namespace Edrath.UI
{
    // The existing views expose legacy Text references to gameplay/UI contracts.
    // Keep those data/layout sources and render their glyphs through the existing SDF fonts.
    // InputField keeps its own text renderer/caret; no input or content is duplicated here.
    [DisallowMultipleComponent]public sealed class EdrathPanelGlyphs:MonoBehaviour
    {
        UnityEngine.UI.Text source;TextMeshProUGUI glyphs;bool serif,scrolling;
        public static void Attach(UnityEngine.UI.Text text)
        {
            if(text==null||text.GetComponentInParent<UnityEngine.UI.InputField>()!=null)return;
            var bridge=text.GetComponent<EdrathPanelGlyphs>()??text.gameObject.AddComponent<EdrathPanelGlyphs>();bridge.source=text;bridge.serif=text.font!=null&&(text.font.name.Contains("Georgia")||text.font.name.Contains("Times"));bridge.scrolling=text.GetComponentInParent<UnityEngine.UI.ScrollRect>()!=null;bridge.Sync();
        }
        public static float PreferredHeight(UnityEngine.UI.Text text,float width)
        {Attach(text);var bridge=text.GetComponent<EdrathPanelGlyphs>();return bridge==null?text.preferredHeight:Mathf.Max(text.preferredHeight,bridge.glyphs.GetPreferredValues(text.text,Mathf.Max(1,width),Mathf.Infinity).y);}
        public void RevealCharacters(int count){if(glyphs!=null && glyphs.maxVisibleCharacters!=count)glyphs.maxVisibleCharacters=count;}
        void LateUpdate()=>Sync();
        void Sync()
        {
            if(source==null)return;
            if(glyphs==null){var r=EdrathUiTheme.Fill(transform,"SdfGlyphs");glyphs=r.gameObject.AddComponent<TextMeshProUGUI>();glyphs.raycastTarget=false;glyphs.enableAutoSizing=false;}
            glyphs.font=EdrathUiTheme.Sdf(serif);glyphs.text=source.text;glyphs.color=source.color;glyphs.fontSize=source.fontSize;
            glyphs.fontStyle=source.fontStyle==FontStyle.Bold?FontStyles.Bold:source.fontStyle==FontStyle.Italic?FontStyles.Italic:source.fontStyle==FontStyle.BoldAndItalic?FontStyles.Bold|FontStyles.Italic:FontStyles.Normal;
            glyphs.richText=source.supportRichText;glyphs.textWrappingMode=source.horizontalOverflow==HorizontalWrapMode.Wrap?TextWrappingModes.Normal:TextWrappingModes.NoWrap;
            glyphs.overflowMode=scrolling||source.verticalOverflow==VerticalWrapMode.Overflow?TextOverflowModes.Overflow:TextOverflowModes.Truncate;
            switch(source.alignment){case TextAnchor.UpperLeft:glyphs.alignment=TextAlignmentOptions.TopLeft;break;case TextAnchor.UpperCenter:glyphs.alignment=TextAlignmentOptions.Top;break;case TextAnchor.UpperRight:glyphs.alignment=TextAlignmentOptions.TopRight;break;case TextAnchor.MiddleLeft:glyphs.alignment=TextAlignmentOptions.Left;break;case TextAnchor.MiddleCenter:glyphs.alignment=TextAlignmentOptions.Center;break;case TextAnchor.MiddleRight:glyphs.alignment=TextAlignmentOptions.Right;break;case TextAnchor.LowerLeft:glyphs.alignment=TextAlignmentOptions.BottomLeft;break;case TextAnchor.LowerCenter:glyphs.alignment=TextAlignmentOptions.Bottom;break;default:glyphs.alignment=TextAlignmentOptions.BottomRight;break;}
            source.enabled=false;
        }
        void OnDestroy(){if(source!=null)source.enabled=true;}
    }
}
