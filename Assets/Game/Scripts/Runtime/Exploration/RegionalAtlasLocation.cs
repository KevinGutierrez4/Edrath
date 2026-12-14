using UnityEngine;
namespace Edrath.Exploration
{
    // Shared assembly contract: the atlas does not depend on regional Assembly-CSharp code.
    public struct RegionalAtlasLocation
    {
        public string RegionId,Label;public Vector2 UV;public bool Interior;
    }
    public interface IRegionalAtlasLocation
    {
        bool TryGetAtlasLocation(out RegionalAtlasLocation location);
        bool AtlasSiteConnected(string siteId);
        void ObserveAtlas(ExplorationSession knowledge);
    }
}
