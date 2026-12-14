using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalRoadJourney
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        [Serializable]sealed class Sample{public float time,expectedHeight,physicalHeight;public Vector3 position;public string ground;}
        [Serializable]sealed class Timeline{public List<Sample> samples;}
        [Serializable]sealed class Result{public bool passed,fromPreservedEntry;public int route,samples;public float length;public string scope;}
        string root,priorRoot,priorAppearance;Bootstrap boot;VeldrathWorldDirector world;VeldrathGround ground;VeldrathRegionalRoadNetwork network;readonly Driver driver=new Driver();readonly List<Sample> samples=new List<Sample>();float nextSample;
        IEnumerator Wait(Func<bool> ready,string label,float seconds=45)
        {float until=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            samples.Clear();driver.Move=Vector2.zero;world=null;nextSample=0;priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            root=Path.GetFullPath("Docs/Phase9/Evidence/RegionalRoads/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");boot=Bootstrap.Instance;
            Assert.That(boot.BeginCampaign(),Is.True);yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!boot.Scenes.IsLoading;},"Reference campaign");
            world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(driver,null);
            ground=Object.FindAnyObjectByType<VeldrathGround>();network=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");Assert.That(network,Is.Not.Null);network.Validate();
        }
        void Trace()
        {
            var player=world.Host.Arena.Player;var p=player.transform.position;float expected=ground.At(new Vector2(p.x,p.z)).y;
            Assert.That(p.y,Is.GreaterThan(expected-.25f),"No fall through terrain/seam");Assert.That(p.y-expected,Is.LessThan(.5f),"No flight or hidden movement bypass");
            var hit=Physics.RaycastAll(p+Vector3.up*2,Vector3.down,5,player.Settings.GroundLayers,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(player.transform)).OrderBy(h=>h.distance).FirstOrDefault();
            Assert.That(hit.collider,Is.Not.Null,"Actual world collider must support the route");Assert.That(hit.point.y,Is.EqualTo(expected).Within(.12f));
            samples.Add(new Sample{time=Time.time,position=p,expectedHeight=expected,physicalHeight=hit.point.y,ground=hit.collider.name});
        }
        IEnumerator Walk(IList<Vector3> points,float timeout)
        {
            float until=Time.realtimeSinceStartup+timeout;var player=world.Host.Arena.Player;
            foreach(var target in points)while(Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up).sqrMagnitude>.16f)
            {
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Real motor route blocked at "+player.transform.position+" toward "+target);Assert.That(world.Host.Arena.PlayerVitals.Alive,Is.True);
                var d=target-player.transform.position;driver.Move=new Vector2(d.x,d.z).normalized;
                if(Time.time>=nextSample){Trace();nextSample=Time.time+.2f;}yield return null;
            }
            driver.Move=Vector2.zero;yield return Wait(()=>player.RequestedPlanarVelocity.sqrMagnitude<.02f,"Release movement");Trace();
        }
        IEnumerator Shot(string name)
        {
            world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(root+"/"+name+"-window.png",image.EncodeToPNG());Object.Destroy(image);VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,root+"/"+name+"-world.png");
        }
        IEnumerator Route(int index,bool fromEntry=false)
        {
            var route=network.Routes[index];File.WriteAllText(root+"/scope.txt",fromEntry?"New campaign: actual motor from preserved F7 entry, existing navigation to start of connector, then whole new connector. No teleport, combat wins or rewards. No bridge/river/city/final art or native F9 approval.":"Road traversal fixture: setup teleport to the shared city-junction start, then actual production motor walks the entire branch. No teleport during the route, no combat wins/rewards. Not a complete exterior campaign, bridge/river/city/final art or native F9 approval.");
            var player=world.Host.Arena.Player;
            if(fromEntry)
            {
                var nav=new NavMeshPath();yield return Wait(()=>NavMesh.CalculatePath(player.transform.position,route.Points[0],NavMesh.AllAreas,nav)&&nav.status==NavMeshPathStatus.PathComplete&&nav.corners.Length>0,"Preserved F7 route reaches regional connector");
                float length=nav.corners.Zip(nav.corners.Skip(1),(a,b)=>Vector3.Distance(a,b)).Sum();yield return Walk(nav.corners,length/2+30);
            }
            else{player.Teleport(route.Points[0]+Vector3.up*.04f,Quaternion.identity);yield return null;}
            yield return Shot("01-start");yield return Walk(route.Points,route.Length/2+30);yield return Shot("02-destination");
            Assert.That(Vector3.Distance(player.transform.position,route.Points.Last()),Is.LessThan(.8f));Assert.That(samples.Count,Is.GreaterThan(30));Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Canonical.Facts.BossDefeated,Is.False);Assert.That(world.Host.Actor.Session.Count("quest.nucleus_sap"),Is.Zero);
            if(index<4)Assert.That(world.Canonical.InteractionLabel(),Does.Contain(index==3?"faltan":"D"+(index+1)),"Correct real destination entrance");
            File.WriteAllText(root+"/result.json",JsonUtility.ToJson(new Result{passed=true,fromPreservedEntry=fromEntry,route=index,samples=samples.Count,length=route.Length,scope="Actual motor and supporting colliders, isolated route journey only; no new combat victories, bridge/river/settlement/final-art/native build approval."},true));
        }
        [UnityTest]public IEnumerator Road01FirstLamentDetourUsesRealGround()=>Route(0);
        [UnityTest]public IEnumerator Road02WhisperGroveUsesRealGround()=>Route(1);
        [UnityTest]public IEnumerator Road03BlackPollenUsesRealGround()=>Route(2);
        [UnityTest]public IEnumerator Road04SanctuaryUsesRealGround()=>Route(3);
        [UnityTest]public IEnumerator Road05SettlementApproachUsesRealGround()=>Route(4);
        [UnityTest]public IEnumerator Road06PreservedEntryConnectsToRegionalJunctionWithoutTeleport()=>Route(5,true);
        [UnityTearDown]public IEnumerator Cleanup()
        {
            File.WriteAllText(root+"/timeline.json",JsonUtility.ToJson(new Timeline{samples=samples},true));driver.Move=Vector2.zero;Time.timeScale=1;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
        }
    }
}
