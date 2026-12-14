using UnityEngine;
namespace Edrath.Veldrath
{
    [DisallowMultipleComponent]
    public sealed class VeldrathGround:MonoBehaviour
    {
        public Terrain Ground;
        public VeldrathRegionalTerrainGrid RegionalSurface;
        public Vector3 At(Vector2 p)
        {
            if(RegionalSurface!=null&&!VeldrathRegionalTerrainGrid.InLegacy(p))
            {
                if(RegionalSurface.RiverTerrain!=null&&RegionalSurface.RiverTerrain.TrySupport(p,out float support))return new Vector3(p.x,support,p.y);
                if(!RegionalSurface.TrySample(p,out float h))throw new System.ArgumentOutOfRangeException(nameof(p),"Outside the authored regional land surface.");
                return new Vector3(p.x,h,p.y);
            }
            return new Vector3(p.x,Ground.SampleHeight(new Vector3(p.x,0,p.y))+Ground.transform.position.y,p.y);
        }
    }
}
