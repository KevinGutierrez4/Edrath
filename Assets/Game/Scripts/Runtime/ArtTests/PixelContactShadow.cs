using Edrath.Player;
using UnityEngine;

namespace Edrath.ArtTests
{
    [DefaultExecutionOrder(310)]
    public sealed class PixelContactShadow : MonoBehaviour
    {
        [SerializeField] private ProtagonistController actor;
        [SerializeField] private Renderer surface;
        [SerializeField, Min(.1f)] private float reach = 2;
        [SerializeField, Range(0, 1)] private float opacity = .38f;
        private MaterialPropertyBlock properties;
        public bool HasSurface { get; private set; }
        public Vector3 SurfaceNormal { get; private set; }
        public float Height { get; private set; }
        public Renderer Surface => surface;
        public void Configure(ProtagonistController subject, Renderer renderer) { actor = subject; surface = renderer; }
        private void LateUpdate() => Refresh();
        public void Refresh()
        {
            if (actor == null || surface == null) return;
            HasSurface = Physics.Raycast(actor.transform.position + Vector3.up * .25f, Vector3.down, out var hit,
                reach + .25f, actor.Settings.GroundLayers, QueryTriggerInteraction.Ignore);
            surface.enabled = HasSurface;
            if (!HasSurface) return;
            Height = Mathf.Max(0, hit.distance - .25f); SurfaceNormal = hit.normal;
            surface.transform.SetPositionAndRotation(hit.point + hit.normal * .012f, Quaternion.FromToRotation(Vector3.forward, hit.normal));
            float width = actor.Settings.Radius * 2.1f;
            surface.transform.localScale = new Vector3(width, width * .6f, 1);
            properties ??= new MaterialPropertyBlock();
            properties.SetColor("_Color", new Color(17f / 255, 21f / 255, 29f / 255, opacity * (1 - Height / reach)));
            surface.SetPropertyBlock(properties);
        }
    }
}
