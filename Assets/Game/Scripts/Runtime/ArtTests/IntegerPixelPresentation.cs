using Edrath.InputSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Edrath.ArtTests
{
    [DefaultExecutionOrder(-200), RequireComponent(typeof(Camera)), DisallowMultipleComponent]
    public sealed class IntegerPixelPresentation : MonoBehaviour, ICameraScreenProjection
    {
        [SerializeField, Min(64)] private int referenceHeight = 540;
        private Camera output;
        private RenderTexture previousTarget;
        private float previousAspect;
        private Canvas canvas;
        private RawImage image;
        private RenderTexture buffer;
        private int screenWidth, screenHeight;
        public RenderTexture Buffer => buffer;
        public RectInt Viewport { get; private set; }
        public int IntegerScale { get; private set; }
        public Canvas PresentationCanvas => canvas;

        public readonly struct Layout
        {
            public readonly int Width, Height, Scale;
            public readonly RectInt Viewport;
            public Layout(int w, int h, int scale, RectInt rect) { Width = w; Height = h; Scale = scale; Viewport = rect; }
        }
        public static Layout CalculateLayout(int width, int height, int reference = 540)
        {
            width = Mathf.Max(1, width); height = Mathf.Max(1, height);
            // Choose the nearest whole screen-pixel scale, then derive the logical
            // dimensions. A fixed 540px buffer left large bars at 960px and 1600px.
            int scale = Mathf.Clamp(Mathf.RoundToInt((float)height / Mathf.Max(1, reference)), 1, Mathf.Min(width, height));
            int logicalWidth = Mathf.Max(1, width / scale);
            int logicalHeight = Mathf.Max(1, height / scale);
            int w = logicalWidth * scale, h = logicalHeight * scale;
            return new Layout(logicalWidth, logicalHeight, scale, new RectInt((width - w) / 2, (height - h) / 2, w, h));
        }
        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            output = GetComponent<Camera>(); previousTarget = output.targetTexture; previousAspect = output.aspect;
            var root = new GameObject("IntegerPixelPresentation_RuntimeOnly", typeof(RectTransform), typeof(Canvas));
            // The world camera targets a texture. This empty display camera supplies
            // a real screen target; Cinemachine still drives only the world camera.
            var displayCamera = root.AddComponent<Camera>(); displayCamera.cullingMask = 0; displayCamera.clearFlags = CameraClearFlags.SolidColor;
            displayCamera.backgroundColor = Color.black; displayCamera.depth = output.depth + 1; displayCamera.orthographic = true;
            displayCamera.nearClipPlane = .01f; displayCamera.farClipPlane = 1; displayCamera.allowHDR = false; displayCamera.allowMSAA = false;
            canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = -100;
            var backdrop = new GameObject("Letterbox", typeof(RectTransform), typeof(Image)); backdrop.transform.SetParent(root.transform, false);
            var bg = backdrop.GetComponent<Image>(); bg.color = Color.black; bg.raycastTarget = false;
            var rect = bg.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var display = new GameObject("World_Point_Integer", typeof(RectTransform), typeof(RawImage)); display.transform.SetParent(root.transform, false);
            image = display.GetComponent<RawImage>(); image.raycastTarget = false;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.zero; image.rectTransform.pivot = Vector2.zero;
            Resize(Screen.width, Screen.height);
        }
        private void Update() { if (canvas != null && (screenWidth != Screen.width || screenHeight != Screen.height)) Resize(Screen.width, Screen.height); }
        private void Resize(int width, int height)
        {
            var layout = CalculateLayout(width, height, referenceHeight);
            screenWidth = width; screenHeight = height; Viewport = layout.Viewport; IntegerScale = layout.Scale;
            output.targetTexture = null;
            if (buffer != null) { buffer.Release(); Destroy(buffer); }
            buffer = new RenderTexture(layout.Width, layout.Height, 24, RenderTextureFormat.ARGB32) {
                name = "Edrath_World_LogicalPixels", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1, useMipMap = false, autoGenerateMips = false };
            buffer.Create(); output.targetTexture = buffer; output.aspect = (float)layout.Width / layout.Height;
            image.texture = buffer; image.rectTransform.anchoredPosition = new Vector2(Viewport.x, Viewport.y);
            image.rectTransform.sizeDelta = new Vector2(Viewport.width, Viewport.height);
        }
        public bool TryScreenToCamera(Vector2 screen, out Vector2 cameraPixel)
        {
            cameraPixel = screen;
            if (!isActiveAndEnabled || buffer == null) return true;
            if (!Viewport.Contains(new Vector2Int(Mathf.FloorToInt(screen.x), Mathf.FloorToInt(screen.y)))) return false;
            cameraPixel = (screen - new Vector2(Viewport.x, Viewport.y)) / IntegerScale;
            return true;
        }
        private void OnDisable()
        {
            if (output != null) { output.targetTexture = previousTarget; output.aspect = previousAspect; }
            if (canvas != null) Destroy(canvas.gameObject);
            if (buffer != null) { buffer.Release(); Destroy(buffer); }
            canvas = null; image = null; buffer = null;
        }
    }
}
