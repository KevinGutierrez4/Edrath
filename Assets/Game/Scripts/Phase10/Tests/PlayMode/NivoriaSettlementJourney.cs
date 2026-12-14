using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.Weapons;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaSettlementJourney
    {
        string previousRoot,previousAppearance,folder;VeldrathWorldDirector world;NivoriaFrontier frontier;
        IEnumerator Wait(Func<bool> ready,string label){float end=Time.realtimeSinceStartup+120;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder=".phase-work/NivoriaAtlasExpansion_20261207/Evidence/Settlement-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            previousRoot=Bootstrap.TestPersistenceRoot;previousAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot/menu");Assert.IsTrue(Bootstrap.Instance.BeginCampaign());
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative frontier registration");
            world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
        }
        void EarnFixtureAccess()
        {
            var f=world.Canonical.Facts;f.EnableRegionalCampaign();for(int i=0;i<3;i++){f.Regional.clearedEncounters[i]=3;f.Regional.mechanismProgress[i]=3;}f.Regional.airflowMask=5;f.Regional.airflowTouchedMask=7;f.totemMask=7;f.sanctuaryCleared=3;
            Assert.IsTrue(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));f.coreClaimed=true;f.Validate();Assert.IsTrue(f.NivoriaUnlocked);
        }

        IEnumerator Walk(Vector3 target)
        {
            var actor=world.Host.Arena.Player;int steps=0;
            while(Vector3.ProjectOnPlane(actor.transform.position-target,Vector3.up).magnitude>.65f){Assert.Less(steps++,1800,"Blocked physical settlement route "+target);var delta=target-actor.transform.position;actor.Step(new Vector2(delta.x,delta.z).normalized,1f/60);if(steps%10==0)yield return null;}
        }
        void CaptureTown(string name,Vector3 position,Vector3 look)
        {
            if(name.StartsWith("Town-",StringComparison.Ordinal)){position+=NivoriaAtlasLayout.TownDelta;look+=NivoriaAtlasLayout.TownDelta;}var go=new GameObject("TownReviewCamera_TEST_ONLY");var camera=go.AddComponent<Camera>();camera.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);camera.enabled=false;camera.fieldOfView=52;camera.transform.position=NivoriaFrontier.Origin+position;camera.transform.LookAt(NivoriaFrontier.Origin+look);
            VeldrathCapture.Render(camera,folder+"/"+name+".png",1280,720);Object.Destroy(go);
        }
        [UnityTest,Timeout(360000)]public IEnumerator WinterTownHasRealServicesWalkableRoadsResidentsAndSharedSave()
        {
            EarnFixtureAccess();var actor=world.Host.Arena.Player;actor.Teleport(frontier.GatePosition,Quaternion.identity);Assert.IsTrue(world.Interact());yield return null;
            var town=Object.FindAnyObjectByType<NivoriaSettlement>();Assert.NotNull(town);Assert.AreEqual(3,town.Services.Count);foreach(var service in town.Services){var local=service.transform.position-NivoriaFrontier.Origin;Assert.AreEqual(NivoriaLandscape.Height(local.x,local.z)+.05f,local.y,.001f,"Service feet follow snow terrain");}
            Assert.AreEqual(7,System.Array.FindAll(town.GetComponentsInChildren<Transform>(),t=>t.name.StartsWith("NivoriaInhabitedHouse_")).Length);
            yield return Walk(frontier.Shelter);yield return Wait(()=>town.GetComponentInChildren<UrbanLifeDirector>()?.Ready==true,"Four residents bind to settlement navigation");
            Assert.AreEqual(4,town.GetComponentInChildren<UrbanLifeDirector>().Residents.Count);var fire=town.GetComponentInChildren<NivoriaSettlementFire>();Assert.NotNull(fire);Assert.Greater(fire.VertexCount,0);Assert.LessOrEqual(fire.VertexCount,3200);
            Assert.AreEqual(7,town.GetComponentsInChildren<NivoriaSettlementFire>().Length,"Three refuge fires plus four new roadside braziers");
            foreach(int checkpoint in new[]{2,3}){var c=NivoriaFrontier.SecondaryHearth(checkpoint)-NivoriaFrontier.Origin;actor.Teleport(NivoriaFrontier.Origin+c+Vector3.back*4,Quaternion.identity);yield return Walk(NivoriaFrontier.Origin+c);Assert.IsTrue(frontier.SaveShelter(),"Refuge remains warm, saveable and physically reachable");CaptureTown("Refuge-"+checkpoint,c+new Vector3(17,12,-17),c+new Vector3(0,1,3));}
            actor.Teleport(frontier.Shelter,Quaternion.identity);
            CaptureTown("Town-overview",new Vector3(46,37,-5),new Vector3(-3,1,33));CaptureTown("Town-mainstreet",new Vector3(0,8,8),new Vector3(0,1.7f,34));
            Assert.IsTrue(world.Host.Actor.Session.Claim("fixture:settlement:coins",0,new[]{new ItemStack("material.coins",250)}));
            for(int i=0;i<3;i++)
            {
                if(i==2)yield return Walk(NivoriaFrontier.Origin+NivoriaAtlasLayout.TownDelta+new Vector3(3,0,24));
                yield return Walk(NivoriaFrontier.Origin+NivoriaSettlement.ServiceLocal(i)+Vector3.back);
                Assert.IsTrue(world.Interact(),"Use regional service "+i);yield return null;Assert.IsTrue(world.Host.Panel.IsOpen);Assert.AreEqual(town.Services[i],world.Host.Stations.Source);Assert.AreEqual(CursorLockMode.None,Cursor.lockState);
                if(i==0){var bag=world.Host.Actor.Session;int before=bag.Count("potion.thermal"),coins=bag.Count("material.coins");world.Host.Stations.Select("potion.thermal");yield return null;var button=System.Array.Find(world.Host.Stations.Canvas.GetComponentsInChildren<UnityEngine.UI.Button>(),b=>b.name=="BuyProduct");Assert.NotNull(button);Assert.IsTrue(button.interactable);button.onClick.Invoke();Assert.AreEqual(before+1,bag.Count("potion.thermal"));Assert.AreEqual(coins-ItemCatalogue.Get("potion.thermal").Price,bag.Count("material.coins"));}
                world.Host.Panel.Close();yield return null;
            }
            CaptureTown("Town-market",new Vector3(-6,4,18),new Vector3(-12,1.4f,29));
            actor.Teleport(frontier.Shelter,Quaternion.identity);Assert.IsTrue(frontier.SaveShelter());int owned=world.Host.Actor.Session.Count("potion.thermal");
            float fireClock=fire.ShaderClock;Time.timeScale=0;var resident=town.GetComponentInChildren<UrbanLifeDirector>().Residents[0];var beforePause=resident.transform.position;yield return new WaitForSecondsRealtime(.15f);Assert.Less(Vector3.Distance(beforePause,resident.transform.position),.025f);Assert.AreEqual(fireClock,fire.ShaderClock);Time.timeScale=1;
            Assert.IsTrue(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu");Assert.IsTrue(Bootstrap.Instance.ContinueCampaign());
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&frontier.Inside&&Object.FindAnyObjectByType<NivoriaSettlement>()!=null;},"Settlement rebuild after Continue");
            Assert.AreEqual(owned,world.Host.Actor.Session.Count("potion.thermal"));Assert.AreEqual(3,world.Host.Sources.FindAll(x=>x!=null&&x.PersistentId.StartsWith("campaign:f10:settlement:")).Count);
            File.WriteAllText(folder+"/Settlement.json","{\"success\":true,\"houses\":7,\"services\":3,\"residents\":4,\"realPurchaseButton\":true,\"cursorReleased\":true,\"physicalRoutes\":true,\"pause\":true,\"continue\":true}");
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;AudioListener.pause=false;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}Bootstrap.TestPersistenceRoot=previousRoot;AppearanceProfileStore.TestRoot=previousAppearance;}
    }
}
