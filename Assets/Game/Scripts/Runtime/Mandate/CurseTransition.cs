namespace Edrath.Mandate
{
    public enum CurseTransitionKind { Activated, Expired, Mitigated }

    // Ephemeral, post-commit presentation facts. Never serialized or replayed on load.
    public readonly struct CurseTransition
    {
        public readonly long Sequence;
        public readonly CurseTransitionKind Kind;
        public readonly int EffectsMask;
        public readonly string CauseId;
        public readonly float PreviousMitigation, CurrentMitigation;
        public CurseTransition(long sequence, CurseTransitionKind kind, int effectsMask, string causeId,
            float previousMitigation = 0, float currentMitigation = 0)
        {
            Sequence=sequence; Kind=kind; EffectsMask=effectsMask; CauseId=causeId;
            PreviousMitigation=previousMitigation; CurrentMitigation=currentMitigation;
        }
        public bool Includes(CurseEffect effect) => (EffectsMask & (1 << (int)effect)) != 0;
    }
}
