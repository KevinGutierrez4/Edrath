#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
    public class EnemyCoordinationJourneyTests
    {
        ArenaDirector arena;ProtagonistController player;readonly List<Object> clones=new List<Object>();string output;
        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale=1;Application.runInBackground=true;EditorSceneManager.LoadSceneInPlayMode(PhaseFourScenes.CombatDemo,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return null;
            arena=Object.FindAnyObjectByType<ArenaDirector>();player=arena.Player;if(arena.Binding.OrbitControl!=null){arena.Binding.OrbitControl.UsePreviousMode();arena.Binding.OrbitControl.enabled=false;}
            Time.timeScale=1;player.BindInput(null,null);player.InputSuspended=false;player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);
            output="Docs/Phase4/Evidence/AdvancedCoordination/"+TestContext.CurrentContext.Test.Name+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff")+".log";
            File.WriteAllText(output,"utc="+DateTime.UtcNow.ToString("O")+"\n");
        }
        [UnityTearDown] public IEnumerator Cleanup(){Time.timeScale=1;foreach(var c in clones)if(c!=null)Object.Destroy(c);clones.Clear();yield return null;}
        void Trace(EnemyActor a,string note)=>File.AppendAllText(output,$"{Time.time:F3} {note} role={a.Definition.Role} state={a.Brain.State} tactic={a.Brain.Tactic} stage={a.Attack.Stage} starts={a.Attack.AttacksStarted} position={a.transform.position} cue={a.Senses.CombatObservation.Cue} confirmed={a.Senses.CombatObservation.ConfirmedAt:F3} grants={arena.OpportunitiesGranted}\n");
        void StartEncounter(){Assert.That(arena.StartNextWave(),Is.True);foreach(var a in arena.Actors){a.Brain.enabled=false;a.Mover.Stop();}}
        EnemyActor Spawn(EnemyRole role,Vector3 at,bool quiet=false)
        {
            var p=arena.Profiles.Single(p=>p.Role==role);if(quiet){p=Object.Instantiate(p);clones.Add(p);p.ReactionSeconds=0;p.ChaseSpeed=.01f;p.Attacks=p.Attacks.Select(a=>JsonUtility.FromJson<EnemyAttackDefinition>(JsonUtility.ToJson(a))).ToArray();foreach(var attack in p.Attacks){attack.Range=.25f;attack.MinimumRange=0;}}
            var a=arena.Spawn(p,at,Quaternion.Euler(0,180,0));a.Brain.enabled=false;a.Mover.Stop();return a;
        }
        void Seek(EnemyActor a,float elapsed){typeof(EnemyAttackController).GetField("started",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(a.Attack,Time.time-elapsed);a.Attack.Tick();}
        IEnumerator Observe(EnemyActor a,float seconds,bool decide=false)
        {
            float end=Time.time+seconds,deadline=Time.realtimeSinceStartup+seconds*3+3;
            do{Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));if(decide)a.Brain.Tick();else a.Senses.Sample(a.Home);Trace(a,"sample");yield return null;}while(Time.time<end);
        }
        IEnumerator ObserveCounter(EnemyActor a,PlayerCombatCue cue)
        {
            // Perception confirmation and the next throttled decision are separate ticks.
            // Observe that real transition, rather than ending a fixed sleep between them.
            float deadline=Time.realtimeSinceStartup+3;
            while(true)
            {
                a.Brain.Tick();Trace(a,"counter-readiness");
                if(a.Senses.CombatObservation.Has(cue)&&a.Brain.Tactic==EnemyTacticalIntent.CounterWindow)yield break;
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),"Visible action must produce a real counter opportunity within the deadline.");
                yield return null;
            }
        }
        [UnityTest] public IEnumerator VisibleBasicStrongSpecialChargeAndWeaponChangesRequireObservationDelay()
        {
            var a=Spawn(EnemyRole.Elite,new Vector3(0,0,-4.5f));yield return Observe(a,.6f);
            Assert.That(arena.PlayerCombat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time),Is.True);yield return Observe(a,.55f);Assert.That(a.Senses.CombatObservation.Has(PlayerCombatCue.Basic),Is.True);
            while(arena.PlayerCombat.ActiveAttack)yield return null;arena.PlayerVitals.RestoreAtRest();
            Assert.That(arena.Equip(WeaponKind.Axe),Is.True);float start=Time.time;Assert.That(arena.PlayerCombat.TryUse(WeaponMove.Strong,Vector3.forward,Time.time),Is.True);
            yield return Observe(a,arena.Balance.ObservationReaction*.5f);Assert.That(a.Senses.CombatObservation.Has(PlayerCombatCue.Strong),Is.False);
            yield return Observe(a,arena.Balance.ObservationReaction+.15f);var observed=a.Senses.CombatObservation;
            Assert.That(observed.Has(PlayerCombatCue.Strong),Is.True);Assert.That(observed.Weapon,Is.EqualTo(WeaponKind.Axe));Assert.That(observed.ConfirmedAt-start,Is.GreaterThanOrEqualTo(arena.Balance.ObservationReaction));
            while(arena.PlayerCombat.ActiveAttack)yield return null;arena.PlayerVitals.RestoreAtRest();Assert.That(arena.Equip(WeaponKind.Staff),Is.True);Assert.That(arena.PlayerCombat.TryUse(WeaponMove.Special,Vector3.forward,Time.time),Is.True);yield return Observe(a,.55f);Assert.That(a.Senses.CombatObservation.Has(PlayerCombatCue.Special|PlayerCombatCue.Ranged),Is.True);
            while(arena.PlayerCombat.ActiveAttack)yield return null;arena.PlayerVitals.RestoreAtRest();Assert.That(arena.Equip(WeaponKind.Bow),Is.True);Assert.That(arena.PlayerCombat.BeginCharge(Vector3.forward,Time.time),Is.True);yield return Observe(a,.55f);Assert.That(a.Senses.CombatObservation.Has(PlayerCombatCue.Charge),Is.True);
        }
        [UnityTest] public IEnumerator OcclusionAndPauseDoNotLeakNewPlayerActions()
        {
            StartEncounter();
            var a=Spawn(EnemyRole.Normal,new Vector3(-4,0,6));player.Teleport(new Vector3(-4,.05f,0),Quaternion.identity);yield return Observe(a,.6f);
            Assert.That(a.Senses.Visible,Is.False);Assert.That(a.Senses.CombatObservation.Valid,Is.False);
            Assert.That(arena.PlayerCombat.BeginCharge(Vector3.forward,Time.time),Is.True);yield return Observe(a,.6f);Assert.That(a.Senses.CombatObservation.Valid,Is.False);
            player.GetComponent<CharacterActions>().CancelCharge(Time.time);player.Teleport(new Vector3(-1,.05f,0),Quaternion.identity);yield return Observe(a,.7f);Assert.That(a.Senses.Visible,Is.True);
            uint revision=a.Senses.CombatObservation.Revision;float clock=Time.time;Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);a.Senses.Sample(a.Home);Assert.That(Time.time,Is.EqualTo(clock));Assert.That(a.Senses.CombatObservation.Revision,Is.EqualTo(revision));Time.timeScale=1;
        }
        [UnityTest] public IEnumerator DodgeAndParryProduceDelayedCounterSpaceWithoutRetargetingCommittedAttacks()
        {
            StartEncounter();var a=Spawn(EnemyRole.Normal,new Vector3(0,0,-4.5f),true);yield return Observe(a,.55f,true);
            var actions=player.GetComponent<CharacterActions>();player.Step(Vector2.zero,.02f);Assert.That(actions.TryDodge(Vector2.right,Time.time),Is.True);int before=a.Attack.AttacksStarted;
            yield return ObserveCounter(a,PlayerCombatCue.Dodge);Assert.That(a.Senses.CombatObservation.Has(PlayerCombatCue.Dodge),Is.True);Assert.That(a.Brain.Tactic,Is.EqualTo(EnemyTacticalIntent.CounterWindow));Assert.That(a.Attack.AttacksStarted,Is.EqualTo(before));
            actions.ResetActions();arena.PlayerVitals.RestoreAtRest();player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);yield return new WaitForSeconds(.8f);
            var attack=new EnemyAttackDefinition{Range=2,Windup=.6f,ActiveSeconds=.2f,Recovery=.5f,Cooldown=.1f,Damage=8};
            actions.CommandHandler(InputCommand.Block,new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.Block,InputCommand.Block),Time.time);
            Assert.That(a.Attack.TryBegin(attack,player.transform.position),Is.True);Vector3 locked=a.Attack.LockedPoint;Seek(a,.62f);Assert.That(arena.PlayerCombat.Parries,Is.GreaterThan(0));a.Attack.Cancel();
            yield return ObserveCounter(a,PlayerCombatCue.Parry);Assert.That(a.Senses.CombatObservation.Has(PlayerCombatCue.Parry),Is.True);Assert.That(a.Brain.Tactic,Is.EqualTo(EnemyTacticalIntent.CounterWindow));Assert.That(a.Attack.LockedPoint,Is.EqualTo(locked));
        }
        [UnityTest] public IEnumerator TwoAttackersShareTurnsDespiteFixedUpdateOrder()=>FairTurns(2,6);
        [UnityTest] public IEnumerator ContextualPriorityCanOverrideSpawnAndUpdateOrder()
        {
            StartEncounter();var first=Spawn(EnemyRole.Normal,new Vector3(-.2f,0,-4.5f));var opportunity=Spawn(EnemyRole.Armored,new Vector3(.2f,0,-4.5f));yield return null;
            var attack=new EnemyAttackDefinition{Range=2,Windup=.6f};arena.UpdateIntent(first,attack,player.transform.position,1);arena.UpdateIntent(opportunity,attack,player.transform.position,2);
            Assert.That(first.Attack.TryBegin(attack,player.transform.position),Is.False);Assert.That(opportunity.Attack.TryBegin(attack,player.transform.position),Is.True);Assert.That(arena.LastOpportunity,Is.EqualTo(opportunity));Trace(opportunity,"context-over-order");
        }
        [UnityTest] public IEnumerator LargerGroupHasBoundedFairTurnsAndNoOverlappingWindups()=>FairTurns(5,10);
        IEnumerator FairTurns(int count,int grants)
        {
            StartEncounter();Time.timeScale=3;var group=new List<EnemyActor>();for(int i=0;i<count;i++)group.Add(Spawn(i%2==0?EnemyRole.Normal:EnemyRole.Elite,new Vector3((i-(count-1)*.5f)*.18f,0,-4.5f)));
            var attack=new EnemyAttackDefinition{Range=3,Windup=.4f,ActiveSeconds=.15f,Recovery=.3f,Cooldown=.2f};var counts=group.ToDictionary(a=>a,a=>0);float deadline=Time.realtimeSinceStartup+25;int total=0;
            while(total<grants)
            {
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),"Eligible attackers must not starve");
                foreach(var a in group)
                {
                    if(!a.Attack.Ready)continue;arena.UpdateIntent(a,attack,player.transform.position,1);
                    if(a.Attack.TryBegin(attack,player.transform.position))
                    {Assert.That(group.Count(e=>e.Attack.Stage==EnemyAttackStage.Windup||e.Attack.Stage==EnemyAttackStage.Active),Is.EqualTo(1));counts[a]++;total++;Trace(a,"grant");a.Attack.Cancel();}
                }
                yield return null;
            }
            foreach(var a in group)Assert.That(counts[a],Is.GreaterThanOrEqualTo(1),"Turn for spawn="+a.SpawnId+" distance="+Vector3.Distance(a.transform.position,player.transform.position));Assert.That(counts.Values.Max()-counts.Values.Min(),Is.LessThanOrEqualTo(1));
        }
        [UnityTest] public IEnumerator AlliedFireLaneDefersAProjectileAndReleasesWhenTheAllyLeaves()
        {
            StartEncounter();var shooter=Spawn(EnemyRole.Ranged,new Vector3(0,0,-1));var ally=Spawn(EnemyRole.Normal,new Vector3(0,0,-3.5f));var shot=shooter.Definition.Attacks.First(a=>a.Delivery==EnemyDelivery.Projectile);yield return null;
            Assert.That(arena.AllyBlocksShot(shooter,player.transform.position,shot),Is.True);arena.UpdateIntent(shooter,shot,player.transform.position,1);Assert.That(shooter.Attack.TryBegin(shot,player.transform.position),Is.False);
            ally.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(3,0,-3.5f));Physics.SyncTransforms();Assert.That(arena.AllyBlocksShot(shooter,player.transform.position,shot),Is.False);Assert.That(shooter.Attack.TryBegin(shot,player.transform.position),Is.True);Trace(shooter,"clear-lane");
        }
        [UnityTest] public IEnumerator SupportTargetIsStableThenChangesAfterDeathAndInvalidHealingCancels()
        {
            StartEncounter();var support=Spawn(EnemyRole.Support,new Vector3(0,0,-1));var one=Spawn(EnemyRole.Normal,new Vector3(-1,0,-1));var two=Spawn(EnemyRole.Ranged,new Vector3(1,0,-1));
            one.Vitals.Receive(new DamageHit(30,sourceTeam:1));two.Vitals.Receive(new DamageHit(20,sourceTeam:1));yield return null;
            var chosen=arena.SelectSupportAlly(support,null,7);Assert.That(chosen,Is.EqualTo(one));Assert.That(arena.SelectSupportAlly(support,one,7),Is.EqualTo(one));
            one.Vitals.Receive(new DamageHit(999,sourceTeam:1,defenseDamage:999));Assert.That(arena.SelectSupportAlly(support,one,7),Is.EqualTo(two));
            var heal=support.Definition.Attacks.First(a=>a.Delivery==EnemyDelivery.HealAllies);Assert.That(support.Attack.TryBegin(heal,two.transform.position),Is.True);two.Vitals.RestoreAtRest();support.Brain.Tick();Assert.That(support.Attack.Stage,Is.EqualTo(EnemyAttackStage.Idle));Trace(support,"cancel-unneeded-heal");
        }
        [UnityTest] public IEnumerator CancellationStaggerDeathAndRestartClearAttackReservations()
        {
            StartEncounter();var a=Spawn(EnemyRole.Normal,new Vector3(0,0,-4.5f));var attack=a.Definition.Attacks[0];arena.UpdateIntent(a,attack,player.transform.position,1);Assert.That(arena.WaitingAttackers,Is.EqualTo(1));
            a.Attack.Cancel();Assert.That(arena.WaitingAttackers,Is.Zero);arena.UpdateIntent(a,attack,player.transform.position,1);a.gameObject.SetActive(false);Assert.That(arena.WaitingAttackers,Is.Zero);a.gameObject.SetActive(true);
            arena.UpdateIntent(a,attack,player.transform.position,1);a.Vitals.Receive(new DamageHit(1,sourceTeam:1,staggerSeconds:1));a.Brain.Tick();Assert.That(a.Brain.State,Is.EqualTo(EnemyState.Controlled));Assert.That(arena.WaitingAttackers,Is.Zero);
            arena.UpdateIntent(a,attack,player.transform.position,1);a.Vitals.Receive(new DamageHit(999,sourceTeam:1,defenseDamage:999));Assert.That(arena.WaitingAttackers,Is.Zero);
            foreach(var enemy in arena.Actors.Where(e=>e.Vitals.Alive).ToArray())enemy.Vitals.Receive(new DamageHit(99999,sourceTeam:1,defenseDamage:999));Assert.That(arena.Restart(),Is.True);Assert.That(arena.WaitingAttackers,Is.Zero);Assert.That(arena.OpportunitiesGranted,Is.Zero);Assert.That(arena.State,Is.EqualTo(ArenaState.Ready));
            yield return null;
        }
        [UnityTest] public IEnumerator MixedLiveGroupRepositionsAndTradesReadableOpportunities()
        {
            StartEncounter();foreach(var old in arena.Actors)old.gameObject.SetActive(false);
            var group=new[]{Spawn(EnemyRole.Normal,new Vector3(-.7f,0,-4.2f)),Spawn(EnemyRole.Armored,new Vector3(.7f,0,-4.2f)),Spawn(EnemyRole.Ranged,new Vector3(0,0,-1)),Spawn(EnemyRole.Support,new Vector3(2,0,-1)),Spawn(EnemyRole.Elite,new Vector3(-2,0,-1))};
            arena.PlayerVitals.ActionInvulnerability=()=>true;Time.timeScale=3;float end=Time.time+18,deadline=Time.realtimeSinceStartup+15;
            while(Time.time<end)
            {
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));foreach(var a in group){a.Brain.Tick();Trace(a,"live");}
                Assert.That(group.Count(a=>(a.Attack.Stage==EnemyAttackStage.Windup||a.Attack.Stage==EnemyAttackStage.Active)&&a.Attack.Current.Delivery!=EnemyDelivery.HealAllies),Is.LessThanOrEqualTo(1));yield return null;
            }
            Assert.That(group.Sum(a=>a.Attack.AttacksStarted),Is.GreaterThanOrEqualTo(3));Assert.That(group.Count(a=>a.Attack.AttacksStarted>0),Is.GreaterThanOrEqualTo(2));Assert.That(group.Sum(a=>a.Brain.TacticalMoves),Is.GreaterThan(0));
        }
    }
}
#endif
