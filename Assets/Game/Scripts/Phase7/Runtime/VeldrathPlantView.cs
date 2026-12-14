using UnityEngine;
namespace Edrath.Veldrath
{
    // Presentation only; the gameplay root and its independent collider never turn or sway.
    [DefaultExecutionOrder(450),DisallowMultipleComponent]
    public sealed class VeldrathPlantView:MonoBehaviour
    {
        public SpriteRenderer Surface;
        public bool GroundAligned;
        public float CullDistance=50;
        Camera view;int sampleOffset;
        void Awake(){sampleOffset=GetEntityId().GetHashCode()&7;}
        public void Bind(Camera camera){view=camera;Present();}
        void LateUpdate(){if(view==null)view=Camera.main;Present();}
        public void Present()
        {
            if(Surface==null||view==null)return;
            if((Time.frameCount+sampleOffset)%8==0)Surface.enabled=(view.transform.position-transform.position).sqrMagnitude<CullDistance*CullDistance;
            if(GroundAligned||!Surface.enabled)return;
            var toward=Vector3.ProjectOnPlane(view.transform.position-Surface.transform.position,Vector3.up);
            if(toward.sqrMagnitude>.001f)Surface.transform.rotation=Quaternion.LookRotation(toward,Vector3.up)*Quaternion.Euler(0,180,0);
        }
    }
}
