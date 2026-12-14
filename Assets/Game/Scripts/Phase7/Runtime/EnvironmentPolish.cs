using System;
using UnityEngine;
namespace Edrath.Veldrath
{
    // Authored scenery metadata. No gameplay, camera or progression authority.
    public sealed class EnvironmentPolish:MonoBehaviour
    {
        public int ClearedPlants,RecomposedTrees,ReliefCount,SignatureDetails;
        public int RegionalPlantsRepositioned,SoftenedBanks;
        public int IndividualPlantsRepositioned;
        public Vector3[] ClearViewPoints;
        public Vector3[] ReliefCenters;
        public float[] ReliefRadii;
        public VeldrathGrassBatch[] TunedBatches;
        public float[] BeforeCullDistances;
    }
}
