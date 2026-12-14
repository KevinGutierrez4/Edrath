using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Persistence;
using Edrath.Phase6;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalLegacyCampaignJourney
    {
        const string Fixture="Docs/Phase9/Evidence/Audit_20261119_01/baseline-campaign-01/isolated-campaign/Campaign/campaign.json";
        string priorRoot,priorAppearance,root;VeldrathWorldDirector world;Bootstrap boot;
        IEnumerator Wait(Func<bool> ready,string label)
        {float until=Time.realtimeSinceStartup+40;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        IEnumerator World(string path)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.gameObject.scene.path==path&&!boot.Scenes.IsLoading;},path);
            world.Canonical.AutomaticEncounters=false;world.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);world.Host.Arena.Binding.OrbitControl.ResumeWorld();world.Host.Arena.Binding.OrbitControl.enabled=false;world.Host.Arena.Player.BindInput(null,null);yield return null;
        }
        [UnitySetUp]public IEnumerator Setup()
        {
            priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            root=Path.GetFullPath("Docs/Phase9/Evidence/LegacyCampaignPlay/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root+"/Campaign");
            Assert.That(File.Exists(Fixture),Is.True);File.Copy(Fixture,root+"/Campaign/campaign.json");
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;Time.timeScale=1;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");boot=Bootstrap.Instance;
        }
        [UnityTest]public IEnumerator ActualF7CoreSurvivesNewDungeonRestAndMenuContinueWithoutDuplicatingOrInventingWins()
        {
            var originalBytes=File.ReadAllBytes(Fixture);var loaded=new SaveStore(root+"/Campaign/campaign.json").Load();Assert.That(loaded.Success,Is.True,loaded.Detail);var original=loaded.Data;
            Assert.That(boot.ContinueCampaign(),Is.True,boot.LastCampaignError+" loader="+boot.Scenes.LastError);yield return World(PhaseSevenScenes.Sanctuary);
            Assert.That(world.Canonical.Facts.BossDefeated&&world.Canonical.Facts.coreClaimed,Is.True);
            Assert.That(world.Host.Actor.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));Assert.That(world.Host.Arena.StartNextWave(),Is.False);
            world.Host.Arena.Player.Teleport(new Vector3(0,.04f,63),Quaternion.identity);yield return null;
            Assert.That(world.Canonical.ClaimCore(),Is.False,"Old core cannot be rewarded again even at its location");
            var travel=world.Host.CaptureSnapshot();travel.canonicalVeldrath.EnableRegionalCampaign();travel.sceneId=PhaseSevenScenes.LocalDungeonId(0);travel.restPointId=PhaseSevenScenes.LocalRestId(0);
            travel.referenceWorld=new ReferenceWorldState{sceneId=travel.sceneId,completedEncounters=0};Assert.That(boot.TravelCampaign(travel),Is.True);
            yield return World(PhaseSevenScenes.FirstLament);
            var facts=world.Canonical.Facts;Assert.That(facts.sliceSanctuaryAccess&&facts.BossDefeated&&facts.coreClaimed,Is.True);
            Assert.That(facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(facts.NivoriaUnlocked,Is.False);
            var actual=world.Host.CaptureSnapshot();
            Assert.That(actual.inventory.items.Select(i=>i.id+":"+i.count).OrderBy(v=>v),Is.EqualTo(original.inventory.items.Select(i=>i.id+":"+i.count).OrderBy(v=>v)));
            Assert.That(actual.inventory.experience,Is.EqualTo(original.inventory.experience));
            Assert.That(actual.weapons.Known,Is.EqualTo(original.weapons.Known));Assert.That(actual.weapons.Levels,Is.EqualTo(original.weapons.Levels));
            Assert.That(actual.weapons.Materials,Is.EqualTo(original.weapons.Materials));Assert.That(actual.weapons.Arrows,Is.EqualTo(original.weapons.Arrows));
            Assert.That(JsonUtility.ToJson(actual.character),Is.EqualTo(JsonUtility.ToJson(original.character)));
            Assert.That(File.ReadAllBytes(boot.CampaignSaves.FilePath),Is.EqualTo(originalBytes),"Continue/travel do not rewrite old checkpoint");
            var point=world.RestPoints[0];world.Host.Arena.Player.Teleport(point.transform.position+Vector3.up*.04f,Quaternion.identity);yield return null;
            Assert.That(world.TryRest(point,out var error),Is.True,error);Assert.That(File.ReadAllBytes(boot.CampaignSaves.BackupPath),Is.EqualTo(originalBytes));
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");
            Assert.That(boot.ContinueCampaign(),Is.True);yield return World(PhaseSevenScenes.FirstLament);
            Assert.That(world.Canonical.Facts.coreClaimed&&world.Canonical.Facts.BossDefeated,Is.True);
            Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Host.Actor.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));
            Assert.That(File.ReadAllBytes(Fixture),Is.EqualTo(originalBytes),"Frozen native F7 fixture remains unchanged");
            File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Actual F7 checkpoint, campaign Continue, new dungeon entry/rest and menu Continue. No new guardian victory claimed.\"}");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}
            Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
        }
    }
}
