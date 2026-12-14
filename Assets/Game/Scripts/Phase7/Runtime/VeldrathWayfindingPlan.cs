using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Geometry only. Roads, character movement, encounters and saved progress retain their owners.
    public static class VeldrathWayfindingPlan
    {
        public readonly struct Sample
        {
            public readonly Vector3 Position, Forward;
            public readonly float Distance, LateralDistance;
            public Sample(Vector3 position, Vector3 forward, float distance, float lateral = 0)
            { Position = position; Forward = forward; Distance = distance; LateralDistance = lateral; }
        }

        static float SegmentLength(Vector3 a, Vector3 b)
        { float x = b.x - a.x, z = b.z - a.z; return Mathf.Sqrt(x * x + z * z); }

        public static float Length(IReadOnlyList<Vector3> path)
        {
            if (path == null || path.Count < 2) throw new ArgumentException("A road needs two points.");
            float length = 0;
            for (int i = 0; i < path.Count; i++)
            {
                var p = path[i];
                if (!float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z))
                    throw new ArgumentException("Non-finite road point.");
                if (i > 0) length += SegmentLength(path[i - 1], p);
            }
            if (length < .01f) throw new ArgumentException("The road has no horizontal extent.");
            return length;
        }

        public static Sample At(IReadOnlyList<Vector3> path, float distance)
        {
            float length = Length(path);
            if (!float.IsFinite(distance)) throw new ArgumentException("Non-finite distance.");
            distance = Mathf.Clamp(distance, 0, length);
            float travelled = 0;
            for (int i = 1; i < path.Count; i++)
            {
                float segment = SegmentLength(path[i - 1], path[i]);
                if (segment < .0001f) continue;
                if (travelled + segment >= distance - .001f || i == path.Count - 1)
                {
                    var forward = path[i] - path[i - 1]; forward.y = 0; forward.Normalize();
                    return new Sample(Vector3.Lerp(path[i - 1], path[i], Mathf.Clamp01((distance - travelled) / segment)), forward, distance);
                }
                travelled += segment;
            }
            // A repeated final point must not erase the last valid tangent.
            for (int i = path.Count - 1; i > 0; i--)
                if (SegmentLength(path[i - 1], path[i]) > .0001f)
                { var forward = path[i] - path[i - 1]; forward.y = 0; return new Sample(path[path.Count - 1], forward.normalized, distance); }
            throw new ArgumentException("Invalid road tangent.");
        }

        public static Sample Project(IReadOnlyList<Vector3> path, Vector3 position)
        {
            Length(path);
            if (!float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z))
                throw new ArgumentException("Non-finite position.");
            float best = float.MaxValue, travelled = 0; Sample result = default;
            for (int i = 1; i < path.Count; i++)
            {
                var delta = path[i] - path[i - 1]; delta.y = 0;
                float squared = delta.sqrMagnitude;
                if (squared < .000001f) continue;
                var offset = position - path[i - 1]; offset.y = 0;
                float fraction = Mathf.Clamp01(Vector3.Dot(offset, delta) / squared);
                var point = Vector3.Lerp(path[i - 1], path[i], fraction);
                float gap = SegmentLength(point, position), segment = Mathf.Sqrt(squared);
                if (gap < best)
                { best = gap; result = new Sample(point, delta / segment, travelled + fraction * segment, gap); }
                travelled += segment;
            }
            return result;
        }

        public static Vector3[] JoinApproach(IReadOnlyList<Vector3> road, IReadOnlyList<Vector3> approach)
        {
            Length(road); Length(approach);
            var join = Project(road, approach[0]);
            if (join.LateralDistance > 8) throw new ArgumentException("Approach does not join this existing road.");
            var points = new List<Vector3> { road[0] }; float travelled = 0;
            for (int i = 1; i < road.Count; i++)
            {
                travelled += SegmentLength(road[i - 1], road[i]);
                if (travelled >= join.Distance) break;
                points.Add(road[i]);
            }
            if (SegmentLength(points[points.Count - 1], join.Position) > .01f) points.Add(join.Position);
            foreach (var point in approach)
                if (SegmentLength(points[points.Count - 1], point) > .01f) points.Add(point);
            return points.ToArray();
        }

        // Only fill missing confirmations; authored guides remain in place.
        public static float[] MissingGuides(float length, IReadOnlyList<float> existing, float maximumGap = 125)
        {
            if (!float.IsFinite(length) || length <= 0 || !float.IsFinite(maximumGap) || maximumGap < 60)
                throw new ArgumentException("Invalid wayfinding spacing.");
            var anchors = new List<float> { 0, length };
            if (existing != null) foreach (float distance in existing)
            {
                if (!float.IsFinite(distance) || distance < 0 || distance > length + .01f)
                    throw new ArgumentException("Guide lies outside the road.");
                anchors.Add(Mathf.Clamp(distance, 0, length));
            }
            anchors.Sort(); var added = new List<float>();
            if (length > 65 && (anchors.Count == 2 || anchors[1] > 45)) { anchors.Add(18); added.Add(18); anchors.Sort(); }
            for (int i = 1; i < anchors.Count; i++)
            {
                float gap = anchors[i] - anchors[i - 1]; int sections = Mathf.CeilToInt(gap / maximumGap);
                for (int j = 1; j < sections; j++) added.Add(Mathf.Lerp(anchors[i - 1], anchors[i], j / (float)sections));
            }
            if (added.Count > 8) throw new ArgumentException("Wayfinding exceeds the bounded eight-marker budget per route.");
            added.Sort(); return added.ToArray();
        }
    }
}
