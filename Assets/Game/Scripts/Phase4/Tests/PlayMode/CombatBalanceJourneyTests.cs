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
    public class CombatBalanceJourneyTests
    {
        ArenaDirector arena;ProtagonistController player;
        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale=1;Application.runInBackground=true;EditorSceneManager.LoadSceneInPlayMode(PhaseFourScenes.CombatDemo,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;yield return null;yield return null;arena=Object.FindAnyObjectByType<ArenaDirector>();player=arena.Player;
            // These are scripted combat journeys. External focus/input must not open a real pause menu mid-run.
            if(arena.Binding.OrbitControl!=null){arena.Binding.OrbitControl.UsePreviousMode();arena.Binding.OrbitControl.enabled=false;}
            Time.timeScale=1;player.BindInput(null,null);player.InputSuspended=false;
            player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);Physics.SyncTransforms();Assert.That(arena.Balance,Is.Not.Null);
        }
        [UnityTearDown] public IEnumerator Cleanup(){Time.timeScale=1;yield return null;}
        EnemyActor Spawn(EnemyRole role,Vector3 at){var a=arena.Spawn(arena.Profiles.Single(p=>p.Role==role),at,Quaternion.Euler(0,180,0));a.Brain.enabled=false;a.Mover.Stop();return a;}
        void Seek(EnemyActor a,float elapsed){typeof(EnemyAttackController).GetField("started",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(a.Attack,Time.time-elapsed);a.Attack.Tick();}
        [UnityTest] public IEnumerator PrecisionPunishesRecoveryWithoutConsumingAnotherCriticalMultiplier()
        {
            foreach(var role in new[]{EnemyRole.Armored,EnemyRole.Elite,EnemyRole.Boss})
            {
                var a=Spawn(role,new Vector3(0,0,-4.5f));yield return null;
                var strike=new EnemyAttackDefinition{Range=2,Windup=.6f,ActiveSeconds=.18f,Recovery=1};Assert.That(a.Attack.TryBegin(strike,player.transform.position),Is.True);
                float before=a.Vitals.Health.Value;a.Vitals.Receive(new DamageHit(16,sourceTeam:1,kind:DamageKind.Physical|DamageKind.Precise|DamageKind.Critical));float guarded=before-a.Vitals.Health.Value;
                Seek(a,.8f);Assert.That(a.Attack.Stage,Is.EqualTo(EnemyAttackStage.Recovery));before=a.Vitals.Health.Value;
                a.Vitals.Receive(new DamageHit(16,sourceTeam:1,kind:DamageKind.Physical|DamageKind.Precise|DamageKind.Critical));
                Assert.That(before-a.Vitals.Health.Value,Is.EqualTo(16*a.Definition.PhysicalMultiplier*1.25f).Within(.001));Assert.That(before-a.Vitals.Health.Value,Is.GreaterThan(guarded));Object.Destroy(a.gameObject);yield return null;
            }
        }
        [UnityTest] public IEnumerator TravelingHostilePatternReservesPressureUntilItLeavesTheArena()
        {
            Assert.That(arena.StartNextWave(),Is.True);foreach(var a in arena.Actors){a.Brain.enabled=false;a.Mover.Stop();}
            var enemy=Spawn(EnemyRole.Ranged,new Vector3(0,0,-1));yield return null;
            var rules=new WeaponAttackRules{Damage=1,Range=8,ProjectileSpeed=1};Assert.That(arena.HostileWorld.Launch(new Vector3(6,1,-2),Vector3.right,rules,new DamageHit(1,enemy.gameObject,2,123),WeaponKind.Staff),Is.True);
            var attack=new EnemyAttackDefinition{Range=7,Windup=.7f};Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.False);
            Time.timeScale=0;float before=Time.time;yield return new WaitForSecondsRealtime(.1f);Assert.That(Time.time,Is.EqualTo(before));Assert.That(arena.HostileWorld.ActiveShots,Is.GreaterThan(0));Time.timeScale=1;
            arena.HostileWorld.CancelSource(enemy.gameObject);Assert.That(arena.HostileWorld.ActiveShots,Is.Zero);Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);
        }
        [UnityTest] public IEnumerator OverlappingEnemyVolleyOffersOneHitEvenWhenFirstProjectileWasDodged()
        {
            var a=Spawn(EnemyRole.Ranged,new Vector3(0,0,-4.5f));yield return null;
            // Deliberately overlap three wide hostile projectiles at the receiver, with protection disabled.
            var attack=new EnemyAttackDefinition{Delivery=EnemyDelivery.Projectile,Range=3,Windup=.6f,ProjectileCount=3,ProjectileRadius=.6f,ProjectileSpeed=7,Damage=8};
            var protection=arena.PlayerVitals.Profile.DamageProtection;var original=arena.PlayerVitals.ActionInvulnerability;
            try
            {
                arena.PlayerVitals.Profile.DamageProtection=0;Assert.That(a.Attack.TryBegin(attack,player.transform.position),Is.True);Seek(a,.62f);arena.HostileWorld.Tick(.3f);
                Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(1));Assert.That(arena.PlayerVitals.Health.Value,Is.EqualTo(arena.PlayerVitals.Health.Maximum-8).Within(.001));
                a.Attack.Cancel();arena.PlayerVitals.RestoreAtRest();yield return new WaitForSeconds(.6f);
                arena.PlayerVitals.ActionInvulnerability=()=>true;int before=arena.PlayerVitals.DamageEvents;Assert.That(a.Attack.TryBegin(attack,player.transform.position),Is.True);Seek(a,.62f);arena.HostileWorld.Tick(.3f);
                arena.PlayerVitals.ActionInvulnerability=()=>false;arena.HostileWorld.Tick(.3f);Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before));
            }
            finally{arena.PlayerVitals.Profile.DamageProtection=protection;arena.PlayerVitals.ActionInvulnerability=original;}
        }
        [Serializable] class Sector{public int encounter,hits,claims,phase;public float seconds;}
        [UnityTest] public IEnumerator ActualBossPatternsInBothPhasesRespectDodgeParryAndGuard()
        {
            Assert.That(arena.StartNextWave(),Is.True);foreach(var existing in arena.Actors){existing.Brain.enabled=false;existing.Mover.Stop();}
            var boss=Spawn(EnemyRole.Boss,new Vector3(0,0,-1));yield return null;var actions=player.GetComponent<CharacterActions>();
            foreach(int phase in new[]{1,2})
            {
                if(phase==2)
                {
                    boss.Vitals.Receive(new DamageHit(300,sourceTeam:1,defenseDamage:999,kind:DamageKind.Magic));boss.Brain.Tick();
                    Assert.That(boss.Brain.Phase,Is.EqualTo(2));Assert.That(boss.Brain.State,Is.EqualTo(EnemyState.PhaseTransition));yield return new WaitForSeconds(boss.Definition.PhaseChangeSeconds+.05f);
                }
                foreach(var attack in boss.Definition.Attacks.Where(a=>a.MinimumPhase<=phase&&a.MaximumPhase>=phase))
                {
                    float distance=attack.Delivery==EnemyDelivery.Melee?1.5f:4;
                    player.Teleport(boss.transform.position+Vector3.back*distance+Vector3.up*.05f,Quaternion.identity);Physics.SyncTransforms();
                    float groundedDeadline=Time.realtimeSinceStartup+2;do{player.Step(Vector2.zero,.02f);yield return null;Assert.That(Time.realtimeSinceStartup,Is.LessThan(groundedDeadline),"Boss fixture must land on the floor");}while(!player.Motor.Grounded);
                    arena.PlayerVitals.RestoreAtRest();int events=arena.PlayerVitals.DamageEvents;int dodgeOffers=arena.HostileWorld.Offers;float stamina=arena.PlayerVitals.Stamina.Value;
                    Assert.That(actions.TryDodge(Vector2.right,Time.time),Is.True,"Boss dodge fixture: grounded="+player.Motor.Grounded+" suspended="+player.InputSuspended+" action="+actions.Action);Assert.That(arena.PlayerVitals.Stamina.Value,Is.EqualTo(stamina-arena.PlayerVitals.Profile.DodgeCost).Within(.001));
                    actions.enabled=false;actions.Tick(Time.time+(arena.PlayerVitals.Profile.DodgeInvulnerabilityStart+arena.PlayerVitals.Profile.DodgeInvulnerabilityEnd)*.5f);
                    Assert.That(actions.Invulnerable,Is.True);Assert.That(boss.Attack.TryBegin(attack,player.transform.position),Is.True);Seek(boss,attack.Windup+.01f);
                    if(attack.Delivery!=EnemyDelivery.Melee)arena.HostileWorld.Tick(distance/attack.ProjectileSpeed+.1f);
                    Assert.That(arena.HostileWorld.Offers-dodgeOffers,Is.EqualTo(1),"Dodge must face a real contact: "+attack.Label);Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(events),"Dodge "+attack.Label);boss.Attack.Cancel();actions.ResetActions();actions.enabled=true;
                    yield return new WaitForSeconds(attack.Windup+attack.ActiveSeconds+arena.CurrentAttackSeparation+attack.Cooldown+.05f);arena.PlayerVitals.RestoreAtRest();int parries=arena.PlayerCombat.Parries;
                    int offersBefore=arena.HostileWorld.Offers;float healthBeforeParry=arena.PlayerVitals.Health.Value;
                    actions.CommandHandler(InputCommand.Block,new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.Block,InputCommand.Block),Time.time);
                    Assert.That(boss.Attack.TryBegin(attack,player.transform.position),Is.True);Seek(boss,attack.Windup+.01f);if(attack.Delivery!=EnemyDelivery.Melee)arena.HostileWorld.Tick(distance/attack.ProjectileSpeed+.1f);
                    Debug.Log("[BALANCE-BOSS-CONTACT] "+attack.Label+" offers="+(arena.HostileWorld.Offers-offersBefore)+" healthDelta="+(healthBeforeParry-arena.PlayerVitals.Health.Value)+" shots="+arena.HostileWorld.ActiveShots+" blocking="+arena.PlayerCombat.Blocking+" action="+actions.Action+" muzzle="+boss.Muzzle+" player="+player.transform.position+" bounds="+player.GetComponent<CharacterController>().bounds);
                    Assert.That(arena.PlayerCombat.Parries,Is.EqualTo(parries+1),"Parry "+attack.Label);Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(events));boss.Attack.Cancel();
                    yield return new WaitForSeconds(attack.Windup+attack.ActiveSeconds+arena.CurrentAttackSeparation+attack.Cooldown+.05f);arena.PlayerVitals.RestoreAtRest();
                    actions.CommandHandler(InputCommand.None,new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None,InputCommand.Block),Time.time);
                    float health=arena.PlayerVitals.Health.Value;Assert.That(boss.Attack.TryBegin(attack,player.transform.position),Is.True);Seek(boss,attack.Windup+.01f);if(attack.Delivery!=EnemyDelivery.Melee)arena.HostileWorld.Tick(distance/attack.ProjectileSpeed+.1f);
                    Assert.That(health-arena.PlayerVitals.Health.Value,Is.EqualTo(attack.Damage*arena.PlayerCombat.Catalogue.BlockDamageMultiplier).Within(.001),"Guard "+attack.Label);
                    Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(events+1));boss.Attack.Cancel();yield return new WaitForSeconds(attack.Windup+attack.ActiveSeconds+arena.CurrentAttackSeparation+attack.Cooldown+.05f);
                    Debug.Log("[BALANCE-BOSS] phase="+phase+" pattern="+attack.Label+" actual dodge/parry/guard passed; clocks sampled at impact, stationary receiver.");
                }
            }
        }
        [Serializable] class Journey{public string utc,weapon,assumptions;public List<Sector> sectors=new List<Sector>();}
        [UnityTest,Timeout(180000)] public IEnumerator StaffCompletesFourControlledEncounters()=>FourEncounters(WeaponKind.Staff);
        [UnityTest,Timeout(180000)] public IEnumerator AxeCompletesFourControlledEncounters()=>FourEncounters(WeaponKind.Axe);
        [UnityTest,Timeout(180000)] public IEnumerator RapierCompletesFourControlledEncounters()=>FourEncounters(WeaponKind.Rapier);
        [UnityTest,Timeout(180000)] public IEnumerator BowCompletesFourControlledEncounters()=>FourEncounters(WeaponKind.Bow);
        IEnumerator FourEncounters(WeaponKind weapon)
        {
            Time.timeScale=3;Assert.That(arena.Equip(weapon),Is.True);var report=new Journey{utc=DateTime.UtcNow.ToString("O"),weapon=weapon.ToString(),assumptions="Live WeaponCombat, damage, collision, resources and armor; unupgraded P0. Enemy brains disabled, player positioned per target, no retaliation/healing/misses; prepare between sectors. Basic attacks (axe strong breaks armor). Boss transition ticked explicitly. Times are controlled throughput, not human completion times. timeScale=3."};
            for(int wave=0;wave<4;wave++)
            {
                Assert.That(arena.Prepare(),Is.True);Assert.That(arena.StartNextWave(),Is.True);foreach(var a in arena.Actors){a.Brain.enabled=false;a.Mover.Stop();}
                float start=Time.time,deadline=Time.realtimeSinceStartup+100;int activations=arena.PlayerCombat.Activations;int phase=1;
                foreach(var a in arena.Actors.ToArray())
                {
                    player.Teleport(a.transform.position+Vector3.back*1.25f,Quaternion.identity);Physics.SyncTransforms();
                    while(a.Vitals.Alive)
                    {
                        Assert.That(Time.timeScale,Is.GreaterThan(0),"Unexpected external pause in a scripted throughput journey");
                        Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),weapon+" stalled in encounter "+wave+" health="+a.Vitals.Health.Value+" action="+player.GetComponent<CharacterActions>().Action+" suspended="+player.InputSuspended+" last="+arena.PlayerCombat.LastMessage);
                        if(a.Definition.Role==EnemyRole.Boss&&a.Brain.Phase==1&&a.Vitals.Health.Fraction<=a.Definition.PhaseTwoFraction)
                        {while(a.Status.Staggered)yield return null;a.Brain.Tick();phase=a.Brain.Phase;Assert.That(a.Brain.State,Is.EqualTo(EnemyState.PhaseTransition));yield return new WaitForSeconds(a.Definition.PhaseChangeSeconds);}
                        if(!arena.PlayerCombat.ActiveAttack)
                            arena.PlayerCombat.TryUse(weapon==WeaponKind.Axe&&a.Defense.Defense>0?WeaponMove.Strong:WeaponMove.Basic,Vector3.forward,Time.time);
                        yield return null;
                    }
                    while(arena.PlayerCombat.ActiveAttack)yield return null;
                }
                var sector=new Sector{encounter=wave+1,seconds=Time.time-start,hits=arena.PlayerCombat.Activations-activations,claims=arena.Rewards.Claims,phase=phase};report.sectors.Add(sector);
                Debug.Log("[BALANCE-JOURNEY] "+weapon+" encounter="+(wave+1)+" seconds="+sector.seconds+" attacks="+sector.hits+" claims="+sector.claims);
                Assert.That(arena.State,Is.EqualTo(wave==3?ArenaState.Victory:ArenaState.Intermission));if(wave==3)Assert.That(phase,Is.EqualTo(2));
            }
            Assert.That(arena.Rewards.Claims,Is.EqualTo(8));Assert.That(arena.Rewards.Boss,Is.EqualTo(1));
            foreach(var a in arena.Actors)arena.EnemyDied(a,1);Assert.That(arena.Rewards.Claims,Is.EqualTo(8));
            string output="Docs/Phase4/Evidence/CombatBalance/journey-"+weapon+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff")+".json";File.WriteAllText(output,JsonUtility.ToJson(report,true));Time.timeScale=1;
        }
    }
}
#endif
