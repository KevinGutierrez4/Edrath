using UnityEngine;

namespace Edrath.CameraSystem
{
    [CreateAssetMenu(menuName = "Edrath/Camera/Third Person Settings")]
    public sealed class ThirdPersonCameraSettings : ScriptableObject
    {
        [Header("Framing (visual settings, not character balance)")]
        [Min(1)] public float Distance = 6;
        [Min(0.5f)] public float Height = 2.8f;
        [Range(0, 45)] public float Inclination = 17;
        [Range(-2, 2)] public float LateralOffset = 0.35f;
        [Min(0)] public float TargetPivotHeight = 1.2f;
        [Range(35, 90)] public float VerticalFieldOfView = 55;
        [Header("Following")]
        [Min(0.01f)] public float PositionDamping = 0.18f;
        [Min(0.01f)] public float RotationSmoothTime = 0.3f;
        [Min(1)] public float MaximumRotationSpeed = 120;
        [Header("Obstacles (exclude the followed actor's layer)")]
        public LayerMask ObstacleLayers = Physics.DefaultRaycastLayers;
        public string IgnoreObstacleTag = "";
        [Range(0.1f, 1)] public float CameraRadius = 0.3f;
        [Range(0.1f, 3)] public float ObstacleRecoveryDamping = 0.8f;
        [Range(0.05f, 0.3f)] public float NearClipPlane = 0.15f;
    }
}
