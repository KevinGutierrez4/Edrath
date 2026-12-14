using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Edrath.CameraSystem
{
    // Input routing/lifecycle only. The motor and Cinemachine retain their writers.
    [DefaultExecutionOrder(50),DisallowMultipleComponent]
    public sealed class ThirdPersonOrbitControl : MonoBehaviour
    {
        private ProtagonistController actor;
        private GameplayInputReader input;
        private ThirdPersonCameraRig rig;
        private ThirdPersonOrbitSettings profile;
        private CameraPauseView menu;
        private bool configured,bound,hasFocus,paused,ready,ownsActorBlock,ownsClock;
        private int acquisitionFrames=2;
        private float previousTimeScale;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisible;
        private EventSystem navigationSystem;
        private bool ownsNavigation,previousNavigation;
        public ThirdPersonOrbitSettings Settings=>profile;
        public ThirdPersonCameraRig Rig=>rig;
        public bool HasApplicationFocus=>hasFocus;
        public bool IsPaused=>paused;
        public bool WorldControlReady=>ready&&!paused&&actor!=null&&!actor.InputSuspended;
        public bool CursorCaptured=>Cursor.lockState==CursorLockMode.Locked&&!Cursor.visible;
        public bool HasModal=>FindAnyObjectByType<CharacterCreatorView>()!=null||FindAnyObjectByType<WeaponArsenalView>()!=null||FindAnyObjectByType<EdrathOptionsView>()!=null||FindAnyObjectByType<Edrath.Learning.PlayerGuideView>()!=null;
        public bool CanOpenCharacterMenus=>actor!=null&&!(actor.GetComponent<CharacterActions>()?.Busy??false)&&(actor.GetComponent<CharacterVitals>()?.Alive??true);
        public event System.Action<bool> FocusChanged;
        public void Configure(ProtagonistController subject,GameplayInputReader reader,ThirdPersonCameraRig camera,ThirdPersonOrbitSettings settings)
        {
            if(subject==null||reader==null||camera==null||settings==null)throw new System.ArgumentNullException(nameof(settings));settings.Validate();
            if(reader.RuntimeActions==null||camera.Output==null)throw new System.InvalidOperationException("Bind the existing reader and camera before configuring orbit.");
            if(configured)ReleaseControl();if(profile!=null)Destroy(profile);
            actor=subject;input=reader;rig=camera;profile=Instantiate(settings);profile.name=settings.name+" (runtime)";
            Edrath.Learning.LearningPreferences.ApplyCamera(profile);
            previousCursorLock=Cursor.lockState;previousCursorVisible=Cursor.visible;hasFocus=Application.isFocused;configured=true;Bind();
            input.SetGameplayBlocked(true);rig.ConfigureOrbit(profile);OnModeChanged();
        }
        private void Bind(){if(configured&&!bound&&rig!=null){rig.ModeChanged+=OnModeChanged;bound=true;}}
        private void OnEnable(){if(configured){Bind();OnModeChanged();}}
        private void OnDisable()=>ReleaseControl();
        private void OnDestroy(){ReleaseControl();if(profile!=null)Destroy(profile);}
        private void OnModeChanged()
        {
            if(!configured||input==null||rig==null||actor==null)return;
            bool free=rig.IsFreeOrbit;actor.ContinuousCameraMovement=free;input.SetCameraLookEnabled(free);
            ready=false;acquisitionFrames=2;input.DiscardPendingGameplay();
        }
        private void Update()=>TickControl();
        public void TickControl()
        {
            if(!configured||actor==null||input==null||rig==null)return;
            if(!actor.gameObject.activeInHierarchy){paused=ready=false;CloseMenu();SetActorBlock(false);SetClockPaused(false);SetNavigationBlocked(false);input.SetGameplayBlocked(false);input.SetCameraLookEnabled(false);FreeCursor();return;}
            // A cinematic/transition may suspend the motor independently. Never
            // acquire and later release a suspension that belongs to that system.
            if(!paused&&!ownsActorBlock&&actor.InputSuspended){ready=false;acquisitionFrames=2;input.SetGameplayBlocked(true);rig.QueueOrbitInput(Vector2.zero,false);SetNavigationBlocked(false);FreeCursor();return;}
            bool free=rig.IsFreeOrbit;
            if(input.CameraLookEnabled!=free)input.SetCameraLookEnabled(free);
            actor.ContinuousCameraMovement=free;
            bool modal=HasModal;
            if(input.ConsumeCameraMenuPressed()&&!modal){if(paused)ResumeWorld();else PauseWorld();}
            if(free&&!hasFocus&&!modal&&!paused)PauseWorld();
            if(paused&&menu==null)menu=CameraPauseView.Open(this);
            bool blocked=paused||free&&(!hasFocus||modal);
            SetClockPaused(paused||free&&modal);
            if(blocked){
                ready=false;acquisitionFrames=2;SetActorBlock(true);input.SetGameplayBlocked(true);rig.QueueOrbitInput(Vector2.zero,false);SetNavigationBlocked(false);FreeCursor();return;
            }
            if(!free){ready=true;SetActorBlock(false);input.SetGameplayBlocked(false);SetNavigationBlocked(false);FreeCursor();return;}
            SetNavigationBlocked(true);
            Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
            if(!ready){
                SetActorBlock(true);input.SetGameplayBlocked(true);rig.QueueOrbitInput(Vector2.zero,false);
                if(--acquisitionFrames<=0){ready=true;input.SetGameplayBlocked(false);SetActorBlock(false);}return;
            }
            SetActorBlock(false);input.SetGameplayBlocked(false);
            var look=input.CameraLook;var degrees=CameraOrbitPose.LookDegrees(look.MousePixels,look.Stick,Mathf.Max(0,Time.unscaledDeltaTime),profile);
            rig.QueueOrbitInput(degrees,actor.InputSource!=null&&actor.InputSource.Frame.Move.sqrMagnitude>.0001f);
        }
        private void SetActorBlock(bool value)
        {
            if(actor==null)return;
            if(value){
                if(!ownsActorBlock){actor.ResetIntent();actor.GetComponent<CharacterActions>()?.CancelCharge(Time.time);if(rig!=null)rig.HoldOrbit();}
                ownsActorBlock=true;actor.InputSuspended=true;
            }else if(ownsActorBlock){if(!HasModal){actor.InputSuspended=false;actor.ResetIntent();}ownsActorBlock=false;}
        }
        private void SetClockPaused(bool value)
        {
            if(value&&!ownsClock){previousTimeScale=Time.timeScale;Time.timeScale=0;ownsClock=true;}
            else if(!value&&ownsClock){if(Time.timeScale==0)Time.timeScale=previousTimeScale;ownsClock=false;}
        }
        private static void FreeCursor(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
        private void SetNavigationBlocked(bool value)
        {
            if(ownsNavigation&&(!value||navigationSystem!=EventSystem.current)){
                if(navigationSystem!=null)navigationSystem.sendNavigationEvents=previousNavigation;
                ownsNavigation=false;navigationSystem=null;
            }
            if(value&&!ownsNavigation&&EventSystem.current!=null){
                navigationSystem=EventSystem.current;previousNavigation=navigationSystem.sendNavigationEvents;
                ownsNavigation=true;navigationSystem.sendNavigationEvents=false;
            }
        }
        public void PauseWorld()
        {
            if(!configured||actor==null||!actor.gameObject.activeInHierarchy)return;
            paused=true;ready=false;acquisitionFrames=2;SetActorBlock(true);input.SetGameplayBlocked(true);SetClockPaused(true);SetNavigationBlocked(false);FreeCursor();
            if(menu==null)menu=CameraPauseView.Open(this);
        }
        public void ResumeWorld()
        {
            if(!configured||rig.IsFreeOrbit&&!hasFocus)return;
            paused=false;ready=false;acquisitionFrames=2;CloseMenu();input.DiscardPendingGameplay();SetClockPaused(rig.IsFreeOrbit&&HasModal);
        }
        public void ApplyApplicationFocus(bool value)
        {
            bool changed=hasFocus!=value;hasFocus=value;
            if(configured&&rig!=null&&rig.IsFreeOrbit&&!value){
                if(!HasModal)PauseWorld();else{ready=false;acquisitionFrames=2;SetActorBlock(true);input.SetGameplayBlocked(true);SetClockPaused(true);SetNavigationBlocked(false);FreeCursor();}
            }
            if(changed)FocusChanged?.Invoke(value);
        }
        private void OnApplicationFocus(bool value)=>ApplyApplicationFocus(value);
        private void OnApplicationPause(bool value)=>ApplyApplicationFocus(!value&&Application.isFocused);
        public void UsePreviousMode(bool resume=true){rig.UseAutomaticFollow();if(resume)ResumeWorld();}
        public void UseFreeMode(bool resume=false){rig.UseFreeOrbit();if(resume)ResumeWorld();}
        public void UseLegacyMode(){rig.UseLegacy();}
        public void OpenAppearance()=>OpenExistingInterface(()=>GetComponent<CharacterPrototypeHud>()?.OpenAppearance());
        public void OpenArsenal()=>OpenExistingInterface(()=>GetComponent<WeaponPrototypeHud>()?.OpenArsenal());
        private void OpenExistingInterface(System.Action open)
        {
            if(!CanOpenCharacterMenus||HasModal)return;
            paused=false;CloseMenu();ready=false;acquisitionFrames=2;input.SetGameplayBlocked(true);actor.InputSuspended=false;open();
            if(!HasModal){paused=true;menu=CameraPauseView.Open(this);}
        }
        public void OpenCampaignPage(Edrath.UI.ICampaignPage page)
        {
            if(!paused||HasModal||!CanOpenCharacterMenus||!ownsActorBlock||page==null)return;
            // Transfer directly to the existing panel, without a gameplay update in between.
            SetClockPaused(false);
            SetActorBlock(false);
            input.DiscardPendingGameplay();
            if(!page.OpenPage()){
                SetActorBlock(true);
                SetClockPaused(true);
                return;
            }
            paused=false;
            CloseMenu();
        }
        public void ReturnToMenu()
        {
            var boot=Bootstrap.Instance;if(boot==null||boot.Scenes.IsLoading)return;
            paused=false;CloseMenu();SetClockPaused(false);FreeCursor();boot.Scenes.TryLoadMenu();
        }
        private void CloseMenu(){if(menu!=null){var root=menu.gameObject;menu=null;Destroy(root);}}
        private void ReleaseControl()
        {
            if(!configured)return;
            if(bound&&rig!=null)rig.ModeChanged-=OnModeChanged;bound=false;
            CloseMenu();paused=ready=false;SetClockPaused(false);SetActorBlock(false);SetNavigationBlocked(false);
            if(actor!=null)actor.ContinuousCameraMovement=false;
            if(input!=null){input.SetCameraLookEnabled(false);input.SetGameplayBlocked(false);input.DiscardPendingGameplay();}
            if(rig!=null)rig.QueueOrbitInput(Vector2.zero,false);
            Cursor.lockState=previousCursorLock;Cursor.visible=previousCursorVisible;
        }
    }
}
