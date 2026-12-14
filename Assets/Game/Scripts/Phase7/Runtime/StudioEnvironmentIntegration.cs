using System;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Authored environment metadata and reversible presentation. Owns no gameplay or save state.
    public sealed class StudioEnvironmentIntegration:MonoBehaviour
    {
        [Serializable]public sealed class Placement
        {public string SourceId,Role;public GameObject Root;public int Triangles;}
        [Serializable]public sealed class BridgeFit
        {public string BridgeId,SourceId;public MeshFilter Presentation;public int SourceTriangles;public float MaximumFloorError;public int FloorChecks;}
        public GameObject Presentation;
        public Placement[] Placements=Array.Empty<Placement>();
        public BridgeFit[] Bridges=Array.Empty<BridgeFit>();
        public Renderer[] PreviousRenderers=Array.Empty<Renderer>();
        public bool[] PreviousRendererEnabled=Array.Empty<bool>();
        public LODGroup[] PreviousLods=Array.Empty<LODGroup>();
        public bool[] PreviousLodEnabled=Array.Empty<bool>();
        public Collider[] ReplacedReliefColliders=Array.Empty<Collider>();
        public void SetPresentation(bool current)
        {
            if(Presentation!=null)Presentation.SetActive(current);
            for(int i=0;i<PreviousLods.Length;i++)if(PreviousLods[i]!=null)PreviousLods[i].enabled=!current&&PreviousLodEnabled[i];
            for(int i=0;i<PreviousRenderers.Length;i++)if(PreviousRenderers[i]!=null)PreviousRenderers[i].enabled=!current&&PreviousRendererEnabled[i];
        }
    }
}
