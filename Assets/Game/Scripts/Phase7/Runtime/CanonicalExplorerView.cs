using Edrath.Character;
using Edrath.ArtTests;
using UnityEngine;
namespace Edrath.Veldrath
{
    [DefaultExecutionOrder(330)] public sealed class CanonicalExplorerView:MonoBehaviour
    {
        public CanonicalVeldrathDirector World;
        public ActorDirectionalArt Art;
        public SpriteRenderer Body;
        public Transform Roots;
        public Camera Camera;
        int direction;
        void LateUpdate()
        {
            if(World==null||Art==null||Camera==null)return;
            Vector3 toward=Vector3.ProjectOnPlane(Camera.transform.position-transform.position,Vector3.up);
            if(toward.sqrMagnitude>.001f)direction=PixelMotionAvatar.ResolveDirectionIndex(Vector3.SignedAngle(transform.forward,toward,Vector3.up),direction,4);
            int row=World.Facts.explorerFreed?(World.DialogueOpen?5:(int)(Time.time*1.7f)%2):4;
            Body.sprite=Art.Frame(row,direction);if(Roots!=null)Roots.gameObject.SetActive(!World.Facts.explorerFreed);
        }
    }
}
