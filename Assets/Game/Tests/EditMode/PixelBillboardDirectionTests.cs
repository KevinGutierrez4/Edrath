using Edrath.ArtTests;
using NUnit.Framework;

namespace Edrath.Tests
{
    public sealed class PixelBillboardDirectionTests
    {
        [TestCase(0, 0)]
        [TestCase(-45, 1)]
        [TestCase(-90, 2)]
        [TestCase(-135, 3)]
        [TestCase(180, 4)]
        [TestCase(135, 5)]
        [TestCase(90, 6)]
        [TestCase(45, 7)]
        public void CameraAngleSelectsTheMatchingEightWayView(float angle, int expected)
        {
            Assert.That(PixelMotionAvatar.ResolveDirectionIndex(angle, 4, 4), Is.EqualTo(expected));
        }

        [Test]
        public void DirectionHysteresisPreventsViewFlickerAtSectorEdges()
        {
            Assert.That(PixelMotionAvatar.ResolveDirectionIndex(-25, 0, 4), Is.EqualTo(0));
            Assert.That(PixelMotionAvatar.ResolveDirectionIndex(-27, 0, 4), Is.EqualTo(1));
            Assert.That(PixelMotionAvatar.ResolveDirectionIndex(179, 4, 4), Is.EqualTo(4));
        }
    }
}
