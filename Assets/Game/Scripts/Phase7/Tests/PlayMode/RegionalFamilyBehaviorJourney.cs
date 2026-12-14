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
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalFamilyBehaviorJourney
    {
        sealed class Driver:IGameplayInputSource
        {
            public Vector2 Move;public Vector3 Aim=Vector3.forward;public InputCommand Press;
            public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Aim,Press);
            public InputCommand ConsumePressed(){var value=Press;Press=InputCommand.None;return value;}
        }
        [Serializable]sealed class Sample
        {
            public float time,health,timeScale;public bool focused;public string stage;
            public Vector3 position;public int poisonTicks,shots,heals;
            public EnemySample[] enemies;
        }
        [Serializable]sealed class EnemySample
        {public string id,state,attack,phase,tactic;public Vector3 position;public float health,defense,y;public int launched,breaks;}
        [Serializable]sealed class Result
        {public string scope;public bool passed;public int samples,sourceHits,poisonHits,heals,breaks;public float woundedHealth,healedHealth;}
        readonly List<Sample> samples=new List<Sample>();readonly Driver driver=new Driver();
        string root,priorRoot,priorAppearance,stage="setup";Bootstrap boot;VeldrathWorldDirector world;
        ArenaDirector Arena=>world.Host.Arena;
        CombatStatusReceiver PlayerStatus=>Arena.PlayerVitals.GetComponent<CombatStatusReceiver>();
        IEnumerator Wait(Func<bool> ready,string label,float seconds=40)
        {
            float until=Time.realtimeSinceStartup+seconds;
            while(!ready())
            {
                if(world!=null&&world.Ready&&Arena!=null&&Arena.PlayerVitals!=null)Trace();
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;
            }
        }
        void Trace()
        {
            samples.Add(new Sample{time=Time.time,health=Arena.PlayerVitals.Health.Value,timeScale=Time.timeScale,focused=Application.isFocused,stage=stage,
                position=Arena.Player.transform.position,poisonTicks=PlayerStatus.PoisonTicks,shots=Arena.HostileWorld.ActiveShots,heals=Arena.SupportPulses,
                enemies=Arena.Actors.Where(a=>a!=null).Select(a=>new EnemySample{id=a.Definition.Id,state=a.Brain.State.ToString(),attack=a.Attack.Current?.Label,
                    phase=a.Attack.Stage.ToString(),tactic=a.Brain.Tactic.ToString(),position=a.transform.position,health=a.Vitals.Health.Value,defense=a.Defense.Defense,y=a.transform.position.y,launched=a.Attack.ProjectilesLaunched,breaks=a.Defense.DefenseBreaks}).ToArray()});
        }
        [UnitySetUp]public IEnumerator Setup()
        {
            samples.Clear();stage="setup";world=null;driver.Move=Vector2.zero;driver.Aim=Vector3.forward;driver.Press=InputCommand.None;
            priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            root=Path.GetFullPath("Docs/Phase9/Evidence/FamilyBehaviors/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");boot=Bootstrap.Instance;
            boot.SetStartingWeapon(TestContext.CurrentContext.Test.Name.StartsWith("Beast")?WeaponKind.Axe:WeaponKind.Staff);
            Assert.That(boot.BeginCampaign(),Is.True);yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!boot.Scenes.IsLoading;},"Campaign");
            world.Canonical.AutomaticEncounters=false;var orbit=Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            Arena.Player.BindInput(driver,null);Arena.Profiles=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies").Profiles;
            File.WriteAllText(root+"/scope.txt","Editor PlayMode focal fixtures in the existing Reference campaign. Real AI/motor/weapon damage, no direct damage/healing or fabricated victories. Starting weapon selected through Bootstrap creator contract. Player is teleported only for setup; these tests do not prove exterior traversal, normal encounter integration, final art or a Windows build.");
        }
        void Start(params (string id,Vector2 point)[] entries)
        {
            var ground=Object.FindAnyObjectByType<VeldrathGround>();
            Arena.Player.Teleport(ground.At(new Vector2(0,12))+Vector3.up*.04f,Quaternion.identity);
            Arena.Waves=new[]{new ArenaWave{Label="F9 behavior fixture",Enemies=entries.Select(e=>
            {
                var profile=Arena.Profiles.Single(p=>p.Id=="veldrath:"+e.id);
                return new EnemySpawn{DefinitionId=profile.Id,Role=profile.Role,Position=ground.At(e.point),Yaw=180};
            }).ToArray()}};
            Assert.That(Arena.StartNextWave(),Is.True);stage="observe";
        }
        IEnumerator Shot(string name)
        {
            Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return VeldrathCapture.WaitForCaptureFrame();
            var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(root+"/"+name+(Application.isBatchMode?"-camera-batch.png":"-window.png"),image.EncodeToPNG());Object.Destroy(image);
            VeldrathCapture.Render(Arena.Binding.CameraRig.Output,root+"/"+name+"-world.png");Trace();
        }
        void Finish(Result result)
        {
            Trace();Assert.That(samples.Count,Is.GreaterThan(10));Assert.That(Arena.PlayerVitals.Alive,Is.True);
            Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Canonical.Facts.coreClaimed,Is.False);
            result.passed=true;result.samples=samples.Count;result.scope="Focal AI/weapon behavior fixture, not normal regional encounter/traversal or final balance/art approval.";
            File.WriteAllText(root+"/result.json",JsonUtility.ToJson(result,true));
        }
        [UnityTest]public IEnumerator SporeNaturalVolleyAppliesPoisonThroughExistingDamageAndStatusReceivers()
        {
            Start(("espora-saltarina",new Vector2(0,15.4f)));var spore=Arena.Actors.Single();int projectileHits=0,poisonHits=0;
            Arena.PlayerVitals.Damaged+=(hit,amount)=>{if(hit.Source==spore.gameObject&&amount>0){if((hit.Kind&DamageKind.Projectile)!=0)projectileHits++;else poisonHits++;}};
            yield return Wait(()=>projectileHits>0&&PlayerStatus.Poisoned,"Natural radial volley actually hits and poisons",20);
            Assert.That(spore.Attack.ProjectilesLaunched,Is.GreaterThanOrEqualTo(5));Assert.That(spore.Attack.ProjectilesLaunched%5,Is.Zero);
            yield return Shot("01-natural-spore-poison");stage="poison-tick";
            yield return Wait(()=>PlayerStatus.PoisonTicks>0&&poisonHits>0,"Real poison tick attributed to Espora",8);
            Assert.That(spore.Definition.Role,Is.EqualTo(EnemyRole.Afflicter));Assert.That(spore.Mover.Ready,Is.True);
            Assert.That(spore.GetComponents<EnemyLocomotion>().Length,Is.EqualTo(1));
            Finish(new Result{sourceHits=projectileHits,poisonHits=poisonHits});
        }
        [UnityTest]public IEnumerator DruidNaturallyHealsAllyWoundedByStaffThenUsesHostileProjectile()
        {
            Start(("acechador-raices",new Vector2(0,18)),("druida-marchito",new Vector2(4,18)));
            var ally=Arena.Actors.Single(a=>a.Definition.Role==EnemyRole.Normal);var druid=Arena.Actors.Single(a=>a.Definition.Role==EnemyRole.Support);
            int allyHits=0,druidHits=0,healEvents=0;float healedHealth=0;
            ally.Vitals.Damaged+=(hit,amount)=>{if(hit.Source==Arena.Player.gameObject&&amount>0)allyHits++;};
            Arena.PlayerVitals.Damaged+=(hit,amount)=>{if(hit.Source==druid.gameObject&&amount>0&&(hit.Kind&DamageKind.Projectile)!=0)druidHits++;};
            Arena.AllyHealed+=(actor,amount)=>{if(actor==ally&&amount>0){healEvents++;healedHealth=actor.Vitals.Health.Value;}};
            driver.Aim=(ally.transform.position-Arena.Player.transform.position).normalized;driver.Press=InputCommand.AttackBasic;stage="staff-wounds-ally";
            yield return Wait(()=>allyHits>0,"One real staff shot wounds ally",8);driver.Press=InputCommand.None;
            float wounded=ally.Vitals.Health.Value;Assert.That(wounded,Is.GreaterThan(0));Assert.That(wounded,Is.LessThan(ally.Definition.Vitals.MaximumHealth));
            stage="natural-support";yield return Wait(()=>healEvents>0&&Arena.SupportPulses>0,"Druid heals actual wound through shared support",20);
            Assert.That(healedHealth,Is.GreaterThan(wounded));yield return Shot("01-natural-druid-support");
            Assert.That(allyHits,Is.EqualTo(1),"Support must heal a single genuine wound");
            // A stationary target behind the wounded melee ally can legitimately block the
            // support's projectile lane. Walk to an open angle through the production motor;
            // do not disable the ally or bypass the AI's friendly-fire avoidance.
            stage="walk-opens-projectile-lane";var openPoint=new Vector3(6,0,11);
            yield return Wait(()=>
            {
                var delta=Vector3.ProjectOnPlane(openPoint-Arena.Player.transform.position,Vector3.up);
                driver.Move=delta.magnitude>.45f?new Vector2(delta.x,delta.z).normalized:Vector2.zero;
                return delta.magnitude<=.45f;
            },"Player walks to an open projectile angle",8);
            driver.Move=Vector2.zero;
            // The melee ally follows and can close that lane again. Defeat it with real
            // staff shots before isolating the support's offensive response. Never remove
            // its collider, inject damage, disable coordination or enlarge an attack.
            float nextShot=0;stage="staff-defeats-blocking-ally";
            yield return Wait(()=>
            {
                if(!ally.Vitals.Alive)return true;
                driver.Aim=(ally.transform.position-Arena.Player.transform.position).normalized;
                if(Time.time>=nextShot){driver.Press=InputCommand.AttackBasic;nextShot=Time.time+.65f;}
                return false;
            },"Real staff damage defeats the healed ally",12);
            driver.Press=InputCommand.None;Assert.That(allyHits,Is.GreaterThan(1));
            stage="natural-projectile";yield return Wait(()=>druidHits>0,"Druid projectile actually damages player",20);
            Assert.That(druid.Attack.ProjectilesLaunched,Is.GreaterThan(0));
            yield return Shot("02-natural-druid-projectile");Finish(new Result{sourceHits=druidHits,heals=healEvents,woundedHealth=wounded,healedHealth=healedHealth});
        }
        [UnityTest]public IEnumerator BeastArmorBreaksFromRealAxeAndNaturalHeavyAttackHits()
        {
            Start(("bestia-savia",new Vector2(0,14)));var beast=Arena.Actors.Single();int beastHits=0,weaponHits=0;float next=0;
            Assert.That(Arena.PlayerCombat.Equipped,Is.EqualTo(WeaponKind.Axe));Assert.That(beast.Defense.Defense,Is.EqualTo(35));
            beast.Vitals.Damaged+=(hit,amount)=>{if(hit.Source==Arena.Player.gameObject&&amount>0)weaponHits++;};
            Arena.PlayerVitals.Damaged+=(hit,amount)=>{if(hit.Source==beast.gameObject&&amount>0)beastHits++;};
            stage="axe-breaks-defense";
            yield return Wait(()=>
            {
                Assert.That(beast.Vitals.Alive,Is.True);Assert.That(Arena.PlayerVitals.Alive,Is.True);
                var delta=Vector3.ProjectOnPlane(beast.transform.position-Arena.Player.transform.position,Vector3.up);driver.Aim=delta.normalized;
                driver.Move=delta.magnitude>1.25f?new Vector2(delta.x,delta.z).normalized:Vector2.zero;
                if(Time.time>=next){driver.Press=InputCommand.AttackBasic;next=Time.time+.2f;}
                return beast.Defense.DefenseBreaks>0;
            },"Actual axe strikes break Bestia defense",20);
            driver.Press=InputCommand.None;driver.Move=Vector2.zero;Assert.That(weaponHits,Is.GreaterThanOrEqualTo(2));Assert.That(beast.Defense.Defense,Is.Zero);
            yield return Shot("01-natural-beast-armor-break");stage="natural-heavy-hit";
            yield return Wait(()=>beastHits>0,"Natural heavy strike actually hits",15);Assert.That(beast.Attack.MeleeOffers,Is.GreaterThan(0));
            yield return Shot("02-natural-beast-heavy");Finish(new Result{sourceHits=beastHits,breaks=beast.Defense.DefenseBreaks});
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            File.WriteAllText(root+"/timeline.json",JsonUtility.ToJson(new Timeline{samples=samples},true));driver.Move=Vector2.zero;driver.Press=InputCommand.None;Time.timeScale=1;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}
            Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
        }
        [Serializable]sealed class Timeline{public List<Sample> samples;}
    }
}
