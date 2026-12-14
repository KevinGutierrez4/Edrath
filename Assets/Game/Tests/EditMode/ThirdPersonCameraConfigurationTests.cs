using System.Linq;
using Edrath.CameraSystem;
using Edrath.Core;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Tests
{
    public sealed class ThirdPersonCameraConfigurationTests
    {
        [Test] public void CinemachineThreeIsResolvedAtTheAuthorizedVersion()
        {
            var package=UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(CinemachineCamera).Assembly);
            Assert.That(package,Is.Not.Null);Assert.That(package.name,Is.EqualTo("com.unity.cinemachine"));
            Assert.That(package.version,Is.EqualTo("3.1.7"));
        }
        [Test] public void CameraHasOneOutputNoInputOrbitAndARecoverableLegacyRig()
        {
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.OpenScene(PhaseOneScenes.PrototypeRoom,OpenSceneMode.Additive);
            try {
                var components=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).ToArray();
                var rig=components.OfType<ThirdPersonCameraRig>().Single();
                Assert.That(components.OfType<UnityEngine.Camera>().Count(),Is.EqualTo(1));
                Assert.That(components.OfType<CinemachineBrain>().Count(),Is.EqualTo(1));
                Assert.That(components.OfType<CinemachineCamera>().Count(),Is.EqualTo(1));
                Assert.That(components.Any(c=>c!=null&&c.GetType().Name.Contains("InputAxisController")),Is.False);
                Assert.That(rig.VirtualCamera.Follow.IsChildOf(rig.Target),Is.False,"Camera tracking pose must not inherit target rotation directly.");
                Assert.That(rig.Output.transform.parent,Is.Null);
                Assert.That(rig.Target.GetComponentInParent<Edrath.Player.ProtagonistController>(),Is.Not.Null);
                Assert.That((rig.Settings.ObstacleLayers.value&(1<<rig.Target.gameObject.layer)),Is.Zero,"Fixture collider must not occlude its own camera.");
                var legacy=components.OfType<OrthographicFollowRig>().Single();var serialized=new SerializedObject(legacy);
                Assert.That(serialized.FindProperty("offset").vector3Value,Is.EqualTo(new Vector3(0,12,-12)));
                Assert.That(serialized.FindProperty("angles").vector3Value,Is.EqualTo(new Vector3(45,0,0)));
                Assert.That(serialized.FindProperty("referenceHalfHeight").floatValue,Is.EqualTo(9));
                Assert.That(legacy.enabled,Is.False);Assert.That(rig.enabled,Is.True);
                Assert.That(components.OfType<CharacterController>().Count(),Is.EqualTo(1));
                Assert.That(components.OfType<Rigidbody>().Count(),Is.Zero);
            } finally {EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        }
    }
}
