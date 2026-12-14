using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Weapons
{
    [Serializable] public sealed class HandSpriteFrame
    { public Sprite Sprite; public Vector2 Left, Right; public bool Embedded; }
    [Serializable] public sealed class WeaponHandBinding
    { public WeaponKind Kind; public int Direction; public Vector2 Grip; public float Angle; public bool Mirror, LeftHand; public float Scale = 1; }
    public sealed class WeaponGripLibrary : ScriptableObject
    {
        public HandSpriteFrame[] Frames;
        public WeaponHandBinding[] Bindings;
        private Dictionary<string, HandSpriteFrame> index;
        public bool TryFrame(Sprite sprite, out HandSpriteFrame frame)
        {
            frame = null; if (sprite == null || Frames == null) return false;
            if (index == null) { index = new Dictionary<string, HandSpriteFrame>(); foreach (var entry in Frames) if (entry.Sprite != null) index.Add(entry.Sprite.name, entry); }
            // Cosmetic variants preserve the original sprite name and geometry.
            if (index.TryGetValue(sprite.name, out frame)) return true;
            var extra = WeaponPresentationLibrary.Load();
            return extra != null && extra.TryHandFrame(sprite, out frame);
        }
        public WeaponHandBinding Binding(WeaponKind kind, int direction) => Bindings[(int)kind * 8 + direction];
    }
}
