using System;
using System.IO;
using UnityEngine;

namespace Edrath.Mandate
{
    public enum CurseEffect { ObediencePain, NumbHands, ArcaneSilence, ForcedExhaustion, BrokenVision, ExposedMark }
    public enum MandateChoice { Obey, Resist }

    [Serializable] public sealed class CurseEffectRule
    {
        public CurseEffect Kind;
        public float Seconds = 10;
        public float Intensity = 1;
    }

    [CreateAssetMenu(menuName = "Edrath/Fase 5/Mandato P0")]
    public sealed class MandateRules : ScriptableObject
    {
        public bool Provisional = true;
        public float Maximum = 100, PurifierReduction = 20, MaximumMitigation = .75f;
        public int EventLimit = 8192, DecisionLimit = 2048;
        public float[] Thresholds = { 25, 50, 75 };
        public CurseEffect[] ThresholdEffects = { CurseEffect.NumbHands, CurseEffect.ArcaneSilence, CurseEffect.ExposedMark };
        public CurseEffectRule[] Effects = {
            new CurseEffectRule { Kind=CurseEffect.ObediencePain, Seconds=.6f, Intensity=8 },
            new CurseEffectRule { Kind=CurseEffect.NumbHands, Seconds=12, Intensity=.65f },
            new CurseEffectRule { Kind=CurseEffect.ArcaneSilence, Seconds=8, Intensity=1 },
            new CurseEffectRule { Kind=CurseEffect.ForcedExhaustion, Seconds=12, Intensity=1.5f },
            new CurseEffectRule { Kind=CurseEffect.BrokenVision, Seconds=10, Intensity=.18f },
            new CurseEffectRule { Kind=CurseEffect.ExposedMark, Seconds=14, Intensity=1.35f }
        };
        public CurseEffectRule Get(CurseEffect kind) => Array.Find(Effects, e => e.Kind == kind);
        public void Validate()
        {
            MandateSaveState.Number(Maximum, 1, 1000000); MandateSaveState.Number(PurifierReduction, 0, Maximum);
            MandateSaveState.Number(MaximumMitigation, 0, .95f);
            if (EventLimit < 1 || EventLimit > 8192 || DecisionLimit < 1 || DecisionLimit > 2048 ||
                Effects == null || Effects.Length != 6 || Thresholds == null || ThresholdEffects == null || Thresholds.Length != ThresholdEffects.Length)
                throw new InvalidDataException("Invalid Mandate configuration.");
            var kinds = new System.Collections.Generic.HashSet<CurseEffect>();
            foreach (var e in Effects)
            {
                if (e == null || !Enum.IsDefined(typeof(CurseEffect), e.Kind) || !kinds.Add(e.Kind)) throw new InvalidDataException("Six distinct canonical effects required.");
                MandateSaveState.Number(e.Seconds, .05f, 3600); MandateSaveState.Number(e.Intensity, 0, 10000);
                if (e.Kind == CurseEffect.NumbHands) MandateSaveState.Number(e.Intensity, .01f, 1);
                if (e.Kind == CurseEffect.ForcedExhaustion || e.Kind == CurseEffect.ExposedMark) MandateSaveState.Number(e.Intensity, 1, 10);
                if (e.Kind == CurseEffect.BrokenVision) MandateSaveState.Number(e.Intensity, 0, .3f);
            }
            float previous = 0;
            for (int i = 0; i < Thresholds.Length; i++)
            {
                MandateSaveState.Number(Thresholds[i], previous, Maximum);
                if (Thresholds[i] <= previous || !Enum.IsDefined(typeof(CurseEffect), ThresholdEffects[i])) throw new InvalidDataException("Ordered thresholds required.");
                previous = Thresholds[i];
            }
        }
        public static string Label(CurseEffect e) => new[] { "Dolor de Obediencia", "Manos Entumecidas", "Silencio Arcano", "Agotamiento Forzado", "Visión Quebrada", "Marca Expuesta" }[(int)e];
        public static MandateRules Load()
        {
            var rules = Resources.Load<MandateRules>("MandateP0");
            if (rules == null) { rules = CreateInstance<MandateRules>(); rules.hideFlags = HideFlags.HideAndDontSave; }
            rules.Validate(); return rules;
        }
    }
}
