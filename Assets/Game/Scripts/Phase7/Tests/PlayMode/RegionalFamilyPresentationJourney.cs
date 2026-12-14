using System;
using System.Collections;
using System.Collections.Generic;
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
    public sealed class RegionalFamilyPresentationJourney
    {
        sealed class CombatDriver:IGameplayInputSource
        {
            public Vector3 Aim=Vector3.forward;public InputCommand Press;
            public GameplayInputFrame Frame=>new GameplayInputFrame(Vector2.zero,Aim,Press);
            public InputCommand ConsumePressed(){var p=Press;Press=InputCommand.None;return p;}
        }
        [Serializable]sealed class RasterSample{public string id;public int pose,direction,cutoutPixels,opaqueControlPixels;}
        [Serializable]sealed class RasterReport{public string scope;public bool passed;public List<RasterSample> samples;}
        string root,priorRoot,priorAppearance;Bootstrap boot;VeldrathWorldDirector world;GameObject probe,lightOwner;Material controlMaterial;
        IEnumerator Wait(Func<bool> ready,string label,float seconds=40)
        {float until=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;root=Path.GetFullPath((System.Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??"Docs/Phase9/Evidence")+"/FamilyPresentation/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");boot=Bootstrap.Instance;
            Assert.That(boot.BeginCampaign(),Is.True);yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!boot.Scenes.IsLoading;},"Existing reference campaign");
            world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
        }
        int Raster(Camera camera,SpriteRenderer body,string name,bool save)
        {
            var previous=RenderTexture.active;var target=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGB32);Texture2D frame=null;
            try
            {
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;frame=new Texture2D(256,256,TextureFormat.RGBA32,false);
                frame.ReadPixels(new Rect(0,0,256,256),0,0);frame.Apply();int count=0;
                foreach(var p in frame.GetPixels32())if(!(p.r>240&&p.g<15&&p.b>240))count++;
                if(save)File.WriteAllBytes(root+"/"+name+".png",frame.EncodeToPNG());return count;
            }
            finally{camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);if(frame!=null)Object.Destroy(frame);}
        }
        [UnityTest]public IEnumerator FourBanksRenderAllViewsAndActionPosesWithRealClippingAndNegativeControl()
        {
            Assert.That(Object.FindObjectsByType<Renderer>().Any(r=>r.gameObject.layer==31),Is.False,"Reserved test layer must actually be isolated");
            probe=new GameObject("FamilyRasterProbe");probe.layer=31;var body=probe.AddComponent<SpriteRenderer>();body.sharedMaterial=world.Host.Arena.SpriteMaterial;
            var camOwner=new GameObject("FamilyRasterCamera");camOwner.transform.SetParent(probe.transform,false);var camera=camOwner.AddComponent<Camera>();camera.enabled=false;camera.cullingMask=1<<31;
            camera.orthographic=true;camera.aspect=1;camera.allowHDR=false;camera.allowMSAA=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(1,0,1,0);camera.nearClipPlane=.1f;camera.farClipPlane=20;
            lightOwner=new GameObject("FamilyRasterLight");var light=lightOwner.AddComponent<Light>();light.type=LightType.Directional;light.cullingMask=1<<31;light.intensity=1.2f;light.shadows=LightShadows.None;light.transform.rotation=Quaternion.Euler(35,-30,0);
            var original=body.sharedMaterial;Assert.That(original.IsKeywordEnabled("_ALPHATEST_ON"),Is.True);controlMaterial=new Material(original);controlMaterial.DisableKeyword("_ALPHATEST_ON");controlMaterial.SetFloat("_AlphaClip",0);
            var catalogue=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");var result=new RasterReport{scope="GPU SpriteRenderer raster diagnostic in existing campaign:4 new families,8 views, idle/anticipation/strike/death, cutout-on vs per-asset opaque control. Not world combat, physical resolutions or human animation approval.",samples=new List<RasterSample>()};
            foreach(var profile in catalogue.Profiles.Skip(2))foreach(int pose in new[]{0,4,5,7})for(int direction=0;direction<8;direction++)
            {
                body.sprite=profile.DirectionalArt.Frame(pose,direction);body.sharedMaterial=original;
                var bounds=body.bounds;camera.orthographicSize=Mathf.Max(bounds.extents.x,bounds.extents.y)*1.15f;camera.transform.position=bounds.center+Vector3.back*10;camera.transform.rotation=Quaternion.identity;
                yield return null;string name=profile.Id.Replace(':','-')+"-pose"+pose+"-view"+direction;
                int positive=Raster(camera,body,name,true);Assert.That(positive,Is.GreaterThan(100),name+" actual renderer must draw");
                int negative=0;
                if(pose==0&&direction==0)
                {
                    body.sharedMaterial=controlMaterial;negative=Raster(camera,body,name+"-opaque-control",true);body.sharedMaterial=original;
                    Assert.That(negative,Is.GreaterThan(positive+500),name+" disabling clipping must expose its transparent rectangle");
                }
                result.samples.Add(new RasterSample{id=profile.Id,pose=pose,direction=direction,cutoutPixels=positive,opaqueControlPixels=negative});
            }
            Assert.That(result.samples.Count,Is.EqualTo(128));result.passed=true;File.WriteAllText(root+"/raster-result.json",JsonUtility.ToJson(result,true));
        }
        [UnityTest]public IEnumerator ExplicitSpeciesSpawnDistinctActorsAndInvalidIdDoesNotAdvanceEncounter()
        {
            var arena=world.Host.Arena;var catalogue=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");catalogue.Validate();arena.Profiles=catalogue.Profiles;
            var ground=Object.FindAnyObjectByType<VeldrathGround>();
            var spawns=catalogue.Profiles.Select((p,i)=>new EnemySpawn{DefinitionId=p.Id,Role=p.Role,Position=ground.At(new Vector2(-10+i*4,18)),Yaw=180}).ToArray();
            arena.Waves=new[]{new ArenaWave{Label="Species identity fixture only",Enemies=new[]{new EnemySpawn{Role=EnemyRole.Normal,DefinitionId="invalid-identity"}}}};
            Assert.Throws<ArgumentException>(()=>arena.StartNextWave());Assert.That(arena.State,Is.EqualTo(ArenaState.Ready));Assert.That(arena.WaveIndex,Is.EqualTo(-1));Assert.That(arena.Actors.Count,Is.Zero);
            arena.Waves=new[]{new ArenaWave{Label="Species identity fixture only",Enemies=spawns}};Assert.That(arena.StartNextWave(),Is.True);yield return null;yield return null;
            Assert.That(arena.Actors.Count,Is.EqualTo(6));Assert.That(arena.Actors.Select(a=>a.Definition.Id).OrderBy(v=>v),Is.EqualTo(catalogue.Profiles.Select(p=>p.Id).OrderBy(v=>v)));
            Assert.That(arena.Actors.Select(a=>a.SpawnId).Distinct().Count(),Is.EqualTo(6));
            foreach(var actor in arena.Actors)
            {
                Assert.That(actor.Mover.Ready,Is.True,actor.Definition.Id);Assert.That(actor.GetComponents<EnemyBrain>().Length,Is.EqualTo(1));Assert.That(actor.GetComponents<EnemyLocomotion>().Length,Is.EqualTo(1));
                Assert.That(actor.GetComponent<EnemyPresentation>().BodyRenderer.sprite.texture,Is.SameAs(actor.Definition.DirectionalArt.Frames[0].texture));
            }
            Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Canonical.Facts.coreClaimed,Is.False);
            File.WriteAllText(root+"/identity-result.json","{\"passed\":true,\"scope\":\"Runtime custom-wave fixture in preserved Reference:6 actual species, two sharing Normal role, distinct IDs/actors/navigation owners. Invalid explicit ID rejected before state mutation. No normal campaign encounter integration, AI combat or victory claimed.\"}");
        }
        [UnityTest]public IEnumerator SameRoleSpeciesAtSharedOriginReceiveOwnRewardFromActualWeaponsOnceEach()
            =>SharedOriginReward(false);
        [UnityTest]public IEnumerator IdenticalSpeciesAtSharedOriginReceiveBothAuthoredRewardsOnceEach()
            =>SharedOriginReward(true);
        IEnumerator SharedOriginReward(bool identical)
        {
            var arena=world.Host.Arena;var catalogue=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");
            var wolf=catalogue.Find("veldrath:lobo-corrupto");var stalker=identical?wolf:catalogue.Find("veldrath:acechador-raices");var ground=Object.FindAnyObjectByType<VeldrathGround>();
            var position=ground.At(new Vector2(0,18));arena.Profiles=catalogue.Profiles;
            arena.Waves=new[]{new ArenaWave{Label="Reward identity fixture only",Enemies=new[]{new EnemySpawn{DefinitionId=wolf.Id,Role=wolf.Role,Position=position},new EnemySpawn{DefinitionId=stalker.Id,Role=stalker.Role,Position=position}}}};
            arena.Player.Teleport(ground.At(new Vector2(0,12))+Vector3.up*.04f,Quaternion.identity);var driver=new CombatDriver();arena.Player.BindInput(driver,null);
            int coins=world.Host.Actor.Session.Count("material.coins");Assert.That(arena.StartNextWave(),Is.True);
            Assert.That(arena.AuthoredSpawnIndex(arena.Actors[0]),Is.EqualTo(0));Assert.That(arena.AuthoredSpawnIndex(arena.Actors[1]),Is.EqualTo(1));
            Assert.That(Vector3.Distance(arena.Actors[0].Home,arena.Actors[1].Home),Is.LessThan(.01f),"Fixture must expose shared-origin ambiguity");
            float next=0;
            yield return Wait(()=>
            {
                Assert.That(arena.PlayerVitals.Alive,Is.True);var target=arena.Actors.Where(a=>a!=null&&a.Vitals.Alive).OrderBy(a=>(a.transform.position-arena.Player.transform.position).sqrMagnitude).FirstOrDefault();
                if(target!=null){driver.Aim=Vector3.ProjectOnPlane(target.transform.position-arena.Player.transform.position,Vector3.up).normalized;if(Time.time>=next){driver.Press=InputCommand.AttackBasic;next=Time.time+.2f;}}
                return arena.State==ArenaState.Victory;
            },"Actual staff attacks defeat two species",30);
            driver.Press=InputCommand.None;
            Assert.That(world.Host.Actor.Session.Count("material.coins"),Is.EqualTo(coins+wolf.Coins+stalker.Coins));
            Assert.That(world.Host.Actor.Session.HasClaimed("campaign:enemy:"+PhaseSevenScenes.ReferenceId+":0:0"),Is.True);
            Assert.That(world.Host.Actor.Session.HasClaimed("campaign:enemy:"+PhaseSevenScenes.ReferenceId+":0:1"),Is.True);
            float until=Time.time+.5f;yield return Wait(()=>Time.time>=until,"No repeated death reward",3);
            Assert.That(world.Host.Actor.Session.Count("material.coins"),Is.EqualTo(coins+wolf.Coins+stalker.Coins));Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);
            var retired=arena.Actors.ToArray();Assert.That(arena.RestoreEncounterCheckpoint(0),Is.True);
            foreach(var actor in retired)Assert.That(arena.AuthoredSpawnIndex(actor),Is.EqualTo(-1),"Retired wave cannot retain reward origin metadata");
            File.WriteAllText(root+"/reward-identity-result.json","{\"passed\":true,\"scope\":\"Custom shared-origin Normal-role fixture in Reference. Actual staff/AI combat and two distinct canonical inventory claims, no direct damage/gift. Setup teleports player; not normal encounter integration or map traversal proof.\"}");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            if(probe!=null)Object.Destroy(probe);if(lightOwner!=null)Object.Destroy(lightOwner);if(controlMaterial!=null)Object.Destroy(controlMaterial);Time.timeScale=1;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}
            Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
        }
    }
}
