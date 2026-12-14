// Cumulative settlement acceptance: production motor, public services, support, residents and camera evidence.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.ArtTests;
using Edrath.Core;
using Edrath.SceneFlow;
using Edrath.InputSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
 public sealed class SettlementPolishJourney
 {
  sealed class Driver:IGameplayInputSource {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
  [Serializable]sealed class Metric {public string kind,id,basis;public Vector3 position,size;public float terrainBaseDifference;}
  [Serializable]sealed class View {public string file;public Vector3 player,camera;public float yaw,pitch,fov;}
  [Serializable]sealed class Route {public string id,status;public Vector3 start,end,actual;public float distance;public bool reached;}
  [Serializable]sealed class Resident {public string id,activity;public float travelledDelta,phase;public Vector3 start,end;}
  [Serializable]sealed class Evidence {public string utc,scope;public int residents;public List<Metric> objects=new List<Metric>();public List<View> views=new List<View>();public List<Route> routes=new List<Route>();public List<Resident> life=new List<Resident>();}
  string prior,appearance,folder;VeldrathWorldDirector world;VeldrathGround ground;readonly Driver driver=new Driver();readonly Evidence evidence=new Evidence();
  IEnumerator Wait(Func<bool> ready,string label,float seconds=150){float end=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(label);yield return null;}}
  Vector3 Floor(float x,float z)=>ground.At(new Vector2(x,z))+Vector3.up*.04f;
  void Place(Vector3 position,float yaw){driver.Move=Vector2.zero;world.Host.Arena.Player.Teleport(Floor(position.x,position.z),Quaternion.Euler(0,yaw,0));}
  IEnumerator Shot(string name,Vector3 position,float yaw,float pitch=17)
  {
   Place(position,yaw);var rig=world.Host.Arena.Binding.CameraRig;rig.SnapToTarget();if(rig.IsFreeOrbit)rig.SetOrbitAngles(yaw,pitch);
   for(int i=0;i<4;i++)yield return null;
   string file=name+".png";VeldrathCapture.Render(rig.Output,Path.Combine(folder,file));
   evidence.views.Add(new View{file=file,player=world.Host.Arena.Player.transform.position,camera=rig.Output.transform.position,yaw=rig.RenderedYaw,pitch=rig.RenderedPitch,fov=rig.Output.fieldOfView});
   if(name=="06-WorkshopLane"){
    var pivot=world.Host.Arena.Player.transform.position+new Vector3(0,1.6f,-.35f);var hits=Physics.SphereCastAll(pivot,.35f,new Vector3(-6,1.1f,0).normalized,7,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    string Hierarchy(Transform t){string p=t.name;while(t.parent!=null){t=t.parent;p=t.name+"/"+p;}return p;}
    File.WriteAllText(Path.Combine(folder,"RuntimeCameraObstacles.txt"),string.Join("\n",hits.OrderBy(h=>h.distance).Select(h=>h.distance+" "+Hierarchy(h.collider.transform)+" "+h.collider.bounds)));
    float until=Time.time+1.2f;while(Time.time<until)yield return null;VeldrathCapture.Render(rig.Output,Path.Combine(folder,"06-WorkshopLane-settled.png"));File.WriteAllText(Path.Combine(folder,"CameraSettled.txt"),Vector3.Distance(rig.Output.transform.position,world.Host.Arena.Player.transform.position).ToString("R"));
   }
   Debug.Log("[SETTLEMENT REVIEW] "+name+" player="+world.Host.Arena.Player.transform.position);
  }
  void Body(SpriteRenderer body,string kind,string id)
  {
   if(body==null||body.sprite==null)return;
   bool readable=body.sprite.texture.isReadable;var b=readable?WorldScaleAudit.OpaqueBounds(body):body.bounds;
   evidence.objects.Add(new Metric{kind=kind,id=id,basis=readable?"opaque alpha >=128":"renderer bounds including transparent margins",position=b.center,size=b.size,terrainBaseDifference=b.min.y-ground.At(new Vector2(b.center.x,b.center.z)).y});
  }
  IEnumerator Walk(string id,Vector3 target,bool elevated=false)
  {
   var actor=world.Host.Arena.Player;var route=new Route{id=id,start=actor.transform.position,end=elevated?target:Floor(target.x,target.z)};
   var path=new NavMeshPath();bool found=NavMesh.SamplePosition(route.end,out var hit,1.5f,NavMesh.AllAreas)&&NavMesh.CalculatePath(actor.transform.position,hit.position,NavMesh.AllAreas,path);
   route.status=found?path.status.ToString():"NoPath";evidence.routes.Add(route);
   if(found&&path.status==NavMeshPathStatus.PathComplete)
   {
    float deadline=Time.realtimeSinceStartup+45;bool timedOut=false;
    foreach(var corner in path.corners.Skip(1))
    {
     while(Vector3.ProjectOnPlane(corner-actor.transform.position,Vector3.up).sqrMagnitude>.0324f)
     {
      if(Time.realtimeSinceStartup>deadline){timedOut=true;break;}
      var before=actor.transform.position;var delta=corner-before;driver.Move=Vector2.ClampMagnitude(new Vector2(delta.x,delta.z)*3,1);yield return null;
      route.distance+=Vector3.ProjectOnPlane(actor.transform.position-before,Vector3.up).magnitude;
     }
     if(timedOut)break;
    }
    route.reached=Vector3.ProjectOnPlane(route.end-actor.transform.position,Vector3.up).magnitude<.7f;
   }
   driver.Move=Vector2.zero;route.actual=actor.transform.position;
   File.WriteAllText(Path.Combine(folder,"Measurements.json"),JsonUtility.ToJson(evidence,true));
  }
  [UnityTest,Timeout(600000)]public IEnumerator SettlementVisualAndFunctionalAcceptance()
  {
   folder=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");if(string.IsNullOrEmpty(folder))folder=Path.GetFullPath(".phase-evidence/SettlementPolish_20261209/Adhoc/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
   prior=Bootstrap.TestPersistenceRoot;appearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.Combine(folder,"IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
   yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
   yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<Edrath.UI.MainMenuView>()!=null,"Boot/menu");
   Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True,"Existing campaign entry");
   yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Current campaign world");
   world.Canonical.AutomaticEncounters=false;ground=Object.FindAnyObjectByType<VeldrathGround>();Assert.That(ground,Is.Not.Null);
   var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
   var actor=world.Host.Arena.Player;actor.BindInput(driver,null);UrbanLifeDirector life=null;
   yield return Wait(()=>{life=Object.FindAnyObjectByType<UrbanLifeDirector>();return life!=null&&life.Ready;},"Urban residents");
   var data=Resources.Load<UrbanLifeDefinition>("F9CitySliceLife");var town=Resources.Load<VeldrathSettlementContent>("F9Settlements");
   evidence.utc=DateTime.UtcNow.ToString("O");evidence.scope="Existing Boot -> campaign in VeldrathReference. Isolated save. Offscreen production camera PNGs without overlay UI. Setup teleports between viewpoints; route samples use original protagonist motor and NavMesh. Temporary overhead camera only for layout. No production edits, cart, build or artistic approval.";evidence.residents=life.Residents.Count;
   Body(actor.GetComponent<PixelMotionAvatar>().Portrait,"hero","approved protagonist");
   foreach(var r in life.Residents)Body(r.Body,"resident",r.Definition.Id);
   foreach(var r in Object.FindObjectsByType<RegionalServiceKeeperView>())Body(r.Body,"service",r.name);
   foreach(var r in Object.FindObjectsByType<CanonicalExplorerView>())Body(r.Body,"explorer",r.name);
   foreach(var r in Object.FindObjectsByType<VeldrathApothecaryView>())Body(r.Body,"apothecary",r.name);
   foreach(var spec in town.Buildings.Where(b=>b.Settlement==0))
   {
    var go=GameObject.Find(spec.Id);if(go==null)continue;var renderers=go.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();if(renderers.Length==0)continue;
    var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
    evidence.objects.Add(new Metric{kind="building",id=spec.Id,basis="combined enabled mesh bounds, terrain at centre is not a support proof",position=bounds.center,size=bounds.size,terrainBaseDifference=bounds.min.y-ground.At(new Vector2(bounds.center.x,bounds.center.z)).y});
   }
   yield return Shot("01-approach",data.Plaza+new Vector3(0,0,48),180);
   yield return Shot("02-north-street",data.Plaza+new Vector3(0,0,22),180);
   yield return Shot("03-plaza",data.Plaza+new Vector3(-2,0,4),180);
   yield return Shot("04-plaza-reverse",data.Plaza+new Vector3(-2,0,-4),0);
   yield return Shot("05-courtyard",data.Plaza+new Vector3(-10.5f,0,-17),0);
   foreach(var street in data.Streets){yield return Shot("06-"+street.Label,street.Points[street.Points.Length/2],90);}
   foreach(var service in town.Services.Where(s=>s.Id.StartsWith("campaign:f9:town0:")))yield return Shot("07-service-"+service.Kind,service.Position+Vector3.back*3,0);
   yield return Shot("08-west-edge",data.Plaza+new Vector3(-39,0,0),90);
   yield return Shot("09-south-edge",data.Plaza+new Vector3(0,0,-47),0);
   var residentStart=life.Residents.Select(r=>r.transform.position).ToArray();var distances=life.Residents.Select(r=>r.DistanceTravelled).ToArray();Place(data.Plaza+new Vector3(0,0,12),180);float until=Time.time+10;while(Time.time<until)yield return null;
   for(int i=0;i<life.Residents.Count;i++){var r=life.Residents[i];evidence.life.Add(new Resident{id=r.Definition.Id,activity=r.Activity.ToString(),start=residentStart[i],end=r.transform.position,travelledDelta=r.DistanceTravelled-distances[i],phase=r.AnimationPhase});}
   Place(data.Plaza+new Vector3(0,0,15),180);yield return null;yield return Walk("north street to plaza",data.Plaza);
   foreach(var street in data.Streets){Place(street.Points[0],90);yield return null;yield return Walk(street.Label,street.Points[street.Points.Length-1]);}
   File.WriteAllText(Path.Combine(folder,"Measurements.json"),JsonUtility.ToJson(evidence,true));
   Assert.That(evidence.views.Count,Is.GreaterThanOrEqualTo(10)); yield return VerifyPolish(life,data,town);Assert.That(evidence.objects.Count(o=>o.kind=="building"),Is.GreaterThanOrEqualTo(20));
   Assert.That(evidence.views.All(v=>File.Exists(Path.Combine(folder,v.file))&&new FileInfo(Path.Combine(folder,v.file)).Length>10000),Is.True,"Fresh nonempty camera evidence");
  }
  IEnumerator VerifyPolish(UrbanLifeDirector life,UrbanLifeDefinition data,VeldrathSettlementContent town)
  {
   Assert.That(life.Residents.Count,Is.EqualTo(10));Assert.That(life.Residents.Count(r=>!r.Definition.Conversing),Is.EqualTo(6));
   Assert.That(evidence.objects.Where(o=>o.kind=="building").All(o=>o.size.y>7.5f&&o.size.y<9.1f),Is.True,"House height normalized against original hero");
   Assert.That(Mathf.Abs(evidence.objects.Single(o=>o.kind=="hero").size.y-2.1154327f),Is.LessThan(.02f),"Hero size preserved");
   Assert.That(evidence.routes.All(r=>r.reached),Is.True,"Three existing streets pass with original motor");
   var workshop=evidence.views.Single(v=>v.file=="06-WorkshopLane.png");Assert.That(Vector3.Distance(workshop.camera,workshop.player),Is.GreaterThan(3.5f),"Widened workshop street improves physical camera clearance");
   var signs=Object.FindObjectsByType<SettlementSignSurface>();Assert.That(signs.Length,Is.EqualTo(3));foreach(var sign in signs){Assert.That(sign.Faces.Length,Is.EqualTo(2));foreach(var face in sign.Faces)Assert.That(face.GetComponent<Renderer>().sharedMaterial.shader.name,Is.EqualTo("Edrath/Veldrath/InscribedWorldText"));Assert.That(Vector3.Dot(sign.Faces[0].transform.forward,sign.Faces[1].transform.forward),Is.LessThan(-.99f));}
   foreach(var service in town.Services.Where(s=>s.Id.StartsWith("campaign:f9:town0:")))
   {
    Place(service.Position+Vector3.back*1.6f,0);yield return null;var source=world.Host.Sources.Single(s=>s.PersistentId==service.Id);Assert.That(world.Host.Nearest(),Is.SameAs(source));Assert.That(world.Host.Interact(),Is.True,service.Id);Assert.That(world.Host.Panel.IsOpen&&world.Host.Arena.Player.InputSuspended,Is.True);Assert.That(Cursor.visible&&Cursor.lockState==CursorLockMode.None,Is.True);world.Host.Stations.Close();yield return null;Assert.That(world.Host.Arena.Player.InputSuspended,Is.False);
   }
   Place(data.Plaza+Vector3.back*10,0);var positions=life.Residents.Select(r=>r.transform.position).ToArray();var phases=life.Residents.Select(r=>r.AnimationPhase).ToArray();Time.timeScale=0;for(int i=0;i<12;i++)yield return null;Assert.That(life.Residents.Select((r,i)=>Vector3.Distance(r.transform.position,positions[i])<.02f&&Mathf.Abs(r.AnimationPhase-phases[i])<.001f).All(v=>v),Is.True,"Pause holds all ten residents");Time.timeScale=1;
   var access=Object.FindAnyObjectByType<VeldrathHouseAccess>();Assert.That(access,Is.Not.Null);var entries=access.Landings.Where(l=>l.BuildingId.StartsWith("F9Town1")).ToArray();int connected=0;
   foreach(var entry in entries){var path=new NavMeshPath();bool ok=NavMesh.SamplePosition(entry.Approach,out var a,.7f,NavMesh.AllAreas)&&NavMesh.SamplePosition(entry.Platform,out var b,.7f,NavMesh.AllAreas)&&NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;Assert.That(ok,Is.True,entry.Id);connected++;}
   foreach(string id in new[]{"F9Town1Building2","F9Town1Building5","F9Town1Building6","F9Town1Building12","F9Town1Building16"})
   {
    var entry=entries.First(l=>l.BuildingId==id);Place(entry.Approach,0);yield return null;yield return Walk("Moved porch "+id,entry.Platform,true);Assert.That(evidence.routes.Last().reached,Is.True,id);Assert.That(Mathf.Abs(world.Host.Arena.Player.transform.position.y-entry.Platform.y),Is.LessThan(.22f),"Original motor reaches physical porch "+id);
   }
   var route=Object.FindAnyObjectByType<FirstLamentRoute>();int gateIndex=Array.FindIndex(route.Path,p=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(249.6f,21.6f))>66);Assert.That(gateIndex,Is.GreaterThan(3));Place(route.Path[Mathf.Min(gateIndex+4,route.Path.Length-1)],90);yield return null;yield return Walk("Across existing western arrival route",route.Path[gateIndex-4]);Assert.That(evidence.routes.Last().reached,Is.True,"Gate keeps actual campaign road passable");
   world.Host.Arena.Player.BindInput(driver,null);yield return new FirstLamentRouteAcceptanceProxy().Check(world,folder);
   File.WriteAllText(Path.Combine(folder,"Acceptance.txt"),"All three original services/nearest selection and modal ownership. Ten residents pause. "+connected+" first-town public landings connected; four shifted houses reached by original motor. House/hero scale and workshop camera clearance checked. Original story facts untouched. Camera renders, not native-window or performance approval.");
   File.WriteAllText(Path.Combine(folder,"Measurements.json"),JsonUtility.ToJson(evidence,true));
  }
  sealed class FirstLamentRouteAcceptanceProxy
  {
   public IEnumerator Check(VeldrathWorldDirector world,string folder){var route=Object.FindAnyObjectByType<FirstLamentRoute>();Assert.That(route,Is.Not.Null);var p=route.Path.OrderBy(v=>Mathf.Abs(Vector2.Distance(new Vector2(v.x,v.z),new Vector2(249.6f,21.6f))-66)).First();var rig=world.Host.Arena.Binding.CameraRig;world.Host.Arena.Player.Teleport(p+Vector3.up*.04f,Quaternion.LookRotation(Vector3.right));rig.SnapToTarget();if(rig.IsFreeOrbit)rig.SetOrbitAngles(90,17);for(int i=0;i<4;i++)yield return null;VeldrathCapture.Render(rig.Output,Path.Combine(folder,"11-actual-western-gate.png"));}
  }
  [UnityTest,Timeout(600000)]public IEnumerator ExistingResidentMovementYieldPauseAndServicesRemainUsable()
  {
   folder=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");if(string.IsNullOrEmpty(folder))folder=Path.GetFullPath(".phase-evidence/SettlementPolish_20261209/Adhoc/"+Guid.NewGuid().ToString("N"));folder=Path.Combine(folder,"CityRegression");Directory.CreateDirectory(folder);prior=Bootstrap.TestPersistenceRoot;appearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.Combine(folder,"IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
   yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Regression Boot");Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True);
   yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Regression campaign");world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
   yield return new CitySliceAcceptance(folder,(ok,label)=>Assert.That(ok,Is.True,label)).Run();
  }
  [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;driver.Move=Vector2.zero;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Return to menu");}Bootstrap.TestPersistenceRoot=prior;AppearanceProfileStore.TestRoot=appearance;}
 }
}
