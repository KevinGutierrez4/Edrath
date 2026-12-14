#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Player;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Edrath.Enemies.Tests
{
    public class EnemyAiJourneyTests
    {
        [Serializable] class Sample { public float at; public string state, navigation; public Vector3 position, memory; public bool visible; public int visits, skips, retries; }
        [Serializable] class Trace { public string test; public List<Sample> samples = new List<Sample>(); }
        ArenaDirector arena;
        ProtagonistController player;
        EnemyDefinition profile;
        readonly List<Object> cleanup = new List<Object>();
        readonly List<NavMeshDataInstance> islands = new List<NavMeshDataInstance>();
        EnemyActor subject;
        Trace trace;
        string lastState;
        Vector3 origin = new Vector3(-8,0,1);

        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale = 1; Application.runInBackground = true;
            EditorSceneManager.LoadSceneInPlayMode(PhaseFourScenes.CombatDemo, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
            arena = Object.FindAnyObjectByType<ArenaDirector>(); Assert.That(arena, Is.Not.Null);
            if(arena.Binding.OrbitControl!=null){arena.Binding.OrbitControl.ApplyApplicationFocus(true);arena.Binding.OrbitControl.ResumeWorld();arena.Binding.OrbitControl.enabled=false;}Time.timeScale=1;
            player = arena.Player; player.BindInput(null, null); player.InputSuspended = false;
            Assert.That(arena.StartNextWave(), Is.True);
            foreach (var existing in arena.Actors) { existing.Brain.enabled = false; existing.Mover.Stop(); }
            MovePlayer(new Vector3(10,.05f,-10));
            profile = Object.Instantiate(Array.Find(arena.Profiles, p => p.Role == EnemyRole.Normal)); cleanup.Add(profile);
            profile.PatrolOffsets = new[] { new Vector3(-.7f,0,0), new Vector3(.7f,0,0), new Vector3(0,0,.7f) };
            profile.PatrolWaits = new[] { .12f, .2f, .12f }; profile.PatrolWait = .12f;
            profile.PatrolSpeed = 2; profile.ChaseSpeed = 3; profile.Acceleration = 12;
            profile.SightRange = 3.8f; profile.KeepSightRange = 4.5f;
            profile.SightAngle = 100; profile.KeepSightAngle = 150; profile.LeashRadius = 15;
            profile.ReactionSeconds = .12f; profile.MemorySeconds = .25f; profile.DecisionInterval = .05f; profile.RepathInterval = .1f;
            profile.SearchSeconds = .4f; profile.InvestigationTravelSeconds = 4; profile.ReturnTravelSeconds = 5;
            profile.NavigationRetrySeconds = .2f; profile.NavigationRetryCount = 1;
            profile.StuckSeconds = .5f; profile.ProgressDistance = .04f; profile.ReacquireDelay = .4f; profile.ArrivalDistance = .12f;
            profile.Validate();
            trace = new Trace { test = TestContext.CurrentContext.Test.Name };
        }

        EnemyActor Spawn(Vector3? at = null, Quaternion? facing = null)
        {
            subject = arena.Spawn(profile, at ?? origin, facing ?? Quaternion.identity); cleanup.Add(subject.gameObject); lastState = null;
            return subject;
        }
        void MovePlayer(Vector3 point) { player.Teleport(point, Quaternion.identity); Physics.SyncTransforms(); }

        void SampleState()
        {
            if (subject == null) return;
            string key = subject.Brain.State + ":" + subject.Mover.NavigationState + ":" + subject.Brain.WaypointsVisited + ":" + subject.Brain.SkippedWaypoints;
            if (key == lastState) return; lastState = key;
            trace.samples.Add(new Sample { at=Time.time, state=subject.Brain.State.ToString(), navigation=subject.Mover.NavigationState.ToString(),
                position=subject.transform.position, memory=subject.Senses.LastKnownPosition, visible=subject.Senses.Visible,
                visits=subject.Brain.WaypointsVisited, skips=subject.Brain.SkippedWaypoints, retries=subject.Brain.NavigationRetries });
        }
        IEnumerator Until(Func<bool> predicate, float seconds, string reason)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!predicate()) { SampleState(); Assert.That(Time.realtimeSinceStartup, Is.LessThan(end), reason); yield return null; }
            SampleState();
        }

        [UnityTest] public IEnumerator PatrolStartsVisitsEveryConfiguredPointAndWaits()
        {
            var enemy = Spawn(); yield return null;
            Assert.That(enemy.Brain.State, Is.EqualTo(EnemyState.Patrol));
            yield return Until(() => enemy.Brain.WaypointsVisited >= 3, 9, "Three patrol points must be reached.");
            var visits = trace.samples.Where(s => s.visits > 0).Select(s => s.visits).Distinct().ToArray();
            Assert.That(visits.Length, Is.GreaterThanOrEqualTo(3));
            Assert.That(enemy.Brain.SkippedWaypoints, Is.Zero);
            Assert.That(Vector3.Distance(origin, enemy.transform.position), Is.GreaterThan(.1f));
            var pausedAtPoint = enemy.transform.position; int count = enemy.Brain.WaypointsVisited;
            yield return new WaitForSeconds(.07f);
            Assert.That(enemy.Brain.WaypointsVisited, Is.EqualTo(count));
            Assert.That(Vector3.Distance(pausedAtPoint, enemy.transform.position), Is.LessThan(.08f));
        }

        [UnityTest] public IEnumerator ConeRangeAndCoverRejectDetectionBeforeVisibleChase()
        {
            profile.PatrolOffsets = Array.Empty<Vector3>(); profile.PatrolWaits = Array.Empty<float>();
            var enemy = Spawn();
            MovePlayer(origin + Vector3.back * 2); yield return new WaitForSeconds(.25f);
            Assert.That(enemy.Senses.Visible, Is.False); Assert.That(enemy.Brain.State, Is.EqualTo(EnemyState.Patrol));
            MovePlayer(origin + Vector3.forward * 6); yield return new WaitForSeconds(.2f);
            Assert.That(enemy.Senses.Visible, Is.False);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); cleanup.Add(wall);
            wall.transform.position = origin + new Vector3(0,1,1.5f); wall.transform.localScale = new Vector3(3,2,.3f);
            MovePlayer(origin + Vector3.forward * 3); Physics.SyncTransforms(); yield return new WaitForSeconds(.2f);
            Assert.That(enemy.Senses.SightReason, Is.EqualTo("Occluded")); Assert.That(enemy.Brain.State, Is.EqualTo(EnemyState.Patrol));
            wall.SetActive(false); Physics.SyncTransforms();
            yield return Until(() => enemy.Brain.State == EnemyState.Chase, 2, "Removing cover must permit chase.");
            Vector3 before = enemy.transform.position;
            yield return Until(() => Vector3.Distance(before, enemy.transform.position) > .2f, 2, "A live agent must advance.");
        }

        [UnityTest] public IEnumerator LostSightInvestigatesFrozenMemoryReturnsHomeAndResumesPatrol()
        {
            var enemy = Spawn(); MovePlayer(origin + Vector3.forward * 3.5f);
            yield return Until(() => enemy.Brain.State == EnemyState.Chase, 2, "Player must be detected.");
            Vector3 remembered = enemy.Senses.LastKnownPosition;
            MovePlayer(new Vector3(10,.05f,-10));
            yield return Until(() => enemy.Brain.State == EnemyState.Investigate, 1, "Lost sight must enter explicit investigation.");
            Assert.That(Vector3.Distance(enemy.Brain.InvestigationPoint, remembered), Is.LessThan(.15f));
            MovePlayer(new Vector3(8,.05f,-9)); yield return new WaitForSeconds(.15f);
            Assert.That(Vector3.Distance(enemy.Senses.LastKnownPosition, remembered), Is.LessThan(.15f), "An unseen target cannot update memory.");
            yield return Until(() => enemy.Brain.Inspecting, 5, "Enemy must approach the last seen location, then search.");
            Assert.That(Vector3.ProjectOnPlane(enemy.transform.position - remembered, Vector3.up).magnitude, Is.LessThan(.35f));
            yield return Until(() => enemy.Brain.State == EnemyState.Return, 2, "Search must end on its configurable deadline.");
            yield return Until(() => enemy.Brain.State == EnemyState.Patrol && enemy.Brain.ReturnedHome, 5, "Return must reach the original post.");
            Assert.That(Vector3.ProjectOnPlane(enemy.transform.position - origin, Vector3.up).magnitude, Is.LessThan(.35f));
            int visits = enemy.Brain.WaypointsVisited;
            yield return Until(() => enemy.Brain.WaypointsVisited > visits, 4, "Patrol must resume after return.");
        }

        [UnityTest] public IEnumerator SeeingPlayerAgainInterruptsInvestigation()
        {
            profile.PatrolOffsets = Array.Empty<Vector3>(); profile.PatrolWaits = Array.Empty<float>();
            var enemy = Spawn(); MovePlayer(origin + Vector3.forward * 3.5f);
            yield return Until(() => enemy.Brain.State == EnemyState.Chase, 2, "Chase must start.");
            MovePlayer(new Vector3(10,.05f,-10));
            yield return Until(() => enemy.Brain.State == EnemyState.Investigate, 1, "Investigation must start.");
            MovePlayer(enemy.transform.position + enemy.transform.forward * 3);
            yield return Until(() => enemy.Brain.State == EnemyState.Chase, 1, "Visible player must interrupt search.");
        }

        [UnityTest] public IEnumerator PauseFreezesNavigationAndSearchClockThenResumes()
        {
            var enemy = Spawn();
            yield return Until(() => enemy.Mover.Velocity.sqrMagnitude > .05f, 2, "Patrol must move before pausing.");
            Time.timeScale = 0; enemy.Brain.Tick(); Vector3 position = enemy.transform.position; int transitions = enemy.Brain.Transitions;
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(Vector3.Distance(position, enemy.transform.position), Is.LessThan(.01f));
            Assert.That(enemy.Brain.Transitions, Is.EqualTo(transitions));
            Time.timeScale = 1;
            yield return Until(() => Vector3.Distance(position, enemy.transform.position) > .15f, 2, "Patrol must resume.");
            MovePlayer(enemy.transform.position + enemy.transform.forward * 3);
            yield return Until(() => enemy.Brain.State == EnemyState.Chase, 2, "Chase before search pause.");
            MovePlayer(new Vector3(10,.05f,-10)); yield return Until(() => enemy.Brain.Inspecting, 6, "Arrive at the search location.");
            Time.timeScale = 0; enemy.Brain.Tick(); float time = Time.time;
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(Time.time, Is.EqualTo(time).Within(.001f)); Assert.That(enemy.Brain.Inspecting, Is.True);
            Time.timeScale = 1;
            yield return Until(() => enemy.Brain.State == EnemyState.Return, 2, "Search timer resumes after pause.");
        }

        [UnityTest] public IEnumerator DeathDuringChaseStopsBrainAgentAndAttacks()
        {
            var enemy = Spawn(); MovePlayer(origin + Vector3.forward * 3.5f);
            yield return Until(() => enemy.Brain.State == EnemyState.Chase, 2, "Enemy must be chasing before lethal hit.");
            enemy.Vitals.Receive(new DamageHit(9999, sourceTeam:1)); Vector3 at = enemy.transform.position;
            int attacks = enemy.Attack.AttacksStarted; yield return new WaitForSeconds(.3f);
            Assert.That(enemy.Brain.State, Is.EqualTo(EnemyState.Dead)); Assert.That(enemy.Attack.Stage, Is.EqualTo(EnemyAttackStage.Idle));
            Assert.That(enemy.Attack.AttacksStarted, Is.EqualTo(attacks)); Assert.That(Vector3.Distance(at, enemy.transform.position), Is.LessThan(.01f));
            Assert.That(enemy.Senses.HasKnownPosition, Is.False);
        }

        void DisconnectedIslands()
        {
            var sources = new List<NavMeshBuildSource>();
            foreach (float x in new[] { 50f, 60f }) sources.Add(new NavMeshBuildSource { shape=NavMeshBuildSourceShape.Box,
                transform=Matrix4x4.TRS(new Vector3(x,-.1f,50),Quaternion.identity,Vector3.one), size=new Vector3(4,.2f,4), area=0 });
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), sources, new Bounds(new Vector3(55,0,50),new Vector3(22,4,8)),Vector3.zero,Quaternion.identity);
            Assert.That(data, Is.Not.Null); cleanup.Add(data); islands.Add(NavMesh.AddNavMeshData(data));
        }

        [UnityTest] public IEnumerator PartialRouteIsNeverArrivalAndPatrolSkipsItAfterBoundedRetries()
        {
            DisconnectedIslands(); profile.PatrolOffsets = new[] { new Vector3(10,0,0) }; profile.PatrolWaits = Array.Empty<float>();
            var enemy = Spawn(new Vector3(50,0,50));
            yield return Until(() => enemy.Mover.PathStatus == NavMeshPathStatus.PathPartial, 2, "Disconnected target must produce a genuine partial route.");
            Assert.That(enemy.Mover.Arrived, Is.False);
            yield return Until(() => enemy.Brain.SkippedWaypoints > 0, 3, "Unreachable patrol point cannot block the route forever.");
            Assert.That(enemy.Brain.WaypointsVisited, Is.Zero);
            Assert.That(enemy.Brain.NavigationRetries, Is.GreaterThan(0)); Assert.That(enemy.Mover.DestinationRequests, Is.LessThan(20));
        }

        [UnityTest] public IEnumerator DisconnectedHomeUsesSafeBoundedFallbackWithoutTeleporting()
        {
            DisconnectedIslands(); profile.LeashRadius = 4; profile.PatrolOffsets = Array.Empty<Vector3>(); profile.PatrolWaits = Array.Empty<float>();
            var enemy = Spawn(new Vector3(50,0,50));
            MovePlayer(new Vector3(50,.05f,53));
            yield return Until(() => enemy.Brain.State == EnemyState.Chase, 2, "Acquire target on home island.");
            Assert.That(enemy.Mover.Warp(new Vector3(60,0,50)), Is.True); MovePlayer(new Vector3(10,.05f,-10));
            yield return Until(() => enemy.Brain.State == EnemyState.Return, 1, "Leash must trigger return.");
            yield return Until(() => enemy.Brain.ReturnFallbacks == 1 && enemy.Brain.State == EnemyState.Patrol, 3, "Disconnected home must exit return safely.");
            Assert.That(enemy.Brain.ReturnedHome, Is.False); Assert.That(enemy.transform.position.x, Is.GreaterThan(57));
            Assert.That(enemy.Mover.Ready, Is.True);
            yield return new WaitForSeconds(.5f); Assert.That(enemy.Brain.ReturnFallbacks, Is.EqualTo(1), "No return loop while holding an unreachable post.");
        }

        [UnityTest] public IEnumerator StalledMovementIsDetectedAndCanRecover()
        {
            var enemy = Spawn(); enemy.Brain.enabled = false;
            Assert.That(enemy.Mover.MoveTo(origin + Vector3.forward * 2, .001f, .1f), Is.True);
            yield return Until(() => enemy.Mover.NavigationState == EnemyNavigationState.Stuck, 2, "Actual lack of progress must trip the watchdog.");
            Assert.That(enemy.Mover.StuckEvents, Is.EqualTo(1)); Assert.That(enemy.Mover.Arrived, Is.False);
            enemy.Mover.Retry(); Assert.That(enemy.Mover.MoveTo(origin + Vector3.forward * 2, 3, .1f), Is.True);
            yield return Until(() => enemy.Mover.Arrived, 3, "A retried healthy movement must complete.");
        }

        [UnityTest] public IEnumerator InvalidGoalAndMissingTargetRemainSafe()
        {
            var enemy = Spawn(); enemy.Senses.Configure(profile, null);
            yield return new WaitForSeconds(.2f); Assert.That(enemy.Senses.Visible, Is.False);
            Assert.That(enemy.Senses.SightReason, Is.EqualTo("NoLivingTarget"));
            enemy.Brain.enabled = false;
            Assert.That(enemy.Mover.MoveTo(new Vector3(500,0,500),2,.1f), Is.False);
            Assert.That(enemy.Mover.NavigationState, Is.EqualTo(EnemyNavigationState.Invalid)); Assert.That(enemy.Mover.Arrived, Is.False);
            Assert.Throws<ArgumentException>(() => enemy.Mover.MoveTo(new Vector3(float.NaN,0,0),2,.1f));
            enemy.GetComponent<NavMeshAgent>().enabled = false;
            Assert.That(enemy.Mover.MoveTo(origin,2,.1f), Is.False); Assert.That(enemy.Mover.Arrived, Is.False);
        }

        [UnityTest] public IEnumerator InvestigationNavigatesAroundBakedCoverWithoutCrossingItsBody()
        {
            profile.SightRange = 9; profile.KeepSightRange = 10;
            profile.InvestigationTravelSeconds = 6;
            var enemy = Spawn(new Vector3(-4,0,6), Quaternion.Euler(0,180,0));
            MovePlayer(new Vector3(-1,.05f,0));
            yield return Until(() => enemy.Brain.State == EnemyState.Chase, 2, "The player beside cover must be detected.");
            Vector3 remembered = enemy.Senses.LastKnownPosition;
            MovePlayer(new Vector3(10,.05f,-10));
            yield return Until(() => enemy.Brain.State == EnemyState.Investigate, 1, "Investigation must begin after loss of sight.");
            var pillar = GameObject.Find("CoverWest").GetComponent<Collider>();
            float deadline = Time.realtimeSinceStartup + 7;
            int samples = 0;
            while (!enemy.Brain.Inspecting)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Must reach the remembered position by navigating around cover.");
                Vector3 center = enemy.transform.position + Vector3.up * profile.Height * .5f;
                float clearance = Vector3.Distance(center, pillar.ClosestPoint(center));
                Assert.That(clearance, Is.GreaterThanOrEqualTo(profile.Radius - .04f), "Enemy body may not cross the baked pillar.");
                SampleState(); samples++; yield return null;
            }
            Assert.That(samples, Is.GreaterThan(10), "Verify the moving journey, not a single endpoint.");
            Assert.That(Vector3.ProjectOnPlane(enemy.transform.position - remembered,Vector3.up).magnitude, Is.LessThan(.35f));
            yield return Until(() => enemy.Brain.State == EnemyState.Return, 2, "Search must finish.");
            yield return Until(() => enemy.Brain.State == EnemyState.Patrol && enemy.Brain.ReturnedHome, 6, "Return around the same obstacle must succeed.");
        }

        [UnityTest] public IEnumerator AllExistingWavesAndBossShareTheExpandedBrain()
        {
            // Current first wave already active. Advance through the unchanged director.
            for (int wave = 0; wave < arena.Waves.Length; wave++)
            {
                Assert.That(arena.WaveIndex, Is.EqualTo(wave));
                foreach (var enemy in arena.Actors)
                {
                    Assert.That(enemy.Definition.PatrolOffsets.Length, Is.EqualTo(3));
                    enemy.Brain.enabled = true;
                }
                MovePlayer(new Vector3(10,.05f,-10)); yield return new WaitForSeconds(.35f);
                foreach (var enemy in arena.Actors.ToArray())
                {
                    Assert.That(enemy.Vitals.Alive, Is.True); Assert.That(enemy.Mover.Ready, Is.True);
                    Assert.That(enemy.Brain.State, Is.Not.EqualTo(EnemyState.Dead));
                    enemy.Vitals.Receive(new DamageHit(99999, sourceTeam:1, defenseDamage:99999));
                }
                if (wave < arena.Waves.Length-1) Assert.That(arena.StartNextWave(), Is.True);
            }
            Assert.That(arena.State, Is.EqualTo(ArenaState.Victory)); Assert.That(arena.Rewards.Claims, Is.EqualTo(8));
        }

        [UnityTearDown] public IEnumerator Teardown()
        {
            Time.timeScale = 1; SampleState();
            string folder = "Docs/Phase4/Evidence/AdvancedAI/Traces";
            Directory.CreateDirectory(folder);
            File.WriteAllText(folder + "/" + trace.test + "-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".json", JsonUtility.ToJson(trace,true));
            foreach (var instance in islands) instance.Remove(); islands.Clear();
            foreach (var item in cleanup) if (item != null) Object.Destroy(item); cleanup.Clear();
            yield return null;
        }
    }
}
#endif
