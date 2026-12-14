using System;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Authored art metadata; does not own movement, progression or save state.
    [DisallowMultipleComponent]
    public sealed class FirstLamentMapIntegration : MonoBehaviour
    {
        [Serializable] public sealed class Placement
        {
            public string PartId, Kind;
            public GameObject Root;
            public int Triangles;
            public float TargetHeight, RoadClearance;
        }
        public GameObject Presentation;
        public Placement[] Placements=Array.Empty<Placement>();
        public string SourceModelId="01a21d24-2485-7df4-8f44-960780bf2055";
        public void SetPresentation(bool visible) { if(Presentation!=null)Presentation.SetActive(visible); }
    }
}
