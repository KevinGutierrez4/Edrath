using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Unity.Profiling;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
 public sealed class LivingDungeonJourney
 {
  sealed class Driver:IGameplayInputSource
  {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
  [Serializable]sealed class Point{public int dungeon;public Vector3 from,to,arrived;public float seconds,maxHeight;public bool grounded;}
  [Serializable]sealed class Cost{public int dungeon;public long triangles,drawCalls,sets;public float medianFrameMs,p95FrameMs;}
  [Serializable]sealed class MotionSample{public int dungeon;public float maximumUpVectorChange;public bool frozenOnPause;}
  [Serializable]sealed class Evidence{public string scope="Real existing motor walks added pockets/ramps; diagnostic relocation only between isolated sites. No combat or real-device/FPS guarantee from these walks.";public List<Point> points=new List<Point>();public List<Cost> cost=new List<Cost>();public List<MotionSample> motion=new List<MotionSample>();}
  string oldSave,oldAppearance,folder;VeldrathWorldDirector world;LivingDungeonAmbience marker;Driver driver=new Driver();Evidence evidence=new Evidence();
  IEnumerator Wait(Func<bool> ready,string label,float timeout=50){float until=Time.realtimeSinceStartup+timeout;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
  IEnumerator Ready(string scene)
  {
   yield return Wait(()=>{world=Object.FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene.path==scene);return world!=null&&world.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Campaign world ready");
   world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var control=world.Host.Arena.Binding.OrbitControl;control.ApplyApplicationFocus(true);control.ResumeWorld();control.enabled=false;
   marker=Object.FindObjectsByType<LivingDungeonAmbience>().FirstOrDefault(m=>m.gameObject.scene==world.gameObject.scene);if(scene!=PhaseSevenScenes.Reference)yield return Wait(()=>marker!=null&&marker.Ready,"New presentation follows existing campaign initialization");
   world.Host.Arena.Player.BindInput(driver,null);driver.Move=Vector2.zero;
  }
  void Relocate(Vector3 point){var cc=world.Host.Actor.GetComponent<CharacterController>();cc.enabled=false;world.Host.Actor.transform.position=point+Vector3.up*.035f;cc.enabled=true;Physics.SyncTransforms();}
  IEnumerator Walk(Vector3 target,int dungeon)
  {
   var actor=world.Host.Actor.transform;float start=Time.realtimeSinceStartup,highest=actor.position.y;bool grounded=false;var row=new Point{dungeon=dungeon,from=actor.position,to=target};
   while(Vector3.Distance(Vector3.ProjectOnPlane(actor.position-target,Vector3.up),Vector3.zero)>.2f)
   {
    var delta=target-actor.position;driver.Move=new Vector2(delta.x,delta.z).normalized;yield return null;highest=Mathf.Max(highest,actor.position.y);grounded|=world.Host.Arena.Player.GetComponent<Edrath.Player.CharacterMotor3D>().Grounded;
    Assert.That(Time.realtimeSinceStartup-start,Is.LessThan(10),"Real motor route blocked at "+actor.position+" toward "+target);
   }
   driver.Move=Vector2.zero;row.arrived=actor.position;row.seconds=Time.realtimeSinceStartup-start;row.maxHeight=highest;row.grounded=grounded;evidence.points.Add(row);File.WriteAllText(folder+"/PartialResults.json",JsonUtility.ToJson(evidence,true));Assert.That(grounded,Is.True);
  }
  [UnityTest,Timeout(300000)]public IEnumerator AddedCurvesAndGentleRisesAreWalkableAndPresentationStaysStateDriven()
  {
   folder="Docs/Phase9/DungeonLivingInteriors_20261204_01/Journeys/"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;
   yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
   for(int d=2;d<=4;d++)
   {
    var snapshot=world.Host.CaptureSnapshot();snapshot.canonicalVeldrath.EnableRegionalCampaign();snapshot.sceneId=d==4?PhaseSevenScenes.SanctuaryId:PhaseSevenScenes.LocalDungeonId(d-1);snapshot.restPointId=d==4?"sanctuary-entry":PhaseSevenScenes.LocalRestId(d-1);snapshot.referenceWorld=new ReferenceWorldState{sceneId=snapshot.sceneId,completedEncounters=0};Assert.That(Bootstrap.Instance.TravelCampaign(snapshot),Is.True);yield return Ready(d==2?PhaseSevenScenes.WhisperGrove:d==3?PhaseSevenScenes.BlackPollen:PhaseSevenScenes.Sanctuary);
    var points=marker.JourneyWaypoints;for(int i=0;i<points.Length;i+=3)
    {
     Assert.That(NavMesh.SamplePosition(points[i],out var start,1,NavMesh.AllAreas),Is.True);Assert.That(NavMesh.SamplePosition(points[i+1],out var end,1,NavMesh.AllAreas),Is.True);var path=new NavMeshPath();Assert.That(NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,Is.True,"New pocket complete path");
     Relocate(start.position);yield return Walk(end.position,d);Assert.That(world.Host.Actor.transform.position.y,Is.GreaterThan(.13f),"Actor climbed actual gentle rise");yield return Walk(start.position,d);
    }
    Assert.That(marker.RenderedGateSegments,Is.GreaterThan(0));Assert.That(marker.HiddenPrototypeLabels,Is.GreaterThan(0));Assert.That(marker.LocalAudio.All(a=>a.isPlaying),Is.True,"Registered localized ambience playing");
    var moving=marker.Motion.Where(m=>m.Target!=null).Select(m=>m.Target).ToArray();Assert.That(moving.Length,Is.GreaterThan(0));
    var initialUp=moving.Select(t=>t.localRotation*Vector3.up).ToArray();float maximumChange=0,clock=marker.MotionClock,until=Time.realtimeSinceStartup+1;
    while(Time.realtimeSinceStartup<until){yield return null;for(int i=0;i<moving.Length;i++)maximumChange=Mathf.Max(maximumChange,Vector3.Distance(initialUp[i],moving[i].localRotation*Vector3.up));}
    Assert.That(marker.MotionClock,Is.GreaterThan(clock));Assert.That(maximumChange,Is.GreaterThan(.00001f),"Actual decorative transforms move; vector distance avoids subdegree Quaternion.Angle rounding");
    Time.timeScale=0;clock=marker.MotionClock;var paused=moving.Select(t=>t.localRotation).ToArray();yield return new WaitForSecondsRealtime(.12f);Assert.That(marker.MotionClock,Is.EqualTo(clock));for(int i=0;i<moving.Length;i++)Assert.That(moving[i].localRotation.Equals(paused[i]),Is.True,"Decoration freezes on pause");Time.timeScale=1;
    evidence.motion.Add(new MotionSample{dungeon=d,maximumUpVectorChange=maximumChange,frozenOnPause=true});
    if(d==3)
    {
     // Reproduce the exact straight trajectory that stalled in the initial full regression.
     Relocate(new Vector3(-4.970524f,.04f,64.16899f));yield return Walk(new Vector3(16,0,58.7f),d);
     yield return Walk(new Vector3(-4.970524f,0,64.16899f),d);
     // State observation only; actual E valve gameplay is verified by RegionalBlackPollenJourney.
     int original=world.Canonical.Facts.Regional.airflowMask;world.Canonical.Facts.Regional.airflowMask=0;yield return null;var a=marker.AirflowDirections.ToArray();world.Canonical.Facts.Regional.airflowMask=7;yield return null;for(int i=0;i<3;i++)Assert.That(Vector3.Dot(a[i],marker.AirflowDirections[i]),Is.LessThan(-.99f));world.Canonical.Facts.Regional.airflowMask=original;
    }
    using(var tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count"))using(var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count"))using(var sets=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count"))
    {
     var times=new List<float>();float last=Time.realtimeSinceStartup;for(int f=0;f<100;f++){yield return null;float now=Time.realtimeSinceStartup;if(f>=10)times.Add((now-last)*1000);last=now;}
     times.Sort();evidence.cost.Add(new Cost{dungeon=d,triangles=tris.Valid?tris.LastValue:-1,drawCalls=draws.Valid?draws.LastValue:-1,sets=sets.Valid?sets.LastValue:-1,medianFrameMs=times[times.Count/2],p95FrameMs=times[(int)(times.Count*.95f)]});
    }
   }
   File.WriteAllText(folder+"/Results.json",JsonUtility.ToJson(evidence,true));
  }
  [UnityTearDown]public IEnumerator Cleanup(){driver.Move=Vector2.zero;Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Return menu");}Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;}
 }
}
