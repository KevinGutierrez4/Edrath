using UnityEngine;
namespace Edrath.Veldrath
{
    // Serialized presentation inventory. No movement, camera, damage or progression ownership.
    public sealed class FirstLamentAtmosphere:MonoBehaviour
    {
        public Renderer[] Background,RoomStone;
        public Light[] LocalLights;
        public int AuthoredTriangles,StoneBlocks;
    }
}
