using System;
using System.IO;
using System.Collections;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.Phase6;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
namespace Edrath.Atlas.Tests
{
    public sealed class AtlasJourneys
    {
        [UnityTest]public IEnumerator ReferenceMarkersMatchAllRealResourceObjectsAndBothRestPoints()
        {
            var sites=AtlasCatalogue.Load().regions[0].sites;
            foreach(var source in world.Host.Sources){var p=source.transform.position;Assert.That(Array.Exists(sites,s=>s.sceneId==PhaseSevenScenes.ReferenceId&&Vector2.Distance(s.worldXZ,new Vector2(p.x,p.z))<.02f),Is.True,"Unmapped real source: "+source.PersistentId);}
            foreach(var point in world.RestPoints){var p=point.transform.position;Assert.That(Array.Exists(sites,s=>s.kind==AtlasSiteKind.Rest&&Vector2.Distance(s.worldXZ,new Vector2(p.x,p.z))<.02f),Is.True,"Unmapped real rest: "+point.Id);}
            yield return null;
        }
        AtlasSceneBinding atlas;VeldrathWorldDirector world;
        [UnitySetUp]public IEnumerator Setup()
        {
            Time.timeScale=1;InventoryDemoHost.PersistenceRootOverride=Path.GetFullPath("Temp/AtlasJourneySaves/"+Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseSevenScenes.Reference,new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(PhaseSevenScenes.Reference);
#endif
            float until=Time.realtimeSinceStartup+30;while((atlas=UnityEngine.Object.FindAnyObjectByType<AtlasSceneBinding>())==null||!atlas.Ready){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until));yield return null;}world=UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>();world.AutomaticEncounters=false;
            // Exercise the existing explicit focus lifecycle. This is not physical Alt+Tab evidence.
            world.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);world.Host.Arena.Binding.OrbitControl.ResumeWorld();yield return null;yield return null;yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(atlas!=null&&atlas.Panel!=null)atlas.Panel.Close();InventoryDemoHost.PersistenceRootOverride=null;Time.timeScale=1;yield return null;}
        [UnityTest]public IEnumerator AtlasModalSuspendsGameplayButPreservesExistingCameraRigAndDoesNotDiscoverViewedRegions()
        {
            var host=world.Host;var rig=host.Arena.Binding.CameraRig;var before=atlas.Session.Capture();Assert.That(atlas.Open(),Is.True);yield return null;Assert.That(host.Arena.Player.InputSuspended,Is.True);Assert.That(host.Panel.Mode,Is.EqualTo("Atlas"));Assert.That(host.Arena.Binding.CameraRig,Is.SameAs(rig));Assert.That(Time.timeScale,Is.EqualTo(1));
            for(int i=0;i<4;i++){atlas.Panel.ShowRegion(i);yield return null;Assert.That(atlas.Panel.Rig.RegionIndex,Is.EqualTo(i));Assert.That(atlas.Session.Available("nivoria"),Is.False);}Assert.That(atlas.Session.DiscoveredCount,Is.EqualTo(before.discoveredSites.Length));atlas.Panel.Close();Assert.That(host.Arena.Player.InputSuspended,Is.False);Assert.That(host.Panel.IsOpen,Is.False);Assert.That(atlas.Panel.Opened,Is.False);
        }
        [UnityTest]public IEnumerator PanZoomSelectionClampAndAtlasCameraRemainIndependentOfCinemachine()
        {
            Assert.That(atlas.Open(),Is.True);yield return null;var rig=atlas.Panel.Rig;Assert.That(rig.TriangleCount,Is.GreaterThan(20000));Assert.That(rig.View.CompareTag("MainCamera"),Is.False);Assert.That(rig.View.cullingMask,Is.EqualTo(1<<AtlasWorldRig.Layer));atlas.Panel.ShowRegion(3);float initial=rig.Zoom;rig.ZoomAt(.5f,Vector2.one*.5f);Assert.That(rig.Zoom,Is.LessThan(initial));rig.Pan(new Vector2(10000,10000));Assert.That((rig.Centre-AtlasCatalogue.Load().regions[3].worldCentre).magnitude,Is.LessThan(90));atlas.Panel.Select("ignaroth.dungeon.4");Assert.That(atlas.Panel.SelectedSite,Is.EqualTo("ignaroth.dungeon.4"));Assert.That(atlas.Panel.Description.text,Does.Contain("bloqueada"));yield return null;
        }
        [UnityTest]public IEnumerator ActualWorldPositionDiscoversNearbySourceAndHostSaveAndReloadPreserveIt()
        {
            var host=world.Host;var ground=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>();host.Arena.Player.Teleport(ground.At(new Vector2(3,8))+Vector3.up*.04f,Quaternion.identity);yield return null;yield return null;Assert.That(atlas.Session.Discovered("veldrath.reference.herb.1"),Is.True);var save=host.CaptureSnapshot();Assert.That(save.exploration,Is.Not.Null);host.Saves.Save(save);atlas.Session.Restore(null);Assert.That(atlas.Session.DiscoveredCount,Is.Zero);Assert.That(host.LoadTrial(),Is.True);Assert.That(atlas.Session.Discovered("veldrath.reference.herb.1"),Is.True);
        }
        [UnityTest]public IEnumerator ReopeningAtlasReusesOneRigWithoutDuplicatedLaunchersOrLossOfInventoryModal()
        {
            Assert.That(atlas.Open(),Is.True);yield return null;var rig=atlas.Panel.Rig;for(int i=0;i<6;i++){atlas.Panel.Close();Assert.That(atlas.Open(),Is.True);yield return null;Assert.That(atlas.Panel.Rig,Is.SameAs(rig));}Assert.That(UnityEngine.Object.FindObjectsByType<AtlasWorldRig>().Length,Is.EqualTo(1));atlas.Panel.Close();Assert.That(world.Host.Panel.Open(),Is.True);Assert.That(atlas.Open(),Is.False);world.Host.Panel.Close();
        }
    }
}
