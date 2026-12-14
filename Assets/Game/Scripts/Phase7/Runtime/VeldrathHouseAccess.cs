using System;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Authored public-porch landing metadata. Closed houses remain closed.
    // No movement, interaction, scene-flow or save ownership is introduced here.
    public sealed class VeldrathHouseAccess:MonoBehaviour
    {
        [Serializable]public sealed class Landing{public string Id,BuildingId;public Vector3 Approach,Platform;public float Width,Slope;}
        public Landing[] Landings=Array.Empty<Landing>();
        public int StructuralProxies,PorchMeshes;
    }
}
