#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using Edrath.Character;
using Edrath.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace Edrath.Enemies.Tests
{
    public sealed class EnemyStatusPulseJourneyTests
    {
        ArenaDirector arena;
        [UnitySetUp]public IEnumerator Setup()
        {
            Time.timeScale=1;Application.runInBackground=true;EditorSceneManager.LoadSceneInPlayMode(PhaseFourScenes.CombatDemo,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            arena=Object.FindAnyObjectByType<ArenaDirector>();arena.Binding.OrbitControl.enabled=false;Time.timeScale=1;arena.Player.BindInput(null,null);arena.Player.InputSuspended=false;arena.Player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;yield return null;}
        EnemyActor Wolf()
        {
            var p=Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Game/Data/Phase7Canonical/lobo-corrupto.asset"));
            var e=arena.Spawn(p,new Vector3(0,0,-3),Quaternion.Euler(0,180,0));Object.Destroy(p);e.Brain.enabled=false;e.Mover.Stop();Physics.SyncTransforms();return e;
        }
        void Execute(EnemyActor enemy)
        {typeof(EnemyAttackController).GetField("started",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(enemy.Attack,Time.time-enemy.Attack.Current.Windup-.05f);enemy.Attack.Tick();}
        [UnityTest]public IEnumerator RoarTelegraphsThenAppliesOneStatusWithoutDamage()
        {
            var e=Wolf();yield return null;var a=EnemyAbilityCatalogue.Signature("veldrath:lobo-corrupto");var s=arena.Player.GetComponent<CombatStatusReceiver>();float health=arena.PlayerVitals.Health.Value;
            Assert.IsTrue(e.Attack.TryBegin(a,arena.Player.transform.position));e.Attack.Tick();Assert.IsFalse(s.HasDebuff(CombatDebuffKind.Exposed));Execute(e);e.Attack.Tick();
            Assert.IsTrue(s.HasDebuff(CombatDebuffKind.Exposed));Assert.AreEqual(health,arena.PlayerVitals.Health.Value);Assert.AreEqual(1,e.Attack.StatusOffers);Assert.AreEqual(0,e.Attack.ProjectilesLaunched);e.Attack.Cancel();Assert.IsFalse(e.Attack.TryBegin(a,arena.Player.transform.position));
        }
        [UnityTest]public IEnumerator WallDodgePauseAndDeathPreventRoarApplication()
        {
            var e=Wolf();yield return null;var a=EnemyAbilityCatalogue.Signature("veldrath:lobo-corrupto");var s=arena.Player.GetComponent<CombatStatusReceiver>();
            Assert.IsTrue(e.Attack.TryBegin(a,arena.Player.transform.position));var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(0,1,-4.5f);wall.transform.localScale=new Vector3(3,3,.3f);Physics.SyncTransforms();Execute(e);Assert.IsFalse(s.HasDebuff(CombatDebuffKind.Exposed));Object.Destroy(wall);e.Attack.Cancel();Object.Destroy(e.gameObject);yield return null;
            e=Wolf();yield return null;Assert.IsTrue(e.Attack.TryBegin(a,arena.Player.transform.position));arena.PlayerVitals.ActionInvulnerability=()=>true;Execute(e);Assert.IsFalse(s.HasDebuff(CombatDebuffKind.Exposed));arena.PlayerVitals.ActionInvulnerability=null;e.Attack.Cancel();Object.Destroy(e.gameObject);yield return null;
            e=Wolf();yield return null;Assert.IsTrue(e.Attack.TryBegin(a,arena.Player.transform.position));Time.timeScale=0;float elapsed=e.Attack.Elapsed;yield return new WaitForSecondsRealtime(.08f);e.Attack.Tick();Assert.AreEqual(elapsed,e.Attack.Elapsed,.001f);Assert.IsFalse(s.HasDebuff(CombatDebuffKind.Exposed));Time.timeScale=1;e.Vitals.ApplyInternalDamage(10000,Time.time);e.Attack.Tick();Assert.AreEqual(EnemyAttackStage.Idle,e.Attack.Stage);Assert.IsFalse(s.HasDebuff(CombatDebuffKind.Exposed));
        }
    }
}
#endif
