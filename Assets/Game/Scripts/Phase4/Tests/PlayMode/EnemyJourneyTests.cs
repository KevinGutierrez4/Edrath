#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Player;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Enemies.Tests
{
    public class EnemyJourneyTests
    {
        ArenaDirector arena;ProtagonistController player;
        [UnitySetUp]public IEnumerator Setup()
        {
            Time.timeScale=1;
            EditorSceneManager.LoadSceneInPlayMode(PhaseFourScenes.CombatDemo,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;yield return null;yield return null;
            arena=Object.FindAnyObjectByType<ArenaDirector>();Assert.That(arena,Is.Not.Null);
            if(arena.Binding.OrbitControl!=null){arena.Binding.OrbitControl.ApplyApplicationFocus(true);arena.Binding.OrbitControl.ResumeWorld();arena.Binding.OrbitControl.enabled=false;}Time.timeScale=1;
            player=arena.Player;player.BindInput(null,null);player.InputSuspended=false;
            Assert.That(arena.State,Is.EqualTo(ArenaState.Ready));
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;yield return null;}
        EnemyActor Spawn(EnemyRole role,Vector3 position,bool freeze=true)
        {
            var enemy=arena.Spawn(Array.Find(arena.Profiles,p=>p.Role==role),position,Quaternion.Euler(0,180,0));
            if(freeze){enemy.Brain.enabled=false;enemy.Mover.Stop();}return enemy;
        }
        IEnumerator Wait(Func<bool> condition,float seconds,string message)
        {
            float deadline=Time.realtimeSinceStartup+seconds;
            while(!condition()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),message);yield return null;}
        }
        void MovePlayer(Vector3 at){player.Teleport(at,Quaternion.identity);Physics.SyncTransforms();}
        [UnityTest]public IEnumerator EveryWeaponDamagesARealEnemyWithTwoHurtboxes()
        {
            MovePlayer(new Vector3(0,.05f,-6));
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
            {
                var enemy=Spawn(EnemyRole.Normal,new Vector3(0,0,-4.7f));yield return null;
                Assert.That(enemy.GetComponentsInChildren<Collider>().Length,Is.GreaterThanOrEqualTo(2));
                arena.PlayerVitals.RestoreAtRest();Assert.That(arena.Equip(kind),Is.True);
                Assert.That(arena.PlayerCombat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time),Is.True,arena.PlayerCombat.LastMessage);
                yield return Wait(()=>!arena.PlayerCombat.ActiveAttack,5,"Attack recovery must finish");
                yield return Wait(()=>enemy.Vitals.DamageEvents>0,3,kind+" must hit a real enemy");
                Assert.That(enemy.Vitals.DamageEvents,Is.EqualTo(1),kind+" deduplicates colliders");
                enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);yield return null;
            }
        }
        [UnityTest]public IEnumerator PerceptionIsBlockedByCoverAndThenChasesAroundIt()
        {
            Assert.That(arena.StartNextWave(),Is.True);
            foreach(var actor in arena.Actors){actor.Brain.enabled=false;actor.Mover.Stop();}
            var enemy=Spawn(EnemyRole.Normal,new Vector3(-4,0,6),false);
            MovePlayer(new Vector3(-4,.05f,0));yield return new WaitForSeconds(.4f);
            Assert.That(enemy.Senses.Visible,Is.False);Assert.That(enemy.Senses.SightReason,Is.EqualTo("Occluded"));
            // Positive control: move out from behind the pillar.
            MovePlayer(new Vector3(-1,.05f,0));
            yield return Wait(()=>enemy.Senses.Visible,3,"Enemy sees the unobstructed player");
            var from=enemy.transform.position;
            yield return Wait(()=>Vector3.Distance(from,enemy.transform.position)>.5f,4,"Agent must actually advance");
            Assert.That(enemy.Mover.Ready,Is.True);Assert.That(enemy.Mover.PathStatus,Is.EqualTo(NavMeshPathStatus.PathComplete));
        }
        [UnityTest]public IEnumerator AttackHasWindupOneImpactRecoveryAndDeathCancelsIt()
        {
            MovePlayer(new Vector3(0,.05f,-6));var enemy=Spawn(EnemyRole.Normal,new Vector3(0,0,-4.6f));
            yield return null;var attack=new EnemyAttackDefinition{Windup=.3f,ActiveSeconds=.25f,Recovery=.4f,Damage=7,Range=2};
            arena.PlayerVitals.enabled=false;
            int before=arena.PlayerVitals.DamageEvents;
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);
            enemy.Attack.Tick();Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before));
            yield return new WaitForSeconds(.32f);enemy.Attack.Tick();enemy.Attack.Tick();
            Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before+1));
            yield return new WaitForSeconds(.27f);enemy.Attack.Tick();Assert.That(enemy.Attack.Stage,Is.EqualTo(EnemyAttackStage.Recovery));
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.False);
            enemy.Vitals.Receive(new DamageHit(9999,sourceTeam:1));enemy.Attack.Tick();
            Assert.That(enemy.Brain.State,Is.EqualTo(EnemyState.Dead));Assert.That(enemy.Attack.Stage,Is.EqualTo(EnemyAttackStage.Idle));
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.False);
            Assert.That(enemy.GetComponentsInChildren<Collider>().All(c=>!c.enabled),Is.True);
        }
        [UnityTest]public IEnumerator DeathAwardsOnceAndCompletesTheEncounter()
        {
            arena.StartNextWave();yield return null;
            foreach(var enemy in arena.Actors.ToArray()){enemy.Vitals.Receive(new DamageHit(99999,sourceTeam:1));enemy.gameObject.SetActive(false);enemy.gameObject.SetActive(true);arena.EnemyDied(enemy,1);}
            Assert.That(arena.State,Is.EqualTo(ArenaState.Intermission));Assert.That(arena.Rewards.Claims,Is.EqualTo(2));
            Assert.That(arena.Rewards.Coins,Is.EqualTo(arena.Profiles.Where(p=>p.Role==EnemyRole.Normal||p.Role==EnemyRole.Armored).Sum(p=>p.Coins)));
        }
        [UnityTest]public IEnumerator BossChangesPhaseAndUsesItsSecondPhasePattern()
        {
            arena.StartNextWave();foreach(var a in arena.Actors){a.Brain.enabled=false;a.Mover.Stop();}
            var boss=Spawn(EnemyRole.Boss,new Vector3(0,0,1));boss.Brain.enabled=false;yield return null;
            boss.Vitals.Receive(new DamageHit(300,sourceTeam:1,defenseDamage:999,kind:DamageKind.Magic));
            boss.Brain.Tick();Assert.That(boss.Brain.Phase,Is.EqualTo(2));Assert.That(boss.Brain.State,Is.EqualTo(EnemyState.PhaseTransition));
            yield return new WaitForSeconds(boss.Definition.PhaseChangeSeconds+.1f);
            var radial=boss.Definition.Attacks.Single(a=>a.MinimumPhase==2);
            Assert.That(boss.Attack.TryBegin(radial,player.transform.position),Is.True);
            yield return new WaitForSeconds(radial.Windup+.02f);boss.Attack.Tick();
            Assert.That(boss.Attack.ProjectilesLaunched,Is.EqualTo(radial.ProjectileCount));
            boss.Vitals.Receive(new DamageHit(9999,sourceTeam:1,defenseDamage:999));
            Assert.That(arena.Rewards.Boss,Is.EqualTo(1));Assert.That(arena.HostileWorld.ActiveShots,Is.Zero);
        }
        [UnityTest]public IEnumerator RootStaggerAndPoisonExpireAndDoNotSurviveDeath()
        {
            var enemy=Spawn(EnemyRole.Normal,new Vector3(0,0,0));yield return null;
            enemy.Vitals.Receive(new DamageHit(1,sourceTeam:1,kind:DamageKind.Trap,staggerSeconds:.2f));Assert.That(enemy.Status.Rooted,Is.True);
            yield return new WaitForSeconds(.25f);Assert.That(enemy.Status.Rooted,Is.False);
            enemy.Vitals.Receive(new DamageHit(1,sourceTeam:1,staggerSeconds:.2f));Assert.That(enemy.Status.Staggered,Is.True);
            enemy.Status.ApplyPoison(player.gameObject,1,1.5f,2);yield return new WaitForSeconds(1.1f);
            Assert.That(enemy.Status.PoisonTicks,Is.EqualTo(1));
            enemy.Vitals.Receive(new DamageHit(9999,sourceTeam:1));Assert.That(enemy.Status.Poisoned,Is.False);Assert.That(enemy.Status.Staggered,Is.False);
        }
        [UnityTest]public IEnumerator PauseAndLongFramesCannotDealLateOrDuplicateDamage()
        {
            MovePlayer(new Vector3(0,.05f,-6));var enemy=Spawn(EnemyRole.Normal,new Vector3(0,0,-4.6f));yield return null;
            var attack=new EnemyAttackDefinition{Windup=.3f,ActiveSeconds=.15f,Recovery=.8f,Damage=7,Range=2};
            Assert.That(enemy.Attack.TryBegin(attack,player.transform.position),Is.True);
            typeof(EnemyAttackController).GetField("started",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(enemy.Attack,Time.time-.7f);
            int before=arena.PlayerVitals.DamageEvents;Time.timeScale=0;enemy.Attack.Tick();
            Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before),"Paused attacks cannot query damage");
            Time.timeScale=1;enemy.Attack.Tick();enemy.Attack.Tick();
            Assert.That(arena.PlayerVitals.DamageEvents,Is.EqualTo(before),"A missed active window cannot deal late damage");
            Assert.That(enemy.Attack.Stage,Is.EqualTo(EnemyAttackStage.Recovery));yield return null;
        }
        [UnityTest]public IEnumerator ArenaViewCanBeInspectedAtTwoAspectRatios()
        {
            arena.StartNextWave();foreach(var actor in arena.Actors){actor.Brain.enabled=false;actor.Mover.Stop();}
            Assert.That(Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Exclude).Length,Is.EqualTo(1));
            foreach(var enemy in arena.Actors){Assert.That(enemy.GetComponent<EnemyPresentation>().BodyRenderer,Is.Not.Null);}
            if(!Application.isBatchMode)
            {
                string folder="Docs/Phase4/Evidence/Visual-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");Directory.CreateDirectory(folder);
                foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1024,768)})
                {
                    Screen.SetResolution(size.x,size.y,false);yield return null;yield return null;yield return new WaitForEndOfFrame();
                    var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(folder+"/"+size.x+"x"+size.y+".png",image.EncodeToPNG());Object.Destroy(image);
                }
            }
            yield return null;
        }
    }
}
#endif