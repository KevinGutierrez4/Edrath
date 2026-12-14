using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalGroveIllusionJourney
    {
        const string Fixture="Docs/Phase9/Evidence/WhisperGrovePlay/aa51437f013945619539dd25467f2b5f/Campaign/campaign.json.bak";
        const string PollenFixture="Docs/Phase9/Evidence/BlackPollenPlay/360ecc28638e4ef6a7c82da56e751357/Campaign/campaign.json.bak";
        sealed class Driver:IGameplayInputSource
        {
            public Vector2 Move;
            public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);
            public InputCommand ConsumePressed()=>InputCommand.None;
        }
        string root,priorRoot,priorAppearance;Bootstrap boot;VeldrathWorldDirector world;readonly Driver driver=new Driver();
        IEnumerator Wait(Func<bool> ready,string label,float seconds=40)
        {float until=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            bool pollen=TestContext.CurrentContext.Test.Name.StartsWith("NaturalSepulturero");
            root=Path.GetFullPath("Docs/Phase9/Evidence/"+(pollen?"PollenSectorVisual/":"GroveIllusionVisual/")+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root+"/Campaign");
            File.Copy(pollen?PollenFixture:Fixture,root+"/Campaign/campaign.json");Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");boot=Bootstrap.Instance;
            Assert.That(boot.ContinueCampaign(),Is.True);
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!boot.Scenes.IsLoading;},"Actual pre-guardian checkpoint");
            var control=world.Host.Arena.Binding.OrbitControl;control.UsePreviousMode(false);control.ApplyApplicationFocus(true);control.ResumeWorld();control.enabled=false;
            world.Host.Arena.Player.BindInput(driver,null);world.Canonical.AutomaticEncounters=true;
        }
        [UnityTest]public IEnumerator NaturalSepultureroSectorsWarnExposeAndLeaveRefugeSafe()
        {
            Assert.That(world.Canonical.LocalDungeonIndex,Is.EqualTo(2));Assert.That(world.Canonical.Completed,Is.EqualTo(2));
            var bytes=File.ReadAllBytes(boot.CampaignSaves.FilePath);
            yield return Wait(()=>
            {
                var delta=new Vector3(0,0,112)-world.Host.Actor.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;
                return world.Host.Arena.State==ArenaState.Fighting;
            },"Motor enters Sepulturero encounter",15);
            EnemyActor guardian=null;yield return Wait(()=>{guardian=world.Host.Arena.Actors.FirstOrDefault(a=>a!=null&&a.Vitals.Alive);return guardian!=null;},"Guardian");
            bool warningSeen=false;
            yield return Wait(()=>
            {
                var delta=Vector3.ProjectOnPlane(guardian.transform.position-world.Host.Actor.transform.position,Vector3.up);
                driver.Move=delta.magnitude>4.5f?new Vector2(delta.x,delta.z).normalized:Vector2.zero;
                warningSeen|=Object.FindObjectsByType<LineRenderer>().Any(r=>r.name.StartsWith("PollenSectorWarning")&&r.enabled);
                Assert.That(world.Host.Arena.PlayerVitals.Alive,Is.True);return guardian.GetComponent<SepultureroSectorPattern>()?.ActiveSectors>0;
            },"Natural infection warning then active sectors",25);
            driver.Move=Vector2.zero;Assert.That(warningSeen,Is.True);
            var sectors=Object.FindObjectsByType<PollenExposureVolume>().Where(z=>z.name.StartsWith("InfectedArenaSector")).ToArray();
            Assert.That(sectors.Length,Is.EqualTo(2));Assert.That(sectors.All(z=>z.Toxic&&!z.Area.Contains(BlackPollenLayout.ThresholdRest)),Is.True);
            foreach(var sector in sectors){var color=sector.GetComponent<LineRenderer>().startColor;Assert.That(color.r-color.b,Is.GreaterThan(.2f),"Amber already on activation frame; no white flash");}
            var camera=world.Host.Arena.Binding.CameraRig.Output;yield return new WaitForEndOfFrame();
            var screen=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(root+"/sectors-normal-window.png",screen.EncodeToPNG());Object.Destroy(screen);
            float fov=camera.fieldOfView;try{camera.fieldOfView=75;VeldrathCapture.Render(camera,root+"/sectors-diagnostic-wide.png",1920,1080);}finally{camera.fieldOfView=fov;}
            // Exposure provocation only: the complete earlier journey already proves motor/combat.
            var status=world.Host.Arena.Player.GetComponent<CombatStatusReceiver>();int ticks=status.PoisonTicks;float health=world.Host.Arena.PlayerVitals.Health.Value;
            var vitals=world.Host.Arena.PlayerVitals;bool sectorDamage=false;
            void ObservedDamage(DamageHit hit,float amount){if(amount>0&&hit.Source!=null&&hit.Source.name.StartsWith("InfectedArenaSector"))sectorDamage=true;}
            vitals.Damaged+=ObservedDamage;
            var target=sectors[0].Area.center;target.y=.04f;world.Host.Arena.Player.Teleport(target,Quaternion.identity);
            try{yield return Wait(()=>status.PoisonTicks>ticks&&sectorDamage,"Actual damage from infected-sector poison source",4);}
            finally{vitals.Damaged-=ObservedDamage;}
            Assert.That(world.Host.Arena.PlayerVitals.Health.Value,Is.LessThan(health));
            Assert.That(File.ReadAllBytes(boot.CampaignSaves.FilePath),Is.EqualTo(bytes));Assert.That(world.Canonical.Completed,Is.EqualTo(2));
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading,"Unload");
            Assert.That(Object.FindObjectsByType<PollenExposureVolume>().Length,Is.Zero);
            File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Real pre-guardian checkpoint, natural warning/infection, two sectors, safe refuge and actual status damage. Teleport only to provoke exposure after capture, no injected damage/victory. Diagnostic FOV75 restored, all volumes unload.\"}");
        }
        [UnityTest]public IEnumerator NaturalGuardianAttackCreatesDistinctRendererOnlyCopiesAndPreservesSharedMaterial()
        {
            Assert.That(world.Canonical.LocalDungeonIndex,Is.EqualTo(1));Assert.That(world.Canonical.Completed,Is.EqualTo(2));
            Assert.That(world.Canonical.Facts.Regional.mechanismProgress[1],Is.EqualTo(3));
            var bytes=File.ReadAllBytes(boot.CampaignSaves.FilePath);
            yield return Wait(()=>
            {
                var delta=new Vector3(16,0,117)-world.Host.Actor.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;
                return world.Host.Arena.State==ArenaState.Fighting;
            },"Motor enters guardian encounter",15);
            EnemyActor guardian=null;
            yield return Wait(()=>{guardian=world.Host.Arena.Actors.FirstOrDefault(a=>a!=null&&a.Vitals.Alive);return guardian!=null;},"Guardian actor");
            var original=guardian.GetComponent<EnemyPresentation>().BodyRenderer;var shared=original.sharedMaterial;var baseColor=shared.GetColor("_BaseColor");
            yield return Wait(()=>
            {
                var delta=Vector3.ProjectOnPlane(guardian.transform.position-world.Host.Actor.transform.position,Vector3.up);
                driver.Move=delta.magnitude>3.5f?new Vector2(delta.x,delta.z).normalized:Vector2.zero;
                Assert.That(world.Host.Arena.PlayerVitals.Alive,Is.True);
                return guardian.GetComponent<ViudaIllusionPattern>()?.ActiveCopies>0;
            },"Natural AI executes illusion pattern",25);
            driver.Move=Vector2.zero;yield return null;
            var copies=Object.FindObjectsByType<SpriteRenderer>().Where(r=>r.name.StartsWith("ViudaVisualIllusion")).ToArray();
            Assert.That(copies.Length,Is.InRange(1,2));
            foreach(var copy in copies)
            {
                Assert.That(copy.GetComponentsInChildren<Collider>().Length,Is.Zero);Assert.That(copy.GetComponent<EnemyActor>(),Is.Null);
                Assert.That(copy.sharedMaterial,Is.SameAs(shared));
                var block=new MaterialPropertyBlock();copy.GetPropertyBlock(block);var tint=block.GetColor("_BaseColor");
                Assert.That(tint.b-tint.r,Is.GreaterThan(.5f));Assert.That(tint.a,Is.EqualTo(1));
                Assert.That(copy.sprite,Is.SameAs(original.sprite));
            }
            Assert.That(shared.GetColor("_BaseColor"),Is.EqualTo(baseColor));Assert.That(world.Host.Arena.Actors.Count(a=>a!=null&&a.Vitals.Alive),Is.EqualTo(1));
            var camera=world.Host.Arena.Binding.CameraRig.Output;
            yield return new WaitForEndOfFrame();var screen=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(root+"/illusions-normal-window.png",screen.EncodeToPNG());Object.Destroy(screen);
            float fov=camera.fieldOfView;
            try{camera.fieldOfView=75;VeldrathCapture.Render(camera,root+"/illusions-diagnostic-wide.png",1920,1080);}
            finally{camera.fieldOfView=fov;}
            Assert.That(File.ReadAllBytes(boot.CampaignSaves.FilePath),Is.EqualTo(bytes));
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading,"Unload");
            Assert.That(Object.FindObjectsByType<SpriteRenderer>().Any(r=>r.name.StartsWith("ViudaVisualIllusion")),Is.False);
            File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Real pre-boss checkpoint from full journey; natural AI attack, renderer-local tint, no clone actors/colliders, scene cleanup. Normal capture plus transient diagnostic FOV75 render, restored. No physical focus or human art approval.\"}");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            driver.Move=Vector2.zero;Time.timeScale=1;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}
            Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
        }
    }
}
