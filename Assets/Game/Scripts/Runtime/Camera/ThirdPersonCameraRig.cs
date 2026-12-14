using Unity.Cinemachine;
using UnityEngine;

namespace Edrath.CameraSystem
{
    // This adapter consumes a pose, never device input or movement commands.
    // It owns the update clock; only CinemachineBrain writes the output camera pose.
    [DefaultExecutionOrder(200), DisallowMultipleComponent]
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Transform trackingPose;
        [SerializeField] private UnityEngine.Camera output;
        [SerializeField] private CinemachineBrain brain;
        [SerializeField] private CinemachineCamera virtualCamera;
        [SerializeField] private ThirdPersonCameraSettings settings;
        [SerializeField] private OrthographicFollowRig legacy;
        [SerializeField] private float legacyNearClip = 0.3f;
        private float yaw, yawVelocity;
        private float pitch,pitchVelocity,orbitDistance,orbitHeight,distanceVelocity,heightVelocity;
        private ThirdPersonOrbitSettings orbitSettings;
        private readonly CameraOrbitPose orbit=new CameraOrbitPose();
        private Vector2 orbitDelta;
        private bool useOrbit,orbitMoving;
        private bool initialized;
        private int updateFrame;
        public Transform Target => target;
        public ThirdPersonCameraSettings Settings => settings;
        public CinemachineCamera VirtualCamera => virtualCamera;
        public CinemachineThirdPersonFollow Follower => virtualCamera.GetComponent<CinemachineThirdPersonFollow>();
        public UnityEngine.Camera Output => output;
        public bool IsFreeOrbit=>enabled&&useOrbit&&orbitSettings!=null;
        public ThirdPersonOrbitSettings OrbitSettings=>orbitSettings;
        public float RenderedYaw=>yaw;
        public float RenderedPitch=>pitch;
        public event System.Action ModeChanged;

        public void ConfigureOrbit(ThirdPersonOrbitSettings profile)
        {
            if(profile==null)throw new System.ArgumentNullException(nameof(profile));profile.Validate();
            orbitSettings=profile;useOrbit=true;UsePerspective();
        }
        public void UseAutomaticFollow(){useOrbit=false;UsePerspective();}
        public void UseFreeOrbit(){if(orbitSettings==null)throw new System.InvalidOperationException("Orbit profile is missing.");useOrbit=true;UsePerspective();}
        public void QueueOrbitInput(Vector2 angularDelta,bool moving){orbitDelta+=angularDelta;orbitMoving=moving;}
        public void HoldOrbit()
        {
            if(!IsFreeOrbit)return;
            orbit.Reset(yaw,pitch,Time.unscaledTime,orbitSettings);yawVelocity=pitchVelocity=0;orbitDelta=Vector2.zero;orbitMoving=false;
        }
        public void SetOrbitAngles(float horizontal,float vertical)
        {
            if(!IsFreeOrbit)throw new System.InvalidOperationException("Enable free orbit first.");
            orbit.Reset(horizontal,vertical,Time.unscaledTime,orbitSettings);yaw=orbit.Yaw;pitch=orbit.Pitch;yawVelocity=pitchVelocity=0;orbitDelta=Vector2.zero;
            virtualCamera.PreviousStateIsValid=false;Step(0);
        }

        public void Configure(Transform subject, Transform pose, UnityEngine.Camera camera,
            CinemachineBrain cameraBrain, CinemachineCamera procedural, ThirdPersonCameraSettings profile,
            OrthographicFollowRig previous)
        {
            target = subject; trackingPose = pose; output = camera; brain = cameraBrain;
            virtualCamera = procedural; settings = profile; legacy = previous;
            legacyNearClip = camera.nearClipPlane;
            UsePerspective();
        }

        public void Bind(Transform subject) { target = subject; SnapToTarget(); }
        public void SetSettings(ThirdPersonCameraSettings profile) { settings = profile; SnapToTarget(); }
        private void OnEnable() { initialized = false; }
        private void LateUpdate() => Step(Time.deltaTime);

        public void UsePerspective()
        {
            if (legacy != null) legacy.enabled = false;
            enabled = true; brain.enabled = true; virtualCamera.enabled = true;
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
            brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;
            brain.LensModeOverride = new CinemachineBrain.LensModeOverrideSettings {
                Enabled = true, DefaultMode = LensSettings.OverrideModes.Perspective };
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
            SnapToTarget();
            ModeChanged?.Invoke();
        }

        public void UseLegacy()
        {
            enabled = false; virtualCamera.enabled = false; brain.enabled = false;
            if (legacy != null) { output.nearClipPlane = legacyNearClip; legacy.enabled = true; legacy.ApplyNow(); }
            orbitDelta=Vector2.zero;ModeChanged?.Invoke();
        }

        public void SnapToTarget()
        {
            initialized = false;
            orbitDelta=Vector2.zero;
            if (virtualCamera != null) virtualCamera.PreviousStateIsValid = false;
            Step(-1);
        }

