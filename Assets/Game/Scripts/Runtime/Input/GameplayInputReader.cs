using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace Edrath.InputSystem
{
    [DisallowMultipleComponent]
    public sealed partial class GameplayInputReader : MonoBehaviour, IGameplayInputSource
    {
        public const string MapName = "EdrathGameplay";
        [SerializeField] private InputActionAsset sourceActions;
        [SerializeField] private Transform aimOrigin;
        [SerializeField] private UnityEngine.Camera view;
        private InputActionAsset actions;
        private InputActionMap map;
        private Vector2 move;
        private Vector3 aim = Vector3.forward;
        private InputCommand pressed;
        private InputCommand pointerPressed;
        private InputCommand held, released, deniedPointerCommands;
        private InputCommand deniedCommands;
        private InputCommand interfacePressed;
        private bool inventoryControls;
        private bool atlasControls,atlasPressed;
        private InputAction cameraMouse,cameraStick;
        private bool cameraLookEnabled,gameplayBlocked,menuPressed,requireNeutralMove,requireNeutralCameraStick;
        private bool optionsInputBlocked;
        public void SetOptionsInputBlocked(bool value){optionsInputBlocked=value;DiscardPendingGameplay();menuPressed=atlasPressed=false;}
        private bool pointerAimAvailable, stickAimAvailable, hasAim;
        private Vector3 pointerAim = Vector3.forward, stickAim = Vector3.forward;
        private static readonly InputCommand[] Commands = { InputCommand.AttackBasic, InputCommand.AttackStrong, InputCommand.Dodge,
            InputCommand.Block, InputCommand.Special, InputCommand.UseItem, InputCommand.Interact, InputCommand.Pause };
        private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
        private readonly DigitalMoveReleaseFilter digitalRelease = new DigitalMoveReleaseFilter();
        public InputDeviceKind ActiveDevice { get { EdrathDeviceUsage.Poll();return EdrathDeviceUsage.IsGamepad?InputDeviceKind.Gamepad:InputDeviceKind.KeyboardMouse; } }
        public bool FocusPressed=>Gamepad.current?.rightStickButton.wasPressedThisFrame==true||Mouse.current?.middleButton.wasPressedThisFrame==true;
        public float FocusStick=>Gamepad.current?.rightStick.x.ReadValue()??0;
        public float FocusWheel=>Mouse.current?.scroll.y.ReadValue()??0;
        public Transform FocusTarget {get;set;}
        Vector3 FocusAim=>FocusTarget!=null&&aimOrigin!=null?Vector3.ProjectOnPlane(FocusTarget.position-aimOrigin.position,Vector3.up).normalized:aim;
        public GameplayInputFrame Frame => gameplayBlocked?new GameplayInputFrame(Vector2.zero,aim,InputCommand.None,hasAim:false):new GameplayInputFrame(move, FocusAim, pressed, held, released, hasAim||FocusTarget!=null);
        public InputActionAsset RuntimeActions => actions;
        public bool CameraLookEnabled=>cameraLookEnabled;
        public bool GameplayBlocked=>gameplayBlocked;
        public CameraLookFrame CameraLook=>!cameraLookEnabled||gameplayBlocked?default:new CameraLookFrame(cameraMouse?.ReadValue<Vector2>()??Vector2.zero,requireNeutralCameraStick||FocusTarget!=null?Vector2.zero:Edrath.UI.EdrathOptionsSettings.Stick(cameraStick?.ReadValue<Vector2>()??Vector2.zero,true));
        public bool ConsumeCameraMenuPressed(){bool value=menuPressed;menuPressed=false;return value;}
        public InputCommand ConsumeInterfacePressed(){var value=interfacePressed;interfacePressed=InputCommand.None;return value;}
        public bool ConsumeAtlasPressed(){bool value=atlasPressed;atlasPressed=false;return value;}
        public void EnableAtlasControls()
        {
            if(atlasControls||map==null)return;bool active=map.enabled;if(active)map.Disable();
            var action=map.FindAction("Atlas")??map.AddAction("Atlas",InputActionType.Button,expectedControlLayout:"Button");
            if(action.bindings.Count==0){action.AddBinding("<Keyboard>/m",groups:"Keyboard&Mouse");action.AddBinding("<Gamepad>/dpad/up",groups:"Gamepad");}atlasControls=true;EdrathControlPreferences.Apply(actions);if(active)map.Enable();
        }
        public void EnableInventoryControls()
        {
            if(inventoryControls||map==null)return;
            bool active=map.enabled;if(active)map.Disable();
            if(map.FindAction("Inventory")==null){var action=map.AddAction("Inventory",InputActionType.Button,expectedControlLayout:"Button");action.AddBinding("<Keyboard>/i",groups:"Keyboard&Mouse");action.AddBinding("<Gamepad>/select",groups:"Gamepad");}
            EdrathControlPreferences.AddBelt(map);
            inventoryControls=true;EdrathControlPreferences.Apply(actions);if(active)map.Enable();
        }
        public void SetCameraLookEnabled(bool value)
        {
            if(cameraLookEnabled==value&&(!value||cameraMouse!=null))return;
            cameraLookEnabled=value;
            if(map==null)return;
            if(value&&cameraMouse==null){
                bool enabledBefore=map.enabled;if(enabledBefore)map.Disable();
                // Only the reader's private clone is extended. The original11 actions,
                // bindings and IDs in the shared asset remain unchanged.
                cameraMouse=map.FindAction("CameraLookDelta")??map.AddAction("CameraLookDelta",InputActionType.PassThrough,"<Mouse>/delta",expectedControlLayout:"Vector2");
                cameraStick=map.FindAction("CameraLookStick")??map.AddAction("CameraLookStick",InputActionType.Value,"<Gamepad>/rightStick",expectedControlLayout:"Vector2");
                if(enabledBefore)map.Enable();
            }
            if(value){if(map.enabled){cameraMouse?.Enable();cameraStick?.Enable();}}
            else{cameraMouse?.Disable();cameraStick?.Disable();}
            DiscardPendingGameplay();
        }
        public void SetGameplayBlocked(bool value)
        {
            if(gameplayBlocked==value)return;gameplayBlocked=value;DiscardPendingGameplay();
        }
        public void DiscardPendingGameplay()
        {
            pressed=pointerPressed=held=released=InputCommand.None;move=Vector2.zero;digitalRelease.Reset();
            interfacePressed=InputCommand.None;
            if(map==null)return;
            // Retain existing origin-denial latches; add buttons already held at the
            // transition. A new press after a neutral sample remains immediately usable.
            foreach(var command in Commands)if(map[command.ToString()].IsPressed())deniedCommands|=command;
            requireNeutralMove|=map["Move"].ReadValue<Vector2>().sqrMagnitude>.000001f;
            requireNeutralCameraStick|=(cameraStick?.ReadValue<Vector2>()??Vector2.zero).sqrMagnitude>.000001f;
        }

        private void OnEnable() { if (sourceActions != null) Initialize(sourceActions, aimOrigin, view); }
        private void OnDisable() => Release();

        public void Initialize(InputActionAsset source, Transform origin, UnityEngine.Camera camera,
            InputDevice[] allowedDevices = null)
        {
            bool restoreAtlas=atlasControls,restoreBag=inventoryControls,restoreJournal=journalAction!=null;
            Release();
            sourceActions = source;
            aimOrigin = origin;
            view = camera;
            actions = Instantiate(source);
            if (allowedDevices != null) actions.devices = allowedDevices;
            map = actions.FindActionMap(MapName, true);
            EdrathControlPreferences.Apply(actions);
            if(restoreAtlas)EnableAtlasControls();
            if(restoreBag)EnableInventoryControls();
            if(restoreJournal)EnableJournalControls();
            map.actionTriggered += OnAction;
            map.Enable();
            if(cameraLookEnabled)SetCameraLookEnabled(true);

        }

        private void OnAction(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            if(optionsInputBlocked)return;
            if(context.action.name=="CameraLookDelta"||context.action.name=="CameraLookStick"){
                EdrathDeviceUsage.Observe(context.control);
                return;
            }
            // A new direction key is an intentional gesture, not the residual half
            // of a diagonal release. Do not delay it (e.g. W+A -> LeftArrow).
            if (context.action.name == "Move" && context.control.device is Keyboard &&
                context.control is UnityEngine.InputSystem.Controls.ButtonControl button && button.isPressed)
                digitalRelease.Reset();
            EdrathDeviceUsage.Observe(context.control);
            if(context.action.name=="Atlas"){if(!gameplayBlocked||context.control.device is Keyboard)atlasPressed=true;return;}
            if (context.action.name == "AimPointer" && context.control.device is Pointer) pointerAimAvailable = true;
            if (System.Enum.TryParse(context.action.name, out InputCommand command))
            {
                if(command==InputCommand.Inventory){interfacePressed|=command;return;}
                if(command==InputCommand.Interact&&!gameplayBlocked&&(deniedCommands&command)==0)interfacePressed|=command;
                if(command==InputCommand.Pause)menuPressed=true;
                // Input callbacks precede the EventSystem update. Defer mouse commands to Sample,
                // then raycast the current pointer instead of reading stale IsPointerOverGameObject.
                if (context.control.device is Pointer) { pointerPressed |= command; pointerAimAvailable = true; }
                else if(!gameplayBlocked&&(deniedCommands&command)==0)pressed |= command;
            }
        }

        public void ReloadBindingPreferences()
        {
            if(actions==null)return;bool active=map.enabled;map.Disable();actions.RemoveAllBindingOverrides();
            EdrathControlPreferences.Apply(actions);if(active)map.Enable();DiscardPendingGameplay();
        }

        private void Update() => Sample();
        public void Sample() => Sample(Time.unscaledTime);
        public void Sample(float sampleTime)
        {
            if (map == null) return;
            var lookStick=cameraStick?.ReadValue<Vector2>()??Vector2.zero;
            if(gameplayBlocked&&lookStick.sqrMagnitude>.000001f)requireNeutralCameraStick=true;
            if(lookStick.sqrMagnitude<.000001f)requireNeutralCameraStick=false;
            if (pointerPressed != InputCommand.None)
            {
                var accepted=pointerPressed&~deniedCommands;
                if (gameplayBlocked||PointerIsBlocked()) deniedPointerCommands |= pointerPressed;
                else { deniedPointerCommands &= ~accepted; pressed |= accepted; deniedPointerCommands|=pointerPressed&deniedCommands; }
                pointerPressed = InputCommand.None;
            }
            InputCommand nextHeld = InputCommand.None;
            foreach (var command in Commands)
            {
                var action = map[command.ToString()]; bool down = action.IsPressed();
                if (!down) {deniedPointerCommands &= ~command;deniedCommands&=~command;}
                else {
                    if(gameplayBlocked)deniedCommands|=command;
                    if((deniedCommands&command)==0&&(!(action.activeControl?.device is Pointer)||(deniedPointerCommands&command)==0))nextHeld|=command;
                }
            }
            released = held & ~nextHeld; held = nextHeld;
            var movement = map["Move"];
            var raw = Vector2.ClampMagnitude(movement.ReadValue<Vector2>(), 1);
            if(gameplayBlocked&&raw.sqrMagnitude>.000001f)requireNeutralMove=true;
            if(requireNeutralMove&&raw.sqrMagnitude<.000001f){requireNeutralMove=false;digitalRelease.Reset();}
            if(requireNeutralMove){move=Vector2.zero;digitalRelease.Reset();}
            else if (movement.activeControl?.device is Keyboard) move = digitalRelease.Resolve(raw, sampleTime);
            else { digitalRelease.Reset(); move = Edrath.UI.EdrathOptionsSettings.Stick(raw,false); }
            if(cameraLookEnabled){
                // Free look owns the pointer. Combat keeps its existing horizontal
                // plane and follows the rendered camera heading. Intersecting the
                // centre ray with the muzzle-height plane can hit behind the actor
                // (at the default shoulder offset it aimed 108 degrees sideways).
                aim=AimProjector.StickDirection(view,Vector2.up);hasAim=view!=null&&aim.sqrMagnitude>.0001f;
            }
            else if (ActiveDevice == InputDeviceKind.Gamepad)
            {
                Vector3 candidate = AimProjector.StickDirection(view, map["AimStick"].ReadValue<Vector2>());
                if (candidate.sqrMagnitude > 0) { stickAim = candidate; stickAimAvailable = true; }
                hasAim = stickAimAvailable; aim = hasAim ? stickAim : aimOrigin != null ? aimOrigin.forward : Vector3.forward;
            }
            else
            {
                hasAim = pointerAimAvailable && AimProjector.TryPointerDirection(view, map["AimPointer"].ReadValue<Vector2>(),
                    aimOrigin == null ? Vector3.zero : aimOrigin.position, out pointerAim);
                aim = hasAim ? pointerAim : aimOrigin != null ? aimOrigin.forward : Vector3.forward;
            }
        }

        public InputCommand ConsumePressed()
        {
            InputCommand value = pressed;
            pressed = InputCommand.None;
            return gameplayBlocked?InputCommand.None:value;
        }
        private bool PointerIsBlocked()
        {
            var position = map["AimPointer"].ReadValue<Vector2>();
            // Editor toolbars, window borders and integer-presentation bars are not
            // world clicks. Reject the press at its origin and retain the existing
            // denied-hold latch until release, even if the pointer re-enters the world.
            if (position.x < 0 || position.y < 0 || position.x >= Screen.width || position.y >= Screen.height) return true;
            var projection = view != null ? view.GetComponent<ICameraScreenProjection>() : null;
            if (projection != null && !projection.TryScreenToCamera(position, out _)) return true;
            if (EventSystem.current == null) return false;
            var pointer = new PointerEventData(EventSystem.current) { position = position };
            pointerHits.Clear(); EventSystem.current.RaycastAll(pointer, pointerHits); return pointerHits.Count > 0;
        }

        private void Release()
        {
            ReleaseJournalControls();
            if (map != null) { map.actionTriggered -= OnAction; map.Disable(); }
            if (actions != null)
            {
                if (Application.isPlaying) Destroy(actions);
                else DestroyImmediate(actions);
            }
            actions = null;
            map = null;
            cameraMouse=cameraStick=null;deniedCommands=InputCommand.None;menuPressed=requireNeutralMove=requireNeutralCameraStick=false;
            interfacePressed=InputCommand.None;inventoryControls=false;atlasControls=atlasPressed=false;
            pressed = InputCommand.None;
            pointerPressed = InputCommand.None; pointerHits.Clear();
            held = released = deniedPointerCommands = InputCommand.None;
            pointerAimAvailable = stickAimAvailable = hasAim = false; pointerAim = stickAim = aim = Vector3.forward;
            move = Vector2.zero;
            digitalRelease.Reset();
        }
    }
}

