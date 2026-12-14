using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.InputSystem;
using Edrath.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Edrath.Prologue
{
    // Scene composition for the pre-Mandate explorer. The existing motor owns all motion.
    public sealed class PrologueExplorationBinding:MonoBehaviour
    {
        [SerializeField] ProtagonistController player;
        [SerializeField] GameplayInputReader input;
        [SerializeField] InputActionAsset actions;
        [SerializeField] Camera view;
        [SerializeField] ThirdPersonCameraRig cameraRig;
        public ThirdPersonOrbitControl OrbitControl{get;private set;}
        public ProtagonistController Player=>player;
        public GameplayInputReader Input=>input;
        public Camera View=>view;
        public ThirdPersonCameraRig CameraRig=>cameraRig;
        public bool Ready{get;private set;}
        public void Configure(ProtagonistController actor,GameplayInputReader reader,InputActionAsset source,Camera camera,ThirdPersonCameraRig rig)
        {player=actor;input=reader;actions=source;view=camera;cameraRig=rig;}
        void Start()
        {
            input.Initialize(actions,player.transform,view);
            player.BindInput(input,view.transform);
            player.GetComponent<PixelMotionAvatar>().BindView(view);
            cameraRig.Bind(player.CameraReference);
            // Existing scene bundles predate the serialized profile connection.
            // The canonical defaults keep those scenes fully controllable too.
            var profile=ScriptableObject.CreateInstance<ThirdPersonOrbitSettings>();
            OrbitControl=GetComponent<ThirdPersonOrbitControl>()??gameObject.AddComponent<ThirdPersonOrbitControl>();
            OrbitControl.Configure(player,input,cameraRig,profile);
            Destroy(profile);
            if(PrologueTransitionHost.InProgress){player.InputSuspended=true;input.SetGameplayBlocked(true);}
            Ready=true;
        }
        void OnDestroy(){Ready=false;}
    }
}
