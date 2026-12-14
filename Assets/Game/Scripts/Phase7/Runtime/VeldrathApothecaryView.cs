using Edrath.ArtTests;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Veldrath
{
    [DefaultExecutionOrder(330)]public sealed class VeldrathApothecaryView:MonoBehaviour
    {
        public CanonicalVeldrathDirector World;public ActorDirectionalArt Art;public SpriteRenderer Body;public Camera Camera;int direction;
        void LateUpdate()
        {
            if(World==null||Art==null||Body==null||Camera==null)return;
            var toward=Vector3.ProjectOnPlane(Camera.transform.position-transform.position,Vector3.up);
            if(toward.sqrMagnitude>.001f)direction=PixelMotionAvatar.ResolveDirectionIndex(Vector3.SignedAngle(transform.forward,toward,Vector3.up),direction,4);
            Body.sprite=Art.Frame(World.ApothecaryTalking?4+(int)(Time.time*2)%2:0,direction);
        }
    }
}
