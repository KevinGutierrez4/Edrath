using System;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed class PollenHazardProfile:ScriptableObject
    {
        public float PoisonDamagePerTick=3,PoisonSeconds=1.5f,RefreshSeconds=.75f;
        public float SectorWarningSeconds=1.3f,SectorActiveSeconds=5.5f;
        public void Validate()
        {
            foreach(float v in new[]{PoisonDamagePerTick,PoisonSeconds,RefreshSeconds,SectorWarningSeconds,SectorActiveSeconds})
                if(!float.IsFinite(v)||v<=0)throw new ArgumentException("Positive finite pollen P0 values required.");
            if(PoisonSeconds<=1||RefreshSeconds>=PoisonSeconds||SectorWarningSeconds<.5f||SectorActiveSeconds<1)
                throw new ArgumentException("Pollen requires a real tick window, bounded refresh and legible warning.");
        }
    }
}
