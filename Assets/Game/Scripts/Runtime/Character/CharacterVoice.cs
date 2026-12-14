using UnityEngine;

namespace Edrath.Character
{
    // Nonverbal synthesized prototype timbres; no actor recordings or external dependencies.
    [RequireComponent(typeof(CharacterVitals))]
    public sealed class CharacterVoice : MonoBehaviour
    {
        private CharacterVitals vitals;
        private CharacterActions actions;
        private void Awake() { vitals = GetComponent<CharacterVitals>(); actions = GetComponent<CharacterActions>(); vitals.Damaged += Hurt; if (actions != null) actions.Changed += Act; }
        private void Hurt(DamageHit hit, float amount) => Preview(GetComponent<CharacterAppearance>()?.Identity.Voice ?? 0);
        private void Act(CharacterAction action) { if (action == CharacterAction.Dodge) Preview(GetComponent<CharacterAppearance>()?.Identity.Voice ?? 0, .65f); }
        private void OnDestroy() { if (vitals != null) vitals.Damaged -= Hurt; if (actions != null) actions.Changed -= Act; }
        public static AudioClip MakeClip(int timbre)
        {
            const int rate = 22050, length = 6615; var samples = new float[length]; float pitch = timbre == 1 ? 95 : timbre == 2 ? 175 : 135;
            uint noise = 17; float smooth = 0;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / rate, envelope = Mathf.Sin(Mathf.PI * i / length) * Mathf.Exp(-5 * t);
                noise = noise * 1664525 + 1013904223; smooth = Mathf.Lerp(smooth, (noise >> 8) / 8388608f - 1, .12f);
                float phase = 2 * Mathf.PI * pitch * (t - .18f * t * t);
                samples[i] = (.06f * Mathf.Sin(phase) + .035f * Mathf.Sin(phase * 2) + .025f * smooth) * envelope;
            }
            var clip = AudioClip.Create("PrototypeVoice_" + timbre, length, 1, rate, false); clip.SetData(samples, 0); return clip;
        }
        public static void Preview(int timbre, float volume = 1)
        {
            var root = new GameObject("PrototypeVoicePreview"); var source = root.AddComponent<AudioSource>(); source.spatialBlend = 0;
            source.clip = MakeClip(timbre); source.volume = volume; Edrath.UI.EdrathAudioChannel.Register(source,true); source.Play(); root.AddComponent<ReleaseClip>().Clip = source.clip;
            Destroy(root, source.clip.length + .1f);
        }
        private sealed class ReleaseClip : MonoBehaviour { public AudioClip Clip; private void OnDestroy() { if (Clip != null) Destroy(Clip); } }
    }
}
