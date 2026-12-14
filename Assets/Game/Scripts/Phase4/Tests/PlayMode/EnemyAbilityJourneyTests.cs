#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using Edrath.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Enemies.Tests
{
    public sealed class EnemyAbilityJourneyTests
    {
        ArenaDirector arena;EnemyActor enemy;
        [UnitySetUp]public IEnumerator Setup()
        {
            Time.timeScale=1;EditorSceneManager.LoadSceneInPlayMode(PhaseFourScenes.CombatDemo,new LoadSceneParameters(LoadSceneMode.Single));
            for(int i=0;i<4;i++)yield return null;
            arena=Object.FindAnyObjectByType<ArenaDirector>();Assert.NotNull(arena);arena.AutoStartAtDemoThreshold=false;
            arena.Binding.OrbitControl.enabled=false;Time.timeScale=1;arena.Player.BindInput(null,null);arena.Player.InputSuspended=false;
            arena.Player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);
            enemy=arena.Spawn(arena.Profiles.First(p=>p.Role==EnemyRole.Normal),new Vector3(0,0,-3),Quaternion.Euler(0,180,0));enemy.Brain.enabled=false;enemy.Mover.Stop();yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;yield return null;}
        void Seek(float elapsed)=>typeof(EnemyAttackController).GetField("started",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(enemy.Attack,Time.time-elapsed);
        EnemyAttackDefinition Area(){var a=EnemyAbilityCatalogue.Signature("veldrath:acechador-raices");a.GroundZones=1;return a;}
        [UnityTest]public IEnumerator LockedGroundPulseDeduplicatesHurtboxesAndCooldownSurvivesCancel()
        {
            var a=Area();int before=arena.PlayerVitals.DamageEvents;
            Assert.IsTrue(enemy.Attack.TryBegin(a,arena.Player.transform.position));enemy.Attack.Tick();Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before));
            Seek(a.Windup+.03f);enemy.Attack.Tick();enemy.Attack.Tick();Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before+1));
            enemy.Attack.Cancel();Assert.IsFalse(enemy.Attack.TryBegin(a,arena.Player.transform.position));yield return null;
        }
        [UnityTest]public IEnumerator EscapingCommittedAreaIsSafeAndLongFramesNeverDealLateDamage()
        {
            var a=Area();var target=arena.Player.transform.position;int before=arena.PlayerVitals.DamageEvents;
            Assert.IsTrue(enemy.Attack.TryBegin(a,target));arena.Player.Teleport(target+Vector3.right*3,Quaternion.identity);Physics.SyncTransforms();
            Seek(a.Windup+.03f);enemy.Attack.Tick();Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before));
            enemy.Attack.Cancel();yield return new WaitForSeconds(a.Cooldown+.1f);a=Area();Assert.IsTrue(enemy.Attack.TryBegin(a,arena.Player.transform.position));Seek(a.Windup+a.ActiveSeconds+.1f);enemy.Attack.Tick();Assert.That(enemy.Attack.MissedWindows,Is.EqualTo(1));Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before));yield return null;
        }
        [UnityTest]public IEnumerator PauseDeathAndCoverPreventGroundDamage()
        {
            var a=Area();var point=arena.Player.transform.position;
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(0,1,-4.5f);wall.transform.localScale=new Vector3(3,2,.2f);Physics.SyncTransforms();Assert.IsFalse(enemy.Attack.TryBegin(a,point));Object.Destroy(wall);yield return null;
            Assert.IsTrue(enemy.Attack.TryBegin(a,point));int before=arena.PlayerVitals.DamageEvents;float clock=enemy.Attack.Elapsed;
            Time.timeScale=0;yield return new WaitForSecondsRealtime(.12f);enemy.Attack.Tick();Assert.That(enemy.Attack.Elapsed,Is.EqualTo(clock).Within(.001f));Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before));
            Time.timeScale=1;enemy.Vitals.ApplyInternalDamage(99999,Time.time);Seek(a.Windup+.02f);enemy.Attack.Tick();Assert.That(enemy.Attack.Stage,Is.EqualTo(EnemyAttackStage.Idle));Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before));
        }
        [UnityTest]public IEnumerator SideZonesBehindCoverAreOmittedBeforeWindupAndCannotReappear()
        {
            var a=Area();a.GroundZones=3;a.BurstRadius=1;
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(1.35f,1,-4.5f);wall.transform.localScale=new Vector3(.8f,2,.3f);Physics.SyncTransforms();
            Assert.IsTrue(enemy.Attack.TryBegin(a,arena.Player.transform.position));int mask=enemy.Attack.GroundZoneMask;
            Assert.That(mask&1,Is.EqualTo(1));Assert.That(mask,Is.Not.EqualTo(7));Object.Destroy(wall);yield return null;
            Assert.That(enemy.Attack.GroundZoneMask,Is.EqualTo(mask),"Removing cover after commitment cannot create an unadvertised damage zone");
        }
    }
}
#endif
