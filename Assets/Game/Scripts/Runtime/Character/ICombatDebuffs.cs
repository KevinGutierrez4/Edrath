namespace Edrath.Character
{
    // Independent from the Mandate afflictions slot; neither system replaces the other.
    public interface ICombatDebuffs
    {
        float MovementMultiplier { get; }
        float StaminaCostMultiplier { get; }
        bool ActionsLocked { get; }
        bool MagicBlocked { get; }
        float Incoming(DamageHit hit,float defendedAmount);
    }
}
