using System;
using UnityEngine;
namespace Edrath.Veldrath
{
    // Authored route evidence. Campaign, encounter and save owners remain unchanged.
    public sealed class FirstLamentRoute:MonoBehaviour
    {
        [Serializable]public sealed class Beat{public string Kind;public float Distance;public Vector3 Position;}
        public Vector3[] Path;
        public float Length;
        public Beat[] Beats;
        public TextMesh[] Signs;
        public Vector3[] EncounterCentres;
        public Vector3[] GatheringPositions;
        public int RootDetails;
    }
}