        // Explicit stepping also supports deterministic camera journeys without a character controller.
        public void Step(float deltaTime)
        {
            if (target == null || trackingPose == null || settings == null || output == null ||
                virtualCamera == null || brain == null) return;
            if (!brain.enabled || !virtualCamera.enabled) return;
            var heading = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            float desiredYaw = heading.sqrMagnitude > 0.0001f ? Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg : yaw;
            bool reset = !initialized || deltaTime < 0;
            bool free=useOrbit&&orbitSettings!=null;float desiredPitch=settings.Inclination;
            if(free){
                if(reset){orbit.Reset(desiredYaw,orbitSettings.InitialPitch,Time.unscaledTime,orbitSettings);orbitDistance=orbitSettings.Distance;orbitHeight=orbitSettings.Height;distanceVelocity=heightVelocity=0;}
                else orbit.Step(orbitDelta,desiredYaw,orbitMoving,Mathf.Max(0,deltaTime),Time.unscaledTime,orbitSettings);
                desiredYaw=orbit.Yaw;desiredPitch=orbit.Pitch;
                if(!reset&&deltaTime>0){orbitDistance=Mathf.SmoothDamp(orbitDistance,orbitSettings.Distance,ref distanceVelocity,orbitSettings.FramingSmoothTime,Mathf.Infinity,deltaTime);orbitHeight=Mathf.SmoothDamp(orbitHeight,orbitSettings.Height,ref heightVelocity,orbitSettings.FramingSmoothTime,Mathf.Infinity,deltaTime);}
            }
            orbitDelta=Vector2.zero;
            if (reset) { yaw = desiredYaw; pitch=desiredPitch; yawVelocity = pitchVelocity=0; }
            // SmoothDamp with dt=0 can poison its velocity with 0/0 at rest. Pausing
            // holds the rendered angles and preserves a finite state for resumption.
            else if(deltaTime>0){
                float smooth=free?orbitSettings.RotationSmoothTime:settings.RotationSmoothTime,maxSpeed=free?orbitSettings.MaximumRotationSpeed:settings.MaximumRotationSpeed;
                yaw=Mathf.SmoothDampAngle(yaw,desiredYaw,ref yawVelocity,Mathf.Max(.01f,smooth),Mathf.Max(1,maxSpeed),deltaTime);
                pitch=free?Mathf.SmoothDamp(pitch,desiredPitch,ref pitchVelocity,Mathf.Max(.01f,smooth),Mathf.Max(1,maxSpeed),deltaTime):settings.Inclination;
            }
            float distance=free?orbitDistance:settings.Distance,height=free?orbitHeight:settings.Height;
            trackingPose.SetPositionAndRotation(target.position + Vector3.up * settings.TargetPivotHeight,
                Quaternion.Euler(pitch, yaw, 0));
            virtualCamera.Follow = trackingPose;
            var follow = Follower;
            follow.ShoulderOffset = new Vector3(settings.LateralOffset,
                height - settings.TargetPivotHeight - distance * Mathf.Sin((free?orbitSettings.InitialPitch:settings.Inclination) * Mathf.Deg2Rad), 0);
            follow.VerticalArmLength = 0;
            follow.CameraSide = 1;
            follow.CameraDistance = Mathf.Max(1, distance);
            follow.Damping = Vector3.one * Mathf.Max(0, free?orbitSettings.FollowDamping:settings.PositionDamping);
            var lens = virtualCamera.Lens;
            float narrow = Mathf.Max(1, (16f / 9f) / Mathf.Max(0.1f, output.aspect));
            lens.FieldOfView = Mathf.Min(140, 2 * Mathf.Atan(Mathf.Tan(settings.VerticalFieldOfView * Mathf.Deg2Rad / 2) * narrow) * Mathf.Rad2Deg);
            lens.NearClipPlane = settings.NearClipPlane;
            lens.FarClipPlane = 1000;
            lens.ModeOverride = LensSettings.OverrideModes.Perspective;
            virtualCamera.Lens = lens;
            // A sphere containing the near-plane corners prevents clipping at wide aspect ratios.
            float halfHeight = lens.NearClipPlane * Mathf.Tan(lens.FieldOfView * Mathf.Deg2Rad / 2);
            float envelope = Mathf.Sqrt(lens.NearClipPlane * lens.NearClipPlane + halfHeight * halfHeight * (1 + output.aspect * output.aspect));
            follow.AvoidObstacles = new CinemachineThirdPersonFollow.ObstacleSettings {
                Enabled = true, CollisionFilter = settings.ObstacleLayers,
                IgnoreTag = settings.IgnoreObstacleTag ?? "", CameraRadius = Mathf.Max(settings.CameraRadius, envelope + 0.03f),
                // Safety takes precedence when an obstacle enters the boom; recovery is damped.
                DampingIntoCollision = 0, DampingFromCollision = free?orbitSettings.ObstacleRecoveryDamping:settings.ObstacleRecoveryDamping };
            if (reset) virtualCamera.PreviousStateIsValid = false;
            output.orthographic = false;
            brain.ManualUpdate(++updateFrame, reset ? -1 : deltaTime);
            initialized = true;
        }
    }
}
