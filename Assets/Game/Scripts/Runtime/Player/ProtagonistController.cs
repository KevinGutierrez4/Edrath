using Edrath.InputSystem;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Player
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMotor3D), typeof(ProtagonistPresentation))]
    public sealed class ProtagonistController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementSettings settings;
        private CharacterMotor3D motor;
        private IGameplayInputSource input;
        private Transform view;
        private readonly CameraRelativeMoveFrame moveFrame=new CameraRelativeMoveFrame();
        private Vector3 planarVelocity;
        private float verticalVelocity;
        private CharacterActions actions;
        private CharacterVitals vitals;
        public PlayerMovementSettings Settings => settings;
        public CharacterMotor3D Motor => motor!=null?motor:(motor=GetComponent<CharacterMotor3D>());
        public Vector3 DesiredDirection {get;private set;}
        public Vector3 RequestedPlanarVelocity => planarVelocity;
        public float VerticalVelocity => verticalVelocity;
        public IGameplayInputSource InputSource => input;
        public bool InputSuspended { get; set; }
        public bool ContinuousCameraMovement {get=>moveFrame.Continuous;set{if(moveFrame.Continuous!=value){moveFrame.Continuous=value;ResetIntent();}}}
        public Transform CameraReference => GetComponent<ProtagonistPresentation>().CameraReference;
        private void Awake() {actions=GetComponent<CharacterActions>();if(settings!=null)ApplySettings(settings);}
        public void ApplySettings(PlayerMovementSettings profile)
        {
            // Configure validates first. Rejecting a bad profile must preserve the previous rules.
            Motor.Configure(profile);
            settings = profile;
            GetComponent<ProtagonistPresentation>().Apply(profile);
            ResetIntent();
        }
        public void BindInput(IGameplayInputSource source,Transform cameraView) {input=source;view=cameraView;ResetIntent();}
        private void Update() {if(input!=null)Step(InputSuspended?Vector2.zero:input.Frame.Move,Time.deltaTime);}
        private void OnDisable()=>ResetIntent();
        public void ResetIntent() {moveFrame.Reset();planarVelocity=Vector3.zero;verticalVelocity=0;DesiredDirection=Vector3.zero;}
        public void Teleport(Vector3 position,Quaternion facing) {Motor.Teleport(position,facing);ResetIntent();}
        public Vector3 ResolveMovementIntent(Vector2 move) => moveFrame.Resolve(move,view);
        public void Step(Vector2 move,float dt)
        {
            if(settings==null||dt<=0)return;
            Motor.ProbeGround(Motor.Grounded);
            DesiredDirection=ResolveMovementIntent(move);
            if(actions==null)actions=GetComponent<CharacterActions>();
            if(vitals==null)vitals=GetComponent<CharacterVitals>();
            var desiredVelocity=DesiredDirection*settings.MoveSpeed*(actions!=null&&actions.isActiveAndEnabled?actions.MovementScale:1)*(vitals?.Equipment?.Session?.IsWorn("forge.boots")==true?1.06f:1)*(vitals?.CombatDebuffs?.MovementMultiplier??1);
            if(actions!=null && actions.isActiveAndEnabled && actions.TryGetMotionOverride(desiredVelocity,out var actionVelocity,out var actionFacing))
            {planarVelocity=actionVelocity;DesiredDirection=actionFacing;}
            else planarVelocity=Vector3.MoveTowards(planarVelocity,desiredVelocity,(DesiredDirection.sqrMagnitude>.000001f?settings.Acceleration:settings.Deceleration)*dt);
            if(Motor.Grounded&&verticalVelocity<=0)verticalVelocity=0;
            float previous=verticalVelocity;
            if(!Motor.Grounded)verticalVelocity=Mathf.Max(-settings.MaximumFallSpeed,verticalVelocity-settings.Gravity*dt);
            Motor.Move(planarVelocity,(previous+verticalVelocity)*.5f*dt,DesiredDirection,settings.TurnSpeed,dt);
            if(Motor.Grounded||((Motor.Collisions&CollisionFlags.Above)!=0&&verticalVelocity>0))verticalVelocity=0;
        }
    }
}
