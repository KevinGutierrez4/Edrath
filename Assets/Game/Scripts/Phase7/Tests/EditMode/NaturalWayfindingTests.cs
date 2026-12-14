using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class NaturalWayfindingTests
    {
        static readonly Vector3[] Bent = { Vector3.zero, new Vector3(0, 2, 10), new Vector3(10, 2, 10) };

        [Test] public void SamplesUseRoadDistanceAndTheTurnRatherThanTheStraightChord()
        {
            Assert.That(VeldrathWayfindingPlan.Length(Bent), Is.EqualTo(20).Within(.001));
            var sample = VeldrathWayfindingPlan.At(Bent, 15);
            Assert.That(sample.Position, Is.EqualTo(new Vector3(5, 2, 10)));
            Assert.That(sample.Forward, Is.EqualTo(Vector3.right));
            Assert.That(VeldrathWayfindingPlan.At(Bent, -20).Position, Is.EqualTo(Vector3.zero));
            Assert.That(VeldrathWayfindingPlan.At(Bent, 100).Position, Is.EqualTo(Bent.Last()));
        }

        [Test] public void ProjectionUsesTheCorrectRoadLegAndIgnoresVerticalReadingHeight()
        {
            var projection = VeldrathWayfindingPlan.Project(Bent, new Vector3(4, 100, 12));
            Assert.That(projection.Position, Is.EqualTo(new Vector3(4, 2, 10)));
            Assert.That(projection.Distance, Is.EqualTo(14).Within(.001));
            Assert.That(projection.LateralDistance, Is.EqualTo(2).Within(.001));
            var repeated = new[] { Vector3.zero, Vector3.zero, Vector3.forward * 10, Vector3.forward * 10 };
            Assert.That(VeldrathWayfindingPlan.At(repeated, 10).Forward, Is.EqualTo(Vector3.forward));
        }

        [Test] public void ExistingFirstLamentGuidesNeedNoDuplicatePosts()
        {
            var anchors = new[] { 44f, 162f, 257f };
            Assert.That(VeldrathWayfindingPlan.MissingGuides(379, anchors), Is.Empty);
            Assert.That(anchors, Is.EqualTo(new[] { 44f, 162f, 257f }));
        }

        [Test] public void MissingConfirmationsCloseLongGapsWithABoundedNumberOfPosts()
        {
            var existing = new[] { 54f, 318f };
            var added = VeldrathWayfindingPlan.MissingGuides(453, existing);
            Assert.That(added.Length, Is.InRange(1, 8));
            var all = existing.Concat(added).Concat(new[] { 0f, 453f }).OrderBy(x => x).ToArray();
            for (int i = 1; i < all.Length; i++) Assert.That(all[i] - all[i - 1], Is.LessThanOrEqualTo(125.01f));
            Assert.That(added.Any(p => p <= 45), Is.True);
            Assert.That(added.Intersect(existing), Is.Empty);
        }

        [Test] public void ApproachReplacesTheOldTailWithoutChangingEitherSourcePath()
        {
            var approach = new[] { new Vector3(2, 2, 10), new Vector3(2, 3, 15), new Vector3(4, 3, 18) };
            var before = Bent.ToArray();
            var joined = VeldrathWayfindingPlan.JoinApproach(Bent, approach);
            Assert.That(joined.First(), Is.EqualTo(Bent.First()));
            Assert.That(joined.Last(), Is.EqualTo(approach.Last()));
            Assert.That(Array.IndexOf(joined, Bent.Last()), Is.EqualTo(-1));
            Assert.That(Bent, Is.EqualTo(before));
            Assert.Throws<ArgumentException>(() => VeldrathWayfindingPlan.JoinApproach(Bent, new[] { Vector3.one * 100, Vector3.one * 110 }));
        }

        [Test] public void InvalidGeometryAndUnboundedMarkerBudgetsAreRejected()
        {
            Assert.Throws<ArgumentException>(() => VeldrathWayfindingPlan.Length(null));
            Assert.Throws<ArgumentException>(() => VeldrathWayfindingPlan.Length(new[] { Vector3.zero, Vector3.up }));
            Assert.Throws<ArgumentException>(() => VeldrathWayfindingPlan.At(Bent, float.NaN));
            Assert.Throws<ArgumentException>(() => VeldrathWayfindingPlan.MissingGuides(100, new[] { float.PositiveInfinity }));
            Assert.Throws<ArgumentException>(() => VeldrathWayfindingPlan.MissingGuides(10000, Array.Empty<float>()));
        }
    }
}
