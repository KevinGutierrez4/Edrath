using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Atlas;
using Edrath.Exploration;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalSurfaceJourney
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        [Serializable]sealed class Sample{public float t,expectedHeight;public Vector3 position;public bool outsideLegacy;}
        [Serializable]sealed class Timeline{public List<Sample> samples;}
        string root,priorRoot,priorAppearance;Bootstrap boot;VeldrathWorldDirector world;VeldrathGround ground;readonly Driver driver=new Driver();readonly List<Sample> samples=new List<Sample>();
        Collider temporarilyDisabled;
        IEnumerator Wait(Func<bool> ready,string label,float seconds=40)
        {float until=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            samples.Clear();driver.Move=Vector2.zero;world=null;priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            root=Path.GetFullPath("Docs/Phase9/Evidence/RegionalSurface/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");boot=Bootstrap.Instance;
            Assert.That(boot.BeginCampaign(),Is.True);yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!boot.Scenes.IsLoading;},"Existing cumulative Reference");
            world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(driver,null);
            ground=Object.FindAnyObjectByType<VeldrathGround>();Assert.That(ground.RegionalSurface,Is.Not.Null);
        }
        IEnumerator Shot(string name)
        {
            world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(root+"/"+name+"-window.png",image.EncodeToPNG());Object.Destroy(image);
            VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,root+"/"+name+"-world.png");
        }
        [UnityTest]public IEnumerator RealMotorCrossesOriginalTerrainSeamAndFloorProbeRejectsDisabledCollider()
        {
            var arena=world.Host.Arena;var destination=ground.At(new Vector2(165.5f,-8.7f));var path=new NavMeshPath();
            yield return Shot("01-preserved-start");
            yield return Wait(()=>NavMesh.CalculatePath(arena.Player.transform.position,destination,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete&&path.corners.Length>0,"Connected navigation across F7 seam");
            Assert.That(Vector3.ProjectOnPlane(path.corners.Last()-destination,Vector3.up).magnitude,Is.LessThan(.5f));
            float length=path.corners.Zip(path.corners.Skip(1),(a,b)=>Vector3.Distance(a,b)).Sum();float until=Time.realtimeSinceStartup+length/2+30;
            foreach(var corner in path.corners.Skip(1))while(Vector3.ProjectOnPlane(corner-arena.Player.transform.position,Vector3.up).sqrMagnitude>.16f)
            {
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Motor must cross actual colliders, not only accept NavMesh route; actual="+arena.Player.transform.position);
                var d=corner-arena.Player.transform.position;driver.Move=new Vector2(d.x,d.z).normalized;var p=arena.Player.transform.position;var xz=new Vector2(p.x,p.z);bool extended=!VeldrathRegionalTerrainGrid.InLegacy(xz);float expected=ground.At(xz).y;
                Assert.That(p.y,Is.GreaterThan(expected-.25f),"No fall through seam");if(extended)Assert.That(Mathf.Abs(p.y-expected),Is.LessThan(.3f),"Physical mesh and authored sample agree");
                samples.Add(new Sample{t=Time.time,position=p,outsideLegacy=extended,expectedHeight=expected});yield return null;
            }
            driver.Move=Vector2.zero;yield return Wait(()=>arena.Player.RequestedPlanarVelocity.sqrMagnitude<.02f,"Movement release");
            Assert.That(Vector3.Distance(arena.Player.transform.position,destination),Is.LessThan(.8f));Assert.That(samples.Count(s=>s.outsideLegacy),Is.GreaterThan(20));
            yield return Shot("02-real-extension-arrival");
            AtlasSceneBinding atlas=null;yield return Wait(()=>{atlas=Object.FindAnyObjectByType<AtlasSceneBinding>();return atlas!=null&&atlas.Ready;},"Existing atlas adapter");
            var uv=AtlasCatalogue.ReferenceToUV(new Vector2(arena.Player.transform.position.x,arena.Player.transform.position.z));
            Assert.That(atlas.HasPhysicalPlayer,Is.True,"Atlas remains usable outside the old F7 rectangle");Assert.That(Vector2.Distance(atlas.PlayerUV,uv),Is.LessThan(.00001f));
            Assert.That(atlas.Session.Explored("veldrath",3,2),Is.True,"A new cell must come from this actual motor journey");
            int discovered=atlas.Session.DiscoveredCount;Assert.That(atlas.Open(),Is.True);yield return Shot("03-live-atlas-outside-f7");atlas.Panel.Close();
            Assert.That(atlas.Session.DiscoveredCount,Is.EqualTo(discovered),"Viewing atlas cannot discover unbound sites");
            Assert.That(atlas.Session.Capture().completedDungeons.Length,Is.Zero);
            // Probe beside the actor, never through its capsule.
            var witness=ground.At(new Vector2(destination.x+3,destination.z));var origin=witness+Vector3.up*3;
            Assert.That(Physics.Raycast(origin,Vector3.down,out var hit,5,arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore),Is.True);
            Assert.That(hit.collider.name,Does.StartWith("RegionalSurface_"));Assert.That(Mathf.Abs(hit.point.y-witness.y),Is.LessThan(.02f));
            temporarilyDisabled=hit.collider;temporarilyDisabled.enabled=false;
            Assert.That(Physics.Raycast(origin,Vector3.down,out _,5,arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore),Is.False,"Negative control: sampling data cannot masquerade as physical floor");
            temporarilyDisabled.enabled=true;temporarilyDisabled=null;
            Assert.That(Physics.Raycast(origin,Vector3.down,out _,5,arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore),Is.True);
            Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Canonical.Facts.coreClaimed,Is.False);
            File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Initial actual motor crossing from preserved F7 terrain to new surface; physical collider positive/disabled-negative/restored controls. No teleport. Not full regional traversal/doors/atlas/NPC/art/performance or native build approval.\"}");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            if(temporarilyDisabled!=null)temporarilyDisabled.enabled=true;driver.Move=Vector2.zero;Time.timeScale=1;
            File.WriteAllText(root+"/timeline.json",JsonUtility.ToJson(new Timeline{samples=samples},true));
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}
            Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
        }
    }
}
