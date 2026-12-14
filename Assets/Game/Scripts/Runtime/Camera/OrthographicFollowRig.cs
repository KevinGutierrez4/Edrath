using UnityEngine;

namespace Edrath.CameraSystem
{
    [DisallowMultipleComponent, RequireComponent(typeof(UnityEngine.Camera))]
    public sealed class OrthographicFollowRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0, 12, -12);
        [SerializeField] private Vector3 angles = new Vector3(45, 0, 0);
        [SerializeField, Min(0.01f)] private float referenceHalfHeight = 9;
        public Transform Target => target;
        public const float ReferenceAspect = 16f / 9f;

        public void Bind(Transform value) { target = value; ApplyNow(); }
        private void LateUpdate() => ApplyNow();

        public void ApplyNow()
        {
            var output = GetComponent<UnityEngine.Camera>();
            output.orthographic = true;
            // Preserve the reference frame on narrower windows; show more world on wider ones.
            output.orthographicSize = referenceHalfHeight * Mathf.Max(1, ReferenceAspect / Mathf.Max(0.01f, output.aspect));
            transform.rotation = Quaternion.Euler(angles);
            if (target != null) transform.position = target.position + offset;
        }
    }
}
