using UnityEngine;

namespace Edrath.Player
{
    public sealed class ProtagonistPresentation : MonoBehaviour
    {
        [SerializeField] private Transform modelRoot,placeholder,directionMarker,cameraReference;
        public Transform ModelRoot => modelRoot;
        public Transform CameraReference => cameraReference;
        public void Configure(Transform model,Transform temporary,Transform front,Transform reference,PlayerMovementSettings settings)
        {modelRoot=model;placeholder=temporary;directionMarker=front;cameraReference=reference;Apply(settings);}
        public void Apply(PlayerMovementSettings settings)
        {
            if(settings==null)return;
            if(placeholder!=null){placeholder.localPosition=Vector3.up*(settings.Height/2);placeholder.localScale=new Vector3(2*settings.Radius,settings.Height/2,2*settings.Radius);}
            if(directionMarker!=null){directionMarker.localPosition=new Vector3(0,settings.Height*.65f,settings.Radius+.025f);directionMarker.localScale=new Vector3(.25f,settings.Height*.16f,.06f);}
            // The camera adapter already adds its own pivot height; this reference is at the feet.
            if(cameraReference!=null)cameraReference.localPosition=Vector3.zero;
        }
    }
}
