using UnityEngine;

namespace Edrath.Character
{
    [System.Flags] public enum DamageKind { Physical = 1, Magic = 2, Precise = 4, Rupture = 8, Trap = 16, Projectile = 32, Critical = 64, Cold = 128, Heat = 256 }
    public readonly struct DamageHit
    {
        public readonly float Amount, DefenseDamage, StaggerSeconds;
        public readonly Vector3 Point, Direction;
        public readonly GameObject Source;
        public readonly int SourceTeam;
        public readonly ulong AttackId;
        public readonly DamageKind Kind;
        public DamageHit(float amount, GameObject source = null, int sourceTeam = 0, ulong attackId = 0,
            Vector3 direction = default, Vector3 point = default, float defenseDamage = 0, DamageKind kind = DamageKind.Physical, float staggerSeconds = 0)
        {
            ResourcePool.RequireNonNegative(amount, nameof(amount)); ResourcePool.RequireNonNegative(defenseDamage, nameof(defenseDamage));
            ResourcePool.RequireNonNegative(staggerSeconds, nameof(staggerSeconds)); StaggerSeconds = staggerSeconds;
            Amount = amount; Source = source; SourceTeam = sourceTeam; AttackId = attackId;
            Direction = direction; Point = point; DefenseDamage = defenseDamage; Kind = kind;
        }
    }
    public interface IDamageReceiver
    {
        int Team { get; }
        bool Alive { get; }
        bool Receive(DamageHit hit);
    }
}
