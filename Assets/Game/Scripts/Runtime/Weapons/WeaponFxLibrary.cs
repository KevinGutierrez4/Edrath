using UnityEngine;

namespace Edrath.Weapons
{
    public sealed class WeaponFxLibrary : ScriptableObject
    {
        public Material[] Materials = new Material[4];
        public AudioClip[] Sounds = new AudioClip[13];
        [Range(0, 1)] public float Volume = .65f;
        public AudioClip Sound(WeaponKind kind, WeaponMove move) => Sounds[move == WeaponMove.Trap ? 12 : (int)kind * 3 + (int)move];
    }
}
