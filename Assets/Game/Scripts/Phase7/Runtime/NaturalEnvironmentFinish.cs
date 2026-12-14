using UnityEngine;
namespace Edrath.Veldrath
{
    // Presentation metadata only; the existing river/ground/campaign remain gameplay owners.
    public sealed class NaturalEnvironmentFinish:MonoBehaviour
    {
        public MeshRenderer[] Water,GroundSurfaces;
        public int SettledProps,RubbleInstances,BankPlantInstances;
        public Vector3 RiverViewPosition,RiverViewTarget;
    }
}
