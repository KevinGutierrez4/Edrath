using System;
using System.Linq;
using Edrath.CameraSystem;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Tests
{
    public sealed class ProtagonistConfigurationTests
    {
        [Test] public void MovementFrameIsCameraRelativeButDoesNotFeedAutoFollowBackIntoHeldInput()
        {
            var view=new GameObject("fixture-view");
            try{
                var frame=new CameraRelativeMoveFrame();view.transform.rotation=Quaternion.Euler(17,90,0);
                Assert.That(Vector3.Distance(frame.Resolve(Vector2.up,view.transform),Vector3.right),Is.LessThan(.001f));
                view.transform.rotation=Quaternion.Euler(17,180,0);
                Assert.That(Vector3.Distance(frame.Resolve(Vector2.up,view.transform),Vector3.right),Is.LessThan(.001f));
                frame.Resolve(Vector2.zero,view.transform);
                Assert.That(Vector3.Distance(frame.Resolve(Vector2.up,view.transform),Vector3.back),Is.LessThan(.001f));
                Assert.That(frame.Resolve(new Vector2(.3f,.4f),view.transform).magnitude,Is.EqualTo(.5f).Within(.001f));
                Assert.That(frame.Resolve(Vector2.one,view.transform).magnitude,Is.EqualTo(1).Within(.001f));
            }finally{UnityEngine.Object.DestroyImmediate(view);}
        }
        [Test] public void VerticalCameraFallbackStillProducesPlanarMovement()
        {
            var view=new GameObject("fixture-view");
            try{view.transform.rotation=Quaternion.Euler(90,0,0);var v=new CameraRelativeMoveFrame().Resolve(Vector2.up,view.transform);
                Assert.That(v.y,Is.EqualTo(0).Within(.001f));Assert.That(v.magnitude,Is.EqualTo(1).Within(.001f));}
            finally{UnityEngine.Object.DestroyImmediate(view);}
        }
        [Test] public void InvalidDimensionsAndNonFiniteSettingsAreRejected()
        {
            var p=ScriptableObject.CreateInstance<PlayerMovementSettings>();
            try{p.Height=.6f;Assert.Throws<ArgumentException>(()=>p.Validate());p.Height=1.8f;p.Gravity=float.NaN;Assert.Throws<ArgumentException>(()=>p.Validate());}
            finally{UnityEngine.Object.DestroyImmediate(p);}
        }
        [Test] public void PrefabSeparatesMotorPresentationAndCameraReferenceWithoutDeviceReadersOrRigidbodies()
        {
            var root=PrefabUtility.LoadPrefabContents("Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab");
            try{
                var player=root.GetComponent<ProtagonistController>();var model=root.GetComponent<ProtagonistPresentation>();
                Assert.That(player,Is.Not.Null);Assert.That(root.GetComponentsInChildren<CharacterController>(true).Length,Is.EqualTo(1));
                Assert.That(root.GetComponentsInChildren<Rigidbody>(true).Length,Is.Zero);
                Assert.That(root.GetComponentsInChildren<GameplayInputReader>(true).Length,Is.Zero);
                Assert.That(model.ModelRoot,Is.Not.Null);Assert.That(model.CameraReference,Is.Not.Null);
                Assert.That(model.CameraReference.localPosition,Is.EqualTo(Vector3.zero));Assert.That(root.transform.localScale,Is.EqualTo(Vector3.one));
                player.Settings.Validate();
                Assert.That(player.Motor.Capsule.height,Is.EqualTo(player.Settings.Height).Within(.001f));
                Assert.That(player.Motor.Capsule.radius,Is.EqualTo(player.Settings.Radius).Within(.001f));
            }finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        [Test] public void PrototypeReusesOneInputReaderAndBindsBothCameraModesToTheActor()
        {
            var old=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene(PhaseOneScenes.PrototypeRoom,OpenSceneMode.Additive);
            try{
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Component>(true)).ToArray();
                var player=all.OfType<ProtagonistController>().Single();var rig=all.OfType<ThirdPersonCameraRig>().Single();
                Assert.That(all.OfType<GameplayInputReader>().Count(),Is.EqualTo(1));Assert.That(all.OfType<ProtagonistSceneBinding>().Count(),Is.EqualTo(1));
                Assert.That(rig.Target,Is.EqualTo(player.CameraReference));
                Assert.That(all.OfType<OrthographicFollowRig>().Single().Target,Is.EqualTo(player.CameraReference));
                Assert.That((player.Settings.GroundLayers.value&(1<<player.gameObject.layer)),Is.Zero);
                Assert.That((rig.Settings.ObstacleLayers.value&(1<<player.gameObject.layer)),Is.Zero);
            }finally{EditorSceneManager.CloseScene(scene,true);if(old.IsValid()&&old.isLoaded)SceneManager.SetActiveScene(old);}
        }
        [Test] public void AddingAControllerAlsoProvidesItsRequiredPresentationAndMotor()
        {
            var root=new GameObject("controller-composition-fixture");
            try{
                root.AddComponent<ProtagonistController>();
                Assert.That(root.GetComponent<CharacterMotor3D>(),Is.Not.Null);
                Assert.That(root.GetComponent<CharacterController>(),Is.Not.Null);
                Assert.That(root.GetComponent<ProtagonistPresentation>(),Is.Not.Null);
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        [Test] public void RejectingAnInvalidProfileLeavesThePreviousControllerConfigurationIntact()
        {
            var root=PrefabUtility.LoadPrefabContents("Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab");
            var valid=ScriptableObject.CreateInstance<PlayerMovementSettings>();
            var invalid=ScriptableObject.CreateInstance<PlayerMovementSettings>();
            try{
                var player=root.GetComponent<ProtagonistController>();player.ApplySettings(valid);
                invalid.Gravity=float.NaN;
                Assert.Throws<ArgumentException>(()=>player.ApplySettings(invalid));
                Assert.That(player.Settings,Is.SameAs(valid),"A rejected update must not poison the next simulation step.");
                Assert.That(player.Motor.Capsule.height,Is.EqualTo(valid.Height));
            }finally{
                PrefabUtility.UnloadPrefabContents(root);
                UnityEngine.Object.DestroyImmediate(valid);UnityEngine.Object.DestroyImmediate(invalid);
            }
        }
    }
}
