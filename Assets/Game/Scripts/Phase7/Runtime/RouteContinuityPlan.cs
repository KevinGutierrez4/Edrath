using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Veldrath
{
    public static class RouteContinuityPlan
    {
        public readonly struct Detail
        {
            public readonly int Layer;public readonly float Distance,Lateral,Scale,Yaw;
            public Detail(int layer,float distance,float lateral,float scale,float yaw){Layer=layer;Distance=distance;Lateral=lateral;Scale=scale;Yaw=yaw;}
        }
        public static Detail[] Create(float length)
        {
            if(!float.IsFinite(length)||length<100||length>1200)throw new ArgumentException("Bounded existing approach required.");
            var result=new List<Detail>();int station=0;
            for(float distance=48;distance<length-18;distance+=12,station++)
            {
                float progress=distance/length;
                foreach(int side in new[]{-1,1})
                {
                    // Groups rather than a uniform fence; deterministic without touching Unity's random state.
                    for(int blade=0;blade<4;blade++)result.Add(new Detail(blade==0&&progress<.65f?1:0,distance+Mathf.Sin(station*2.3f+blade)*2,side*(5.2f+blade*.72f+.4f*Mathf.Sin(station)),.7f+blade*.13f,0));
                    if(progress>.4f&&station%2==0)result.Add(new Detail(2,distance+2,side*7.4f,.65f+progress*.35f,station*31));
                    if(progress>.65f)result.Add(new Detail(3,distance-2,side*(6.5f+.8f*Mathf.Sin(station)),.45f+progress*.4f,station*57));
                }
            }
            if(result.Count>900)throw new ArgumentException("Continuity instance budget exceeded.");
            return result.ToArray();
        }
    }
}
