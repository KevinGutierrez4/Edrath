using UnityEngine;

namespace Edrath.Weapons
{
    // Deterministic, nonverbal prototype SFX. No recordings, network service or extra package.
    public static class WeaponAudioSynth
    {
        public static AudioClip Create(WeaponKind weapon, WeaponMove move)
        {
            const int rate = 22050; float length = move == WeaponMove.Special ? .55f : move == WeaponMove.Strong ? .4f : .24f;
            var data = new float[Mathf.CeilToInt(rate * length)]; uint seed = 593u + (uint)weapon * 17 + (uint)move; float low = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate, u = t / length, attack = Mathf.Clamp01(u * 30), envelope = attack * Mathf.Pow(1 - u, 2);
                seed = seed * 1664525 + 1013904223; float noise = (seed >> 8) / 8388608f - 1; low = Mathf.Lerp(low, noise, .08f);
                float sample;
                if (weapon == WeaponKind.Staff) sample = .16f * Mathf.Sin(2 * Mathf.PI * (420 * t + 900 * t * t)) + .06f * Mathf.Sin(2 * Mathf.PI * 1240 * t);
                else if (weapon == WeaponKind.Axe) sample = .38f * low + .2f * Mathf.Sin(2 * Mathf.PI * 74 * t) * Mathf.Exp(-12 * t);
                else if (weapon == WeaponKind.Rapier) sample = .12f * Mathf.Sin(2 * Mathf.PI * 1670 * t) * Mathf.Exp(-9 * t) + .14f * noise;
                else sample = .22f * Mathf.Sin(2 * Mathf.PI * (260 * t - 120 * t * t)) * Mathf.Exp(-11 * t) + .08f * low;
                if (move == WeaponMove.Special) sample += .07f * Mathf.Sin(2 * Mathf.PI * 110 * t);
                data[i] = Mathf.Clamp(sample * envelope, -.8f, .8f);
            }
            var clip = AudioClip.Create(weapon + "_" + move + "_P0", data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }
    }
}
