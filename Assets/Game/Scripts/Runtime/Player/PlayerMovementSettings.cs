using System;
using UnityEngine;

namespace Edrath.Player
{
    [CreateAssetMenu(menuName="Edrath/Player/Movement Settings")]
    public sealed class PlayerMovementSettings : ScriptableObject
    {
        [Header("Provisional physical dimensions, not final appearance")]
        [Min(.5f)] public float Height=1.8f;
        [Min(.1f)] public float Radius=.4f;
        [Min(.005f)] public float SkinWidth=.04f;
        [Range(0,70)] public float SlopeLimit=45;
        [Min(0)] public float StepHeight=.2f;
        [Min(.01f)] public float GroundTolerance=.055f;
        [Min(0)] public float GroundSnapDistance=.15f;
        public LayerMask GroundLayers=Physics.DefaultRaycastLayers;
        [Header("Technical test values; no RPG attributes")]
        [Min(.1f)] public float MoveSpeed=4;
        [Min(.1f)] public float Acceleration=14;
        [Min(.1f)] public float Deceleration=18;
        [Min(1)] public float TurnSpeed=540;
        [Min(.1f)] public float Gravity=20;
        [Min(.1f)] public float MaximumFallSpeed=35;
        public void Validate()
        {
            foreach(float n in new[]{Height,Radius,SkinWidth,SlopeLimit,StepHeight,GroundTolerance,GroundSnapDistance,
                MoveSpeed,Acceleration,Deceleration,TurnSpeed,Gravity,MaximumFallSpeed})
                if(float.IsNaN(n)||float.IsInfinity(n))throw new ArgumentException("Movement settings must be finite.");
            if(Radius<=0||Height<2*Radius||SkinWidth<=0||SkinWidth>=Radius||StepHeight<0||StepHeight>=Height||
                GroundTolerance<=0||GroundSnapDistance<0||GroundSnapDistance>StepHeight||SlopeLimit<0||SlopeLimit>70||
                MoveSpeed<=0||Acceleration<=0||Deceleration<=0||TurnSpeed<=0||Gravity<=0||MaximumFallSpeed<=0)
                throw new ArgumentException("Invalid capsule or movement metrics.");
        }
    }
}
