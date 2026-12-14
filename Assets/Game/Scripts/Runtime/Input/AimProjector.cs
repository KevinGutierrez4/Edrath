using UnityEngine;

namespace Edrath.InputSystem
{
    public static class AimProjector
    {
        public static bool TryPointerDirection(UnityEngine.Camera camera, Vector2 screenPosition,
            Vector3 origin, out Vector3 direction)
        {
            direction = Vector3.zero;
            if (camera == null) return false;
            var projection = camera.GetComponent<ICameraScreenProjection>();
            if (projection != null && !projection.TryScreenToCamera(screenPosition, out screenPosition)) return false;
            var ray = camera.ScreenPointToRay(screenPosition);
            if (!new Plane(Vector3.up, origin).Raycast(ray, out float distance)) return false;
            direction = Vector3.ProjectOnPlane(ray.GetPoint(distance) - origin, Vector3.up).normalized;
            return direction.sqrMagnitude > 0;
        }

        public static Vector3 StickDirection(UnityEngine.Camera camera, Vector2 stick)
        {
            Vector3 forward = camera == null ? Vector3.forward : Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            return (right * stick.x + forward * stick.y).normalized;
        }
    }
}
