#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class EnemyAbilityCampaignJourney
    {
        string oldSave,oldAppearance,folder;float priorCaptureDelta;VeldrathWorldDirector world;
        IEnumerator Wait(Func<bool> condition,string label){float until=Time.realtimeSinceStartup+100;while(!condition()){Assert.Less(Time.realtimeSinceStartup,until,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder=(Environment.GetEnvironmentVariable("EDRATH_ABILITY_REVIEW_ROOT")??"Docs/EnemyAbilities_20261206")+"/Captures/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);
            oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder);AppearanceProfileStore.TestRoot=Path.GetFullPath(folder);
            priorCaptureDelta=Time.captureDeltaTime;Time.captureDeltaTime=1f/60;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");Assert.IsTrue(Bootstrap.Instance.BeginCampaign());
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative campaign");
            world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);world.Host.Arena.Player.InputSuspended=false;Time.timeScale=1;
            foreach(var e in Object.FindObjectsByType<EnemyActor>()){e.Brain.enabled=false;e.Attack.Cancel();e.Mover.Stop();}
        }
        EnemyDefinition Profile(string id)
        {
            if(id.StartsWith("veldrath:"))
            {
                foreach(var guid in AssetDatabase.FindAssets("t:EnemyDefinition",new[]{"Assets/Game/Data/Phase9Veldrath","Assets/Game/Data/Phase7Canonical"})){var p=AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));if(p.Id==id&&!p.PrototypeOnly)return p;}
                throw new Exception("Missing canonical profile "+id);
            }
            int family=Array.IndexOf(new[]{"nivoria:caballero-sepultado","nivoria:espectro-glacial","nivoria:gusano-hielo","nivoria:coloso-permafrost","nivoria:sacerdote-nieve","nivoria:lobo-escarcha"},id);
            return family>=0?NivoriaFamilies.Profile(family):id=="nivoria:capitan-escarchado"?NivoriaRegionalActors.Profile(true):NivoriaCast.Boss(id.Contains("astronoma")?1:id.Contains("abismo")?2:3);
        }
        [UnityTest,Timeout(480000)]public IEnumerator TwentyCanonicalEnemiesRenderAndExecuteOnCumulativeCampaign()
        {
            var arena=world.Host.Arena;var player=arena.Player;var basePoint=player.transform.position;var rig=arena.Binding.CameraRig;rig.UseFreeOrbit();
            // A review camera is separate from the player's normal orbit. It never ships or changes a scene asset.
            var reviewRoot=new GameObject("AbilityReviewCamera_TEST_ONLY");var camera=reviewRoot.AddComponent<Camera>();camera.CopyFrom(rig.Output);camera.enabled=false;camera.fieldOfView=50;
            int reviewed=0;bool orbsOnly=Environment.GetEnvironmentVariable("EDRATH_ABILITY_ORBS_ONLY")=="1";
            foreach(string id in EnemyAbilityCatalogue.Ids.Where(id=>!orbsOnly||EnemyAbilityCatalogue.Signature(id).Delivery==EnemyDelivery.Projectile))
            {
                var profile=Profile(id);Assert.IsTrue(NavMesh.SamplePosition(basePoint+Vector3.forward*4,out var sample,6,NavMesh.AllAreas));
                var enemy=NivoriaRegionalActors.Spawn(profile,world.transform,sample.position,arena,9000);enemy.Brain.enabled=false;enemy.Mover.Stop();
                // The review keeps the canonical Veldrath sprite material; Nivoria's factory is only used for the null-arena lifecycle adapter.
                if(id.StartsWith("veldrath:"))enemy.GetComponent<EnemyPresentation>().BodyRenderer.sharedMaterial=arena.SpriteMaterial;
                typeof(EnemyBrain).GetProperty("Phase").SetValue(enemy.Brain,2);
                var a=enemy.Definition.Attacks.Last();Assert.That(a.Label,Is.EqualTo(EnemyAbilityCatalogue.Signature(id).Label));Assert.That(enemy.Definition.Attacks.Length,Is.EqualTo(profile.Attacks.Length+1+EnemyRepertoireCatalogue.Subject(id).actions.Length));Assert.IsFalse(profile.name.EndsWith(" [abilities]"));
                foreach(var reviewedMove in EnemyRepertoireCatalogue.Subject(id).actions)Assert.That(enemy.Definition.Attacks.Count(entry=>entry.RepertoireId==reviewedMove.pattern),Is.EqualTo(1),"Each approved repertoire attack must exist exactly once in the cumulative campaign");
                Assert.IsTrue(enemy.GetComponent<EnemyAbilityVfx>().Ready);Assert.AreNotSame(profile,enemy.Definition);
                bool began=false;Vector3 point=basePoint;
                for(int placement=0;placement<7&&!began;placement++)
                {
                    if(placement>0&&NavMesh.SamplePosition(basePoint+Quaternion.AngleAxis(placement*51,Vector3.up)*Vector3.forward*4,out var alternate,2,NavMesh.AllAreas))enemy.Mover.Warp(alternate.position);
                    Physics.SyncTransforms();
                    for(int z=-2;z<=2&&!began;z++)for(int x=-2;x<=2&&!began;x++)
                    {var candidate=basePoint+new Vector3(x*1.5f,0,z*1.5f);if(NavMesh.SamplePosition(candidate,out var ground,1,NavMesh.AllAreas)&&enemy.Attack.CanUse(a,ground.position)){point=ground.position;began=enemy.Attack.TryBegin(a,point);}}
                }
                Assert.IsTrue(began,"Signature has a legal aim on actual campaign: "+id+" timeScale="+Time.timeScale+" ready="+enemy.Attack.Ready+" alive="+enemy.Vitals.Alive+" stagger="+enemy.Status.Staggered+" phase="+enemy.Brain.Phase+" position="+enemy.transform.position);
                player.Teleport(point+Vector3.right*3,Quaternion.identity);player.GetComponent<CharacterVitals>().RestoreAtRest();
                Vector3 center=a.Delivery==EnemyDelivery.GroundBurst?point:sample.position;camera.transform.position=center+new Vector3(7,9,-10);camera.transform.LookAt(center+Vector3.up*.5f);
                if(Environment.GetEnvironmentVariable("EDRATH_ABILITY_VIDEO")=="1")
                {
                    yield return EnemyAbilityVideoCapture.Record(enemy,camera,folder+"/"+id.Replace(':','-')+".mp4");reviewed++;
                    enemy.Attack.Cancel();enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);yield return null;
                    player.Teleport(basePoint,Quaternion.identity);yield return new WaitForSeconds(.45f);continue;
                }
                typeof(EnemyAttackController).GetField("started",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(enemy.Attack,Time.time-a.Windup*.65f);enemy.Attack.Tick();Time.timeScale=0;yield return null;
                string file=id.Replace(':','-');VeldrathCapture.Render(camera,folder+"/"+file+"-Windup.png",1280,720);
                Assert.That(enemy.GetComponent<EnemyAbilityVfx>().VertexCount,Is.InRange(4,EnemyAbilityGeometry3D.VertexLimit+2048));
                Time.timeScale=1;typeof(EnemyAttackController).GetField("started",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(enemy.Attack,Time.time-a.Windup-.20f);enemy.Attack.Tick();Time.timeScale=0;yield return null;
                VeldrathCapture.Render(camera,folder+"/"+file+"-Impact.png",1280,720);
                Assert.That(enemy.Attack.Stage,Is.EqualTo(EnemyAttackStage.Active));
                var spatial=enemy.GetComponent<EnemyAbilityVfx>();Assert.That(spatial.VertexCount,Is.LessThanOrEqualTo(EnemyAbilityGeometry3D.VertexLimit+2048));Assert.IsFalse(spatial.GeometryOverflowed);
                Assert.That(enemy.GetComponentInChildren<ParticleSystemRenderer>().renderMode,Is.EqualTo(ParticleSystemRenderMode.Mesh));
                if(a.Delivery==EnemyDelivery.GroundBurst)
                {
                    Assert.That(spatial.SpatialBounds.size.y,Is.GreaterThan(.3f));Assert.That(spatial.SpatialBounds.size.z,Is.GreaterThan(.3f));
                    if(id=="veldrath:vigia-corteza"||id=="veldrath:sepulturero-micelar"||id=="veldrath:viuda-musgosa"||id=="nivoria:reina-invierno-hueco")
                    {
                        var unchanged=spatial.SpatialMesh.vertices;
                        foreach(int yaw in new[]{0,90,180,270}){camera.transform.position=center+Quaternion.AngleAxis(yaw,Vector3.up)*new Vector3(7,7,-9);camera.transform.LookAt(center+Vector3.up*.8f);yield return null;CollectionAssert.AreEqual(unchanged,spatial.SpatialMesh.vertices,"3D geometry cannot turn to face the camera");VeldrathCapture.Render(camera,folder+"/"+file+"-Orbit"+yaw+".png",1280,720);}
                        camera.transform.position=center+new Vector3(7,9,-10);camera.transform.LookAt(center+Vector3.up*.5f);
                        foreach(float age in new[]{.05f,.62f})
                        {Time.timeScale=1;typeof(EnemyAttackController).GetField("started",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(enemy.Attack,Time.time-a.Windup-age);enemy.Attack.Tick();Time.timeScale=0;yield return null;Assert.IsFalse(spatial.GeometryOverflowed);VeldrathCapture.Render(camera,folder+"/"+file+(age<.1f?"-Rise.png":"-Dissolve.png"),1280,720);}
                        Time.timeScale=1;typeof(EnemyAttackController).GetField("started",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(enemy.Attack,Time.time-a.Windup-.2f);enemy.Attack.Tick();Time.timeScale=0;yield return null;
                    }
                }
                if(id=="veldrath:vigia-corteza"||id=="nivoria:coloso-permafrost")
                {player.Teleport(sample.position+new Vector3(1,0,-4),Quaternion.identity);rig.SnapToTarget();rig.SetOrbitAngles(0,16);yield return null;VeldrathCapture.RenderInteger(rig.Output,folder+"/"+file+"-GameCamera.png",1600,900);}
                Time.timeScale=1;enemy.Attack.Cancel();Assert.That(arena.HostileWorld.ActiveShots,Is.Zero);enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);yield return null;
                player.Teleport(basePoint,Quaternion.identity);yield return new WaitForSeconds(.45f); // Honor the regional shared attack separation between review cases.
            }
            Object.Destroy(reviewRoot);File.WriteAllText(folder+"/Result.json",Environment.GetEnvironmentVariable("EDRATH_ABILITY_VIDEO")=="1"?"{\"success\":true,\"continuousVideos\":"+reviewed+",\"scope\":\"Actual cumulative campaign, continuous fixed-step simulation and offscreen review camera\"}":"{\"success\":true,\"canonicalEnemies\":20,\"windupImpactPairs\":20,\"scope\":\"Actual cumulative campaign; test-driven timing and separate review camera, plus two game-camera captures\"}");
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;Time.captureDeltaTime=priorCaptureDelta;Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;yield return null;}
    }
}
#endif
