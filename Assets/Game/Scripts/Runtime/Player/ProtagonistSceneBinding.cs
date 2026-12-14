using Edrath.CameraSystem;
using Edrath.ArtTests;
using Edrath.InputSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Edrath.Player
{
    // Scene composition only. No input polling, services, movement rules or save format here.
    public sealed class ProtagonistSceneBinding : MonoBehaviour
    {
        [SerializeField] private ProtagonistController player;
        [SerializeField] private GameplayInputReader input;
        [SerializeField] private ThirdPersonCameraRig cameraRig;
        [SerializeField] private OrthographicFollowRig legacy;
        [SerializeField] private ThirdPersonOrbitSettings orbitProfile;
        [SerializeField] private Button resetButton,cameraButton;
        private Vector3 spawn;
        private Quaternion facing;
        public ProtagonistController Player => player;
        public ThirdPersonCameraRig CameraRig => cameraRig;
        public ThirdPersonOrbitControl OrbitControl {get;private set;}
        public void ConfigureOrbitProfile(ThirdPersonOrbitSettings profile)
        {
            if(profile==null)throw new System.ArgumentNullException(nameof(profile));profile.Validate();orbitProfile=profile;
            if(!Application.isPlaying)return;
            OrbitControl=GetComponent<ThirdPersonOrbitControl>();if(OrbitControl==null)OrbitControl=gameObject.AddComponent<ThirdPersonOrbitControl>();
            OrbitControl.Configure(player,input,cameraRig,profile);
        }
        private void Start()
        {
            spawn=player.transform.position;facing=player.transform.rotation;
            player.BindInput(input,cameraRig.Output.transform);
            bool perspective=cameraRig.enabled;
            legacy.Bind(player.CameraReference);cameraRig.Bind(player.CameraReference);
            var pixelMotion=player.GetComponent<PixelMotionAvatar>();
            if(pixelMotion!=null)pixelMotion.BindView(cameraRig.Output);
            if(perspective)cameraRig.UsePerspective();else cameraRig.UseLegacy();
            if(orbitProfile!=null)ConfigureOrbitProfile(orbitProfile);
            if(resetButton!=null)resetButton.onClick.AddListener(ResetTrial);
            if(cameraButton!=null)cameraButton.onClick.AddListener(ToggleCamera);
        }
        public void ResetTrial() {player.GetComponent<Edrath.Character.CharacterVitals>()?.RestoreAtRest();player.Teleport(spawn,facing);cameraRig.SnapToTarget();}
        public void ToggleCamera() {if(cameraRig.enabled)cameraRig.UseLegacy();else cameraRig.UsePerspective();}
        private void OnDestroy()
        {
            if(resetButton!=null)resetButton.onClick.RemoveListener(ResetTrial);
            if(cameraButton!=null)cameraButton.onClick.RemoveListener(ToggleCamera);
        }
    }
}
