using UnityEngine;

namespace Edrath.ArtTests
{
    // Presentation clock only. In particular an attack, dodge or teleport cannot
    // advance an invisible walking cycle and change the supporting leg on return.
    public sealed class PixelLocomotionClock
    {
        public float StridePhase { get; private set; }
        public float IdlePhase { get; private set; }
        public float StrideMeters { get; private set; }
        private bool idle=true;
        public static float ValidTravel(float distance,float dt,float planarSpeed,float teleportLimit)
        {
            if(dt<=0||distance<0||float.IsNaN(distance)||float.IsInfinity(distance))return 0;
            // Scene setup and external correction must not become a hidden stride.
            float plausible=Mathf.Max(.02f,Mathf.Max(0,planarSpeed)*dt*2+.02f);
            return distance<=Mathf.Min(teleportLimit,plausible)?distance:0;
        }
        public float Advance(PixelGait gait,float distance,float dt,bool actionActive,float targetStride)
        {
            if(dt<=0)return gait==PixelGait.Idle?IdlePhase:StridePhase;
            if(actionActive)return gait==PixelGait.Idle?IdlePhase:StridePhase;
            if(gait==PixelGait.Idle){
                if(!idle)IdlePhase=0;
                IdlePhase=Mathf.Repeat(IdlePhase+dt*.625f,1);idle=true;return IdlePhase;
            }
            idle=false;
            targetStride=Mathf.Max(.25f,targetStride);
            if(StrideMeters<=0)StrideMeters=targetStride;
            else StrideMeters=Mathf.Lerp(StrideMeters,targetStride,1-Mathf.Exp(-dt/.12f));
            StridePhase=Mathf.Repeat(StridePhase+Mathf.Max(0,distance)/StrideMeters,1);
            return StridePhase;
        }
    }
}
