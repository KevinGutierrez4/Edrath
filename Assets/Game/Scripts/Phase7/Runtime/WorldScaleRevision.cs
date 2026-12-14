using System;
using UnityEngine;
namespace Edrath.Veldrath
{
    public sealed class WorldScaleRevision:MonoBehaviour
    {
        [Serializable]public sealed class Crossing{public string id;public float previousLength,visibleLength,previousWidth,walkWidth;public int firstSection,lastSection;}
        [Serializable]public sealed class House{public string id;public float beforeHeight,afterHeight,factor;}
        public Crossing[] Crossings=Array.Empty<Crossing>();public House[] Houses=Array.Empty<House>();
        public bool PorchesPreserved;
        public string Scope="User-requested smaller bridges, selectively taller houses and human NPC proportions; same cumulative campaign.";
    }
}
