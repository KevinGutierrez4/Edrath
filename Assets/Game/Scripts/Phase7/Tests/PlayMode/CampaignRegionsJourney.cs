using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Character;
using Edrath.Persistence;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.Xalkora;
using Edrath.Ignaroth;
using Edrath.SceneFlow;
using Edrath.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    [Explicit("Real campaign scene migration, isolated save and read-back evidence")]
    public sealed class CampaignRegionsJourney
    {
        Bootstrap boot;VeldrathWorldDirector world;string folder,oldSave,oldAppearance;bool oldAudio;
        IEnumerator Wait(Func<bool> test,string label,float timeout=200){float until=Time.realtimeSinceStartup+timeout;while(!test()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder=Environment.GetEnvironmentVariable("EDRATH_REGION_OUTPUT");Assert.That(folder,Is.Not.Empty);oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=folder+"/Save";AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
            oldAudio=AudioListener.pause;AudioListener.pause=true;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot/menu");boot=Bootstrap.Instance;Assert.That(boot.BeginCampaign(),Is.True);
            yield return Arrived(PhaseSevenScenes.Reference);
        }
        IEnumerator Arrived(string expected)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return !boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==expected&&world!=null&&world.Ready&&world.gameObject.scene.path==expected&&world.Host.Actor.GetComponent<IgnarothFrontier>()?.Ready==true;},"Arrival "+expected);
            yield return null;yield return null;
            var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            Assert.That(Object.FindObjectsByType<ProtagonistController>().Length,Is.EqualTo(1),"One active hero");
            int content=0;for(int i=0;i<SceneManager.sceneCount;i++)if(PhaseSevenScenes.IsCampaignPath(SceneManager.GetSceneAt(i).path))content++;
            Assert.That(content,Is.EqualTo(1),"Previous content really unloaded");world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;
            yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Gameplay input released");
        }
        SaveData EarnedFixture()
        {
            var f=world.Canonical.Facts;f.EnableRegionalCampaign();for(int i=0;i<3;i++){f.Regional.clearedEncounters[i]=3;f.Regional.mechanismProgress[i]=3;}f.Regional.airflowMask=5;f.Regional.airflowTouchedMask=7;f.totemMask=7;f.sanctuaryCleared=3;f.coreClaimed=true;f.Validate();
            var bag=world.Host.Actor.Session;Assert.That(bag.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}),Is.True);Assert.That(bag.Claim("campaign:f10:frost-core",0,new[]{new ItemStack("quest.nucleus_frost",1)}),Is.True);Assert.That(bag.Claim(IgnarothRules.RequiredClaim,0,new[]{new ItemStack("quest.nucleus_germination",1)}),Is.True);
            var s=world.Host.CaptureSnapshot();s.nivoria=new NivoriaState{visited=true,inside=true,captainDefeated=true,wolfDefeated=true,meltedMask=7,drainMask=7,mirrors=16,anchorsMask=7,cryptSealMask=7,regionalSolvedMask=7,regionalBossMask=7,frostCoreClaimed=true,familyDefeatedMask=31,dungeonWingMask=4095,dungeonWingDefeatedMask=255,notesMask=7,explorerAccepted=true,explorerCompleted=true};
            s.inventory.xalkora=new XalkoraState{visited=true,coreClaimed=true,solvedMask=15,bossMask=15,baitMask=7,acidMask=7,dreamMask=7,templeMask=7,encounterMask=4095};s.ignaroth=new IgnarothState{visited=true,mechanisms=4095};s.restPointId="reference-entry";SaveContributions.ValidateRestore(world.Host.Actor.gameObject,s);return s;
        }
        void InteractAt(Vector3 at){world.Host.Arena.Player.Teleport(at,Quaternion.identity);Physics.SyncTransforms();Assert.That(world.Interact(),Is.True,"E interaction at "+at);}
        void Record(string name)
        {
            var s=world.Host.CaptureSnapshot();File.WriteAllText(folder+"/"+name+".json",JsonUtility.ToJson(s,true));
            Assert.That(s.canonicalVeldrath.NivoriaUnlocked,Is.True);Assert.That(s.nivoria.notesMask,Is.EqualTo(7));Assert.That(s.inventory.xalkora.coreClaimed,Is.True);Assert.That(s.inventory.items.Any(x=>x.id=="quest.nucleus_germination"&&x.count==1),Is.True);
            var camera=world.Host.Arena.Binding.CameraRig.Output;var prior=camera.targetTexture;var active=RenderTexture.active;var rt=new RenderTexture(960,540,24);var image=new Texture2D(960,540,TextureFormat.RGB24,false);
            try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();File.WriteAllBytes(folder+"/"+name+".png",image.EncodeToPNG());}finally{camera.targetTexture=prior;RenderTexture.active=active;Object.Destroy(rt);Object.Destroy(image);}
        }
        [UnityTest,Timeout(1500000)]public IEnumerator AllContinentsDungeonsUnloadAndRestoreExistingSaveFacts()
        {
            var fixture=EarnedFixture();string old=world.gameObject.scene.path;Assert.That(boot.TravelCampaign(fixture),Is.True);Assert.That(boot.TravelCampaign(fixture),Is.False,"Reject overlapping transition");yield return Arrived(CampaignRegions.Path(2));Assert.That(SceneManager.GetSceneByPath(old).isLoaded,Is.False);
            for(int region=2;region<=4;region++)
            {
                Record("Region"+region+"Exterior");
                for(int dungeon=0;dungeon<4;dungeon++)
                {
                    Vector3 entrance=region==2?NivoriaFrontier.RouteMarker(dungeon):region==3?XalkoraRoutes.Entrance(dungeon):IgnarothLayout.Origin+IgnarothLayout.Mouth(dungeon);
                    InteractAt(entrance);yield return Arrived(CampaignRegions.Path(region,dungeon));
                    Assert.That(Object.FindObjectsByType<NivoriaLandscape>().Length,Is.EqualTo(region==2?1:0));Assert.That(Object.FindObjectsByType<XalkoraRoutes>().Length,Is.EqualTo(region==3?1:0));
                    if(region==2&&dungeon==2){InteractAt(NivoriaFrontier.AscentSummit);yield return null;Assert.That(world.Host.Actor.GetComponent<NivoriaFrontier>().InPermafrostAscent,Is.False);}
                    Record("Region"+region+"Dungeon"+dungeon);
                    var saved=world.Host.CaptureSnapshot();world.Host.Saves.Save(saved);Assert.That(world.Host.Saves.Load().Success,Is.True);
                    if(dungeon==0)
                    {
                        Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Unload for continue");Assert.That(boot.ContinueCampaign(),Is.True);yield return Arrived(CampaignRegions.Path(region,dungeon));Record("Region"+region+"Continued");
                    }
                    var exit=region==2?(dungeon==0?NivoriaFrontier.GalleryEntry:NivoriaFrontier.RegionalEntry(dungeon)):region==3?XalkoraRoutes.RoomEntry(dungeon):IgnarothDungeonLayout.Entry(dungeon);
                    InteractAt(exit);
                    if(region==2&&dungeon==2){yield return null;InteractAt(NivoriaFrontier.AscentEntry);}
                    yield return Arrived(CampaignRegions.Path(region));
                }
                if(region<4){InteractAt(region==2?XalkoraFrontier.Gate:IgnarothFrontier.Gate);yield return Arrived(CampaignRegions.Path(region+1));}
            }
            InteractAt(IgnarothFrontier.Entry);yield return Arrived(CampaignRegions.Path(3));Assert.That(Vector3.Distance(world.Host.Actor.transform.position,IgnarothFrontier.Gate+Vector3.right*3),Is.LessThan(1));
            InteractAt(XalkoraRoutes.ExteriorEntry);yield return Arrived(CampaignRegions.Path(2));InteractAt(world.Host.Actor.GetComponent<NivoriaFrontier>().Arrival);yield return Arrived(PhaseSevenScenes.Reference);Record("ReturnedVeldrath");
        }
        [UnityTest,Timeout(600000)]public IEnumerator UnsolvedGalleryRestoresMechanismAndLivingActors()
        {
            var s=EarnedFixture();s.nivoria=new NivoriaState{visited=true,inside=true,galleryInside=true};s.inventory.xalkora=new XalkoraState();s.ignaroth=new IgnarothState();
            Assert.That(boot.TravelCampaign(s),Is.True);yield return Arrived(CampaignRegions.Path(2,0));
            var north=world.Host.Actor.GetComponent<NivoriaFrontier>();Assert.That(north.FamilyEnemy(1),Is.Not.Null);Assert.That(north.FamilyEnemy(1).Vitals.Alive,Is.True);
            Assert.That(GameObject.Find("MeltableIceSeal_0"),Is.Not.Null);
            InteractAt(NivoriaFrontier.DrainValve(0));Assert.That(north.CaptureState().drainMask,Is.EqualTo(1));
            world.Host.Saves.Save(world.Host.CaptureSnapshot());InteractAt(NivoriaFrontier.DrainValve(1));Assert.That(north.CaptureState().drainMask,Is.EqualTo(3));
            Assert.That(world.LoadSaved(),Is.True);yield return null;yield return null;
            Assert.That(north.CaptureState().drainMask,Is.EqualTo(1));Assert.That(north.CaptureState().meltedMask,Is.Zero);Assert.That(north.FamilyEnemy(1),Is.Not.Null);RecordUnsolved("GalleryMechanismRestored");
            var family=north.FamilyEnemy(1);
            var bag=world.Host.Actor.Session;
            int prior=bag.Experience;
            Assert.False(bag.HasClaimed("campaign:f10:family:1"));
            family.Vitals.ApplyInternalDamage(9999,Time.time);
            yield return Wait(()=>bag.HasClaimed("campaign:f10:family:1"),"Gallery family reward",15);
            Assert.AreEqual(NivoriaFinishRules.EarnedExperience(north.CaptureState(),1),bag.Experience-prior);
            world.Host.Saves.Save(world.Host.CaptureSnapshot());
            var saved=world.Host.Saves.Load();Assert.True(saved.Success);
            Assert.AreEqual(north.CaptureState().RewardOffset(1),saved.Data.nivoria.RewardOffset(1));
            float exposure=north.Exposure;Time.timeScale=0;yield return null;yield return null;Assert.That(north.Exposure,Is.EqualTo(exposure));Assert.That(world.Interact(),Is.False);Time.timeScale=1;
        }
        [UnityTest,Timeout(600000)]public IEnumerator UnsolvedJungleLoadsNavigationEnemiesAndIndependentInterior()
        {
            var s=EarnedFixture();s.nivoria.inside=false;s.inventory.xalkora=new XalkoraState{visited=true,inside=true,dungeon=0,checkpoint=1};s.ignaroth=new IgnarothState();
            Assert.That(boot.TravelCampaign(s),Is.True);yield return Arrived(CampaignRegions.Path(3,0));
            var jungle=world.Host.Actor.GetComponent<XalkoraFrontier>();yield return Wait(()=>jungle.Content!=null&&jungle.Content.EncounterActors(0).Count==2,"Living encounter");
            Assert.That(jungle.Content.EncounterActors(0).All(e=>e.Vitals.Alive),Is.True);Assert.That(Object.FindObjectsByType<Edrath.Enemies.EnemyActor>().Length,Is.GreaterThanOrEqualTo(6));
            Assert.That(GameObject.Find("SculptedIsland_0"),Is.Null,"Exterior must not be generated in the dungeon");
            InteractAt(XalkoraRoutes.Mechanism(0,0));Assert.That(jungle.CaptureState().baitMask,Is.Zero,"Encounter still protects the mechanism");
            world.Host.Saves.Save(world.Host.CaptureSnapshot());Assert.That(world.Host.Saves.Load().Success,Is.True);RecordUnsolved("JungleLivingEncounter");
            var pair=jungle.Content.EncounterActors(0).ToArray();
            var bag=world.Host.Actor.Session;
            string key=XalkoraProgression.RewardId("encounter",0,0);
            Assert.False(bag.HasClaimed(key));
            int before=bag.Experience;
            pair[0].Vitals.ApplyInternalDamage(9999,Time.time);
            yield return null;yield return null;
            Assert.False(bag.HasClaimed(key));
            Assert.AreEqual(before,bag.Experience);
            pair[1].Vitals.ApplyInternalDamage(9999,Time.time);
            yield return Wait(()=>bag.HasClaimed(key),"Two defenders, one regional award",15);
            int actual=bag.Experience-before;
            Assert.AreEqual(XalkoraProgression.EncounterExperience(0),actual);
            Assert.False(bag.Claim(key,actual,Array.Empty<ItemStack>()));
            world.Host.Saves.Save(world.Host.CaptureSnapshot());
            Assert.True(world.LoadSaved());
            yield return null;yield return null;
            Assert.True(world.Host.Actor.Session.HasClaimed(key));
            Assert.AreEqual(before+actual,world.Host.Actor.Session.Experience);
        }
        void RecordUnsolved(string name)=>File.WriteAllText(folder+"/"+name+".json",JsonUtility.ToJson(world.Host.CaptureSnapshot(),true));

        [UnityTest,Timeout(600000)]public IEnumerator FrozenV2PermafrostSaveContinuesInItsOwnScene()
        {
            string fixture=".phase-evidence/CampaignSceneMigration_20261210/LegacySaves/legacy-2-2.json";var bytes=File.ReadAllBytes(fixture);var expected=new SaveStore(fixture).Load();Assert.That(expected.Success,Is.True,expected.Detail);
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu before legacy continue");
            Directory.CreateDirectory(Path.GetDirectoryName(boot.CampaignSaves.FilePath));File.WriteAllBytes(boot.CampaignSaves.FilePath,bytes);
            Assert.That(boot.ContinueCampaign(),Is.True);yield return Arrived(CampaignRegions.Path(2,2));
            var state=world.Host.Actor.GetComponent<NivoriaFrontier>().CaptureState();Assert.That(state.dungeon,Is.EqualTo(expected.Data.nivoria.dungeon));Assert.That(state.anchorsMask,Is.EqualTo(expected.Data.nivoria.anchorsMask));Assert.That(state.regionalBossMask,Is.EqualTo(expected.Data.nivoria.regionalBossMask));Assert.That(state.permafrostAscent,Is.EqualTo(expected.Data.nivoria.permafrostAscent));Assert.That(File.ReadAllBytes(fixture),Is.EqualTo(bytes));RecordUnsolved("FrozenV2Continued");
        }
        [UnityTest,Timeout(600000)]public IEnumerator BagAndAtlasUseTheCurrentRegionAndReleaseModalInput()
        {
            var s=EarnedFixture();Assert.That(boot.TravelCampaign(s),Is.True);yield return Arrived(CampaignRegions.Path(2));
            for(int region=2;region<=4;region++)
            {
                Assert.That(world.Host.Panel.Open(),Is.True);Assert.That(world.Host.Arena.Player.InputSuspended,Is.True);Assert.That(world.Interact(),Is.False);world.Host.Panel.Close();Assert.That(world.Host.Arena.Player.InputSuspended,Is.False);
                var atlas=Object.FindObjectsByType<Edrath.Atlas.AtlasSceneBinding>().Single(a=>a.gameObject.scene==world.gameObject.scene);yield return Wait(()=>atlas.Ready,"Regional atlas");Assert.That(atlas.HasMapLocation,Is.True);Assert.That(atlas.PlayerRegionIndex,Is.EqualTo(region-1));Assert.That(atlas.Open(),Is.True);Assert.That(atlas.Panel.Opened,Is.True);Assert.That(atlas.Panel.Rig.RegionIndex,Is.EqualTo(-1),"Atlas opens on the world map");atlas.Panel.CentrePlayer();Assert.That(atlas.Panel.Rig.RegionIndex,Is.EqualTo(region-1));atlas.Panel.Close();Assert.That(world.Host.Arena.Player.InputSuspended,Is.False);RecordUnsolved("Region"+region+"ModalInput");
                Assert.That(boot.Scenes.TryLoad("Assets/Scenes/UnregisteredRegion.unity"),Is.False);Assert.That(boot.Scenes.IsLoading,Is.False);Assert.That(world.Host.Arena.Player.gameObject.activeInHierarchy,Is.True);
                if(region<4){InteractAt(region==2?XalkoraFrontier.Gate:IgnarothFrontier.Gate);yield return Arrived(CampaignRegions.Path(region+1));}
            }
        }

        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(boot!=null&&!boot.Scenes.IsLoading){boot.Scenes.TryLoadMenu();yield return Wait(()=>!boot.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;AudioListener.pause=oldAudio;}
    }
}
