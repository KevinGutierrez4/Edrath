using System;
using UnityEngine;
namespace Edrath.Veldrath
{
    // Authored spatial metadata. CanonicalVeldrathDirector still owns encounter state and rewards.
    public sealed class PurposefulEncounters:MonoBehaviour
    {
        public enum Pattern { Introduction, PoisonPressure, SplitApproach, SupportScreen, EliteScreen, SupportTriangle, HeavyRecovery, MixedGuard }
        [Serializable]public sealed class Site
        {
            public int ZoneIndex;
            public Pattern Purpose;
            public Vector3 Forward,Approach,LeftFlank,RightFlank;
            public BoxCollider Cover;
        }
        public Site[] Sites;
    }
}
