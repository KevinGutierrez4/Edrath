using Edrath.InputSystem;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class DigitalMoveReleaseTests
    {
        [TestCase(true)] [TestCase(false)]
        public void NearSimultaneousDiagonalReleaseKeepsHeadingThenStopsImmediately(bool releaseX)
        {
            var filter = new DigitalMoveReleaseFilter();
            var diagonal = Vector2.one.normalized;
            Assert.That(filter.Resolve(diagonal, 0), Is.EqualTo(diagonal));
            Assert.That(filter.Resolve(releaseX ? Vector2.up : Vector2.right, .01f), Is.EqualTo(diagonal));
            Assert.That(filter.Resolve(Vector2.zero, .03f), Is.EqualTo(Vector2.zero));
            Assert.That(filter.Resolve(Vector2.right, .04f), Is.EqualTo(Vector2.right));
        }
        [Test] public void SustainedCardinalChangeBecomesAnIntentionalTurnAfterTheReleaseWindow()
        {
            var filter = new DigitalMoveReleaseFilter();
            filter.Resolve(Vector2.one.normalized, 0);
            filter.Resolve(Vector2.right, .01f);
            Assert.That(filter.Resolve(Vector2.right, .03f), Is.EqualTo(Vector2.one.normalized));
            Assert.That(filter.Resolve(Vector2.right, .051f), Is.EqualTo(Vector2.right));
        }
        [Test] public void OppositeDirectionAndNewDiagonalRemainImmediate()
        {
            var filter = new DigitalMoveReleaseFilter();
            filter.Resolve(Vector2.one.normalized, 0);
            Assert.That(filter.Resolve(Vector2.left, .01f), Is.EqualTo(Vector2.left));
            Assert.That(filter.Resolve(new Vector2(-1, 1).normalized, .02f), Is.EqualTo(new Vector2(-1, 1).normalized));
        }
    }
}
