using UnityEngine;

namespace Edrath.InputSystem
{
    // Keyboard keys rarely release in the same input update. Coalesce a short partial
    // diagonal release, then accept a sustained cardinal turn. Zero never waits.
    public sealed class DigitalMoveReleaseFilter
    {
        public const float ReleaseWindowSeconds = .04f;
        private Vector2 stable, pending;
        private float pendingSince;
        private bool waiting;

        public void Reset() { stable = pending = Vector2.zero; waiting = false; }

        public Vector2 Resolve(Vector2 raw, float sampleTime)
        {
            if (raw.sqrMagnitude < .000001f) { Reset(); return Vector2.zero; }
            if (waiting)
            {
                if (raw == pending && sampleTime - pendingSince < ReleaseWindowSeconds) return stable;
                waiting = false;
                stable = raw;
                return raw;
            }
            bool diagonal = Mathf.Abs(stable.x) > .5f && Mathf.Abs(stable.y) > .5f;
            bool releasedY = raw.y == 0 && raw.x * stable.x > 0;
            bool releasedX = raw.x == 0 && raw.y * stable.y > 0;
            if (diagonal && (releasedX || releasedY))
            {
                pending = raw; pendingSince = sampleTime; waiting = true;
                return stable;
            }
            stable = raw;
            return raw;
        }
    }
}
