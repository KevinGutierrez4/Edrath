#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class WeaponGripJourneyTests : WeaponJourneyFixture
    {
        [Serializable] private sealed class CameraAudit { public string utc; public string[] cameras; public int activeDisplayCameras; public bool worldCameraEnabled, hasWorldBuffer, hasPresentation; }
        [UnityTest] public IEnumerator EquippedWeaponsUseOneHandRendererWithExactGripAndPreserveBakedActions()
        {
            var handRig = actor.GetComponent<WeaponHandSockets>(); Assert.That(handRig, Is.Not.Null);
            var appearance = actor.GetComponent<CharacterAppearance>(); Assert.That(appearance, Is.Not.Null);
            var brain = rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>(); brain.enabled = false;
            // Reproduce the production presentation order (avatar300, appearance350,
            // sockets375). A modular body's layer texture is deliberately not the
            // composed hand texture. Never depend on the user's saved wardrobe.
            foreach (bool modular in new[] { false, true })
            {
              appearance.Apply(modular ? new CharacterIdentity { HairStyle = 3, Upper = 1, Gloves = 1 } : new CharacterIdentity());
              Assert.That(appearance.Identity.IsDefault, Is.EqualTo(!modular));
              foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind))) for (int d = 0; d < 8; d++)
              {
                Equip(kind); rig.Output.transform.position = origin + Quaternion.AngleAxis(-45 * d, Vector3.up) * Vector3.forward * 6 + Vector3.up * 2.5f; rig.Output.transform.LookAt(origin + Vector3.up);
                avatar.Present(0); appearance.Present(); handRig.Present();
                Assert.That(avatar.DirectionIndex, Is.EqualTo(d)); Assert.That(handRig.WeaponRenderer.enabled, Is.True);
                var expected = handRig.CurrentBinding.LeftHand ? handRig.LeftHand : handRig.RightHand;
                Assert.That(handRig.WeaponRenderer.transform.parent, Is.SameAs(expected)); Assert.That(Vector3.Distance(handRig.GripWorldPosition(), expected.position), Is.LessThan(.001f));
                Assert.That(handRig.HandOccluder.sprite.texture, Is.SameAs(appearance.CompositeSprite.texture), "Occlusion must reuse the currently composed hand pixels, including gloves.");
                if (!modular) Assert.That(appearance.CompositeSprite.texture, Is.SameAs(avatar.Portrait.sprite.texture), "Default identity reuses the original body texture.");
                else Assert.That(appearance.CompositeSprite.texture, Is.Not.SameAs(avatar.Portrait.sprite.texture), "Positive control: modular composite and body-only layer are distinct.");
                Assert.That(actor.GetComponentsInChildren<SpriteRenderer>(true).Count(s => s.name == "HeldWeapon"), Is.EqualTo(1));
                Assert.That(actor.GetComponentsInChildren<Transform>(true).Count(t => t.name == "Hand_L"), Is.EqualTo(1));
                Assert.That(actor.GetComponentsInChildren<Transform>(true).Count(t => t.name == "Hand_R"), Is.EqualTo(1));
              }
            }
            appearance.Apply(new CharacterIdentity());
            Equip(WeaponKind.Staff); Assert.That(combat.BeginCharge(Vector3.forward, Time.time), Is.True); avatar.Present(0); handRig.Present();
            Assert.That(handRig.Embedded, Is.True); Assert.That(handRig.WeaponRenderer.enabled, Is.False); Assert.That(handRig.HandOccluder.enabled, Is.False);
            actions.CancelCharge(Time.time); Assert.That(combat.TryUse(WeaponMove.Basic, Vector3.forward, Time.time), Is.True); avatar.Present(0); handRig.Present(); Assert.That(handRig.WeaponRenderer.enabled, Is.False);
            yield return Complete();
            Debug.Log("[WEAPON-GRIP] 2 looks x4 weapons x8 views: correct presentation order, original/composed hand textures, one held renderer, two sockets, exact handle, no duplicate over baked charge/attack.");
        }
        [UnityTest] public IEnumerator AllLocomotionFramesKeepTheGripOnTheirOwnHandPixels()
        {
            var handRig = actor.GetComponent<WeaponHandSockets>(); rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled = false; avatar.enabled = false;
            int samples = 0;
            foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind))) foreach (var frame in handRig.Library.Frames.Where(f => f.Sprite.name.StartsWith("Idle_") || f.Sprite.name.StartsWith("Walk_") || f.Sprite.name.StartsWith("Run_")))
            {
                Equip(kind); avatar.Portrait.sprite = frame.Sprite; handRig.Present(); var hand = handRig.CurrentBinding.LeftHand ? handRig.LeftHand : handRig.RightHand;
                Assert.That(Vector3.Distance(handRig.GripWorldPosition(), hand.position), Is.LessThan(.001f), frame.Sprite.name); Assert.That(handRig.WeaponRenderer.enabled, Is.True); samples++;
            }
            Assert.That(samples, Is.EqualTo(768)); yield return null;
        }
        [UnityTest] public IEnumerator CaptureFourHeldWeaponsFromEightDirectionsAndAuditActualCameraRouting()
        {
            string folder = "Docs/Verification/WeaponGrips/views-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff"); Directory.CreateDirectory(folder);
            var handRig = actor.GetComponent<WeaponHandSockets>(); var camera = rig.Output; camera.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled = false;
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            var audit = new CameraAudit { utc = DateTime.UtcNow.ToString("O"), cameras = cameras.Select(c => c.name + " enabled=" + c.enabled + " RT=" + (c.targetTexture != null ? c.targetTexture.name : "display") + " mask=" + c.cullingMask).ToArray(),
                activeDisplayCameras = cameras.Count(c => c.isActiveAndEnabled && c.targetTexture == null), worldCameraEnabled = camera.enabled, hasWorldBuffer = camera.targetTexture != null, hasPresentation = camera.GetComponent<IntegerPixelPresentation>() != null };
            File.WriteAllText(folder + "/cameras.json", JsonUtility.ToJson(audit, true));
            Assert.That(audit.activeDisplayCameras, Is.GreaterThanOrEqualTo(1), "Logical RT rendering still needs an active display target.");
            foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind))) for (int d = 0; d < 8; d++) foreach (PixelGait gait in Enum.GetValues(typeof(PixelGait)))
            {
                Equip(kind); camera.transform.position = origin + Quaternion.AngleAxis(-45 * d, Vector3.up) * Vector3.forward * 4.5f + Vector3.up * 1.8f; camera.transform.LookAt(origin + Vector3.up * .9f);
                avatar.Present(0); avatar.Portrait.sprite = avatar.Motion.Frame(gait, d, gait == PixelGait.Idle ? 0 : 2); handRig.Present(); camera.Render(); var previous = RenderTexture.active;
                try
                {
                    var image = Read(camera); var drawn = image.GetPixels32(); File.WriteAllBytes(folder + "/" + kind + "-" + gait + "-" + PixelMotionSet.Views[d] + ".png", image.EncodeToPNG()); Object.Destroy(image);
                    handRig.WeaponRenderer.enabled = false; handRig.HandOccluder.enabled = false; camera.Render(); image = Read(camera); var empty = image.GetPixels32(); Object.Destroy(image);
                    int changed = drawn.Where((p, i) => !p.Equals(empty[i])).Count(); Assert.That(changed, Is.GreaterThan(20), kind + " " + gait + " " + d + " must render real weapon pixels.");
                }
                finally { RenderTexture.active = previous; }
            }
            Assert.That(Directory.GetFiles(folder, "*.png").Length, Is.EqualTo(96)); Debug.Log("[WEAPON-GRIP-CAPTURE] " + folder + " displayCameras=" + audit.activeDisplayCameras); yield return null;
        }
        private static Texture2D Read(Camera camera)
        { RenderTexture.active = camera.targetTexture; var image = new Texture2D(camera.targetTexture.width, camera.targetTexture.height, TextureFormat.RGBA32, false); image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0); image.Apply(); return image; }
    }
}
#endif
