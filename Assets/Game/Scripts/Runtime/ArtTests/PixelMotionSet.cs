using UnityEngine;

namespace Edrath.ArtTests
{
    public enum PixelGait { Idle, Walk, Run }

    [CreateAssetMenu(menuName = "Edrath/Art tests/Pixel motion set")]
    public sealed class PixelMotionSet : ScriptableObject
    {
        public Sprite[] Frames = new Sprite[192];
        public RuntimeAnimatorController Controller;
        public const int FramesPerCycle = 8;
        public static readonly string[] Views = { "Front", "FrontLeft", "Left", "BackLeft", "Back", "BackRight", "Right", "FrontRight" };
        public Sprite Frame(PixelGait gait, int direction, int frame) => Frames[(int)gait * 64 + direction * 8 + frame];
        public static string State(PixelGait gait, int direction) => gait + "_" + Views[direction];
    }
}
