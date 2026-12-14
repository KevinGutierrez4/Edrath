using Edrath.Character;
using UnityEngine;

namespace Edrath.ArtTests
{
    [CreateAssetMenu(menuName = "Edrath/Art tests/Pixel action set")]
    public sealed class PixelActionSet : ScriptableObject
    {
        public Sprite[] Frames = new Sprite[256];
        public RuntimeAnimatorController Controller;
        public static readonly CharacterAction[] Actions = { CharacterAction.Attack, CharacterAction.Dodge, CharacterAction.Hurt, CharacterAction.Death };
        public static string State(CharacterAction action, int direction) => action + "_" + PixelMotionSet.Views[direction];
        public Sprite Frame(CharacterAction action, int direction, int frame) => Frames[(System.Array.IndexOf(Actions, action) * 8 + direction) * 8 + frame];
    }
}
