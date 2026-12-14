using Edrath.Player;
using UnityEngine;

namespace Edrath.ArtTests
{
    // Diagnostic presentation only. It reads the existing actor and camera; it moves neither.
    [DefaultExecutionOrder(300)]
    public sealed class PixelArtProbeAvatar : MonoBehaviour
    {
        [SerializeField] private ProtagonistController actor;
        [SerializeField] private Camera view;
        [SerializeField] private SpriteRenderer portrait;
        [SerializeField] private Sprite[] directions = new Sprite[8];
        public int DirectionIndex { get; private set; }
        public SpriteRenderer Portrait => portrait;
        public Camera View => view;
        public ProtagonistController Actor => actor;

        public void Configure(ProtagonistController subject, Camera camera, SpriteRenderer renderer, Sprite[] views)
        {
            actor = subject;
            view = camera;
            portrait = renderer;
            directions = views;
            ApplyPresentation();
        }

        private void LateUpdate() => ApplyPresentation();

        public void ApplyPresentation()
        {
            if (actor == null || view == null || portrait == null || directions == null || directions.Length != 8) return;
            var towardCamera = Vector3.ProjectOnPlane(view.transform.position - actor.transform.position, Vector3.up);
            var forward = Vector3.ProjectOnPlane(actor.transform.forward, Vector3.up);
            if (towardCamera.sqrMagnitude < .0001f || forward.sqrMagnitude < .0001f) return;
            float relativeAngle = Vector3.SignedAngle(forward, towardCamera, Vector3.up);
            DirectionIndex = (Mathf.RoundToInt(relativeAngle / 45) + 8) % 8;
            var sprite = directions[DirectionIndex];
            if (sprite == null) return;
            portrait.sprite = sprite;
            var cameraForward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
            if (cameraForward.sqrMagnitude > .0001f)
                portrait.transform.rotation = Quaternion.LookRotation(cameraForward, Vector3.up);
            // Normalizer puts the visible body on 116 logical pixels; same body height in all views.
            float scale = actor.Settings.Height * sprite.pixelsPerUnit / 116f;
            portrait.transform.localScale = Vector3.one * scale;
        }
    }
}
