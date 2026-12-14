using System.Linq;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class WeaponGripSetupTests
    {
        [Test] public void EveryOriginalFrameHasHandMetadataAndEachWeaponHasItsOwnHandleReference()
        {
            var library = Resources.Load<WeaponGripLibrary>("WeaponGripLibrary"); Assert.That(library, Is.Not.Null);
            Assert.That(library.Frames.Length, Is.EqualTo(704)); Assert.That(library.Frames.Select(f => f.Sprite.name).Distinct().Count(), Is.EqualTo(704));
            foreach (var frame in library.Frames) foreach (var hand in new[] { frame.Left, frame.Right })
            { Assert.That(hand.x, Is.InRange(0, frame.Sprite.rect.width - 1)); Assert.That(hand.y, Is.InRange(0, frame.Sprite.rect.height - 1)); Assert.That(frame.Sprite.texture.GetPixel(Mathf.FloorToInt(hand.x), Mathf.FloorToInt(hand.y)).a, Is.EqualTo(1)); }
            var visuals = Resources.Load<WeaponVisualSet>("WeaponVisualSet"); Assert.That(library.Bindings.Length, Is.EqualTo(32));
            foreach (var binding in library.Bindings)
            {
                var sprite = visuals.Equipment[(int)binding.Kind * 8 + binding.Direction]; Assert.That(sprite.texture.GetPixel((int)binding.Grip.x, (int)binding.Grip.y).a, Is.EqualTo(1), "Handle must hit actual weapon pixels.");
                Assert.That(binding.Scale, Is.EqualTo(1));
            }
            Assert.That(library.Bindings.Where(b => b.Direction == 4).Select(b => b.Grip).Distinct().Count(), Is.EqualTo(4));
            Assert.That(library.Binding(WeaponKind.Staff, 4).LeftHand, Is.True); Assert.That(library.Binding(WeaponKind.Axe, 4).LeftHand, Is.True);
            Assert.That(library.Binding(WeaponKind.Rapier, 4).LeftHand, Is.False); Assert.That(library.Binding(WeaponKind.Bow, 4).LeftHand, Is.False);
        }
        [Test] public void ExistingPrefabHasOneSocketDriverAndKeepsTheOriginalAvatarAndMotor()
        {
            var root = PrefabUtility.LoadPrefabContents("Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab");
            try
            {
                Assert.That(root.GetComponents<WeaponHandSockets>().Length, Is.EqualTo(1)); Assert.That(root.GetComponents<WeaponAnimationBridge>().Length, Is.EqualTo(1));
                Assert.That(root.GetComponents<CharacterController>().Length, Is.EqualTo(1)); Assert.That(root.GetComponent<Edrath.ArtTests.PixelMotionAvatar>(), Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<Rigidbody>(true).Length, Is.Zero);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
