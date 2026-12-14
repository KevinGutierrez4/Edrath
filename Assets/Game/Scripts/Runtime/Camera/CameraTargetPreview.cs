using UnityEngine;
using UnityEngine.UI;

namespace Edrath.CameraSystem
{
    // Scripted camera fixture, deliberately not a locomotion or protagonist controller.
    public sealed class CameraTargetPreview : MonoBehaviour
    {
        [SerializeField] private ThirdPersonCameraRig rig;
        [SerializeField] private GameObject obstacle;
        [SerializeField] private Button routeButton, turnButton, stopButton, obstacleButton, legacyButton;
        private bool playingRoute;
        private float elapsed;
        private static readonly Vector3[] Points = {
            new Vector3(-3, 0, -1.5f), new Vector3(3, 0, -1.5f),
            new Vector3(3, 0, 3), new Vector3(-3, 0, 3), new Vector3(-3, 0, -1.5f) };
        public bool PlayingRoute => playingRoute;
        public Button RouteButton => routeButton;
        public Button TurnButton => turnButton;
        public GameObject Obstacle => obstacle;
        private void Start()
        {
            routeButton.onClick.AddListener(PlayRoute); turnButton.onClick.AddListener(Turn);
            stopButton.onClick.AddListener(Stop); obstacleButton.onClick.AddListener(ToggleObstacle);
            legacyButton.onClick.AddListener(ToggleLegacy);
        }
        public void PlayRoute() { elapsed = 0; playingRoute = true; }
        public void Stop() { playingRoute = false; }
        public void Turn() { Stop(); transform.rotation *= Quaternion.Euler(0, 90, 0); }
        public void ToggleObstacle() { obstacle.SetActive(!obstacle.activeSelf); Physics.SyncTransforms(); }
        public void ToggleLegacy() { if (rig.enabled) rig.UseLegacy(); else rig.UsePerspective(); }
        private void Update()
        {
            if (!playingRoute) return;
            elapsed += Time.deltaTime;
            const float segmentSeconds = 4; // Fixed fixture schedule; not a movement speed for the game.
            int segment = (int)(elapsed / segmentSeconds);
            if (segment >= Points.Length - 1) { Stop(); return; }
            transform.position = Vector3.Lerp(Points[segment], Points[segment + 1], elapsed / segmentSeconds - segment);
            transform.rotation = Quaternion.LookRotation(Points[segment + 1] - Points[segment]);
        }
        private void OnDestroy()
        {
            if (routeButton != null) routeButton.onClick.RemoveListener(PlayRoute);
            if (turnButton != null) turnButton.onClick.RemoveListener(Turn);
            if (stopButton != null) stopButton.onClick.RemoveListener(Stop);
            if (obstacleButton != null) obstacleButton.onClick.RemoveListener(ToggleObstacle);
            if (legacyButton != null) legacyButton.onClick.RemoveListener(ToggleLegacy);
        }
    }
}
