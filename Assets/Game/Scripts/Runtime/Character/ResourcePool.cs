using System;

namespace Edrath.Character
{
    // A bounded resource, independent of devices, transforms, UI and combat delivery.
    public sealed class ResourcePool
    {
        public float Maximum { get; private set; }
        public void SetMaximum(float maximum)
        {RequireNonNegative(maximum,nameof(maximum));if(maximum<=0)throw new ArgumentOutOfRangeException(nameof(maximum));if(maximum==Maximum)return;float fraction=Fraction;Maximum=maximum;Value=maximum*fraction;}
        public float Value { get; private set; }
        public float Fraction => Value / Maximum;
        public float LastSpentTime { get; private set; } = float.NegativeInfinity;
        public ResourcePool(float maximum)
        {
            RequireNonNegative(maximum, nameof(maximum));
            if (maximum <= 0) throw new ArgumentOutOfRangeException(nameof(maximum));
            Maximum = Value = maximum;
        }
        public bool CanSpend(float amount) { RequireNonNegative(amount, nameof(amount)); return Value >= amount; }
        public bool TrySpend(float amount, float now)
        {
            RequireTime(now);
            if (!CanSpend(amount)) return false;
            if (amount > 0) { Value -= amount; LastSpentTime = now; }
            return true;
        }
        public float Drain(float amount, float now)
        {
            RequireNonNegative(amount, nameof(amount)); RequireTime(now);
            float applied = Math.Min(Value, amount);
            if (applied > 0) { Value -= applied; LastSpentTime = now; }
            return applied;
        }
        public float Restore(float amount)
        {
            RequireNonNegative(amount, nameof(amount));
            float applied = Math.Min(Maximum - Value, amount); Value += applied; return applied;
        }
        public void Fill() { Value = Maximum; LastSpentTime = float.NegativeInfinity; }
        public void RestoreSnapshot(float fraction, float lastSpentTime)
        {
            RequireNonNegative(fraction, nameof(fraction)); RequireTime(lastSpentTime);
            if (fraction > 1) throw new ArgumentOutOfRangeException(nameof(fraction));
            Value = Maximum * fraction; LastSpentTime = lastSpentTime;
        }
        public void TickRecovery(float rate, float delay, float deltaTime, float now)
        {
            RequireNonNegative(rate, nameof(rate)); RequireNonNegative(delay, nameof(delay));
            RequireNonNegative(deltaTime, nameof(deltaTime)); RequireTime(now);
            // Integrate only the portion of this tick that follows the recovery delay.
            float eligible = Math.Max(0, Math.Min(deltaTime, now - (LastSpentTime + delay)));
            Restore(rate * eligible);
        }
        public static void RequireNonNegative(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0) throw new ArgumentOutOfRangeException(name);
        }
        private static void RequireTime(float now)
        {
            if (float.IsNaN(now) || float.IsInfinity(now)) throw new ArgumentOutOfRangeException(nameof(now));
        }
    }
}
