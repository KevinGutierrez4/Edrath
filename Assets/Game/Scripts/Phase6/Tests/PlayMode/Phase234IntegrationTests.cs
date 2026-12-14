#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.InputSystem;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Phase6.Tests
{
    public sealed class Phase234IntegrationTests
    {
        sealed class IdleInput:IGameplayInputSource{public GameplayInputFrame Frame=>new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        InventoryDemoHost host;CombatFxDirector fx;Phase234FxBinding cues;
        IEnumerator Wait(Func<bool> condition){float until=Time.realtimeSinceStartup+18;while(!condition()){Assert.Less(Time.realtimeSinceStartup,until,"Readiness deadline");yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            Time.timeScale=1;Application.runInBackground=true;InventoryDemoHost.PersistenceRootOverride=Path.GetFullPath("Docs/Phase6/Evidence/PlaySaves/"+Guid.NewGuid().ToString("N"));var old=SceneManager.GetActiveScene().handle;EditorSceneManager.LoadSceneInPlayMode(PhaseSixScenes.Demo,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>{host=Object.FindAnyObjectByType<InventoryDemoHost>();return host!=null&&host.Ready&&host.gameObject.scene.handle!=old;});if(host.Arena.Binding.OrbitControl!=null)host.Arena.Binding.OrbitControl.enabled=false;host.Arena.Player.BindInput(null,null);host.Arena.Player.InputSuspended=false;yield return null;fx=Object.FindAnyObjectByType<CombatFxDirector>();cues=fx.GetComponent<Phase234FxBinding>();
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;InventoryDemoHost.PersistenceRootOverride=null;yield return null;}
        [UnityTest]public IEnumerator FallingProducesOneLandingCueWithoutInventingJumpInput()
        {
            yield return Wait(()=>host.Arena.Player.Motor.Grounded);int count=cues.LandingSignals;host.Arena.Player.BindInput(new IdleInput(),null);host.Arena.Player.Motor.Teleport(host.Actor.transform.position+Vector3.up*1.8f,Quaternion.identity);yield return Wait(()=>cues.LandingSignals>count);Assert.That(cues.LandingSignals,Is.EqualTo(count+1));
        }
        [UnityTest]public IEnumerator ChargeCueCancelsAtActualChargeCancellation()
        {
            host.Arena.PlayerCombat.TryEquip(WeaponKind.Staff);fx.Clear();Assert.That(host.Arena.PlayerCombat.BeginCharge(Vector3.forward,Time.time),Is.True);yield return null;Assert.That(fx.Pool.Active,Is.GreaterThan(0));host.Arena.Player.GetComponent<CharacterActions>().CancelCharge(Time.time);Assert.That(fx.Pool.Active,Is.Zero);
        }
        [UnityTest]public IEnumerator ConfirmedHealingNeverSignalsForAlreadyFullAlly()
        {
            var support=host.Arena.Spawn(Array.Find(host.Arena.Profiles,p=>p.Role==EnemyRole.Support),new Vector3(-2,0,-1),Quaternion.identity);var ally=host.Arena.Spawn(Array.Find(host.Arena.Profiles,p=>p.Role==EnemyRole.Normal),new Vector3(-1,0,-1),Quaternion.identity);support.Brain.enabled=ally.Brain.enabled=false;int before=cues.HealSignals;host.Arena.HealAllies(support,6,5);Assert.That(cues.HealSignals,Is.EqualTo(before));ally.Vitals.Health.Drain(10,Time.time);host.Arena.HealAllies(support,6,5);Assert.That(cues.HealSignals,Is.EqualTo(before+1));yield return null;
        }
        [UnityTest]public IEnumerator AdditionalEffectsRespectInstanceBudgetAndPauseWithoutTouchingHealth()
        {
            fx.Clear();float health=host.Arena.PlayerVitals.Health.Value;for(int n=0;n<12;){for(int k=0;k<4&&n<12;k++,n++)Assert.That(fx.Pool.Play(Phase234FxLibrary.Item,host.Actor.transform.position,host.Actor.gameObject),Is.True);yield return null;}
            Assert.That(fx.Pool.Active,Is.EqualTo(12));Assert.That(fx.Pool.Play(Phase234FxLibrary.Item,host.Actor.transform.position,host.Actor.gameObject),Is.False);Assert.That(fx.Pool.Reserved,Is.LessThanOrEqualTo(256));Assert.That(fx.Pool.Created,Is.LessThanOrEqualTo(40));float clock=fx.Pool.SimulationClock;Time.timeScale=0;yield return null;yield return null;Assert.That(fx.Pool.SimulationClock,Is.EqualTo(clock));Assert.That(host.Arena.PlayerVitals.Health.Value,Is.EqualTo(health));Time.timeScale=1;fx.Clear();Assert.That(fx.Pool.LiveParticles,Is.Zero);
        }
        [UnityTest]public IEnumerator FullInactiveCacheCanPlayAnEffectNotPreviouslyRequested()
        {
            fx.Clear();yield return null;
            for(int n=0;n<12;){for(int k=0;k<4&&n<12;k++,n++)Assert.That(fx.Pool.Play(Phase234FxLibrary.Item,host.Actor.transform.position,host.Actor.gameObject),Is.True);yield return null;}
            fx.Clear();yield return null;
            for(int n=0;n<5;){for(int k=0;k<4&&n<5;k++,n++)Assert.That(fx.Pool.Play(Phase234FxLibrary.Scroll,host.Actor.transform.position,host.Actor.gameObject),Is.True);yield return null;}
            fx.Clear();yield return null;Assert.That(fx.Pool.Created,Is.EqualTo(40));Assert.That(fx.Pool.Active,Is.Zero);
            Assert.That(fx.Pool.Play(Phase234FxLibrary.Landing,host.Actor.transform.position,host.Actor.gameObject),Is.True,"Inactive duplicate caches must not permanently starve a new effect.");Assert.That(fx.Pool.Created,Is.LessThanOrEqualTo(40));
        }
    }
}
#endif
