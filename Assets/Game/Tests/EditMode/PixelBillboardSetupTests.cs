using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Edrath.Tests
{
    public sealed class PixelBillboardSetupTests
    {
        [Test]
        public void PrefabUsesTheExistingEightWayV002AnimationSetAndKeepsPhysicsSeparate()
        {
            const string path = "Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var actor = root.GetComponent<ProtagonistController>();
                var avatar = root.GetComponent<PixelMotionAvatar>();
                var capsule = root.GetComponent<CharacterController>();
                var sprite = root.GetComponentInChildren<SpriteRenderer>(true);
                var billboard = sprite.GetComponent<SpriteYBillboard>();
                var animator = sprite.GetComponent<Animator>();
                Assert.That(actor, Is.Not.Null);
                Assert.That(avatar, Is.Not.Null);
                Assert.That(capsule, Is.Not.Null);
                Assert.That(avatar.Motion.Frames.Length, Is.EqualTo(192));
                Assert.That(avatar.EffectiveController, Is.EqualTo(animator.runtimeAnimatorController));
                foreach(var clip in avatar.Motion.Controller.animationClips)
                    Assert.That(animator.runtimeAnimatorController.animationClips, Does.Contain(clip), "Original v002 clip must remain referenced.");
                Assert.That(billboard, Is.Not.Null);
                Assert.That(billboard.YawCorrection, Is.EqualTo(180));
                Assert.That(animator.applyRootMotion, Is.False);
                Assert.That(sprite.sprite, Is.EqualTo(avatar.Motion.Frame(PixelGait.Idle, 4, 0)));
                Assert.That(sprite.sharedMaterial.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                Assert.That(sprite.sharedMaterial.GetFloat("_AlphaClip"), Is.EqualTo(1));
                Assert.That(sprite.sharedMaterial.GetFloat("_Cutoff"), Is.EqualTo(.5f));
                Assert.That(sprite.sharedMaterial.IsKeywordEnabled("_ALPHATEST_ON"), Is.True);
                Assert.That(sprite.receiveShadows, Is.True);
                Assert.That(sprite.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                Assert.That(root.transform.Find("Model_ReplaceWithApprovedArt/Placeholder_NotFinalAppearance")
                    .GetComponent<Renderer>().enabled, Is.False);
                Assert.That(root.transform.Find("Model_ReplaceWithApprovedArt/DirectionReference")
                    .GetComponent<Renderer>().enabled, Is.False);
                Assert.That(root.GetComponentInChildren<PixelContactShadow>(true), Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<Collider>(true).Count(c => c != capsule), Is.EqualTo(0));
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [Test]
        public void PrototypeRoomRetainsCinemachineFollowAndUsesIntegerPixelPresentation()
        {
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/PrototypeRoom.unity", OpenSceneMode.Additive);
            try
            {
                var rig = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ThirdPersonCameraRig>(true)).Single();
                Assert.That(rig.VirtualCamera, Is.Not.Null);
                Assert.That(rig.VirtualCamera.Follow, Is.Not.Null);
                Assert.That(rig.Output.orthographic, Is.False);
                Assert.That(rig.Settings.Distance, Is.EqualTo(6));
                Assert.That(rig.Settings.Height, Is.EqualTo(2.8f));
                Assert.That(rig.Settings.Inclination, Is.EqualTo(17));
                Assert.That(rig.Settings.VerticalFieldOfView, Is.EqualTo(55));
                Assert.That(rig.Output.allowMSAA, Is.False);
                Assert.That(rig.Output.GetComponent<IntegerPixelPresentation>(), Is.Not.Null);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }
    }
}
