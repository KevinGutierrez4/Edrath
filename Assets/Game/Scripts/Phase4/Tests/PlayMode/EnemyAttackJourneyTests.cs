#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Enemies.Tests
{
    using Edrath.Progression;
    public class VeldrathTempoTests
    {
        [Test]public void AttackIntervals()
        {
            var rows=new System.Collections.Generic.List<string>{"enemy;difficulty;attack;windup;active;oldInterval;newInterval;repeatInterval"};
            var assets=new[]{"Phase7Canonical/lobo-corrupto","Phase7Canonical/guardian-corteza","Phase9Veldrath/FamilyProfiles/EsporaP0","Phase9Veldrath/FamilyProfiles/AcechadorP0","Phase9Veldrath/FamilyProfiles/DruidaP0","Phase9Veldrath/FamilyProfiles/BestiaP0","Phase9Veldrath/VigiaP0","Phase9Veldrath/ViudaP0","Phase9Veldrath/SepultureroP0","Phase7Canonical/ciervo-mil-raices"};
            for(int i=0;i<15;i++){
                int slot=i<10?i:new[]{0,3,1,4,5}[i-10];
                var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Game/Data/"+assets[slot]+".asset");
                Assert.NotNull(asset,assets[slot]);
                var source=i<10?EnemyAbilityCatalogue.ForLife(asset):Object.Instantiate(asset);
                Assert.AreNotSame(asset,source);
                if(i>=10)HuntBestiary.Prepare(source,i-10);
                // Compare against the actual melee moves, not their discarded spell templates.
                var baseline=Object.Instantiate(source);
                EnemyProgression.PrepareContactAttacks(baseline);
                float previous=float.MaxValue;
                foreach(var d in new[]{CampaignDifficulty.Easy,CampaignDifficulty.Intermediate,CampaignDifficulty.Hard,CampaignDifficulty.Absolute}){
                    var p=Object.Instantiate(source);p.Vitals=Object.Instantiate(source.Vitals);
                    EnemyProgression.Apply(p,d);
                    int faster=0;float sum=0;
                    for(int j=0;j<p.Attacks.Length;j++){
                        var a=p.Attacks[j];var orig=baseline.Attacks[j];
                        float f=EnemyProgression.RecoveryFactor(d);
                        Assert.AreEqual(orig.ActiveSeconds,a.ActiveSeconds);
                        Assert.AreEqual(Mathf.Max(.1f,orig.Windup*EnemyProgression.WindupFactor(d)),a.Windup,.001f);
                        float old=a.Windup+a.ActiveSeconds+orig.Recovery*f+(i<10?.65f:orig.Cooldown*f);
                        float span=a.Windup+a.ActiveSeconds+a.Recovery+(i<10?a.FollowupDelay:a.Cooldown);
                        float repeat=a.Windup+a.ActiveSeconds+a.Recovery+(i<10?Mathf.Max(a.FollowupDelay,a.Cooldown):a.Cooldown);
                        Assert.LessOrEqual(span,old+.001f);
                        if(a.Ultimate||a.Delivery==EnemyDelivery.HealAllies||a.Damage<=0){
                            Assert.AreEqual(old,span,.001f);Assert.AreEqual(orig.Cooldown*f,a.Cooldown,.001f);continue;
                        }
                        if(span<old-.001f)faster++;
                        sum+=span;
                        rows.Add(FormattableString.Invariant($"{p.Id};{d};{a.Label};{a.Windup:F3};{a.ActiveSeconds:F3};{old:F3};{span:F3};{repeat:F3}"));
                    }
                    Assert.Greater(faster,0,p.Id);Assert.Less(sum,previous,p.Id);previous=sum;
                    Object.Destroy(p.Vitals);Object.Destroy(p);
                }
                Object.Destroy(baseline);
                if(i>=10)HuntBestiary.Release(source.DirectionalArt);
                Object.Destroy(source);
            }
            var dir=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");
            if(!string.IsNullOrEmpty(dir))File.WriteAllLines(Path.Combine(dir,"Tempo.csv"),rows);
        }
    }
}
namespace Edrath.Enemies.Tests
{
    public class EnemyAttackJourneyTests
    {
        ArenaDirector arena;ProtagonistController player;
        [UnitySetUp]public IEnumerator Setup()
        {
            Time.timeScale=1;Application.runInBackground=true;
            EditorSceneManager.LoadSceneInPlayMode(PhaseFourScenes.CombatDemo,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;yield return null;yield return null;
            arena=Object.FindAnyObjectByType<ArenaDirector>();player=arena.Player;
            // Match the newer F4 fixtures: an offscreen test owns its logical pause,
            // rather than inheriting a desktop focus loss. Never activate an OS window.
            string diagnosis="Docs/CharacterPolish/20261202_01/EnemyFixtureFocus.jsonl";
            Directory.CreateDirectory(Path.GetDirectoryName(diagnosis));
            File.AppendAllText(diagnosis,"{\"utc\":\""+DateTime.UtcNow.ToString("O")+"\",\"timeScaleBefore\":"+Time.timeScale.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"orbitEnabled\":"+(arena.Binding.OrbitControl!=null&&arena.Binding.OrbitControl.enabled?"true":"false")+"}\n");
            if(arena.Binding.OrbitControl!=null)arena.Binding.OrbitControl.enabled=false;Time.timeScale=1;
            player.BindInput(null,null);player.InputSuspended=false;
            player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);Physics.SyncTransforms();
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;yield return null;}
        EnemyActor Spawn(EnemyRole role,Vector3? at=null)
        {
            var enemy=arena.Spawn(arena.Profiles.Single(p=>p.Role==role),at??new Vector3(0,0,-4.6f),Quaternion.Euler(0,180,0));
            enemy.Brain.enabled=false;enemy.Mover.Stop();return enemy;
        }
        void Seek(EnemyActor enemy,float elapsed)
        {typeof(EnemyAttackController).GetField("started",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(enemy.Attack,Time.time-elapsed);}
        EnemyAttackDefinition Strike()=>new EnemyAttackDefinition{Range=2,Windup=.4f,ActiveSeconds=.2f,Recovery=.5f,Cooldown=.4f,Damage=8};
        [UnityTest]public IEnumerator FasterLifeUsesRetimedDamageWindowWithoutChangingItsSource()
        {
            var source=arena.Profiles.Single(p=>p.Role==EnemyRole.Normal);string original=JsonUtility.ToJson(source);
            var enemy=Spawn(EnemyRole.Normal);yield return null;var attack=enemy.Definition.Attacks[0];
            Assert.That(enemy.Definition,Is.Not.SameAs(source));
            Assert.That(attack.Windup,Is.EqualTo(source.Attacks[0].Windup*.8f).Within(.0001f));
            Assert.That(attack.ActiveSeconds,Is.EqualTo(source.Attacks[0].ActiveSeconds*.85f).Within(.0001f));
            Assert.That(enemy.Definition.ChaseSpeed,Is.EqualTo(source.ChaseSpeed));
            int before=arena.PlayerVitals.DamageEvents;Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);
            Seek(enemy,attack.Windup*.5f);enemy.Attack.Tick();Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before));
            Seek(enemy,attack.Windup+attack.ActiveSeconds*.5f);enemy.Attack.Tick();enemy.Attack.Tick();
            Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before+1));Assert.That(JsonUtility.ToJson(source),Is.EqualTo(original));
        }
        [UnityTest]public IEnumerator TelegraphPrecedesDamageAndSameWindowHitsOnlyOnce()
        {
            var enemy=Spawn(EnemyRole.Normal);yield return null;var attack=Strike();int before=arena.PlayerVitals.DamageEvents;
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);enemy.Attack.Tick();yield return null;
            Assert.That(enemy.GetComponentInChildren<LineRenderer>().enabled,Is.True);
            Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before));
            Seek(enemy,.45f);enemy.Attack.Tick();enemy.Attack.Tick();
            Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before+1));
            Seek(enemy,.7f);enemy.Attack.Tick();Assert.That(enemy.Attack.Stage,Is.EqualTo(EnemyAttackStage.Recovery));
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.False);
        }
        [UnityTest]public IEnumerator PauseInPreparationAndExecutionCannotAdvanceOrDamage()
        {
            var enemy=Spawn(EnemyRole.Normal);yield return null;var attack=Strike();Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);
            Time.timeScale=0;float before=enemy.Attack.Elapsed;yield return new WaitForSecondsRealtime(.15f);enemy.Attack.Tick();
            Assert.That(enemy.Attack.Elapsed,Is.EqualTo(before).Within(.001));Assert.That(enemy.Attack.Stage,Is.EqualTo(EnemyAttackStage.Windup));
            Time.timeScale=1;Seek(enemy,.45f);enemy.Attack.Tick();int hits=arena.PlayerVitals.DamageEvents;
            Time.timeScale=0;enemy.Attack.Tick();yield return new WaitForSecondsRealtime(.1f);enemy.Attack.Tick();
            Assert.That(enemy.Attack.Stage,Is.EqualTo(EnemyAttackStage.Active));Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(hits));
            Assert.That(Spawn(EnemyRole.Normal,new Vector3(2,0,-4.6f)).Attack.TryBegin(null,Vector3.zero),Is.False);
        }
        [UnityTest]public IEnumerator CancellationAndDeathRemoveLiveProjectiles()
        {
            var enemy=Spawn(EnemyRole.Ranged,new Vector3(0,0,-1));yield return null;
            var attack=enemy.Definition.Attacks.First(a=>a.Delivery==EnemyDelivery.Projectile);
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);Seek(enemy,attack.Windup+.02f);enemy.Attack.Tick();
            Assert.That(arena.HostileWorld.ActiveShots,Is.GreaterThan(0));enemy.Attack.Cancel();Assert.That(arena.HostileWorld.ActiveShots,Is.Zero);
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.False,"Cancel retains recovery cooldown");
            enemy.Vitals.Receive(new DamageHit(9999,sourceTeam:1));Assert.That(enemy.Attack.Stage,Is.EqualTo(EnemyAttackStage.Idle));
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.False);
        }
        [UnityTest]public IEnumerator SimultaneousHostileWindupsAreSpaced()
        {
            arena.StartNextWave();foreach(var existing in arena.Actors){existing.Brain.enabled=false;existing.Mover.Stop();}
            var one=Spawn(EnemyRole.Normal);var two=Spawn(EnemyRole.Normal,new Vector3(.3f,0,-4.6f));yield return null;
            var attack=Strike();Assert.That(one.Attack.TryBegin(attack,player.transform.position),Is.True);
            Assert.That(two.Attack.TryBegin(attack,player.transform.position),Is.False);
            Seek(one,1.2f);one.Attack.Tick();yield return new WaitForSeconds(arena.CurrentAttackSeparation+.05f+attack.Windup+attack.ActiveSeconds);
            Assert.That(two.Attack.TryBegin(attack,player.transform.position),Is.True);
        }
        [UnityTest]public IEnumerator RangeNullAndSolidCoverPreventAttackStarts()
        {
            var enemy=Spawn(EnemyRole.Normal);yield return null;var attack=Strike();attack.MinimumRange=1.5f;
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.False);
            Assert.That(enemy.Attack.TryBegin(null,player.transform.position),Is.False);
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(0,1,-5.3f);wall.transform.localScale=new Vector3(2,2,.2f);Physics.SyncTransforms();
            attack.MinimumRange=0;Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.False);Object.Destroy(wall);
        }
        [UnityTest]public IEnumerator DodgeAndPerfectBlockUseExistingPlayerRulesAndStamina()
        {
            var enemy=Spawn(EnemyRole.Normal);yield return null;var attack=Strike();var actions=player.GetComponent<CharacterActions>();
            float stamina=arena.PlayerVitals.Stamina.Value;
            Assert.That(actions.TryDodge(Vector2.right,Time.time),Is.True);Assert.That(arena.PlayerVitals.Stamina.Value,Is.LessThan(stamina));
            actions.enabled=false;actions.Tick(Time.time+(arena.PlayerVitals.Profile.DodgeInvulnerabilityStart+arena.PlayerVitals.Profile.DodgeInvulnerabilityEnd)*.5f);
            Assert.That(actions.Invulnerable,Is.True);Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);
            Seek(enemy,.45f);enemy.Attack.Tick();Assert.That(arena.PlayerVitals.DamageEvents,Is.Zero);
            enemy.Attack.Cancel();actions.ResetActions();actions.enabled=true;
            yield return new WaitForSeconds(.45f);arena.PlayerVitals.RestoreAtRest();
            int parries=arena.PlayerCombat.Parries;stamina=arena.PlayerVitals.Stamina.Value;
            actions.CommandHandler(InputCommand.Block,new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.Block,InputCommand.Block),Time.time);
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);Seek(enemy,.45f);enemy.Attack.Tick();
            Assert.That(arena.PlayerCombat.Parries,Is.EqualTo(parries+1));Assert.That(arena.PlayerVitals.DamageEvents,Is.Zero);Assert.That(arena.PlayerVitals.Stamina.Value,Is.LessThan(stamina));
            enemy.Attack.Cancel();yield return new WaitForSeconds(.45f);arena.PlayerVitals.RestoreAtRest();
            actions.CommandHandler(InputCommand.None,new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None,InputCommand.Block),Time.time);
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);Seek(enemy,.45f);enemy.Attack.Tick();
            Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(1));Assert.That(arena.PlayerVitals.Health.Value,Is.GreaterThan(arena.PlayerVitals.Health.Maximum-attack.Damage));
        }
        [UnityTest]public IEnumerator VenomProjectileAppliesStatusOnlyAfterAcceptedDamage()
        {
            var enemy=Spawn(EnemyRole.Afflicter,new Vector3(0,0,-1));yield return null;
            var attack=JsonUtility.FromJson<EnemyAttackDefinition>(JsonUtility.ToJson(enemy.Definition.Attacks.First(a=>a.Affliction==EnemyAffliction.Poison)));
            attack.Cooldown=.1f;var original=arena.PlayerVitals.ActionInvulnerability;var status=player.GetComponent<CombatStatusReceiver>();
            arena.PlayerVitals.ActionInvulnerability=()=>true;
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);Seek(enemy,attack.Windup+.02f);enemy.Attack.Tick();
            Seek(enemy,attack.Windup+attack.ActiveSeconds+attack.Recovery+.01f);enemy.Attack.Tick();
            yield return new WaitForSeconds(1.1f);Assert.That(status.Poisoned,Is.False);Assert.That(arena.PlayerVitals.DamageEvents,Is.Zero);
            arena.PlayerVitals.ActionInvulnerability=original;
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);Seek(enemy,attack.Windup+.02f);enemy.Attack.Tick();
            yield return new WaitForSeconds(1.1f);Assert.That(arena.PlayerVitals.DamageEvents,Is.GreaterThan(0));Assert.That(status.Poisoned,Is.True);
        }
        [UnityTest]public IEnumerator RangedSelectionSkipsAnOutOfRangeMeleeEntry()
        {
            arena.StartNextWave();foreach(var existing in arena.Actors){existing.Brain.enabled=false;existing.Mover.Stop();}
            var profile=Object.Instantiate(arena.Profiles.Single(p=>p.Role==EnemyRole.Ranged));
            profile.Attacks=new[]{profile.Attacks.Last(),profile.Attacks.First()};
            var enemy=arena.Spawn(profile,new Vector3(0,0,-1),Quaternion.Euler(0,180,0));enemy.Brain.enabled=false;
            float deadline=Time.realtimeSinceStartup+3;
            while(enemy.Attack.Stage==EnemyAttackStage.Idle&&Time.realtimeSinceStartup<deadline){enemy.Brain.Tick();yield return null;}
            Assert.That(enemy.Attack.Stage,Is.EqualTo(EnemyAttackStage.Windup));
            Assert.That(enemy.Attack.Current.Delivery,Is.EqualTo(EnemyDelivery.Projectile));
            Object.Destroy(enemy.gameObject);Object.Destroy(profile);
        }
        [UnityTest]public IEnumerator FlyingRecoveryActuallyWithdrawsUsingNavigation()
        {
            arena.StartNextWave();foreach(var existing in arena.Actors){existing.Brain.enabled=false;existing.Mover.Stop();}
            var enemy=Spawn(EnemyRole.Flying);yield return null;var attack=enemy.Definition.Attacks[0];
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);
            Seek(enemy,attack.Windup+attack.ActiveSeconds+.05f);enemy.Brain.Tick();
            float before=Vector3.Distance(enemy.transform.position,player.transform.position);
            yield return new WaitForSeconds(.4f);
            Assert.That(Vector3.Distance(enemy.transform.position,player.transform.position),Is.GreaterThan(before+.1f));
            Assert.That(enemy.Mover.PathStatus,Is.EqualTo(UnityEngine.AI.NavMeshPathStatus.PathComplete));
        }
        [UnityTest]public IEnumerator SupportHealsAWoundedVisibleAllyOnce()
        {
            var support=Spawn(EnemyRole.Support,new Vector3(0,0,-1));var ally=Spawn(EnemyRole.Normal,new Vector3(1,0,-1));yield return null;
            ally.Vitals.Receive(new DamageHit(20,sourceTeam:1));float before=ally.Vitals.Health.Value;
            var heal=support.Definition.Attacks.Single(a=>a.Delivery==EnemyDelivery.HealAllies);
            Assert.That(arena.WoundedAlly(support,heal.Range),Is.EqualTo(ally));
            Assert.That(support.Attack.TryBegin(heal,ally.transform.position),Is.True);
            Seek(support,heal.Windup+.02f);support.Attack.Tick();support.Attack.Tick();
            Assert.That(ally.Vitals.Health.Value,Is.EqualTo(before+heal.Damage));Assert.That(arena.SupportPulses,Is.EqualTo(1));
        }
        [UnityTest]public IEnumerator BossRecoveryOpensItsArmorAndShowsDistinctPhaseSignals()
        {
            var boss=Spawn(EnemyRole.Boss);yield return null;
            boss.Vitals.ReceiveAt(new DamageHit(10,sourceTeam:1),Time.time);float guarded=boss.LastDamage;
            var attack=Strike();Assert.That(boss.Attack.TryBegin(attack,player.transform.position),Is.True);
            Seek(boss,.7f);boss.Attack.Tick();Assert.That(boss.Defense.RecoveryVulnerable,Is.True);
            boss.Vitals.ReceiveAt(new DamageHit(10,sourceTeam:1),Time.time+.1f);
            Assert.That(boss.LastDamage,Is.GreaterThan(guarded));
            var phaseTwo=boss.Definition.Attacks.Single(a=>a.MinimumPhase==2);
            Assert.That(phaseTwo.Telegraph,Is.Not.EqualTo(boss.Definition.Attacks[0].Telegraph));
        }
        [UnityTest]public IEnumerator CaptureTelegraphShapesForAllEightProfiles()
        {
            string folder="Docs/Phase4/Evidence/AdvancedAttacks/Visual-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");System.IO.Directory.CreateDirectory(folder);
            foreach(EnemyRole role in Enum.GetValues(typeof(EnemyRole)))
            {
                var enemy=Spawn(role,new Vector3(0,0,-1));yield return null;
                var attack=enemy.Definition.Attacks.First(a=>a.MinimumPhase==1&&a.Delivery!=EnemyDelivery.HealAllies);
                Vector3 target=attack.Delivery==EnemyDelivery.Melee?enemy.transform.position+Vector3.back:player.transform.position;
                Assert.That(enemy.Attack.TryBegin(attack,target),Is.True,role.ToString());yield return null;
                var line=enemy.GetComponentInChildren<LineRenderer>();Assert.That(line.enabled,Is.True);Assert.That(line.positionCount,Is.GreaterThan(1));
                Assert.That(line.sharedMaterial.shader.name,Is.EqualTo("Edrath/PrototypeTelegraph"),"Telegraph shader must consume per-attack vertex colors");
                if(!Application.isBatchMode){yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();System.IO.File.WriteAllBytes(folder+"/"+role+".png",image.EncodeToPNG());Object.Destroy(image);}
                enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);yield return null;
            }
        }
        [UnityTest]public IEnumerator FourEncountersKeepEveryRoleAndBossTransition()
        {
            int roles=0;
            for(int wave=0;wave<4;wave++)
            {
                Assert.That(arena.StartNextWave(),Is.True);yield return null;
                foreach(var enemy in arena.Actors.ToArray())
                {
                    roles++;enemy.Brain.enabled=false;enemy.Mover.Stop();
                    if(enemy.Definition.Role==EnemyRole.Boss)
                    {
                        enemy.Vitals.Receive(new DamageHit(300,sourceTeam:1,defenseDamage:999,kind:DamageKind.Magic));enemy.Brain.Tick();
                        Assert.That(enemy.Brain.Phase,Is.EqualTo(2));Assert.That(enemy.Brain.State,Is.EqualTo(EnemyState.PhaseTransition));
                        Assert.That(enemy.Attack.CanUse(enemy.Definition.Attacks.Single(a=>a.MaximumPhase==1),player.transform.position),Is.False);
                    }
                    enemy.Vitals.Receive(new DamageHit(99999,sourceTeam:1,defenseDamage:999));
                }
            }
            Assert.That(roles,Is.EqualTo(8));Assert.That(arena.State,Is.EqualTo(ArenaState.Victory));
        }
    }
}
#endif
