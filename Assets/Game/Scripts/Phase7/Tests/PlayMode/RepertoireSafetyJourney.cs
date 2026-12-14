#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Edrath.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed partial class RepertoireCombatJourney
    {
        EnemyActor SpawnForSafety(string id="veldrath:lobo-corrupto")
        {
            arena.Player.Teleport(new Vector3(-7,.05f,-5),Quaternion.identity);arena.PlayerVitals.RestoreAtRest();
            var enemy=arena.Spawn(Profile(id),new Vector3(-7,0,0),Quaternion.Euler(0,180,0));enemy.Brain.enabled=false;enemy.Mover.Stop();return enemy;
        }
        IEnumerator Until(System.Func<bool> ready,float seconds=20)
        {float end=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end);yield return null;}}
        [UnityTest]public IEnumerator PauseFreezesWindupAndActiveThenDeathReleasesEverything()
        {
            var e=SpawnForSafety();yield return null;var a=e.Definition.Attacks.First(x=>x.RepertoireId=="new_auto_wolf_maul");Assert.IsTrue(e.Attack.TryBegin(a,arena.Player.transform.position));
            float elapsed=e.Attack.Elapsed;var point=e.transform.position;Time.timeScale=0;yield return new WaitForSecondsRealtime(.12f);e.Attack.Tick();Assert.AreEqual(elapsed,e.Attack.Elapsed,.001f);Assert.AreEqual(point,e.transform.position);Time.timeScale=1;
            while(e.Attack.Stage!=EnemyAttackStage.Active){e.Attack.Tick();yield return null;}
            float health=arena.PlayerVitals.Health.Value;elapsed=e.Attack.Elapsed;Time.timeScale=0;yield return new WaitForSecondsRealtime(.12f);e.Attack.Tick();Assert.AreEqual(elapsed,e.Attack.Elapsed,.001f);Assert.AreEqual(health,arena.PlayerVitals.Health.Value);Time.timeScale=1;
            e.Vitals.ApplyInternalDamage(100000,Time.time);e.Attack.Tick();Assert.AreEqual(EnemyAttackStage.Idle,e.Attack.Stage);Assert.IsFalse(e.Attack.Repertoire.Running);
            yield return new WaitForSeconds(.2f);Assert.AreEqual(health,arena.PlayerVitals.Health.Value);
        }
        [UnityTest]public IEnumerator AWallInsertedAfterCommitCancelsTheChargeWithoutAThroughWallHit()
        {
            var e=SpawnForSafety();yield return null;var a=e.Definition.Attacks.First(x=>x.RepertoireId=="new_auto_wolf_maul");Assert.IsTrue(e.Attack.TryBegin(a,arena.Player.transform.position));
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(-7,1.5f,-2);wall.transform.localScale=new Vector3(4,3,.4f);Physics.SyncTransforms();float health=arena.PlayerVitals.Health.Value;
            while(e.Attack.Stage!=EnemyAttackStage.Idle){e.Attack.Tick();yield return null;}
            Assert.Greater(e.Attack.Repertoire.BlockedMoves,0);Assert.AreEqual(health,arena.PlayerVitals.Health.Value);Assert.IsFalse(e.Attack.Repertoire.Running);Object.Destroy(wall);
        }
        [UnityTest]public IEnumerator AutonomousBrainUsesTheThreeWolfMovesWithoutAnyPlayerAction()
        {
            var e=SpawnForSafety();arena.Player.Teleport(new Vector3(-7,.05f,-3),Quaternion.identity);arena.PlayerVitals.ActionInvulnerability=()=>true;
            typeof(ArenaDirector).GetProperty("State").SetValue(arena,ArenaState.Fighting);e.Brain.enabled=true;var used=new HashSet<string>();float until=Time.time+55;float realEnd=Time.realtimeSinceStartup+75;
            while(used.Count<3&&Time.time<until&&Time.realtimeSinceStartup<realEnd)
            {if(e.Attack.Stage!=EnemyAttackStage.Idle&&e.Attack.Current.Delivery==EnemyDelivery.Choreography)used.Add(e.Attack.Current.RepertoireId);yield return null;}
            e.Brain.enabled=false;e.Attack.Cancel();arena.PlayerVitals.ActionInvulnerability=null;CollectionAssert.AreEquivalent(EnemyRepertoireCatalogue.Subject(e.Definition.Id).actions.Select(x=>x.pattern),used);
        }
        [UnityTest]public IEnumerator RealHealthPhaseTransitionCancelsOldPatternAndGatesTheOtherThree()
        {
            var e=SpawnForSafety("veldrath:vigia-corteza");yield return null;typeof(ArenaDirector).GetProperty("State").SetValue(arena,ArenaState.Fighting);
            var phaseOne=e.Definition.Attacks.First(x=>x.RepertoireId=="new_auto_vigia_log");var phaseTwo=e.Definition.Attacks.First(x=>x.RepertoireId=="new_auto_vigia_clap");Assert.IsFalse(e.Attack.CanUse(phaseTwo,arena.Player.transform.position));Assert.IsTrue(e.Attack.TryBegin(phaseOne,arena.Player.transform.position));
            Assert.IsTrue(e.Vitals.Health.TrySpend(e.Vitals.Health.Maximum*.65f,Time.time));e.Brain.Tick();Assert.AreEqual(2,e.Brain.Phase);Assert.AreEqual(EnemyAttackStage.Idle,e.Attack.Stage);Assert.IsFalse(e.Attack.Repertoire.Running);
            yield return Until(()=>e.Attack.Ready);Assert.IsFalse(e.Attack.CanUse(phaseOne,arena.Player.transform.position));Assert.IsTrue(e.Attack.CanUse(phaseTwo,arena.Player.transform.position));yield return Until(()=>e.Attack.TryBegin(phaseTwo,arena.Player.transform.position));e.Attack.Cancel();Assert.IsFalse(e.Attack.Repertoire.Running);
        }
        [UnityTest]public IEnumerator ExtraHurtboxesCannotDuplicateTheThreeSeparateBites()
        {
            var e=SpawnForSafety();yield return null;var extra=new GameObject("Extra real player hurtbox");extra.transform.SetParent(arena.Player.transform,false);extra.transform.localPosition=Vector3.up;extra.AddComponent<SphereCollider>().radius=.7f;Physics.SyncTransforms();
            int accepted=0;bool active=true;var ids=new HashSet<ulong>();arena.PlayerVitals.Damaged+=(hit,amount)=>{if(hit.Source==e.gameObject){accepted++;ids.Add(hit.AttackId);active&=e.Attack.Stage==EnemyAttackStage.Active;}};
            var a=e.Definition.Attacks.First(x=>x.RepertoireId=="new_auto_wolf_maul");Assert.IsTrue(e.Attack.TryBegin(a,arena.Player.transform.position));while(e.Attack.Stage!=EnemyAttackStage.Idle){e.Attack.Tick();yield return null;}
            Assert.GreaterOrEqual(accepted,2);Assert.IsTrue(active,"Damage callbacks must observe the Active state");Assert.LessOrEqual(accepted,e.Attack.Repertoire.ImpactBeats.Count);Assert.AreEqual(accepted,ids.Count);Assert.AreEqual(e.Attack.Repertoire.ImpactBeats.Count,e.Attack.Repertoire.Offers);Object.Destroy(extra);
        }
        [UnityTest]public IEnumerator SkippingTheEntireActiveWindowCannotDealLateDamage()
        {
            var e=SpawnForSafety();yield return null;var a=e.Definition.Attacks.First(x=>x.RepertoireId=="new_auto_wolf_maul");float health=arena.PlayerVitals.Health.Value;Assert.IsTrue(e.Attack.TryBegin(a,arena.Player.transform.position));
            typeof(EnemyAttackController).GetField("started",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(e.Attack,Time.time-a.Windup-a.ActiveSeconds-a.Recovery-1);e.Attack.Tick();
            Assert.AreEqual(EnemyAttackStage.Idle,e.Attack.Stage);Assert.AreEqual(health,arena.PlayerVitals.Health.Value);Assert.AreEqual(0,e.Attack.Repertoire.Offers);Assert.IsFalse(e.Attack.Repertoire.Running);
        }
        [UnityTest]public IEnumerator ACommittedSpellReachesAPlayerOnAnElevatedSurface()
        {
            var e=SpawnForSafety("nivoria:sacerdote-nieve");var platform=GameObject.CreatePrimitive(PrimitiveType.Cube);platform.transform.position=new Vector3(-7,1.75f,-5);platform.transform.localScale=new Vector3(5,.5f,4);arena.Player.Teleport(new Vector3(-7,2.06f,-5),Quaternion.identity);yield return null;Physics.SyncTransforms();
            var a=e.Definition.Attacks.First(x=>x.RepertoireId=="new_auto_priest_hail");float health=arena.PlayerVitals.Health.Value;Assert.IsTrue(e.Attack.TryBegin(a,arena.Player.transform.position));while(e.Attack.Stage!=EnemyAttackStage.Idle){e.Attack.Tick();yield return null;}Assert.Greater(e.Attack.Repertoire.Offers,0);Assert.Less(arena.PlayerVitals.Health.Value,health);Object.Destroy(platform);
        }
        [UnityTest]public IEnumerator CrossingTheActiveEndByOneSmallStepCannotOfferADelayedHit()
        {
            var e=SpawnForSafety("veldrath:espora-saltarina");yield return null;var a=e.Definition.Attacks.First(x=>x.RepertoireId=="new_auto_spore_bomb");float health=arena.PlayerVitals.Health.Value;Assert.IsTrue(e.Attack.TryBegin(a,arena.Player.transform.position));
            var started=typeof(EnemyAttackController).GetField("started",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);started.SetValue(e.Attack,Time.time-a.Windup-a.ActiveSeconds+.006f);e.Attack.Tick();Assert.AreEqual(0,e.Attack.Repertoire.Offers);
            started.SetValue(e.Attack,Time.time-a.Windup-a.ActiveSeconds-.006f);e.Attack.Tick();Assert.AreEqual(EnemyAttackStage.Recovery,e.Attack.Stage);Assert.AreEqual(0,e.Attack.Repertoire.Offers);Assert.AreEqual(health,arena.PlayerVitals.Health.Value);e.Attack.Cancel();
        }
        [UnityTest]public IEnumerator TheRoarKeepsItsApprovedSpatialPressureVolumeDuringExecution()
        {
            var e=SpawnForSafety();arena.Player.Teleport(new Vector3(-7,.05f,-3.5f),Quaternion.identity);yield return null;var a=e.Definition.Attacks.First(x=>x.RepertoireId=="new_auto_wolf_roar");Assert.IsTrue(e.Attack.TryBegin(a,arena.Player.transform.position));
            while(e.Attack.Stage!=EnemyAttackStage.Active){e.Attack.Tick();yield return null;}
            var volume=e.GetComponent<AttackStatusIdentityVfx>();Assert.IsTrue(volume.Visible);Assert.Greater(volume.VertexCount,0);Assert.Greater(volume.SpatialMesh.bounds.size.y,.1f);float clock=volume.ShaderClock;
            Time.timeScale=0;yield return new WaitForSecondsRealtime(.1f);Assert.AreEqual(clock,volume.ShaderClock);Time.timeScale=1;e.Vitals.ApplyInternalDamage(100000,Time.time);yield return null;Assert.IsFalse(volume.Visible);
        }
    }
}
#endif
