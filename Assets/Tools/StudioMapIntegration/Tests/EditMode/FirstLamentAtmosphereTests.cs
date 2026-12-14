using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using Edrath.StudioMap.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.StudioMap.Tests
{
    public sealed class FirstLamentAtmosphereTests
    {
        [Test]public void BackgroundsAndRoomMaterialsExistWithoutAddingGameplaySolids()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);var state=Object.FindAnyObjectByType<FirstLamentAtmosphere>();Assert.That(state,Is.Not.Null);Assert.That(state.Background.Length,Is.EqualTo(4));Assert.That(state.Background.All(r=>r.enabled&&r.sharedMaterial.shader.name=="Universal Render Pipeline/Unlit"),Is.True);Assert.That(state.GetComponentsInChildren<Collider>().Length,Is.Zero);
            var shell=Object.FindAnyObjectByType<FirstLamentArchitecture>();var target=shell.Presentation.transform.Find("ApprovedConceptPresentation");
            if(target==null)Assert.That(state.RoomStone.Select(r=>r.sharedMaterial.GetColor("_BaseColor")).Distinct().Count(),Is.EqualTo(4));
            else{Assert.That(state.RoomStone.Length,Is.EqualTo(4));Assert.That(state.RoomStone.All(r=>r.sharedMaterial.name=="RecessedMortar"),Is.True,"Approved coherent ashlar kit has one backing mortar, with room identity from architecture/light");Assert.That(target.Find("BevelledMasonryCourses").GetComponent<Renderer>().sharedMaterial.name,Is.EqualTo("WeatheredAshlar"));}
            Assert.That(state.AuthoredTriangles,Is.LessThan(18000));
        }
        [Test]public void OnlyThreeLocalRealtimeLightsAndNoNewShadowMaps()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);var state=Object.FindAnyObjectByType<FirstLamentAtmosphere>();Assert.That(state.LocalLights.Length,Is.EqualTo(3));Assert.That(state.LocalLights.All(l=>l.enabled&&l.shadows==LightShadows.None&&l.lightmapBakeType==LightmapBakeType.Realtime),Is.True);var prior=Object.FindAnyObjectByType<FirstLamentRoomArt>();Assert.That(prior.VisualRoot.GetComponentsInChildren<Light>(true).Count(l=>l.enabled),Is.EqualTo(3));
        }
        [TestCase(0,0,0,true)][TestCase(-7,4,0,false)][TestCase(0,0,-12,false)]
        public void WorldLabelFramingKeepsCentreAndRejectsHudOrBehindCamera(float x,float y,float z,bool expected)
        {
            var go=new GameObject("label projection test");try{var camera=go.AddComponent<Camera>();camera.enabled=false;camera.transform.position=new Vector3(0,0,-10);camera.fieldOfView=60;camera.aspect=16/9f;Assert.That(CanonicalWorldLabel.FitsGameplayFrame(camera,new Bounds(new Vector3(x,y,z),Vector3.one*.3f),18),Is.EqualTo(expected));}finally{Object.DestroyImmediate(go);}
        }
        [Test]public void HiddenLabelReappearsWhenItReturnsToTheWorldFrame()
        {
            var cameraObject=new GameObject("label camera");var labelObject=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try{
                var camera=cameraObject.AddComponent<Camera>();camera.enabled=false;camera.transform.position=new Vector3(0,0,-10);camera.aspect=16/9f;
                var label=labelObject.AddComponent<CanonicalWorldLabel>();label.KeepInGameplayFrame=true;var renderer=labelObject.GetComponent<Renderer>();
                label.Refresh(camera);Assert.That(renderer.enabled,Is.True,"initial centre visibility");
                labelObject.transform.position=new Vector3(-7,4,0);label.Refresh(camera);Assert.That(renderer.enabled,Is.False,"HUD zone hides label");
                labelObject.transform.position=Vector3.zero;label.Refresh(camera);Assert.That(renderer.enabled,Is.True,"return to centre restores visibility");
                // OnDisable is a PlayMode lifecycle message; exercised by the real acceptance journey.
            }finally{Object.DestroyImmediate(labelObject);Object.DestroyImmediate(cameraObject);}
        }
    }
}
