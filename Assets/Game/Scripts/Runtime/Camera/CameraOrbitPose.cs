using System;
using UnityEngine;

namespace Edrath.CameraSystem
{
    // Plain angular intent; no Transform, device access or actor movement ownership.
    public sealed class CameraOrbitPose
    {
        public float Yaw {get;private set;}
        public float Pitch {get;private set;}
        private float lastLook;
        private static void Finite(float value){if(float.IsNaN(value)||float.IsInfinity(value))throw new ArgumentOutOfRangeException(nameof(value));}
        public static Vector2 LookDegrees(Vector2 mousePixels,Vector2 stick,float deltaTime,ThirdPersonOrbitSettings profile)
        {
            Finite(mousePixels.x);Finite(mousePixels.y);Finite(stick.x);Finite(stick.y);Finite(deltaTime);
            if(deltaTime<0)throw new ArgumentOutOfRangeException(nameof(deltaTime));
            stick=Vector2.ClampMagnitude(stick,1);
            var result=Vector2.Scale(mousePixels,profile.MouseSensitivity)+Vector2.Scale(stick,profile.StickSpeed)*deltaTime;
            result.y*=profile.InvertY?1:-1;
            result.x=Mathf.Clamp(result.x,-profile.MaximumInputDegreesPerFrame,profile.MaximumInputDegreesPerFrame);
            result.y=Mathf.Clamp(result.y,-profile.MaximumInputDegreesPerFrame,profile.MaximumInputDegreesPerFrame);
            return result;
        }
        public void Reset(float yaw,float pitch,float now,ThirdPersonOrbitSettings profile)
        {
            profile.Validate();Finite(yaw);Finite(pitch);Finite(now);
            Yaw=Mathf.DeltaAngle(0,yaw);Pitch=Mathf.Clamp(pitch,profile.MinimumPitch,profile.MaximumPitch);lastLook=now;
        }
        public void Step(Vector2 degrees,float subjectYaw,bool moving,float deltaTime,float now,ThirdPersonOrbitSettings profile)
        {
            Finite(degrees.x);Finite(degrees.y);Finite(subjectYaw);Finite(deltaTime);Finite(now);
            if(deltaTime<0)throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if(deltaTime==0)return;
            if(degrees.sqrMagnitude>.000001f){Yaw=Mathf.DeltaAngle(0,Yaw+degrees.x);Pitch=Mathf.Clamp(Pitch+degrees.y,profile.MinimumPitch,profile.MaximumPitch);lastLook=now;}
            else if(profile.Recenter&&moving&&now-lastLook>=profile.RecenterDelay)Yaw=Mathf.DeltaAngle(0,Mathf.MoveTowardsAngle(Yaw,subjectYaw,profile.RecenterSpeed*deltaTime));
        }
    }
}
