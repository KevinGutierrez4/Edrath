using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaRoofJourney
    {
        string oldRoot,oldAppearance,folder; VeldrathWorldDirector world; NivoriaFrontier north;
        [Serializable] public class Measure { public string name; public float height,width,playerHeight; public string shader; public float frost; public Vector3 position; }
        [Serializable] public class Evidence { public List<Measure> enemies=new List<Measure>(); public List<Measure> props=new List<Measure>(); public List<Measure> features=new List<Measure>(); public float playerHeight,playerSettingsHeight; }
        IEnumerator Wait(Func<bool> f,string why) { float until=Time.realtimeSinceStartup+150;while(!f()){Assert.Less(Time.realtimeSinceStartup,until,why);yield return null;} }
        void Capture(string name,Vector3 position,Vector3 target) {
            var go=new GameObject("ScaleClimateEvidenceCamera");var camera=go.AddComponent<Camera>();camera.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);camera.enabled=false;camera.fieldOfView=65;camera.transform.position=position;camera.transform.LookAt(target);
            VeldrathCapture.Render(camera,folder+"/"+name+".png",1600,900);Object.Destroy(go);
        }
        static float InkHeight(SpriteRenderer renderer) {
            var sprite=renderer.sprite;Assert.True(sprite.texture.isReadable,"Read actual protagonist silhouette, not its padded canvas");var rect=sprite.textureRect;var pixels=sprite.texture.GetPixels32();int bottom=(int)rect.yMax,top=(int)rect.yMin;
            for(int y=(int)rect.yMin;y<(int)rect.yMax;y++)for(int x=(int)rect.xMin;x<(int)rect.xMax;x++)if(pixels[y*sprite.texture.width+x].a>=128){bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
            Assert.GreaterOrEqual(top,bottom);return (top-bottom+1)/sprite.pixelsPerUnit*renderer.transform.lossyScale.y;
        }
        [UnityTest,Timeout(900000)] public IEnumerator CampaignPropsAndEnemySilhouettesHaveReadableLocalProportions() {
            folder=".phase-evidence/NivoriaSpatialPlans_20261208/RoofReview-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            oldRoot=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.True(Bootstrap.Instance.BeginCampaign());
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();north=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&north!=null&&north.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Campaign ready");
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;var initialOrbit=world.Host.Arena.Binding.OrbitControl;initialOrbit.ApplyApplicationFocus(true);initialOrbit.ResumeWorld();initialOrbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
            var facts=world.Canonical.Facts;facts.EnableRegionalCampaign();for(int i=0;i<3;i++){facts.Regional.clearedEncounters[i]=3;facts.Regional.mechanismProgress[i]=3;}facts.Regional.airflowMask=5;facts.Regional.airflowTouchedMask=7;facts.totemMask=7;facts.sanctuaryCleared=3;
            Assert.True(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new Edrath.Inventory.ItemStack("quest.nucleus_sap",1)}));facts.coreClaimed=true;facts.Validate();world.Host.Arena.Player.Teleport(north.GatePosition,Quaternion.identity);Physics.SyncTransforms();Assert.True(world.Interact(),"Open Nivoria gate after restoring application focus");north.ColdPerSecond=0;
            var evidence=new Evidence();
            for(int id=1;id<4;id++) {
                var snapshot=world.Host.CaptureSnapshot();var s=snapshot.nivoria;s.inside=s.visited=true;s.galleryInside=id==0;s.dungeon=id;s.permafrostAscent=false;s.meltedMask=7;s.captainDefeated=true;s.mirrors=16;s.anchorsMask=7;s.regionalSolvedMask=7;s.regionalBossMask=7;s.cryptSealMask=7;s.freezeRemaining=0;s.cold=0;s.water=0;s.Validate(snapshot.canonicalVeldrath);north.RestoreFrom(snapshot);yield return null;yield return null;
                var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
                var origin=NivoriaFrontier.DungeonInteriorOrigin(id);
                foreach(var enemy in north.RegionalEnemies)if(enemy!=null&&enemy.isActiveAndEnabled){enemy.Brain.enabled=false;enemy.Attack.enabled=false;enemy.Mover.enabled=false;}
                for(int room=0;room<3;room++) {
                    var plan=NivoriaSpatialPlans.Get(id);var centre=plan.Room(room==2?plan.boss:plan.mechanisms[room]).position;world.Host.Arena.Player.Teleport(origin+centre+new Vector3(-3,.05f,-3),Quaternion.identity);world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return null;
                    Capture("Dungeon"+id+"-Room"+room,origin+centre+new Vector3(3,4,-10),origin+centre+new Vector3(0,5,12));
                    Capture("Roof"+id+"-Room"+room,origin+centre+new Vector3(2,8,-10),origin+centre+new Vector3(0,16,9));
                    Assert.NotNull(GameObject.Find("MainRoof_"+id));
                    var identity=GameObject.Find("NivoriaMainIdentity_"+id).GetComponent<NivoriaDungeonPresentation>();Assert.NotNull(identity);float clock=identity.Clock;yield return new WaitForSeconds(.05f);Assert.Greater(identity.Clock,clock,"Regional identity clock advances");clock=identity.Clock;Time.timeScale=0;yield return new WaitForSecondsRealtime(.1f);Assert.AreEqual(clock,identity.Clock,"Identity effects respect pause");Time.timeScale=1;
                    Assert.Zero(identity.GetComponentsInChildren<Collider>().Length,"Dressing preserves existing collision owner");
                }
                foreach(var t in GameObject.Find("NivoriaExpedition_"+id).GetComponentsInChildren<Transform>())if(t.name.StartsWith("DungeonStudioProp_")) {
                    int index=int.Parse(t.name.Substring("DungeonStudioProp_".Length));var renderers=t.GetComponentsInChildren<Renderer>();Assert.Greater(renderers.Length,0);var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    Assert.AreEqual(NivoriaDungeonProportions.Extent(index),Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z),.02f,"Per-object real scale");Assert.AreEqual(index%4==3?3: index==0||index==6||index==8||index==14?3:0,bounds.min.y-origin.y,.03f,"Prop feet stay on their room floor");
                    foreach(var r in renderers)foreach(var m in r.sharedMaterials){Assert.AreEqual("Edrath/Nivoria/WeatheredProp",m.shader.name);Assert.True(m.shader.isSupported);Assert.NotNull(m.GetTexture("_BaseMap"));Assert.NotNull(m.GetTexture("_BumpMap"));}
                    evidence.props.Add(new Measure{name=t.name,height=bounds.size.y,width=bounds.size.x,position=bounds.center,shader=renderers[0].sharedMaterial.shader.name,frost=renderers[0].sharedMaterial.GetFloat("_Frost")});
                }
                var feature=GameObject.Find("RegionalStudioFeature_"+id);Assert.NotNull(feature);var featureRenderers=feature.GetComponentsInChildren<Renderer>();Assert.Greater(featureRenderers.Length,0);var featureBounds=featureRenderers[0].bounds;foreach(var r in featureRenderers)featureBounds.Encapsulate(r.bounds);
                float featureExtent=Mathf.Max(featureBounds.size.x,featureBounds.size.y,featureBounds.size.z);Assert.AreEqual(id==2?10:12,featureExtent,.03f,"Monumental feature dimensions");Assert.AreEqual(origin.y+NivoriaSpatialPlans.Feature(id).y,featureBounds.min.y,.03f,"Feature grounded on its authored plinth/floor");evidence.features.Add(new Measure{name=feature.name,height=featureBounds.size.y,width=featureBounds.size.x,position=featureBounds.center});
                Capture("WingRoof"+id,origin+NivoriaDungeonLayouts.WingRoom(id,1)+new Vector3(4,7,-10),origin+NivoriaDungeonLayouts.WingRoom(id,1)+new Vector3(0,12,2));
                if(id!=0)continue;
                var player=world.Host.Arena.Player;var point=origin+new Vector3(-40,.05f,14);player.Teleport(point,Quaternion.identity);yield return null;yield return null;
                var portrait=player.GetComponent<PixelMotionAvatar>().Portrait;float playerInk=InkHeight(portrait);evidence.playerHeight=playerInk;evidence.playerSettingsHeight=player.Settings.Height;
                for(int kind=0;kind<10;kind++) {
                    var profile=kind<6?NivoriaFamilies.Profile(kind):kind==6?NivoriaRegionalActors.Profile(true):NivoriaCast.Boss(kind-6);
                    var enemy=NivoriaRegionalActors.Spawn(profile,north.transform,point+Vector3.right*3,world.Host.Arena,(ulong)(90000+kind));enemy.Brain.enabled=false;enemy.Attack.enabled=false;enemy.Mover.enabled=false;
                    yield return null;yield return null;var body=enemy.GetComponent<EnemyPresentation>().BodyRenderer;
                    Assert.NotNull(body.sprite);Assert.Greater(body.bounds.size.y,.5f);Assert.True(body.sharedMaterial.shader.isSupported);Assert.GreaterOrEqual(body.bounds.size.y,playerInk*(kind==2||kind==5?.6f:kind==3?1.6f:kind>=6?1.2f:1f),"Visible enemy scale relative to protagonist: "+profile.DisplayName);
                    evidence.enemies.Add(new Measure{name=profile.DisplayName,height=body.bounds.size.y,width=body.bounds.size.x,playerHeight=playerInk,position=body.bounds.center});
                    Capture("Enemy"+kind,point+new Vector3(1.5f,3,-9),point+new Vector3(1.5f,1.8f,0));Object.Destroy(enemy.gameObject);yield return null;
                }
            }
            var lastIdentity=GameObject.Find("NivoriaMainIdentity_3").GetComponent<NivoriaDungeonPresentation>();world.Host.Arena.PlayerVitals.ApplyInternalDamage(99999,Time.time);yield return null;float deathClock=lastIdentity.Clock;yield return new WaitForSeconds(.15f);Assert.AreEqual(deathClock,lastIdentity.Clock,"Regional effects stop on death");
            File.WriteAllText(folder+"/Measures.json",JsonUtility.ToJson(evidence,true));Debug.Log("[NIVORIA-SCALE] "+JsonUtility.ToJson(evidence));
        }
        [UnityTearDown] public IEnumerator Cleanup(){Time.timeScale=1;AudioListener.pause=false;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldRoot;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}
