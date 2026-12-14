using System;
using System.Collections;
using System.IO;
using Edrath.Atlas;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaAtlasExpansionJourney
    {
        const string Evidence=".phase-work/NivoriaAtlasExpansion_20261207/Evidence/";
        string oldSave,oldAppearance,folder;VeldrathWorldDirector world;NivoriaFrontier north;AtlasSceneBinding atlas;
        IEnumerator Wait(Func<bool> ready,string reason){float end=Time.realtimeSinceStartup+150;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end,reason);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder=Evidence+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot/menu");Assert.True(Bootstrap.Instance.BeginCampaign());yield return Ready();
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
            var facts=world.Canonical.Facts;facts.EnableRegionalCampaign();for(int i=0;i<3;i++){facts.Regional.clearedEncounters[i]=3;facts.Regional.mechanismProgress[i]=3;}facts.Regional.airflowMask=5;facts.Regional.airflowTouchedMask=7;facts.totemMask=7;facts.sanctuaryCleared=3;
            Assert.True(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));facts.coreClaimed=true;facts.Validate();Assert.True(facts.NivoriaUnlocked);
            world.Host.Arena.Player.Teleport(north.GatePosition,Quaternion.identity);Assert.True(world.Interact());yield return null;
        }
        IEnumerator Ready()=>Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();north=Object.FindAnyObjectByType<NivoriaFrontier>();atlas=Object.FindAnyObjectByType<AtlasSceneBinding>();return world!=null&&world.Ready&&north!=null&&north.Ready&&atlas!=null&&atlas.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative Nivoria/atlas readiness");
        IEnumerator Walk(Vector3 target)
        {
            var actor=world.Host.Arena.Player;int steps=0;
            while(Vector3.ProjectOnPlane(target-actor.transform.position,Vector3.up).magnitude>.65f)
            {
                Assert.Less(steps++,7000,"Physical road blocked toward "+target+" at "+actor.transform.position);var d=target-actor.transform.position;actor.Step(new Vector2(d.x,d.z).normalized,1f/30);
                Assert.Greater(actor.transform.position.y,-1,"Road left its supporting floor toward "+target+" at "+actor.transform.position);if(steps%12==0){world.Host.Arena.PlayerVitals.Health.Restore(999);yield return null;}
            }
        }
        void Capture(string name,Vector3 position,Vector3 look,bool orthographic=false)
        {
            var go=new GameObject("AtlasExpansionReviewCamera_TEST_ONLY");var camera=go.AddComponent<Camera>();camera.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);camera.enabled=false;camera.fieldOfView=55;camera.farClipPlane=1500;camera.orthographic=orthographic;camera.orthographicSize=225;
            camera.transform.position=NivoriaFrontier.Origin+position;camera.transform.LookAt(NivoriaFrontier.Origin+look);bool fog=RenderSettings.fog;try{if(orthographic)RenderSettings.fog=false;VeldrathCapture.Render(camera,folder+"/"+name+".png",1280,1280);}finally{RenderSettings.fog=fog;Object.Destroy(go);}
        }
        [UnityTest,Timeout(600000)]public IEnumerator ExpandedContinentMatchesAtlasAndPreservesTravelDiscoveryAndSave()
        {
            var actor=world.Host.Arena.Player;Assert.NotNull(GameObject.Find("AtlasAlignedNivoriaTerrain_320x400"));Assert.True(north.Inside);Assert.AreEqual(1,atlas.PlayerRegionIndex);Assert.True(atlas.HasMapLocation);
            // This journey isolates traversal. Attack/ascent regression runs in the other real campaign tests.
            foreach(var enemy in Object.FindObjectsByType<EnemyActor>())if(enemy.transform.position.x>1300)enemy.gameObject.SetActive(false);
            Capture("Continent-before-route-survey",new Vector3(0,350,184),new Vector3(0,0,184.01f),true);
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="RoadMotorPositiveControl_TEST_ONLY";wall.transform.position=north.Arrival+new Vector3(0,1.5f,3);wall.transform.localScale=new Vector3(9,3,.4f);Physics.SyncTransforms();
            for(int i=0;i<90;i++)actor.Step(Vector2.up,1f/60);Assert.Less(actor.transform.position.z,north.Arrival.z+2.7f,"Real motor must detect the control wall");wall.SetActive(false);Object.Destroy(wall);yield return null;
            int routes=0;
            foreach(var route in NivoriaAtlasLayout.RoutesUV)
            {
                actor.Teleport(NivoriaFrontier.Origin+NivoriaAtlasLayout.FromUV(route[0],.05f),Quaternion.identity);yield return null;
                for(int i=1;i<route.Length;i++){Debug.Log("Nivoria physical road "+routes+" leg "+i+" target "+NivoriaAtlasLayout.FromUV(route[i]));yield return Walk(NivoriaFrontier.Origin+NivoriaAtlasLayout.FromUV(route[i],.05f));}routes++;
            }
            Assert.AreEqual(8,routes);var sites=AtlasCatalogue.Load().Region("nivoria").sites;
            for(int i=0;i<4;i++){actor.Teleport(NivoriaFrontier.RouteMarker(i),Quaternion.identity);yield return null;Assert.True(atlas.Session.Discovered(sites[i].id));Assert.Less(Vector2.Distance(atlas.PlayerUV,sites[i].uv),.001f);var p=NivoriaFrontier.RouteMarker(i)-NivoriaFrontier.Origin;Capture("Entrance-"+i,p+new Vector3(i==0?25:i==2?-25:22,12,-24),p+new Vector3(0,6,5));}
            Capture("Continent-overhead",new Vector3(0,350,184),new Vector3(0,0,184.01f),true);
            actor.Teleport(north.Shelter,Quaternion.identity);yield return null;Assert.True(atlas.Open());yield return null;atlas.Panel.CentrePlayer();Assert.AreEqual(1,atlas.Panel.Rig.RegionIndex);Assert.True(actor.InputSuspended);Assert.AreEqual(CursorLockMode.None,Cursor.lockState);
            yield return AtlasCapture.Render(atlas.Panel,folder+"/Atlas-current-location.png",1600,1000);
            atlas.Panel.Select("nivoria.dungeon.2");Assert.False(atlas.Panel.Description.text.Contains("todavía no tienen entrada física"));Assert.True(atlas.Panel.Description.text.Contains("Acceso físico conectado"));atlas.Panel.Close();yield return null;Assert.False(actor.InputSuspended);
            actor.Teleport(NivoriaFrontier.SecondaryHearth(2),Quaternion.identity);Assert.True(north.SaveShelter());Assert.AreEqual(2,north.CaptureState().checkpoint);var saved=world.Host.Saves.Load();Assert.True(saved.Success);Assert.True(Array.Exists(saved.Data.exploration.visitedRegions,s=>s=="nivoria"));
            Assert.True(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu");Assert.True(Bootstrap.Instance.ContinueCampaign());yield return Ready();yield return Wait(()=>north.Inside,"Continue restores region");
            Assert.Less(Vector3.Distance(world.Host.Arena.Player.transform.position,NivoriaFrontier.SecondaryHearth(2)),1);Assert.True(atlas.Session.Discovered("nivoria.dungeon.2"));
            File.WriteAllText(folder+"/AtlasExpansion.json","{\"success\":true,\"physicalRoutes\":8,\"dungeons\":4,\"realAtlasLocation\":true,\"discovery\":true,\"saveContinue\":true,\"positiveControl\":true}");
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(atlas?.Panel!=null)atlas.Panel.Close();if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}
