using System;
using UnityEngine;

namespace Edrath.Player
{
    [DisallowMultipleComponent,RequireComponent(typeof(CharacterController))]
    public sealed class CharacterMotor3D : MonoBehaviour
    {
        private CharacterController capsule;
        private PlayerMovementSettings settings;
        private readonly RaycastHit[] hits=new RaycastHit[32];
        public bool Grounded {get;private set;}
        public Vector3 GroundNormal {get;private set;}=Vector3.up;
        public float GroundGap {get;private set;}
        public Vector3 Velocity {get;private set;}
        public CollisionFlags Collisions {get;private set;}
        public CharacterController Capsule => capsule!=null?capsule:(capsule=GetComponent<CharacterController>());

        public void Configure(PlayerMovementSettings profile)
        {
            if(profile==null)throw new ArgumentNullException(nameof(profile));profile.Validate();settings=profile;
            Capsule.radius=profile.Radius;Capsule.height=profile.Height;Capsule.center=Vector3.up*(profile.Height/2);
            Capsule.skinWidth=profile.SkinWidth;Capsule.slopeLimit=profile.SlopeLimit;
            Capsule.stepOffset=profile.StepHeight;Capsule.minMoveDistance=0;
            ProbeGround(false);
        }
        public void Teleport(Vector3 position,Quaternion rotation)
        {
            bool enabledBefore=Capsule.enabled;Capsule.enabled=false;
            transform.SetPositionAndRotation(position,Quaternion.Euler(0,rotation.eulerAngles.y,0));
            Capsule.enabled=enabledBefore;Velocity=Vector3.zero;Grounded=false;
            if(settings!=null&&enabledBefore)ProbeGround(false);
        }
        public void ProbeGround(bool allowSnap)
        {
            if(settings==null||!Capsule.enabled)return;
            float radius=Mathf.Max(.01f,Capsule.radius-Capsule.skinWidth);
            var origin=transform.TransformPoint(Capsule.center)-Vector3.up*(Capsule.height/2-Capsule.radius);
            float reach=allowSnap?settings.GroundSnapDistance:settings.GroundTolerance;
            float distance=Capsule.skinWidth/Mathf.Max(.2f,Mathf.Cos(Capsule.slopeLimit*Mathf.Deg2Rad))+reach+.01f;
            int count=Physics.SphereCastNonAlloc(origin,radius,Vector3.down,hits,distance,settings.GroundLayers,QueryTriggerInteraction.Ignore);
            var candidates=count==hits.Length?Physics.SphereCastAll(origin,radius,Vector3.down,distance,settings.GroundLayers,QueryTriggerInteraction.Ignore):hits;
            int length=count==hits.Length?candidates.Length:count;
            Grounded=false;GroundNormal=Vector3.up;GroundGap=float.PositiveInfinity;float closest=float.PositiveInfinity;
            for(int i=0;i<length;i++){
                var hit=candidates[i];if(hit.collider==null||hit.collider.transform.IsChildOf(transform))continue;
                var normal=hit.normal;
                if(hit.collider.Raycast(new Ray(origin+Vector3.up*(Capsule.skinWidth+.02f),Vector3.down),out var face,radius+reach+.2f))normal=face.normal;
                else if(hit.distance>.0001f&&hit.collider.Raycast(new Ray(hit.point+Vector3.up*.025f,Vector3.down),out face,.12f))normal=face.normal;
                else if(hit.distance<=.0001f)continue; // An initial overlap alone is not evidence of a supporting floor.
                if(normal.y<=.05f||Vector3.Angle(normal,Vector3.up)>Capsule.slopeLimit+.1f)continue;
                float gap=hit.distance-Capsule.skinWidth/normal.y;
                if(gap>reach+.008f||gap< -Capsule.skinWidth-.025f||hit.distance>=closest)continue;
                closest=hit.distance;Grounded=true;GroundNormal=normal;GroundGap=gap;
            }
        }
        // This is the only regular writer of the actor pose. Exactly one CC.Move per simulation step.
        public void Move(Vector3 planarVelocity,float verticalDisplacement,Vector3 facing,float turnSpeed,float dt)
        {
            if(settings==null||dt<=0||!Capsule.enabled)return;
            bool wasGrounded=Grounded;ProbeGround(wasGrounded);
            var motion=planarVelocity*dt;
            if(Grounded){
                if(planarVelocity.sqrMagnitude>.00001f)motion=Vector3.ProjectOnPlane(planarVelocity,GroundNormal).normalized*planarVelocity.magnitude*dt;
                motion-=Vector3.up*Mathf.Clamp(GroundGap,0,settings.GroundSnapDistance);
            }
            motion+=Vector3.up*verticalDisplacement;
            if(facing.sqrMagnitude>.000001f)
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(Vector3.ProjectOnPlane(facing,Vector3.up)),turnSpeed*dt);
            Capsule.stepOffset=Grounded?settings.StepHeight:0;
            var previous=transform.position;Collisions=Capsule.Move(motion);Velocity=(transform.position-previous)/dt;
            ProbeGround(wasGrounded);
        }
    }
}
