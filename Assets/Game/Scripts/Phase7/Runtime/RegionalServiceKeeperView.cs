using Edrath.Character;
using Edrath.ArtTests;
using UnityEngine;
namespace Edrath.Veldrath
{
    // Independent authored role bank, using the existing eight-view Pixel Art pipeline.
    public sealed class RegionalServiceKeeperView:MonoBehaviour
    {
        public ActorDirectionalArt Art;public SpriteRenderer Body;public Camera View;int direction;
        Edrath.Phase6.InventoryWorldSource source;VeldrathWorldDirector world;
        public bool Serving{get;private set;}
        void LateUpdate()
        {
            if(Art==null||Body==null||View==null)return;var toward=Vector3.ProjectOnPlane(View.transform.position-transform.position,Vector3.up);
            if(toward.sqrMagnitude>.001f)direction=PixelMotionAvatar.ResolveDirectionIndex(Vector3.SignedAngle(transform.forward,toward,Vector3.up),direction,4);
            if(source==null)source=GetComponentInParent<Edrath.Phase6.InventoryWorldSource>();
            if(world==null)world=FindAnyObjectByType<VeldrathWorldDirector>();
            if(Time.timeScale<=0)return;
            Serving=source!=null&&world!=null&&world.Host.Stations!=null&&world.Host.Stations.Source==source&&world.Host.Panel.IsOpen;
            if(world!=null){var to=Vector3.ProjectOnPlane(world.Host.Actor.transform.position-transform.position,Vector3.up);if(to.sqrMagnitude<16&&to.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(to),Time.deltaTime*90);}
            // Use the retained eight-pose service art: breathing, handling goods, serving.
            int pose=Serving?4+(int)(Time.time*2)%2:Time.time%13>9?2+(int)(Time.time*1.6f)%2:(int)(Time.time*1.5f)%2;
            Body.sprite=Art.Frame(pose,direction);
        }
    }
}
