#if UNITY_EDITOR
using Edrath.CameraSystem;
using UnityEngine;
namespace Edrath.Tests
{
    // Explicit archival lane: historical journeys retain their original pointer,
    // gesture basis and camera. CameraOrbitJourneyTests tests the new default.
    internal static class PreviousCameraRegression
    {
        internal static void Select()
        {
            var control=Object.FindAnyObjectByType<ThirdPersonOrbitControl>();if(control==null)return;
            control.UsePreviousMode();control.enabled=false;
            Debug.Log("[CAMERA-REGRESSION] Explicit previous-camera lane; free orbit is tested separately.");
        }
    }
}
#endif
