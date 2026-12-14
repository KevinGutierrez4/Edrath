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
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Unity.Profiling;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
 public sealed class GroveFinishJourney
 {
  sealed class Driver:IGameplayInputSource{public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
  [Serializable]class WalkRow{public Vector3 from,to,actual;public float maxY,seconds;}
  [Serializable]class Report{public string scope="Isolated campaign; diagnostic relocation between room probes, actual unchanged motor walks each sampled mound and return. No combat victory from this fixture. Original full Grove functional regression is separate. Runtime camera used for32 room views; virtual input, no human art/device/FPS approval.";public List<WalkRow> walks=new List<WalkRow>();public int views,hints;public float maxSlope,medianMs,p95Ms;public long triangles,setPass;}
  string oldSave,oldAppearance,folder;VeldrathWorldDirector world;GroveGroundPresentation marker;Driver driver=new Driver();Report report=new Report();
  IEnumerator Wait(Func<bool> f,string label,float timeout=65){float end=Time.realtimeSinceStartup+timeout;while(!f()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),label);yield return null;}}
  IEnumerator Ready(string path){yield return Wait(()=>{world=Object.FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene.path==path);return world!=null&&world.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},path);world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(driver,null);}
  void At(Vector3 p){world.Host.Arena.Player.Teleport(p+Vector3.up*.05f,Quaternion.identity);Physics.SyncTransforms();}
  IEnumerator Walk(Vector3 target)
  {
   var actor=world.Host.Actor.transform;var row=new WalkRow{from=actor.position,to=target,maxY=actor.position.y};var path=new NavMeshPath();Assert.That(NavMesh.CalculatePath(actor.position,target,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,Is.True,"Terrain probe complete route");float begin=Time.realtimeSinceStartup;
   foreach(var p in path.corners.Skip(1))while(Vector3.ProjectOnPlane(p-actor.position,Vector3.up).magnitude>.25f){Assert.That(Time.realtimeSinceStartup-begin,Is.LessThan(20),"Mound motor stalled at "+actor.position+" toward "+p);var delta=p-actor.position;driver.Move=new Vector2(delta.x,delta.z).normalized;row.maxY=Mathf.Max(row.maxY,actor.position.y);Assert.That(actor.position.y,Is.GreaterThan(-.1f));yield return null;}
   driver.Move=Vector2.zero;for(int n=0;n<3;n++)yield return null;row.actual=actor.position;row.seconds=Time.realtimeSinceStartup-begin;report.walks.Add(row);File.WriteAllText(folder+"/Partial.json",JsonUtility.ToJson(report,true));
  }
  [UnityTest,Timeout(420000)]public IEnumerator FinishedGroveRetainsMotorCluesAndReadableViews()
  {
   folder="Docs/Phase9/GroveFinish_20261205_01/Journeys/"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;
   yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
   var save=world.Host.CaptureSnapshot();save.canonicalVeldrath.EnableRegionalCampaign();save.sceneId=PhaseSevenScenes.LocalDungeonId(1);save.restPointId=PhaseSevenScenes.LocalRestId(1);save.referenceWorld=new ReferenceWorldState{sceneId=save.sceneId,completedEncounters=0};Assert.That(Bootstrap.Instance.TravelCampaign(save),Is.True);yield return Ready(PhaseSevenScenes.WhisperGrove);marker=Object.FindAnyObjectByType<GroveGroundPresentation>();yield return Wait(()=>marker!=null&&marker.Ready,"Ground/whisper presentation");Assert.That(marker.FinishedHints,Is.EqualTo(6));var finish=Object.FindAnyObjectByType<GroveFinishPresentation>();yield return Wait(()=>finish!=null&&finish.Ready,"Finished Grove presentation");Assert.That(finish.ZoneRoots.Length,Is.EqualTo(4));Assert.That(finish.GetComponentsInChildren<Collider>(),Is.Empty);var verts=marker.CollisionGround.vertices;var tris=marker.CollisionGround.triangles;for(int n=0;n<tris.Length;n+=3)report.maxSlope=Mathf.Max(report.maxSlope,Vector3.Angle(Vector3.Cross(verts[tris[n+1]]-verts[tris[n]],verts[tris[n+2]]-verts[tris[n]]).normalized,Vector3.up));
   var library=Resources.Load<GroveWhisperLibrary>("F9GroveWhispers");foreach(var hint in world.gameObject.scene.GetRootGameObjects().Where(g=>g.name.StartsWith("WhisperHint"))){int n=int.Parse(hint.name.Substring("WhisperHint".Length));int visible=hint.GetComponentsInChildren<Renderer>().Count(r=>r.name.StartsWith("SapSeal")&&r.enabled);Assert.That(visible,Is.EqualTo(library.Find(n/2,n%2).TrueHint?3:1));Assert.That(hint.transform.Find("CarvedRootPillar").GetComponent<Renderer>().sharedMaterial,Is.SameAs(marker.ClueWood));report.hints++;}
   var combat=world.Host.Arena.Player.GetComponent<WeaponCombat>();combat.UnlockForTraining(WeaponKind.Bow);Assert.That(combat.TryEquip(WeaponKind.Bow),Is.True);var rig=world.Host.Arena.Binding.CameraRig;
   for(int room=0;room<4;room++){Assert.That(NavMesh.SamplePosition(GroveGroundLayout.Rooms[room],out var p,1,NavMesh.AllAreas),Is.True);At(p.position);for(int yaw=0;yaw<360;yaw+=45){rig.SetOrbitAngles(yaw,28);yield return new WaitForSecondsRealtime(.3f);VeldrathCapture.RenderInteger(rig.Output,folder+"/Room"+room+"-Y"+yaw+".png",1280,720);report.views++;}}
   var goals=new[]{new Vector3(-8.8f,0,27),new Vector3(8.3f,0,31),new Vector3(19,0,57),new Vector3(30,0,65),new Vector3(-8.3f,0,87),new Vector3(8.7f,0,96),new Vector3(10.2f,0,121),new Vector3(26,0,135)};
   for(int i=0;i<goals.Length;i++)
   {
    var start=GroveGroundLayout.Rooms[i/2];Assert.That(NavMesh.SamplePosition(start,out var a,1,NavMesh.AllAreas),Is.True);Assert.That(NavMesh.SamplePosition(goals[i],out var b,1.2f,NavMesh.AllAreas),Is.True);At(a.position);yield return Walk(b.position);Assert.That(world.Host.Actor.transform.position.y,Is.GreaterThan(.12f),"Actor actually climbs earth, not a flat floor beneath visual terrain");yield return Walk(a.position);Assert.That(world.Host.Actor.transform.position.y,Is.LessThan(.12f),"Returns to preserved clear combat centre");
   }
   var mist=marker.GetComponentsInChildren<ParticleSystem>();Time.timeScale=0;yield return null;var times=mist.Select(p=>p.time).ToArray();yield return new WaitForSecondsRealtime(.15f);for(int i=0;i<mist.Length;i++)Assert.That(mist[i].time,Is.EqualTo(times[i]).Within(.0001f));Time.timeScale=1;
   using(var triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count"))using(var sets=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count")){var ms=new List<float>();float last=Time.realtimeSinceStartup;for(int n=0;n<100;n++){yield return null;float now=Time.realtimeSinceStartup;if(n>=10)ms.Add((now-last)*1000);last=now;}ms.Sort();report.medianMs=ms[ms.Count/2];report.p95Ms=ms[(int)(ms.Count*.95f)];report.triangles=triangles.Valid?triangles.LastValue:-1;report.setPass=sets.Valid?sets.LastValue:-1;}
   yield return ScenicBudget(finish);File.WriteAllText(folder+"/Results.json",JsonUtility.ToJson(report,true));
  }
  [Serializable]sealed class PerfRow{public bool detailed;public int window;public float median,p95;public long triangles,setPass;}
  [Serializable]sealed class PerfRows{public string scope="Editor-windowed; same actor/camera. Incremental scenic meshes/effects/spotlights toggled only; forest floor material, ambient and replacement-bank state held fixed. Underlying physical geometry unchanged. Three alternating 90-frame windows each. Not release FPS.";public string gpu,pipeline;public int width,height;public PerfRow[] rows;}
  IEnumerator ScenicBudget(GroveFinishPresentation finish)
  {
   var effects=finish.Effects;Time.timeScale=0;yield return null;float clock=finish.MotionClock;var times=effects.Select(p=>p.time).ToArray();yield return new WaitForSecondsRealtime(.15f);Assert.That(finish.MotionClock,Is.EqualTo(clock));for(int i=0;i<times.Length;i++)Assert.That(effects[i].time,Is.EqualTo(times[i]).Within(.0001f));Time.timeScale=1;
   var rows=new List<PerfRow>();using(var tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count"))using(var sets=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count"))
   {for(int w=0;w<6;w++){bool detailed=w%2==1;finish.gameObject.SetActive(detailed);for(int warm=0;warm<30;warm++)yield return null;var ms=new List<float>();float last=Time.realtimeSinceStartup;for(int n=0;n<90;n++){yield return null;float now=Time.realtimeSinceStartup;ms.Add((now-last)*1000);last=now;}ms.Sort();rows.Add(new PerfRow{detailed=detailed,window=w/2,median=ms[45],p95=ms[85],triangles=tris.Valid?tris.LastValue:-1,setPass=sets.Valid?sets.LastValue:-1});}}
   finish.gameObject.SetActive(true);File.WriteAllText(folder+"/PresentationBudget.json",JsonUtility.ToJson(new PerfRows{gpu=SystemInfo.graphicsDeviceName,pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name,width=Screen.width,height=Screen.height,rows=rows.ToArray()},true));
  }
  [UnityTearDown]public IEnumerator Cleanup(){driver.Move=Vector2.zero;Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;}
 }
}
