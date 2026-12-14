using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using Edrath.Xalkora;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraCampaignJourney
    {
        string oldSave,oldAppearance,folder;VeldrathWorldDirector world;XalkoraFrontier frontier;NivoriaFrontier north;
        IEnumerator Wait(Func<bool> condition,string label){float until=Time.realtimeSinceStartup+120;while(!condition()){Assert.Less(Time.realtimeSinceStartup,until,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder="Docs/Phase11/Verification/Captures/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");Assert.IsTrue(Bootstrap.Instance.BeginCampaign());yield return Ready();
        }
        IEnumerator Ready()
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<XalkoraFrontier>();north=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&north!=null&&north.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Existing campaign plus F11 adapter");
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
        }
        void EarnNorthAccessFixture()
        {
            var f=world.Canonical.Facts;f.EnableRegionalCampaign();for(int i=0;i<3;i++){f.Regional.clearedEncounters[i]=3;f.Regional.mechanismProgress[i]=3;}f.Regional.airflowMask=5;f.Regional.airflowTouchedMask=7;f.totemMask=7;f.sanctuaryCleared=3;Assert.IsTrue(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));f.coreClaimed=true;f.Validate();
        }
        IEnumerator Walk(Vector3 target)
        {
            var actor=world.Host.Arena.Player;int n=0;while(Vector3.ProjectOnPlane(actor.transform.position-target,Vector3.up).magnitude>.65f){Assert.Less(n++,2000,"Real motor route blocked: "+target);var delta=target-actor.transform.position;actor.Step(new Vector2(delta.x,delta.z).normalized,1f/60);Assert.Greater(actor.transform.position.y,-.5f,"Route must retain physical ground");if(n%8==0)yield return null;}
        }
        [UnityTest,Timeout(480000)]public IEnumerator CampaignBoundaryRoutesAndAtomicCheckpointPreserveNorthProgress()
        {
            Assert.IsFalse(frontier.Inside);Assert.IsFalse(frontier.CaptureState().visited);EarnNorthAccessFixture();var actor=world.Host.Arena.Player;actor.Teleport(north.GatePosition,Quaternion.identity);Assert.IsTrue(world.Interact());yield return null;Assert.IsTrue(north.Inside);
            foreach(var enemy in Object.FindObjectsByType<Edrath.Enemies.EnemyActor>()){enemy.Brain.enabled=false;enemy.Mover.Stop();}
            actor.Teleport(XalkoraFrontier.Gate,Quaternion.identity);Assert.IsTrue(world.Interact());Assert.IsFalse(frontier.Inside,"Earned Savia alone cannot enter the jungle");
            // Explicit isolated fixture: validates plumbing, never certifies natural F10 balance or grants real saves.
            Assert.IsTrue(world.Host.Actor.Session.Claim("campaign:f10:frost-core",0,new[]{new ItemStack("quest.nucleus_frost",1)}));var saved=world.Host.CaptureSnapshot();saved.nivoria.captainDefeated=true;saved.nivoria.meltedMask=7;saved.nivoria.mirrors=16;saved.nivoria.anchorsMask=7;saved.nivoria.cryptSealMask=7;saved.nivoria.regionalSolvedMask=7;saved.nivoria.regionalBossMask=7;saved.nivoria.frostCoreClaimed=true;saved.nivoria.Validate(saved.canonicalVeldrath);north.RestoreFrom(saved);yield return null;actor.Teleport(XalkoraFrontier.Gate,Quaternion.identity);Assert.IsTrue(world.Interact());yield return Wait(()=>frontier.Inside&&!north.Inside,"Single regional owner");yield return null;
            Assert.That(Vector3.Distance(actor.transform.position,XalkoraRoutes.ExteriorEntry),Is.LessThan(.3f));Assert.AreEqual(3,world.Host.Actor.Session.Continent);
            for(int id=0;id<3;id++)
            {
                yield return Walk(XalkoraRoutes.Entrance(id));Assert.IsTrue(world.Interact());Assert.AreEqual(id,frontier.CaptureState().dungeon);yield return null;
                var path=new NavMeshPath();Assert.IsTrue(NavMesh.CalculatePath(XalkoraRoutes.RoomEntry(id),XalkoraRoutes.Guardian(id),NavMesh.AllAreas,path));Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status);
                foreach(var point in XalkoraRoutes.Paths[id])yield return Walk(XalkoraRoutes.RoomOrigin(id)+point+Vector3.up*.06f);
                if(id==0)for(int i=XalkoraRoutes.Paths[0].Length-2;i>=0;i--)yield return Walk(XalkoraRoutes.RoomOrigin(id)+XalkoraRoutes.Paths[id][i]+Vector3.up*.06f);
                world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/route-"+id+".png");Assert.IsTrue(world.Interact());Assert.AreEqual(-1,frontier.CaptureState().dungeon);
            }
            yield return Walk(XalkoraRoutes.Entrance(3));Assert.IsTrue(world.Interact());Assert.AreEqual(-1,frontier.CaptureState().dungeon,"Temple stays locked without three actual guardians");
            yield return Walk(XalkoraRoutes.Refuge);Assert.IsTrue(frontier.SaveRefuge());var checkpoint=world.Host.Saves.Load();Assert.IsTrue(checkpoint.Success);Assert.IsTrue(checkpoint.Data.inventory.xalkora.inside);Assert.IsFalse(checkpoint.Data.nivoria.inside);Assert.IsTrue(checkpoint.Data.nivoria.frostCoreClaimed);frontier.ValidateRestore(checkpoint.Data);
            Assert.IsTrue(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Return menu");Assert.IsTrue(Bootstrap.Instance.ContinueCampaign());yield return Ready();yield return Wait(()=>frontier.Inside&&!north.Inside&&Vector3.Distance(world.Host.Arena.Player.transform.position,XalkoraRoutes.Refuge)<.4f,"Jungle Continue checkpoint");
            Assert.That(world.Host.Actor.Session.Count("quest.nucleus_frost"),Is.EqualTo(1));Assert.IsFalse(frontier.CaptureState().coreClaimed);yield return Walk(XalkoraRoutes.ExteriorEntry);Assert.IsTrue(world.Interact());yield return Wait(()=>north.Inside&&!frontier.Inside,"Return to existing Nivoria");Assert.AreEqual(2,world.Host.Actor.Session.Continent);Assert.IsTrue(north.CaptureState().frostCoreClaimed);
            File.WriteAllText(folder+"/Result.json","{\"success\":true,\"scope\":\"Acceptance routes and campaign persistence, not final jungle art or full F11 content\",\"walkedDungeonRoutes\":3,\"templeGateEnforced\":true,\"northProgressPreserved\":true}");
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}
