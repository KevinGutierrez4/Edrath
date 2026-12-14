using Edrath.ArtTests;
using UnityEngine;

namespace Edrath.Weapons
{
    public sealed class WeaponVisualSet : ScriptableObject
    {
        public Sprite[] Poses = new Sprite[256], Equipment = new Sprite[32];
        public Vector2[] HeadLandmarks = new Vector2[256];
        public RuntimeAnimatorController Controller;
        public Sprite Pose(WeaponKind kind, int direction, int pose) => Poses[((int)kind * 8 + direction) * 8 + pose];
        public static string State(WeaponKind kind, WeaponMove move, int direction) => kind + "_" + move + "_" + PixelMotionSet.Views[direction];
        public static string ChargeState(WeaponKind kind, int direction) => kind + "_Charge_" + PixelMotionSet.Views[direction];
        public void RegisterLandmarks()
        { for (int i = 0; i < Poses.Length; i++) SpriteLandmarkRegistry.RegisterHead(Poses[i], HeadLandmarks[i]); }
    }
}
