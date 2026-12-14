using Edrath.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class UIIdentityEditTests
    {
        [Test] public void CutStoneFrameActuallyEmitsGeometry()
        {
            var root=new GameObject("UI geometry witness",typeof(RectTransform),typeof(Canvas));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            try{var r=EdrathUiTheme.Rect(root.transform,"Frame",Vector2.zero,Vector2.zero,Vector2.zero,new Vector2(400,80));var f=EdrathUiTheme.Frame(r,EdrathUiTheme.Ink,EdrathUiTheme.Brass);Canvas.ForceUpdateCanvases();var mesh=f.canvasRenderer.GetMesh();Assert.That(mesh,Is.Not.Null);Assert.That(mesh.vertexCount,Is.GreaterThan(30));Assert.That(f.raycastTarget,Is.False);}
            finally{Object.DestroyImmediate(root);}
        }
        [Test] public void StylingPreservesCallbacksAndIsIdempotent()
        {
            var root=new GameObject("Button contract",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));int clicks=0;
            try{var b=root.GetComponent<Button>();b.onClick.AddListener(()=>clicks++);EdrathUiTheme.StyleButton(b);EdrathUiTheme.StyleButton(b);b.onClick.Invoke();Assert.That(clicks,Is.EqualTo(1));Assert.That(root.GetComponentsInChildren<EdrathFrame>().Length,Is.EqualTo(1));Assert.That(root.GetComponents<EdrathButtonFeedback>().Length,Is.EqualTo(1));Assert.That(b.targetGraphic,Is.TypeOf<EdrathFrame>());Assert.That(b.targetGraphic.raycastTarget,Is.True);Assert.That(root.GetComponent<Image>().raycastTarget,Is.False);}
            finally{Object.DestroyImmediate(root);}
        }
        static float Linear(float c)=>c<=.04045f?c/12.92f:Mathf.Pow((c+.055f)/1.055f,2.4f);
        static float Lum(Color c)=>.2126f*Linear(c.r)+.7152f*Linear(c.g)+.0722f*Linear(c.b);
        [Test] public void PrimaryAndSecondaryTextHaveMeasuredContrastOnSolidPanel()
        {
            Assert.That((Lum(EdrathUiTheme.Ivory)+.05f)/(Lum(EdrathUiTheme.Stone)+.05f),Is.GreaterThan(10));
            Assert.That((Lum(EdrathUiTheme.Muted)+.05f)/(Lum(EdrathUiTheme.Stone)+.05f),Is.GreaterThan(4.5f));
        }
        [Test] public void BundledArtFontAndTmpShaderResolveWithoutRemoteServices()
        {
            var texture=Resources.Load<Texture2D>("UIIdentity/VeldrathGate");Assert.That(texture,Is.Not.Null);Assert.That(texture.width,Is.GreaterThan(1000));
            Assert.That(Resources.Load<Font>("UIIdentity/Inter-Regular"),Is.Not.Null);Assert.That(Shader.Find("TextMeshPro/Distance Field"),Is.Not.Null);
        }
        [Test] public void ActualSerifAndBodyFontFacesCanPopulateSpanishGlyphs()
        {
            foreach(bool title in new[]{false,true})
            {
                var font=EdrathUiTheme.Sdf(title);Assert.That(font,Is.Not.Null);
                Assert.That(font.TryAddCharacters("EDRATH El Último Mandato ¿Quién? áéíóúñ"),Is.True);
                Assert.That(font.atlasTexture.width,Is.LessThanOrEqualTo(1024));
            }
        }
    }
}
