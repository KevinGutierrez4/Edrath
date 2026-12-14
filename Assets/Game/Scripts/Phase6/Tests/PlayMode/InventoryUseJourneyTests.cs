#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Inventory;
using Edrath.Mandate;
using Edrath.Phase5;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Phase6.Tests
{
    public sealed class InventoryUseJourneyTests
    {
        MandateDemoHost host;InventorySession inventory;InventoryUseController use;
        IEnumerator Wait(Func<bool> ready){float until=Time.realtimeSinceStartup+15;while(!ready()){Assert.Less(Time.realtimeSinceStartup,until,"Readiness deadline");yield return null;}}
        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale=1;Application.runInBackground=true;MandateDemoHost.TrialPersistenceRootOverride=Path.GetFullPath("Docs/Phase6/Evidence/PlaySaves/"+Guid.NewGuid().ToString("N"));
            var previous=SceneManager.GetActiveScene().handle;EditorSceneManager.LoadSceneInPlayMode(PhaseFiveScenes.Demo,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>{host=Object.FindAnyObjectByType<MandateDemoHost>();return host!=null&&host.gameObject.scene.handle!=previous&&host.Ready;});
            if(host.Arena.Binding.OrbitControl!=null)host.Arena.Binding.OrbitControl.enabled=false;
            host.Arena.Player.BindInput(null,null);host.Arena.Player.InputSuspended=false;host.Arena.Player.GetComponent<CharacterActions>().ResetActions();
            int[] wallet=new int[7];inventory=new InventorySession(k=>wallet[(int)k],delta=>{for(int i=0;i<7;i++)if((long)wallet[i]+delta[i]<0||(long)wallet[i]+delta[i]>1000000)return false;for(int i=0;i<7;i++)wallet[i]+=delta[i];return true;});
            use=host.Arena.Player.gameObject.AddComponent<InventoryUseController>();use.Configure(inventory);use.InCombat=()=>false;yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;MandateDemoHost.TrialPersistenceRootOverride=null;if(use!=null)Object.Destroy(use);yield return null;}
        [UnityTest]public IEnumerator PreparationPrecedesHealAndConsumesExactlyOne()
        {
            var v=host.Arena.PlayerVitals;v.Health.Drain(60,Time.time);inventory.Acquire("potion.health",2);int releases=host.Arena.PlayerCombat.Activations;
            Assert.That(use.TryUse("potion.health"),Is.True);use.Tick(.2f);Assert.That(v.Health.Value,Is.EqualTo(40));Assert.That(inventory.Count("potion.health"),Is.EqualTo(2));
            use.Tick(.16f);Assert.That(v.Health.Value,Is.EqualTo(85));Assert.That(inventory.Count("potion.health"),Is.EqualTo(1));Assert.That(use.Uses,Is.EqualTo(1));Assert.That(host.Arena.PlayerCombat.Activations,Is.EqualTo(releases));Assert.That(use.TryUse("potion.health"),Is.False);yield return null;
        }
        [UnityTest]public IEnumerator PausedPreparationAndRecoveryDoNotAdvance()
        {
            host.Arena.PlayerVitals.Health.Drain(60,Time.time);inventory.Acquire("potion.health",2);Assert.That(use.TryUse("potion.health"),Is.True);
            Time.timeScale=0;use.Tick(10);Assert.That(use.Phase,Is.EqualTo(InventoryUsePhase.Preparing));Assert.That(inventory.Count("potion.health"),Is.EqualTo(2));
            Time.timeScale=1;use.Tick(.36f);Time.timeScale=0;use.Tick(10);Assert.That(use.Phase,Is.EqualTo(InventoryUsePhase.Recovery));Assert.That(inventory.UseCooldown,Is.EqualTo(1.2f));yield return null;
        }
        [UnityTest]public IEnumerator IncomingHitCancelsPreparationWithoutConsumingItem()
        {
            var v=host.Arena.PlayerVitals;v.Health.Drain(50,Time.time);inventory.Acquire("potion.health",1);Assert.That(use.TryUse("potion.health"),Is.True);
            Assert.That(v.Receive(new DamageHit(5,sourceTeam:2)),Is.True);use.Tick(.5f);Assert.That(inventory.Count("potion.health"),Is.EqualTo(1));Assert.That(use.Uses,Is.Zero);Assert.That(use.Cancellations,Is.EqualTo(1));yield return null;
        }
        [UnityTest]public IEnumerator DeathCancelsItemAndPreventsLateHealing()
        {
            var v=host.Arena.PlayerVitals;v.Health.Drain(50,Time.time);inventory.Acquire("potion.health",1);Assert.That(use.TryUse("potion.health"),Is.True);
            Assert.That(v.Receive(new DamageHit(1000,sourceTeam:2)),Is.True);use.Tick(2);Assert.That(v.Alive,Is.False);Assert.That(v.Health.Value,Is.Zero);Assert.That(inventory.Count("potion.health"),Is.EqualTo(1));yield return null;
        }
        [UnityTest]public IEnumerator FullResourcesAndCombatRationAreRefusedBeforePreparation()
        {
            inventory.Acquire("potion.health",1);inventory.Acquire("ration.explorer",1);Assert.That(use.TryUse("potion.health"),Is.False);
            host.Arena.PlayerVitals.Health.Drain(20,Time.time);use.InCombat=()=>true;Assert.That(use.TryUse("ration.explorer"),Is.False);Assert.That(inventory.Count("ration.explorer"),Is.EqualTo(1));yield return null;
        }
        [UnityTest]public IEnumerator FailedDeliveryRefundsScrollAndDoesNotCountUse()
        {
            inventory.Acquire("scroll.fire",1);use.CanCast=e=>true;use.Cast=e=>false;Assert.That(use.TryUse("scroll.fire"),Is.True);use.Tick(.36f);
            Assert.That(inventory.Count("scroll.fire"),Is.EqualTo(1));Assert.That(use.Uses,Is.Zero);Assert.That(inventory.UseCooldown,Is.Zero);yield return null;
        }
        [UnityTest]public IEnumerator PurifierUsesExistingMandateAndConsumesOneRealItem()
        {
            Assert.That(host.AcquireFragment(),Is.True);Assert.That(host.Actor.Apply("phase6:purify-test",30),Is.True);inventory.Acquire("potion.purifier",2);
            Assert.That(use.TryUse("potion.purifier"),Is.True);use.Tick(.36f);Assert.That(host.Actor.Session.Accumulation,Is.LessThan(30));Assert.That(inventory.Count("potion.purifier"),Is.EqualTo(1));yield return null;
        }
    }
}
#endif
