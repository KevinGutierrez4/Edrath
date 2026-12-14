using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
 public sealed class DungeonCompletedExitJourney
 {
  sealed class Driver:IGameplayInputSource{public Vector2 Move;public InputCommand Press;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,Press);public InputCommand ConsumePressed(){var p=Press;Press=InputCommand.None;return p;}}
  [Serializable]sealed class Metric{public int dungeon;public float originalReturnLowerBound,newExitNavDistance,actualWalkSeconds;public Vector3 from,to;public bool statePreserved;}
  [Serializable]sealed class Report{public string scope="Synthetic legal completed checkpoints verify guards and return/save adapter; no new victory or real boss claim. Actual motor walks the final-room exit and a real E keyboard event through the existing interface reader triggers the campaign loader; a real rest commits to disk, because travel is intentionally in memory. Original distance is a straight-line lower bound, not the measured full return path.";public List<Metric> metrics=new List<Metric>();}
  string oldSave,oldAppearance,folder;VeldrathWorldDirector world;Driver driver=new Driver();Report report=new Report();GameplayInputReader reader;Keyboard keyboard;InputSettings previousSettings,testSettings;
  IEnumerator Wait(Func<bool> f,string label,float timeout=60){float end=Time.realtimeSinceStartup+timeout;while(!f()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),label);yield return null;}}
  IEnumerator Ready(string scene){yield return Wait(()=>{world=Object.FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene.path==scene);return world!=null&&world.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},scene);world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var control=world.Host.Arena.Binding.OrbitControl;control.ApplyApplicationFocus(true);control.ResumeWorld();control.enabled=false;reader=world.Host.Arena.Player.InputSource as GameplayInputReader;world.Host.Arena.Player.BindInput(driver,null);driver.Move=Vector2.zero;driver.Press=InputCommand.None;}
  void Relocate(Vector3 p){world.Host.Arena.Player.Teleport(p+Vector3.up*.04f,Quaternion.identity);Physics.SyncTransforms();}
  [UnityTest,Timeout(300000)]public IEnumerator CompletedExitsKeepGuardsAndUseSharedCampaignReturnWithoutGrantingCoreOrRegion()
  {
   folder="Docs/Phase9/DungeonComposition_20261205_01/ExitJourneys/"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;
   previousSettings=UnityEngine.InputSystem.InputSystem.settings;testSettings=Object.Instantiate(previousSettings);testSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;testSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=testSettings;keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
   yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
   var paths=new[]{PhaseSevenScenes.FirstLament,PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary};var sites=new[]{new Vector3(0,0,94),new Vector3(16,0,128),new Vector3(0,0,124),new Vector3(0,0,65)};
   for(int d=1;d<=4;d++)
   {
    var save=world.Host.CaptureSnapshot();save.canonicalVeldrath=new CanonicalVeldrathState();save.canonicalVeldrath.EnableRegionalCampaign();save.sceneId=d==4?PhaseSevenScenes.SanctuaryId:PhaseSevenScenes.LocalDungeonId(d-1);save.restPointId=d==4?"sanctuary-entry":PhaseSevenScenes.LocalRestId(d-1);save.referenceWorld=new ReferenceWorldState{sceneId=save.sceneId,completedEncounters=0};Assert.That(Bootstrap.Instance.TravelCampaign(save),Is.True);yield return Ready(paths[d-1]);
    var marker=Object.FindObjectsByType<DungeonCompositionPresentation>().Single(a=>a.gameObject.scene==world.gameObject.scene);yield return Wait(()=>marker.Ready,"Art/interaction binding");var exit=world.Host.Actor.GetComponent<DungeonCompletedExit>();Assert.That(exit,Is.Not.Null);Relocate(marker.ExitAnchor);yield return null;Assert.That(exit.Available,Is.False);Assert.That(marker.ExitBarrier.enabled,Is.True);Assert.That(marker.ExitObstacle.enabled,Is.True);Assert.That(world.Canonical.TryUseCompletedDungeonExit(),Is.False,"Cannot leave before victory");
    // Explicit synthetic checkpoint only, not a simulated victory or a core reward.
    if(d<4){world.Canonical.Facts.Regional.mechanismProgress[d-1]=3;if(d==3){world.Canonical.Facts.Regional.airflowMask=5;world.Canonical.Facts.Regional.airflowTouchedMask=7;}}
    else world.Canonical.Facts.totemMask=7;
    Assert.That(world.Host.Arena.RestoreEncounterCheckpoint(3),Is.True);yield return null;
    if(d==4){Assert.That(exit.Available,Is.False,"Core is required");Relocate(new Vector3(0,0,63));yield return null;Assert.That(world.Canonical.ClaimCore(),Is.True,"Real unique core claim in synthetic completed checkpoint");Assert.That(exit.Available,Is.False,"Memory revelation is required");world.Canonical.Facts.Regional.sanctuaryMemoryRevealed=true;}
    yield return Wait(()=>exit.Available,"Completed guard unlocks");yield return null;Assert.That(marker.ExitBarrier.enabled,Is.False);Assert.That(marker.ExitObstacle.enabled,Is.False);world.Host.CaptureSnapshot();int coreCount=world.Host.Actor.Session.Count("quest.nucleus_sap"),completed=world.Canonical.Facts.PreviousDungeonsCompleted;bool region=world.Canonical.Facts.NivoriaUnlocked;
    Assert.That(NavMesh.SamplePosition(sites[d-1],out var start,1,NavMesh.AllAreas),Is.True);Assert.That(NavMesh.SamplePosition(marker.ExitAnchor,out var goal,1,NavMesh.AllAreas),Is.True);var path=new NavMeshPath();Assert.That(NavMesh.CalculatePath(start.position,goal.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,Is.True);float length=path.corners.Zip(path.corners.Skip(1),(a,b)=>Vector3.Distance(a,b)).Sum(),old=Vector3.ProjectOnPlane(start.position-world.Canonical.PortalPosition,Vector3.up).magnitude;Assert.That(length,Is.LessThan(old),"New final-room route beats the original return's lower bound");
    Relocate(start.position);float began=Time.realtimeSinceStartup;foreach(var p in path.corners.Skip(1))while(Vector3.ProjectOnPlane(world.Host.Actor.transform.position-p,Vector3.up).magnitude>.25f){Assert.That(Time.realtimeSinceStartup-began,Is.LessThan(20),"Motor reaches new exit");var delta=p-world.Host.Actor.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;yield return null;}driver.Move=Vector2.zero;yield return null;Assert.That(exit.PlayerWithinExit,Is.True);
    float seconds=Time.realtimeSinceStartup-began;Assert.That(reader,Is.Not.Null);reader.Initialize(UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),world.Host.Actor.transform,world.Host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard});world.Host.Arena.Player.BindInput(reader,world.Host.Arena.Binding.CameraRig.Output.transform);for(int i=0;i<4;i++)yield return null;Assert.That(exit.Prompt,Does.StartWith("Volver"));UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Wait(()=>Bootstrap.Instance.Scenes.IsLoading||Bootstrap.Instance.Scenes.CurrentContentPath==PhaseSevenScenes.Reference,"Gameplay Interact starts return");yield return Ready(PhaseSevenScenes.Reference);
    Assert.That(world.Host.Actor.Session.Count("quest.nucleus_sap"),Is.EqualTo(coreCount));Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.EqualTo(completed));Assert.That(world.Canonical.Facts.NivoriaUnlocked,Is.EqualTo(region));var rest=world.RestPoints.OrderBy(r=>Vector3.Distance(world.Host.Actor.transform.position,r.transform.position)).First();Relocate(rest.transform.position);yield return null;Assert.That(world.TryRest(rest,out var restError),Is.True,restError);Assert.That(world.Host.Saves.Load().Success,Is.True,"The existing rest point commits the returned campaign to disk");report.metrics.Add(new Metric{dungeon=d,originalReturnLowerBound=old,newExitNavDistance=length,actualWalkSeconds=seconds,from=start.position,to=goal.position,statePreserved=true});File.WriteAllText(folder+"/Partial.json",JsonUtility.ToJson(report,true));
   }
   File.WriteAllText(folder+"/Results.json",JsonUtility.ToJson(report,true));
  }
  [UnityTearDown]public IEnumerator Cleanup(){driver.Move=Vector2.zero;driver.Press=InputCommand.None;Time.timeScale=1;if(previousSettings!=null)UnityEngine.InputSystem.InputSystem.settings=previousSettings;if(keyboard!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);if(testSettings!=null)Object.Destroy(testSettings);if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;}
 }
}
