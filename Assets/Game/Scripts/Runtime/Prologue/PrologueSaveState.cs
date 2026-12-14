using System;
using UnityEngine;

namespace Edrath.Prologue
{
    [Serializable] public sealed class PrologueSaveState
    {
        public int version=1,stage,examinedMask;
        public bool mechanismActivated,hasPosition;
        // Optional additive flag: historical saves default false and retain their original spawn.
        public bool cityArrivalSeen;
        // Only the immediate arrival save uses the city landing. Ordinary rests clear this marker.
        public bool cityArrivalCheckpoint;
        public Vector3 position;
        public PrologueSaveState Copy() { Validate();return (PrologueSaveState)MemberwiseClone(); }
        public void Validate()
        {
            if(version!=1||stage<0||stage>2||examinedMask<0||examinedMask>127||
                float.IsNaN(position.x)||float.IsInfinity(position.x)||float.IsNaN(position.y)||float.IsInfinity(position.y)||float.IsNaN(position.z)||float.IsInfinity(position.z)||position.sqrMagnitude>1000000)
                throw new ArgumentException("Invalid prologue checkpoint");
        }
    }
}
