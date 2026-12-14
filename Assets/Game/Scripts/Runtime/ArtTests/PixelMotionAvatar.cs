using Edrath.Player;
using Edrath.Character;
using UnityEngine;

namespace Edrath.ArtTests
{
    // Presentation only: the motor remains the sole owner of the actor's pose.
    [DefaultExecutionOrder(300)]
    public sealed class PixelMotionAvatar : MonoBehaviour
    {
        [SerializeField] private ProtagonistController actor;
        [SerializeField] private Camera view;
        [SerializeField] private SpriteRenderer portrait;
        [SerializeField] private Animator animator;
        [SerializeField] private PixelMotionSet motion;
        [SerializeField] private PixelActionSet actions;
        [SerializeField] private RuntimeAnimatorController additionalController;
        [SerializeField] private SpriteYBillboard billboard;
        [SerializeField] private bool preserveWorldScale;
        // Opt-in for perspective cinematics: pixels keep their physical size, not their screen size.
        // Existing campaign instances retain the integer-pixel presentation by default.
        public bool PreserveWorldScale => preserveWorldScale;
        public void SetPreserveWorldScale(bool value) { preserveWorldScale = value; Present(0); }
        [SerializeField, Min(0)] private float idleSpeed = .04f;
        [SerializeField, Range(0, 1)] private float runEntry = .7f;
        [SerializeField, Range(0, 1)] private float runExit = .6f;
        [SerializeField, Range(0, 15)] private float directionHysteresis = 4;
        [SerializeField, Min(.25f)] private float walkStrideMeters = 1.4f;
        [SerializeField, Min(.25f)] private float runStrideMeters = 2f;
        private Vector3 previousFoot;
        private bool hasFootSample;
        private readonly PixelPoseContinuity poseContinuity=new PixelPoseContinuity();
        private Sprite lastMotionSprite; private PixelGait lastMotionGait; private int lastMotionDirection; private float posePhaseOffset;
        public float LastTransitionScoreBefore { get; private set; }
        public float LastTransitionScoreAfter { get; private set; }
        private readonly PixelLocomotionClock locomotionClock=new PixelLocomotionClock();
        public float LastStrideDistance { get; private set; }
        public PixelGait Gait { get; private set; }
        public int DirectionIndex { get; private set; } = 4;
        public int FrameIndex => Mathf.Min(7, Mathf.FloorToInt(Phase * 8));
        public float Phase { get; private set; }
        public float ActualSpeed { get; private set; }
        public int LogicalPixelsPerTexel { get; private set; } = 1;
        public ProtagonistController Actor => actor;
        public Camera View => view;
        public SpriteRenderer Portrait => portrait;
        public PixelMotionSet Motion => motion;
        public Animator Animator => animator;
        public PixelActionSet Actions => actions;
        public IPixelActionPresenter ActionPresenter { get; set; }
        public string CurrentState { get; private set; }
        public RuntimeAnimatorController EffectiveController => additionalController != null ? additionalController : actions != null ? actions.Controller : motion != null ? motion.Controller : null;
        public void ConfigureActions(PixelActionSet set) { actions = set; PrepareAnimator(); }
        public void ConfigureAdditionalController(RuntimeAnimatorController controller) { additionalController = controller; PrepareAnimator(); }
        public static int ResolveDirectionIndex(float signedViewAngleDegrees, int currentDirection, float hysteresisDegrees)
        {
            float currentViewAngle = -currentDirection * 45f;
            if (Mathf.Abs(Mathf.DeltaAngle(currentViewAngle, signedViewAngleDegrees)) <= 22.5f + hysteresisDegrees)
                return currentDirection;
            return (Mathf.RoundToInt(-signedViewAngleDegrees / 45f) + 8) % 8;
        }
        private void Awake()
        {
            if (actor == null) actor = GetComponent<ProtagonistController>();
            if (view == null && Camera.main != null) view = Camera.main;
            if (portrait == null) portrait = GetComponentInChildren<SpriteRenderer>(true);
            if (billboard == null && portrait != null) billboard = portrait.GetComponent<SpriteYBillboard>();
            if (animator == null && portrait != null) animator = portrait.GetComponent<Animator>();
            PrepareAnimator();
        }

