using UnityEngine;

namespace Edrath.ArtTests
{
    /// <summary>Reusable upright SpriteRenderer billboard for sprites placed in a 3D world.</summary>
    [DefaultExecutionOrder(310), DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteYBillboard : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float yawCorrection = 180f;

        public Camera TargetCamera => targetCamera;
        public float YawCorrection => yawCorrection;

        public void Bind(Camera camera) { targetCamera = camera; FaceCamera(); }

        public void FaceCamera()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;
            var towardCamera = Vector3.ProjectOnPlane(targetCamera.transform.position - transform.position, Vector3.up);
            if (towardCamera.sqrMagnitude < .0001f)
                towardCamera = -Vector3.ProjectOnPlane(targetCamera.transform.forward, Vector3.up);
            if (towardCamera.sqrMagnitude < .0001f) return;
            transform.rotation = Quaternion.LookRotation(towardCamera.normalized, Vector3.up) *
                Quaternion.Euler(0, yawCorrection, 0);
        }

        private void LateUpdate() => FaceCamera();
    }
}
