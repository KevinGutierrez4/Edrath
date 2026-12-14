using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaDungeonExpeditionJourney
    {
        string oldRoot,oldAppearance,folder;VeldrathWorldDirector world;NivoriaFrontier north;
        IEnumerator Wait(Func<bool> f,string why){float until=Time.realtimeSinceStartup+300;while(!f()){Assert.Less(Time.realtimeSinceStartup,until,why);yield return null;}}
        IEnumerator Ready()=>Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();north=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&north!=null&&north.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Campaign ready");
        void Use(Vector3 p){world.Host.Arena.Player.Teleport(p,Quaternion.identity);Physics.SyncTransforms();Assert.True(world.Interact(),"Interact "+p);}
        IEnumerator Walk(Vector3 target){var actor=world.Host.Arena.Player;yield return NivoriaSpatialRoutes.Traverse(()=>actor.transform.position,(axis,dt)=>actor.Step(axis,dt),target,()=>world.Host.Arena.PlayerVitals.Health.Restore(999));}
        void Capture(int id,int room){var centre=NivoriaFrontier.ExpeditionStation(id,room);var go=new GameObject("ExpeditionEvidenceCamera");var camera=go.AddComponent<Camera>();camera.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);camera.enabled=false;camera.fieldOfView=72;camera.transform.position=centre+new Vector3(4,4,-10);camera.transform.LookAt(centre+new Vector3(-1,3,5));VeldrathCapture.Render(camera,folder+"/Dungeon"+id+"-Room"+room+".png",1600,900);Object.Destroy(go);}
        [UnityTest,Timeout(900000)]public IEnumerator FourExpeditionsHaveWalkableRampsPersistentEncountersRewardsAndPausedThreeDimensionalEffects()
        {
            folder=".phase-evidence/NivoriaSpatialPlans_20261208/Wings-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldRoot=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.True(Bootstrap.Instance.BeginCampaign());yield return Ready();
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
            var facts=world.Canonical.Facts;facts.EnableRegionalCampaign();for(int i=0;i<3;i++){facts.Regional.clearedEncounters[i]=3;facts.Regional.mechanismProgress[i]=3;}facts.Regional.airflowMask=5;facts.Regional.airflowTouchedMask=7;facts.totemMask=7;facts.sanctuaryCleared=3;Assert.True(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));facts.coreClaimed=true;facts.Validate();Use(north.GatePosition);north.ColdPerSecond=0;
            for(int id=0;id<4;id++){
                // Valid isolated fixture for existing prerequisites, not evidence of defeating the old bosses.
                // The normal regional/native regression separately earns those through the real mechanisms.
                var snapshot=world.Host.CaptureSnapshot();var s=snapshot.nivoria;s.inside=s.visited=true;s.galleryInside=id==0;s.dungeon=id;s.permafrostAscent=false;s.meltedMask=7;s.captainDefeated=true;s.mirrors=16;s.anchorsMask=7;s.regionalSolvedMask=3;s.regionalBossMask=3;s.freezeRemaining=0;s.cold=0;s.water=id==0?.84f:0;s.Validate(snapshot.canonicalVeldrath);north.RestoreFrom(snapshot);yield return null;yield return null;
                orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
                Assert.AreEqual(id==0,north.InGallery);Assert.AreEqual(id,north.CurrentRegionalDungeon);yield return Wait(()=>north.RegionalEnemies.Count>=2,"New encounters registered with shared coordination");
                var origin=NivoriaFrontier.DungeonInteriorOrigin(id);world.Host.Arena.Player.Teleport(origin+NivoriaSpatialPlans.Entry(id),Quaternion.identity);
                for(int room=0;room<3;room++){
                    var target=NivoriaFrontier.ExpeditionStation(id,room);foreach(var point in NivoriaDungeonLayouts.WingApproach(id,room))yield return Walk(origin+point+Vector3.up*.05f);
                    Assert.Less(Vector3.Distance(world.Host.Arena.Player.transform.position,target),3,"Physical station approach");if(room==2)Assert.Greater(world.Host.Arena.Player.transform.position.y,2.7f,"Real controller climbs the 3 m gallery ramp");
                    // Stations refuse use while the live room encounter protects them.
                    if(room<2){int before=north.CaptureState().dungeonWingMask;Assert.True(world.Interact());Assert.AreEqual(before,north.CaptureState().dungeonWingMask);foreach(var enemy in north.RegionalEnemies)if(enemy!=null&&enemy.isActiveAndEnabled&&enemy.Vitals.Alive&&Vector3.Distance(enemy.Home,target)<12)enemy.Vitals.ApplyInternalDamage(99999,Time.time);yield return null;yield return Wait(()=>!world.Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Recovery");}
                    Assert.True(world.Interact());if(id==2&&room>0&&(north.CaptureState().dungeonWingMask&(1<<(id*3+room)))==0)Assert.True(world.Interact());Assert.AreEqual((1<<(room+1))-1,(north.CaptureState().dungeonWingMask>>(id*3))&7);Capture(id,room);
                    if(id==0&&room==0){float hp=world.Host.Arena.PlayerVitals.Health.Value;yield return new WaitForSeconds(1.2f);Assert.AreEqual(hp,world.Host.Arena.PlayerVitals.Health.Value,"Dry expedition room is outside the dangerous main-gallery water footprint");}
                    if(id==0&&room==1)Assert.Less(north.CaptureState().water,.4f,"Bilge station really drains the shared gallery water");
                    if(id==1&&room==0)Assert.Greater(GameObject.Find("AstralCalibrationGimbal").GetComponentsInChildren<MeshRenderer>().Length,0,"Moving instruments retain their actual renderers after static consolidation");
                    if(room==1){world.Host.Arena.Player.Teleport(NivoriaFrontier.ExpeditionHearth(id)+Vector3.right*1.8f,Quaternion.identity);Assert.True(north.SaveShelter(),"New expedition brazier is a functional rest and save point");world.Host.Arena.Player.Teleport(target+Vector3.back*2,Quaternion.identity);}
                    var view=GameObject.Find("NivoriaExpedition_"+id).GetComponent<NivoriaDungeonPresentation>();float clock=view.Clock;Time.timeScale=0;yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(clock,view.Clock);Assert.False(north.TryInteract());Time.timeScale=1;
                }
                yield return Walk(NivoriaFrontier.ExpeditionStation(id,2)+new Vector3(2.5f,0,8));Use(NivoriaFrontier.ExpeditionReward(id)+Vector3.back*1.7f);Assert.AreEqual(1<<id,north.CaptureState().dungeonWingRewardMask&(1<<id));int coins=world.Host.Actor.Session.Count("material.coins");Use(NivoriaFrontier.ExpeditionReward(id)+Vector3.back*1.7f);Assert.AreEqual(coins,world.Host.Actor.Session.Count("material.coins"),"No duplicate reward");
                foreach(var point in NivoriaDungeonLayouts.WingReturn(id))yield return Walk(origin+point+Vector3.up*.05f);
                world.Host.Arena.Player.Teleport(id==0?NivoriaFrontier.GalleryHearth:NivoriaFrontier.RegionalHearth(id),Quaternion.identity);Assert.True(north.SaveShelter());var saved=world.Host.Saves.Load();Assert.True(saved.Success);Assert.AreEqual(north.CaptureState().dungeonWingMask,world.Host.CaptureSnapshot().nivoria.dungeonWingMask);
            }
            Assert.AreEqual(4095,north.CaptureState().dungeonWingMask);Assert.AreEqual(15,north.CaptureState().dungeonWingRewardMask);Assert.AreEqual(255,north.CaptureState().dungeonWingDefeatedMask);
            Assert.True(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu");Assert.True(Bootstrap.Instance.ContinueCampaign());yield return Ready();yield return Wait(()=>north.CurrentRegionalDungeon==3,"Continue crypt");Assert.AreEqual(4095,north.CaptureState().dungeonWingMask);Assert.AreEqual(15,north.CaptureState().dungeonWingRewardMask);Assert.AreEqual(255,north.CaptureState().dungeonWingDefeatedMask);
            var finalView=GameObject.Find("NivoriaExpedition_3").GetComponent<NivoriaDungeonPresentation>();orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);float initial=finalView.Clock;yield return Wait(()=>finalView.Clock>initial+.03f,"Positive live clock");world.Host.Arena.PlayerVitals.ApplyInternalDamage(99999,Time.time);yield return null;float stopped=finalView.Clock;yield return new WaitForSeconds(.2f);Assert.AreEqual(stopped,finalView.Clock);
            File.WriteAllText(folder+"/Result.json","{\"success\":true,\"rooms\":12,\"physicalWingRoutes\":4,\"pause\":true,\"death\":true,\"normalContinue\":true,\"duplicateRewards\":false}");
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;AudioListener.pause=false;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldRoot;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}
