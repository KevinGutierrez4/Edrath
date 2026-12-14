using System.Collections.Generic;
using UnityEngine;

namespace Edrath.ArtTests
{
    // Optional registered presentation data; cosmetics need not know which gameplay module owns a sprite.
    public static class SpriteLandmarkRegistry
    {
        private static readonly Dictionary<Sprite, Vector2> Heads = new Dictionary<Sprite, Vector2>();
        public static void RegisterHead(Sprite sprite, Vector2 head) { if (sprite != null) Heads[sprite] = head; }
        public static bool TryHead(Sprite sprite, out Vector2 head) => Heads.TryGetValue(sprite, out head);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Heads.Clear();
    }
}
