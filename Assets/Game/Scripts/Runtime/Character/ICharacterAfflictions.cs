namespace Edrath.Character
{
    public interface ICharacterAfflictions
    {
        float PhysicalDamageMultiplier { get; }
        float StaminaCostMultiplier { get; }
        bool MagicBlocked { get; }
        float Incoming(DamageHit hit, float amount);
    }
}
