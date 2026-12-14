using UnityEngine;

namespace Edrath.Player
{
    // Capture once per held gesture: auto-recentering must not rotate the input's own basis.
    public sealed class CameraRelativeMoveFrame
    {
        private bool active;
        private Vector3 forward=Vector3.forward,right=Vector3.right;
        public bool Active => active;
        public Vector3 Forward => forward;
        public bool Continuous {get;set;}
        public void Reset() {active=false;}
        public Vector3 Resolve(Vector2 move,Transform view)
        {
            move=Vector2.ClampMagnitude(move,1);
            if(move.sqrMagnitude<.000001f){active=false;return Vector3.zero;}
            if(!active||Continuous){
                forward=view==null?Vector3.forward:Vector3.ProjectOnPlane(view.forward,Vector3.up);
                if(forward.sqrMagnitude<.0001f)forward=view==null?Vector3.forward:Vector3.ProjectOnPlane(view.up,Vector3.up);
                if(forward.sqrMagnitude<.0001f)forward=Vector3.forward;
                forward.Normalize();right=Vector3.Cross(Vector3.up,forward).normalized;active=true;
            }
            return Vector3.ClampMagnitude(forward*move.y+right*move.x,1);
        }
    }
}
