#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Mandate;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Phase5.Tests
{
    public sealed class MandateJourneyTests
    {
        sealed class WalkInput:IGameplayInputSource
        {
            public GameplayInputFrame Frame=>new GameplayInputFrame(Vector2.right,Vector3.forward,InputCommand.None);
            public InputCommand ConsumePressed()=>InputCommand.None;
        }
        MandateDemoHost host;
        IEnumerator Wait(Func<bool> ready){float deadline=Time.realtimeSinceStartup+15;while(!ready()){Assert.Less(Time.realtimeSinceStartup,deadline,"Readiness timeout");yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            Time.timeScale=1;Application.runInBackground=true;
            MandateDemoHost.TrialPersistenceRootOverride=Path.GetFullPath("Docs/Phase5/Evidence/PlaySaves/"+Guid.NewGuid().ToString("N"));
            var previousScene=SceneManager.GetActiveScene().handle;host=null;
            EditorSceneManager.LoadSceneInPlayMode(PhaseFiveScenes.Demo,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>{host=Object.FindAnyObjectByType<MandateDemoHost>();return host!=null&&host.gameObject.scene.handle!=previousScene&&host.Ready;});
            if(host.Arena.Binding.OrbitControl!=null)host.Arena.Binding.OrbitControl.enabled=false;
            host.Arena.Player.BindInput(null,null);Assert.True(host.AcquireFragment());yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;MandateDemoHost.TrialPersistenceRootOverride=null;yield return null;}
        [UnityTest]public IEnumerator RealPainSaveAndReloadNeverDoubleApplyThePunishment()
        {
            var v=host.Actor.Vitals;float before=v.Health.Value;Assert.True(host.Cause(CurseEffect.ObediencePain));Assert.Less(v.Health.Value,before);float saved=v.Health.Value;int events=v.DamageEvents;Assert.True(host.SaveTrial());v.Health.Restore(999);Assert.True(host.LoadTrial());Assert.AreEqual(saved,v.Health.Value,.001);Assert.AreEqual(events,v.DamageEvents);yield return null;
        }
        [UnityTest]public IEnumerator SimultaneousCurseEffectsPreserveExistingMotorMovement()
        {
            host.Cause(CurseEffect.NumbHands);host.Cause(CurseEffect.ForcedExhaustion);host.Cause(CurseEffect.ArcaneSilence);
            var player=host.Arena.Player;var before=player.transform.position;player.BindInput(new WalkInput(),null);
            yield return Wait(()=>Vector3.Distance(before,player.transform.position)>.5f);player.BindInput(null,null);
            Assert.True(host.Actor.Session.Has(CurseEffect.NumbHands));Assert.True(host.Actor.Session.Has(CurseEffect.ForcedExhaustion));Assert.True(host.Actor.Session.Has(CurseEffect.ArcaneSilence));
        }
        [UnityTest]public IEnumerator SilenceBlocksSpellsBeforeManaAndCancelsPreparedCharge()
        {
            var c=host.Arena.PlayerCombat;Assert.True(c.TryEquip(WeaponKind.Staff));Assert.True(c.BeginCharge(Vector3.forward,Time.time));Assert.True(host.Cause(CurseEffect.ArcaneSilence));yield return Wait(()=>!c.IsCharging);float mana=host.Actor.Vitals.Mana.Value;int count=c.Activations;
            Assert.False(c.TryUse(WeaponMove.Basic,Vector3.forward,Time.time));Assert.AreEqual(mana,host.Actor.Vitals.Mana.Value);Assert.AreEqual(count,c.Activations);
            Assert.False(c.TryUse(WeaponMove.Special,Vector3.forward,Time.time));Assert.AreEqual(mana,host.Actor.Vitals.Mana.Value);Assert.AreEqual(count,c.Activations);
            Assert.True(c.TryEquip(WeaponKind.Bow));Assert.True(c.TryUse(WeaponMove.Basic,Vector3.forward,Time.time));yield return null;
        }
        [UnityTest]public IEnumerator ExhaustionChangesRealAttackPaymentAndPhysicalDamageIsReduced()
        {
            var c=host.Arena.PlayerCombat;var v=host.Actor.Vitals;Assert.True(c.TryEquip(WeaponKind.Axe));host.Cause(CurseEffect.ForcedExhaustion);host.Cause(CurseEffect.NumbHands);
            float paid=v.Stamina.Value;var rules=c.Progression.Resolve(c.Definition,WeaponMove.Basic);float offered=-1;
            c.World.Offered+=(target,hit,accepted)=>offered=hit.Amount;
            var enemy=host.Arena.Spawn(host.Arena.Profiles[0],new Vector3(0,0,-4.6f),Quaternion.Euler(0,180,0));enemy.Brain.enabled=false;enemy.Mover.Stop();
            host.Arena.Player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);yield return null;
            paid=v.Stamina.Value;Assert.True(c.TryUse(WeaponMove.Basic,Vector3.forward,Time.time));Assert.AreEqual(rules.Stamina*host.Actor.Session.StaminaMultiplier,paid-v.Stamina.Value,.001);
            yield return Wait(()=>offered>=0);Assert.Less(offered,rules.Damage*c.Definition.BasicComboMultipliers[0]);
        }
        [UnityTest]public IEnumerator MarkAmplifiesOnlyExplicitlyCursedSources()
        {
            var v=host.Actor.Vitals;host.Cause(CurseEffect.ExposedMark);var source=new GameObject("TechnicalCursedSource");source.transform.position=v.transform.position+Vector3.forward;
            float before=v.Health.Value;Assert.True(v.ReceiveAt(new DamageHit(4,source,2),Time.time+10));float normal=before-v.Health.Value;
            source.AddComponent<CursedDamageSource>();before=v.Health.Value;Assert.True(v.ReceiveAt(new DamageHit(4,source,2),Time.time+20));Assert.Greater(before-v.Health.Value,normal);Object.Destroy(source);yield return null;
        }
        [UnityTest]public IEnumerator ExhaustionModifiesDodgeAndParryPaymentWithoutRemovingTheirProtection()
        {
            var v=host.Actor.Vitals;var a=host.Arena.Player.GetComponent<CharacterActions>();var c=host.Arena.PlayerCombat;
            host.Cause(CurseEffect.ForcedExhaustion);Assert.True(c.TryEquip(WeaponKind.Rapier));
            yield return Wait(()=>host.Arena.Player.Motor.Grounded);
            float stamina=v.Stamina.Value;Assert.True(a.TryDodge(Vector2.zero,Time.time));
            Assert.AreEqual(v.StaminaCost(v.Profile.DodgeCost*a.DodgeCostMultiplier),stamina-v.Stamina.Value,.001);
            yield return Wait(()=>a.Invulnerable);float health=v.Health.Value;Assert.False(v.Receive(new DamageHit(5,null,2)));Assert.AreEqual(health,v.Health.Value);
            yield return Wait(()=>!a.Busy);v.RestoreAtRest();int parries=c.Parries;stamina=v.Stamina.Value;
            var source=new GameObject("CursedParrySource");source.AddComponent<CursedDamageSource>();source.transform.position=v.transform.position+host.Arena.Player.transform.forward;
            host.Cause(CurseEffect.ExposedMark);
            a.CommandHandler(InputCommand.Block,new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.Block,InputCommand.Block),Time.time);
            Assert.False(v.Receive(new DamageHit(10,source,2)));Assert.AreEqual(parries+1,c.Parries);Assert.AreEqual(health,v.Health.Value);
            Assert.AreEqual(v.StaminaCost(c.Catalogue.BlockBaseCost+10*c.Catalogue.BlockCostPerDamage),stamina-v.Stamina.Value,.001);
            a.CommandHandler(InputCommand.None,new GameplayInputFrame(),Time.time);Object.Destroy(source);
        }
        [UnityTest]public IEnumerator PauseDeathRecoveryAndRebindingPreserveOneClockAndOneDamageSubscription()
        {
            var a=host.Actor;var s=a.Session;host.Cause(CurseEffect.ForcedExhaustion);float remaining=s.Remaining(CurseEffect.ForcedExhaustion);Time.timeScale=0;yield return null;yield return null;Assert.AreEqual(remaining,s.Remaining(CurseEffect.ForcedExhaustion));Assert.False(host.Cause(CurseEffect.ObediencePain));Time.timeScale=1;
            a.Vitals.ApplyInternalDamage(9999,Time.time);remaining=s.Remaining(CurseEffect.ForcedExhaustion);yield return null;yield return null;Assert.AreEqual(remaining,s.Remaining(CurseEffect.ForcedExhaustion));host.Recover();yield return Wait(()=>a.Vitals.Alive);
            a.Configure(s,true);a.Configure(s,true);float health=a.Vitals.Health.Value;Assert.True(host.Cause(CurseEffect.ObediencePain));Assert.AreEqual(s.Rules.Get(CurseEffect.ObediencePain).Intensity,health-a.Vitals.Health.Value,.001);Assert.True(s.FragmentReceived);
        }
        [UnityTest]public IEnumerator RealDecisionButtonsKeepMandatoryResistancePendingAndVisionIsNonInteractive()
        {
            Assert.True(host.Order(true));
            yield return Wait(()=>Array.Exists(Object.FindObjectsByType<UnityEngine.UI.Button>(),b=>b.name=="ResistMandate"&&b.interactable));
            var buttons=Object.FindObjectsByType<UnityEngine.UI.Button>();
            var resist=Array.Find(buttons,b=>b.name=="ResistMandate");Assert.NotNull(resist);resist.onClick.Invoke();Assert.True(host.Actor.Session.AlreadyResisted);Assert.NotNull(host.Actor.Session.PendingOrder);
            yield return Wait(()=>!host.Arena.Player.GetComponent<CharacterActions>().Busy);
            var obey=Array.Find(buttons,b=>b.name=="ObeyMandate");obey.onClick.Invoke();Assert.IsNull(host.Actor.Session.PendingOrder);
            Assert.True(host.Cause(CurseEffect.BrokenVision));yield return null;var graphic=Object.FindAnyObjectByType<FracturedVisionGraphic>();Assert.NotNull(graphic);Assert.Greater(graphic.Intensity,0);Assert.False(graphic.raycastTarget);
        }
    }
}
#endif
