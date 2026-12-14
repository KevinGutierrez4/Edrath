using System;
using System.Collections.Generic;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Weapons
{
    [Serializable] public sealed class WeaponPresentationBundle
    {
        public WeaponKind Kind;
        public AnimatorOverrideController Controller;
        public string[] GuardStates = Array.Empty<string>();
        public bool EnabledForPrototype;
    }

    // Additive presentation data. It never owns movement, action clocks, damage or input.
    // A bundle is opt-in; incomplete/generated candidates outside Assets cannot activate it.
    public sealed class WeaponPresentationLibrary : ScriptableObject
    {
        public WeaponPresentationBundle[] Bundles = Array.Empty<WeaponPresentationBundle>();
        public AppearanceSource[] Sources = Array.Empty<AppearanceSource>();
        public HandSpriteFrame[] HandFrames = Array.Empty<HandSpriteFrame>();
        private Dictionary<string, AppearanceSource> sources;
        private Dictionary<string, HandSpriteFrame> hands;
        public static WeaponPresentationLibrary Load() => Resources.Load<WeaponPresentationLibrary>("WeaponPresentationLibrary");

        public RuntimeAnimatorController ControllerFor(WeaponKind kind)
        {
            foreach (var bundle in Bundles)
                if (bundle != null && bundle.Kind == kind && bundle.EnabledForPrototype && bundle.Controller != null && bundle.Controller.runtimeAnimatorController != null)
                    return bundle.Controller;
            return null;
        }
        public string GuardState(WeaponKind kind, int direction)
        {
            foreach (var bundle in Bundles)
                if (bundle != null && bundle.Kind == kind && bundle.EnabledForPrototype && bundle.Controller != null && bundle.Controller.runtimeAnimatorController != null && bundle.GuardStates.Length == 8)
                    return bundle.GuardStates[direction];
            return null;
        }
        public bool TrySource(Sprite sprite, out AppearanceSource source)
        {
            source = null;
            if (sprite == null) return false;
            if (sources == null)
            {
                sources = new Dictionary<string, AppearanceSource>();
                foreach (var row in Sources) if (row != null && row.Sprite != null) sources.Add(row.Sprite.name, row);
            }
            return sources.TryGetValue(sprite.name, out source);
        }
        public bool TryHandFrame(Sprite sprite, out HandSpriteFrame frame)
        {
            frame = null;
            if (sprite == null) return false;
            if (hands == null)
            {
                hands = new Dictionary<string, HandSpriteFrame>();
                foreach (var row in HandFrames) if (row != null && row.Sprite != null) hands.Add(row.Sprite.name, row);
            }
            return hands.TryGetValue(sprite.name, out frame);
        }
        public void InvalidateLookup() { sources = null; hands = null; }
        public void RegisterLandmarks()
        {
            foreach (var row in Sources) if (row != null && row.Sprite != null)
                Edrath.ArtTests.SpriteLandmarkRegistry.RegisterHead(row.Sprite, row.Head);
        }
    }
}