        public void Configure(ProtagonistController subject, Camera camera, SpriteRenderer renderer, Animator player, PixelMotionSet set)
        {
            actor = subject; view = camera; portrait = renderer; animator = player; motion = set;
            billboard = renderer != null ? renderer.GetComponent<SpriteYBillboard>() : null;
            PrepareAnimator();
            Present(0);
        }
        public void BindView(Camera camera) { view = camera; if (billboard != null) billboard.Bind(camera); Present(0); }
        private void PrepareAnimator()
        {
            if (animator == null) return;
            if (motion != null) animator.runtimeAnimatorController = EffectiveController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = 0;
        }
        private void LateUpdate() => Present(Time.deltaTime);
        public void Present(float dt)
        {
            if (actor == null || view == null || motion == null || animator == null || portrait == null) return;
            ActualSpeed = Vector3.ProjectOnPlane(actor.Motor.Velocity, Vector3.up).magnitude;
            float normalized = ActualSpeed / Mathf.Max(.01f, actor.Settings.MoveSpeed);
            Gait = ActualSpeed <= idleSpeed ? PixelGait.Idle :
                normalized >= (Gait == PixelGait.Run ? runExit : runEntry) ? PixelGait.Run : PixelGait.Walk;
            var currentFoot=actor.transform.position;
            float travelled=hasFootSample&&dt>0?Vector3.ProjectOnPlane(currentFoot-previousFoot,Vector3.up).magnitude:0;
            previousFoot=currentFoot;hasFootSample=true;
            // A teleport is a setup/scene transition, not a giant walking step.
            LastStrideDistance=PixelLocomotionClock.ValidTravel(travelled,dt,ActualSpeed,Mathf.Max(walkStrideMeters,runStrideMeters)*2);
            var action = actor.GetComponent<CharacterActions>();
            Phase=locomotionClock.Advance(Gait,LastStrideDistance,dt,action!=null&&action.Action!=CharacterAction.None,Gait==PixelGait.Walk?walkStrideMeters:runStrideMeters);
            var towardCamera = Vector3.ProjectOnPlane(view.transform.position - actor.transform.position, Vector3.up);
            if (towardCamera.sqrMagnitude > .0001f)
            {
                float angle = Vector3.SignedAngle(action != null ? action.PresentationFacing : actor.transform.forward, towardCamera, Vector3.up);
                // View order proceeds Front -> FrontLeft -> Left -> BackLeft -> Back -> BackRight -> Right -> FrontRight.
                // Positive Unity yaw puts the camera on the character's right, so invert it to match that order.
                DirectionIndex = ResolveDirectionIndex(angle, DirectionIndex, directionHysteresis);
            }
            // Explicit phase keeps a turning actor on the same footfall through directional changes.
            bool acting = actions != null && action != null && action.Action != CharacterAction.None;
            string state = acting ? PixelActionSet.State(action.Action == CharacterAction.Charge ? CharacterAction.Attack : action.Action, DirectionIndex) : PixelMotionSet.State(Gait, DirectionIndex);
            float progress = acting ? Mathf.Min(.9999f, action.NormalizedTime) : Phase;
            PixelActionPresentation custom=default;bool customAction=ActionPresenter!=null&&ActionPresenter.TryPresent(DirectionIndex,out custom);
            if(customAction){state=custom.State;progress=custom.Progress;}
            if(!acting&&!customAction){
                if(lastMotionSprite!=null&&lastMotionGait!=Gait&&lastMotionDirection==DirectionIndex){
                    float physical=Phase;
                    float matched=poseContinuity.ClosestPhase(motion,lastMotionSprite,Gait,DirectionIndex,physical);
                    LastTransitionScoreBefore=poseContinuity.Score(lastMotionSprite,motion.Frame(Gait,DirectionIndex,Mathf.Min(7,(int)(physical*8))));
                    LastTransitionScoreAfter=poseContinuity.Score(lastMotionSprite,motion.Frame(Gait,DirectionIndex,Mathf.Min(7,(int)(matched*8))));
                    posePhaseOffset=Mathf.Repeat(matched-physical,1);
                }
                Phase=Mathf.Repeat(Phase+posePhaseOffset,1);progress=Phase;
                lastMotionSprite=motion.Frame(Gait,DirectionIndex,FrameIndex);lastMotionGait=Gait;lastMotionDirection=DirectionIndex;
            }else{lastMotionSprite=null;}
            CurrentState = state;
            animator.Play(Animator.StringToHash("Base Layer." + state), 0, Mathf.Min(.9999f, progress));
            animator.Update(0);

            // A camera-facing plane, integer source texels and a snapped VISUAL foot avoid unequal pixels.
            // Nothing snaps or resizes the collider, camera or movement simulation.
            // Keep the sprite upright in world space. SpriteRenderer's visible face is local -Z,
            // so the 180-degree correction keeps the artwork readable when its Y billboard faces the camera.
            var foot = actor.transform.position;
            var projected = view.WorldToScreenPoint(foot);
            if (projected.z <= view.nearClipPlane) return;
            float unitsPerPixel = view.orthographic ? 2 * view.orthographicSize / view.pixelHeight :
                2 * projected.z * Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad) / view.pixelHeight;
            float desiredTexel = actor.Settings.Height / 116f;
            LogicalPixelsPerTexel = Mathf.Max(1, Mathf.RoundToInt(desiredTexel / unitsPerPixel));
            if (preserveWorldScale)
            {
                float scale = desiredTexel * (portrait.sprite != null ? portrait.sprite.pixelsPerUnit : 64f);
                var parentScale = portrait.transform.parent != null ? portrait.transform.parent.lossyScale : Vector3.one;
                portrait.transform.localScale = new Vector3(scale / Mathf.Max(.0001f, Mathf.Abs(parentScale.x)),
                    scale / Mathf.Max(.0001f, Mathf.Abs(parentScale.y)), scale / Mathf.Max(.0001f, Mathf.Abs(parentScale.z)));
                portrait.transform.position = foot;
            }
            else
            {
                portrait.transform.localScale = Vector3.one * (unitsPerPixel * LogicalPixelsPerTexel * 64);
                projected.x = Mathf.Round(projected.x); projected.y = Mathf.Round(projected.y);
                portrait.transform.position = view.ScreenToWorldPoint(projected);
            }
            if (billboard != null) billboard.FaceCamera();
            else
            {
                var horizontalToCamera = Vector3.ProjectOnPlane(view.transform.position - portrait.transform.position, Vector3.up);
                if (horizontalToCamera.sqrMagnitude < .0001f)
                    horizontalToCamera = -Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
                if (horizontalToCamera.sqrMagnitude > .0001f)
                    portrait.transform.rotation = Quaternion.LookRotation(horizontalToCamera.normalized, Vector3.up) * Quaternion.Euler(0, 180f, 0);
            }
        }
    }
}
