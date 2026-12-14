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
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
 public sealed class DungeonCompositionJourney
 {
  sealed class Driver:IGameplayInputSource{public Vector2 Move;public InputCommand Press;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,Press);public InputCommand ConsumePressed(){var p=Press;Press=InputCommand.None;return p;}}
  [Serializable]sealed class WalkRow{public int dungeon;public Vector3 from,to,actual;public float seconds;}
  [Serializable]sealed class ViewRow{public int dungeon,yaw,occluders;public string file;public Vector3 actor;}
  [Serializable]sealed class Report{public string scope="Isolated campaign; actual motor walks new doorway pairs, diagnostic relocation between sites. Real rests separate independent geometry probes. Toxic volume updates suspended only for fixed pictures and restored immediately; live poison/combat tested separately. Training unlocks enable four basics; no kill/balance/human-device claim. Original gate is not opened by this fixture.";public List<WalkRow> walks=new List<WalkRow>();public List<ViewRow> views=new List<ViewRow>();public int emittedBasics,realRests;}
  string oldSave,oldAppearance,folder;VeldrathWorldDirector world;DungeonCompositionPresentation art;Driver driver=new Driver();Report report=new Report();
  IEnumerator Wait(Func<bool> f,string label,float timeout=70){float end=Time.realtimeSinceStartup+timeout;while(!f()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),label);yield return null;}}
  IEnumerator Ready(string scene){yield return Wait(()=>{world=Object.FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene.path==scene);return world!=null&&world.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},scene);world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var control=world.Host.Arena.Binding.OrbitControl;control.ApplyApplicationFocus(true);control.ResumeWorld();control.enabled=false;world.Host.Arena.Player.BindInput(driver,null);driver.Move=Vector2.zero;if(scene!=PhaseSevenScenes.Reference){art=Object.FindObjectsByType<DungeonCompositionPresentation>().Single(a=>a.gameObject.scene==world.gameObject.scene);yield return Wait(()=>art.Ready,"Scene art initialized");}}
  void Relocate(Vector3 p){world.Host.Arena.Player.Teleport(p+Vector3.up*.04f,Quaternion.identity);Physics.SyncTransforms();}
  IEnumerator RestFixture(){yield return Wait(()=>!world.Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Rest recovery",8);var rest=world.RestPoints[0];Relocate(rest.transform.position);driver.Move=Vector2.zero;yield return null;Assert.That(world.TryRest(rest,out var error),Is.True,error);report.realRests++;}
  IEnumerator Walk(Vector3 p,int dungeon)
  {
   var actor=world.Host.Actor.transform;var start=actor.position;var path=new NavMeshPath();Assert.That(NavMesh.CalculatePath(start,p,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,Is.True,"Complete path through authored door");float began=Time.realtimeSinceStartup;
   foreach(var corner in path.corners.Skip(1))while(Vector3.ProjectOnPlane(actor.position-corner,Vector3.up).magnitude>.28f){Assert.That(Time.realtimeSinceStartup-began,Is.LessThan(20),"Motor stuck at "+actor.position+" toward "+p);var delta=corner-actor.position;driver.Move=new Vector2(delta.x,delta.z).normalized;yield return null;Assert.That(actor.position.y,Is.GreaterThan(-.1f));}
   driver.Move=Vector2.zero;Assert.That(Vector3.ProjectOnPlane(actor.position-p,Vector3.up).magnitude,Is.LessThan(.55f));report.walks.Add(new WalkRow{dungeon=dungeon,from=start,to=p,actual=actor.position,seconds=Time.realtimeSinceStartup-began});File.WriteAllText(folder+"/Partial.json",JsonUtility.ToJson(report,true));
  }
  [UnityTest,Timeout(480000)]public IEnumerator FourDungeonCompositionUsesTheExistingMotorWeaponsAndOrbit()
  {
   folder=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??"Docs/Phase9/DungeonComposition_20261205_01/Journeys","Walk")+"/"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;
   yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
   var paths=new[]{PhaseSevenScenes.FirstLament,PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary};var sites=new[]{new Vector3(0,0,29),new Vector3(24,0,62),new Vector3(0,0,31),new Vector3(0,0,36)};
   for(int d=1;d<=4;d++)
   {
    var save=world.Host.CaptureSnapshot();save.canonicalVeldrath.EnableRegionalCampaign();save.sceneId=d==4?PhaseSevenScenes.SanctuaryId:PhaseSevenScenes.LocalDungeonId(d-1);save.restPointId=d==4?"sanctuary-entry":PhaseSevenScenes.LocalRestId(d-1);save.referenceWorld=new ReferenceWorldState{sceneId=save.sceneId,completedEncounters=0};Assert.That(Bootstrap.Instance.TravelCampaign(save),Is.True);yield return Ready(paths[d-1]);
    yield return RestFixture();for(int n=0;n<art.WalkSites.Length;n+=2){Assert.That(NavMesh.SamplePosition(art.WalkSites[n],out var from,.7f,NavMesh.AllAreas),Is.True);Assert.That(NavMesh.SamplePosition(art.WalkSites[n+1],out var to,.7f,NavMesh.AllAreas),Is.True);Relocate(from.position);yield return Walk(to.position,d);yield return Walk(from.position,d);Assert.That(world.Host.Arena.PlayerVitals.Alive,Is.True,"Geometry probe survives");yield return RestFixture();}
    Assert.That(NavMesh.SamplePosition(sites[d-1],out var point,1,NavMesh.AllAreas),Is.True);Relocate(point.position);var rig=world.Host.Arena.Binding.CameraRig;
    var volumes=Object.FindObjectsByType<PollenExposureVolume>().Where(v=>v.gameObject.scene==world.gameObject.scene).ToArray();var enabled=volumes.Select(v=>v.enabled).ToArray();foreach(var v in volumes)v.enabled=false;
    try{for(int yaw=0;yaw<360;yaw+=45){rig.SetOrbitAngles(yaw,28);yield return new WaitForSecondsRealtime(.28f);string file="D"+d+"-Y"+yaw+".png";VeldrathCapture.RenderInteger(rig.Output,folder+"/"+file,1280,720);report.views.Add(new ViewRow{dungeon=d,yaw=yaw,occluders=art.OccludedCount,file=file,actor=world.Host.Actor.transform.position});}}finally{for(int i=0;i<volumes.Length;i++)volumes[i].enabled=enabled[i];}
    yield return RestFixture();Assert.That(world.Host.Arena.PlayerVitals.Alive,Is.True,"Weapon fixture alive at real refuge");
    var combat=world.Host.Arena.Player.GetComponent<WeaponCombat>();var actions=world.Host.Arena.Player.GetComponent<CharacterActions>();int emitted=0;Action<WeaponCombat> observer=_=>emitted++;combat.AttackReleased+=observer;
    foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){yield return Wait(()=>!actions.Busy,"Weapon recovery",8);combat.UnlockForTraining(kind);Assert.That(combat.TryEquip(kind),Is.True,"Equip "+kind+" alive="+world.Host.Arena.PlayerVitals.Alive);int before=combat.Activations,oldEmitted=emitted;driver.Press=InputCommand.AttackBasic;yield return Wait(()=>combat.Activations>before&&emitted>oldEmitted,"Basic attack executes with "+kind,8);}
    combat.AttackReleased-=observer;report.emittedBasics+=emitted;driver.Press=InputCommand.None;yield return Wait(()=>!actions.Busy,"Final weapon recovery",8);
    if(d==4)foreach(var name in new[]{"RootGate0","RootGate1"}){var gate=world.gameObject.scene.GetRootGameObjects().Single(g=>g.name==name);var connector=gate.transform.Find("ArchitectureBoundGateRoots");Assert.That(connector,Is.Not.Null);Assert.That(connector.GetComponentsInChildren<Collider>(true),Is.Empty);Assert.That(connector.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(art.GateConnectors));}
   }
   // Open-room pictures need not occlude anything. Probe a new root from its adjacent
   // walkable ground rather than weakening the cutaway assertion or moving a camera by hand.
   bool responded=false;foreach(var r in art.Cutaway.Where(r=>r.name.Contains("RootButtress")).Take(4))
   {
    var p=r.bounds.center;p.y=0;p.x-=Mathf.Sign(p.x)*1.6f;if(!NavMesh.SamplePosition(p,out var probe,1.5f,NavMesh.AllAreas))continue;Relocate(probe.position);
    for(int yaw=0;yaw<360;yaw+=45){world.Host.Arena.Binding.CameraRig.SetOrbitAngles(yaw,28);yield return new WaitForSecondsRealtime(.25f);if(art.OccludedCount>0){responded=true;VeldrathCapture.RenderInteger(world.Host.Arena.Binding.CameraRig.Output,folder+"/Cutaway-Probe.png",1280,720);break;}}if(responded)break;
   }
   Assert.That(report.emittedBasics,Is.EqualTo(16));Assert.That(responded||report.views.Any(v=>v.occluders>0),Is.True,"Cutaway responded in an actual adjacent-root view");File.WriteAllText(folder+"/Results.json",JsonUtility.ToJson(report,true));
  }
  [UnityTearDown]public IEnumerator Cleanup(){driver.Move=Vector2.zero;driver.Press=InputCommand.None;Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu cleanup");}Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;}
 }
}
