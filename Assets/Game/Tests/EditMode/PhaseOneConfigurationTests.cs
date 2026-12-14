using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Edrath.CameraSystem;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Persistence;
using Edrath.SceneFlow;
using Edrath.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace Edrath.Tests
{
    public sealed class PhaseOneConfigurationTests
    {
        [Serializable] private sealed class Baseline { public Entry[] files; }
        [Serializable] private sealed class Entry { public string path; public string sha256; }

        [Test] public void OriginalFilesAndGuidsRemainExceptApprovedConfigurationAndCinemachinePackageFiles()
        {
            var data=JsonUtility.FromJson<Baseline>("{\"files\":"+File.ReadAllText("Docs/Verification/Phase1Baseline.json")+"}");
            // Cinemachine and the protagonist collision layer were authorized after Phase 1.
            string[] expectedChanges={"Assets/InputSystem_Actions.inputactions","ProjectSettings/ProjectSettings.asset","ProjectSettings/EditorBuildSettings.asset",
                "Packages/manifest.json","Packages/packages-lock.json","ProjectSettings/TagManager.asset"};
            foreach(var entry in data.files.Where(x=>!expectedChanges.Contains(x.path)))
            {
                Assert.That(File.Exists(entry.path),Is.True,entry.path);
                using(var sha=SHA256.Create())using(var stream=File.OpenRead(entry.path))
                {
                    string actual=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
                    // Unity 6000.5.5f1's first Windows build serializes two default URP fields and
                    // removes two missing template component references. Exact audited result only.
                    if(entry.path=="Assets/Settings/DefaultVolumeProfile.asset")
                        Assert.That(actual,Is.EqualTo(entry.sha256).Or.EqualTo("463776C51AE49D4FEF980E8FD268081B2F505610D79315003FAAE1ACFF8F4115").Or.EqualTo("D31338E82C78790990D446C5F2A76E663151D9112B2BF1DCE65F62ED99ECB28F"),entry.path);
                    // VisualAudit removes only missing legacy renderer references. The exact hash
                    // and all 19 preserved volume subassets are checked in VisualAuditCorrectionTests.
                    else if(entry.path=="Assets/Settings/PC_Renderer.asset")
                        Assert.That(actual,Is.EqualTo(entry.sha256).Or.EqualTo("24F53A0A15CB2489021785773587598BF85992785802520ABC3F187C58E27B43"),entry.path);
                    else if(entry.path=="Assets/Settings/PC_RPAsset.asset")
                        Assert.That(actual,Is.EqualTo(entry.sha256).Or.EqualTo("7B3794060807BB7989938DAE6B6B1102800334925A1436F8427FED7043ADBC6F"),entry.path);
                    else if(entry.path=="Assets/Settings/UniversalRenderPipelineGlobalSettings.asset")
                        Assert.That(actual,Is.EqualTo(entry.sha256).Or.EqualTo("B619EC67A31D4CEF359D4BC9AF26ACB4814ADD421E5B786C69EFB7928C6ACFB5"),entry.path);
                    else Assert.That(actual,Is.EqualTo(entry.sha256),entry.path);
                }
            }
            Assert.That(AssetDatabase.AssetPathToGUID("Assets/InputSystem_Actions.inputactions"),Is.EqualTo("052faaac586de48259a63d0c4782560b"));
        }

        [Test] public void OriginalInputMapsIdsAndSchemesArePreserved()
        {
            var original=InputActionAsset.FromJson(File.ReadAllText("Docs/Verification/Phase1OriginalInput.json"));
            try
            {
                var current=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
                foreach(var map in original.actionMaps) Assert.That(current.FindActionMap(map.id).ToJson(),Is.EqualTo(map.ToJson()),map.name);
                Assert.That(current.controlSchemes.ToArray(),Is.EqualTo(original.controlSchemes.ToArray()));
                var gameplay=current.FindActionMap(GameplayInputReader.MapName,true);
                Assert.That(gameplay.actions.Count,Is.EqualTo(11));
                foreach(string action in new[]{"AttackBasic","AttackStrong","Dodge","Block","Special","UseItem","Interact","Pause"})
                {
                    var bindings=gameplay[action].bindings;
                    Assert.That(bindings.Any(x=>x.groups.Contains("Keyboard&Mouse")),Is.True,action);
                    Assert.That(bindings.Any(x=>x.groups.Contains("Gamepad")),Is.True,action);
                }
            }
            finally {UnityEngine.Object.DestroyImmediate(original);}
        }

        [TestCase(PhaseOneScenes.Boot)]
        [TestCase(PhaseOneScenes.MainMenu)]
        [TestCase(PhaseOneScenes.PrototypeRoom)]
        public void SceneHasNoMissingScriptsOrBrokenObjectReferences(string path)
        {
            var old=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                foreach(var root in scene.GetRootGameObjects()) foreach(var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject),Is.Zero,transform.name);
                    foreach(var component in transform.GetComponents<Component>())
                    {
                        var serialized=new SerializedObject(component);var iterator=serialized.GetIterator();
                        while(iterator.Next(true)) if(iterator.propertyType==SerializedPropertyType.ObjectReference)
                            Assert.That(iterator.objectReferenceValue==null && !iterator.objectReferenceEntityIdValue.Equals(default(UnityEngine.EntityId)),Is.False,path+" "+transform.name+"."+iterator.propertyPath);
                    }
                }
                if(path==PhaseOneScenes.Boot)Assert.That(All<Bootstrap>(scene).Length,Is.EqualTo(1));
                else
                {
                    Assert.That(All<EventSystem>(scene).Length,Is.EqualTo(1));
                    var ui=All<InputSystemUIInputModule>(scene).Single();
                    Assert.That(ui.submit.action.name,Is.EqualTo("Submit"));
                    Assert.That(ui.actionsAsset,Is.EqualTo(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions")));
                }
                if(path==PhaseOneScenes.PrototypeRoom)
                {
                    var previousCamera = All<OrthographicFollowRig>(scene).Single();
                    Assert.That(previousCamera.Target,Is.Not.Null);
                    Assert.That(previousCamera.enabled,Is.False,"Previous rig must remain recoverable without competing for the camera.");
                    Assert.That(All<ThirdPersonCameraRig>(scene).Single().Target,Is.EqualTo(previousCamera.Target));
                    Assert.That(All<UnityEngine.Camera>(scene).Single().orthographic,Is.False);
                    Assert.That(All<GameplayInputReader>(scene).Length,Is.EqualTo(1));
                    Assert.That(All<RestPoint>(scene).Single().Id,Is.EqualTo(PhaseOneScenes.RestPointId));
                    Assert.That(All<PrototypeRoomView>(scene).Length,Is.EqualTo(1));
                }
            }
            finally {EditorSceneManager.CloseScene(scene,true);if(old.IsValid()&&old.isLoaded)SceneManager.SetActiveScene(old);}
        }

        [Test] public void BootIsFirstAndTemplateSceneRemainsInBuild()
        {
            Assert.That(EditorBuildSettings.scenes[0].path,Is.EqualTo(PhaseOneScenes.Boot));
            Assert.That(EditorBuildSettings.scenes.Any(s=>s.path=="Assets/Scenes/SampleScene.unity"&&s.enabled),Is.True);
            Assert.That(PlayerSettings.defaultScreenWidth*9,Is.EqualTo(PlayerSettings.defaultScreenHeight*16));
        }

        [Test] public void OrthographicRigFollowsAnchorAndPreservesReferenceFrame()
        {
            var obj=new GameObject("fixture-camera",typeof(UnityEngine.Camera),typeof(OrthographicFollowRig));
            var target=new GameObject("fixture-anchor");
            try
            {
                var camera=obj.GetComponent<UnityEngine.Camera>();camera.aspect=16f/9f;
                var rig=obj.GetComponent<OrthographicFollowRig>();rig.Bind(target.transform);
                Assert.That(camera.orthographic,Is.True);
                var viewport=camera.WorldToViewportPoint(target.transform.position);
                Assert.That(viewport.x,Is.EqualTo(0.5f).Within(0.001f));Assert.That(viewport.y,Is.EqualTo(0.5f).Within(0.001f));
                float referenceWidth=camera.orthographicSize*camera.aspect;
                camera.aspect=4f/3f;rig.ApplyNow();Assert.That(camera.orthographicSize*camera.aspect,Is.GreaterThanOrEqualTo(referenceWidth-0.001f));
                var before=camera.transform.position;target.transform.position=new Vector3(3,0,-2);rig.ApplyNow();
                Assert.That(Vector3.Distance(camera.transform.position-before,target.transform.position),Is.LessThan(0.001f));
                Vector2 pointer=camera.WorldToScreenPoint(target.transform.position+Vector3.right*3);
                Assert.That(AimProjector.TryPointerDirection(camera,pointer,target.transform.position,out var direction),Is.True);
                Assert.That(Vector3.Dot(direction,Vector3.right),Is.GreaterThan(0.999f));
            }
            finally {UnityEngine.Object.DestroyImmediate(obj);UnityEngine.Object.DestroyImmediate(target);}
        }

        private static T[] All<T>(Scene scene) where T:Component => scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<T>(true)).ToArray();
    }
}
