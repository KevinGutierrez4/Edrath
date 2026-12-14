using System;
using UnityEngine;

namespace Edrath.CameraSystem
{
    [CreateAssetMenu(menuName="Edrath/Camera/Free Orbit Settings")]
    public sealed class ThirdPersonOrbitSettings : ScriptableObject
    {
        [Header("Look: mouse degrees/pixel, stick degrees/second")]
        public Vector2 MouseSensitivity=new Vector2(.12f,.12f);
        public Vector2 StickSpeed=new Vector2(140,110);
        public bool InvertY;
        [Range(1,170)] public float MaximumInputDegreesPerFrame=90;
        [Header("Framing; the previous camera profile stays intact")]
        [Range(2,12)] public float Distance=6;
        [Range(.5f,5)] public float Height=2.8f;
        [Range(-35,65)] public float InitialPitch=17;
        [Range(-35,0)] public float MinimumPitch=-8;
        [Range(5,65)] public float MaximumPitch=40;
        [Min(.01f)] public float RotationSmoothTime=.08f;
        [Min(1)] public float MaximumRotationSpeed=360;
        [Min(0)] public float FollowDamping=.18f;
        [Min(.01f)] public float FramingSmoothTime=.18f;
        [Min(0)] public float ObstacleRecoveryDamping=.8f;
        [Header("Optional: never force recentering during exploration")]
        public bool Recenter;
        [Min(0)] public float RecenterDelay=2;
        [Min(1)] public float RecenterSpeed=90;
        public void Validate()
        {
            void Range(float value,float minimum,float maximum,string name){if(float.IsNaN(value)||float.IsInfinity(value)||value<minimum||value>maximum)throw new ArgumentOutOfRangeException(name);}
            Range(MouseSensitivity.x,.001f,2,nameof(MouseSensitivity));Range(MouseSensitivity.y,.001f,2,nameof(MouseSensitivity));
            Range(StickSpeed.x,1,720,nameof(StickSpeed));Range(StickSpeed.y,1,720,nameof(StickSpeed));
            Range(MaximumInputDegreesPerFrame,1,170,nameof(MaximumInputDegreesPerFrame));
            Range(Distance,2,12,nameof(Distance));Range(Height,.5f,5,nameof(Height));
            Range(MinimumPitch,-35,0,nameof(MinimumPitch));Range(MaximumPitch,5,65,nameof(MaximumPitch));
            Range(InitialPitch,MinimumPitch,MaximumPitch,nameof(InitialPitch));
            Range(RotationSmoothTime,.01f,2,nameof(RotationSmoothTime));Range(MaximumRotationSpeed,1,1440,nameof(MaximumRotationSpeed));
            Range(FollowDamping,0,3,nameof(FollowDamping));Range(FramingSmoothTime,.01f,3,nameof(FramingSmoothTime));
            Range(ObstacleRecoveryDamping,0,3,nameof(ObstacleRecoveryDamping));Range(RecenterDelay,0,30,nameof(RecenterDelay));Range(RecenterSpeed,1,720,nameof(RecenterSpeed));
        }
    }
}
