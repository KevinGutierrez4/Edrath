using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Character
{
    public enum AppearanceLayer { Body, Lower, Upper, Head, Hair, Boots, Cape, Scarf, Belt, Gloves, Shoulders }
    [Serializable] public struct AppearanceHeadPose
    {
        public bool Enabled;
        public int CosMicros, SinMicros, ReferenceCut;
        public Vector2Int Pivot, ReferencePivot;
        public Vector2 ReferenceHead;
        public Sprite Reference;
        public Vector2Int[] Foreground;
        // Authoring and runtime share fixed-point coefficients and half-up rounding.
        // This avoids different edge pixels at angles such as 60 degrees on CPU/backend changes.
        public Vector2Int ReferencePixel(int x, int y)
        {
            long dx=x-Pivot.x,dy=y-Pivot.y;
            return new Vector2Int(Round((long)CosMicros*dx+(long)SinMicros*dy+(long)ReferencePivot.x*1000000),
                Round(-(long)SinMicros*dx+(long)CosMicros*dy+(long)ReferencePivot.y*1000000));
        }
        private static int Round(long value)=>(int)Math.Floor(value/1000000d+.5d);
    }
    [Serializable] public sealed class AppearanceSource
    {
        public Sprite Sprite;
        public int Direction, Cut;
        public Vector2 Head, LeftHand, RightHand;
        public Vector2 Neck, Waist, ShoulderLeft, ShoulderRight;
        public Rect Torso;
        public bool EmbeddedWeapon;
        public AppearanceHeadPose HeadPose;
    }
    [Serializable] public sealed class AppearancePiece
    {
        public string Kind;
        public int Variant, Direction;
        public Sprite Sprite;
        public Rect Bounds;
    }
    public sealed class ModularAppearanceLibrary : ScriptableObject
    {
        public AppearanceSource[] Sources;
        public AppearancePiece[] Pieces;
        private Dictionary<string, AppearanceSource> sourceIndex;
        private Dictionary<string, AppearancePiece> pieceIndex;
        public void InvalidateLookup(){sourceIndex=null;pieceIndex=null;}
        public bool TrySource(Sprite sprite, out AppearanceSource source)
        {
            source = null; if (sprite == null) return false;
            if (sourceIndex == null) { sourceIndex = new Dictionary<string, AppearanceSource>(); foreach (var s in Sources) sourceIndex.Add(s.Sprite.name, s); }
            if (sourceIndex.TryGetValue(sprite.name, out source)) return true;
            var extra = Edrath.Weapons.WeaponPresentationLibrary.Load();
            return extra != null && extra.TrySource(sprite, out source);
        }
        public AppearancePiece Piece(string kind, int variant, int direction)
        {
            if (pieceIndex == null) { pieceIndex = new Dictionary<string, AppearancePiece>(); foreach (var p in Pieces) pieceIndex.Add(p.Kind+":"+p.Variant+":"+p.Direction,p); }
            return pieceIndex[kind+":"+variant+":"+direction];
        }
    }
}
