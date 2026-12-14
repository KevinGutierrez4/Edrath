using System;
using UnityEngine;

namespace Edrath.Enemies
{
    // Append new states: the numeric values used by existing presentation stay stable.
    public enum EnemyState { Patrol, Alert, Chase, Windup, Active, Recovery, Return, Controlled, PhaseTransition, Dead, Investigate }

    [DisallowMultipleComponent]
    public sealed class EnemyBrain : MonoBehaviour
    {
        private EnemyActor actor;
        private Quaternion homeRotation;
        private Vector3 homeFacing, investigationPoint, searchFacing;
        private float nextDecision, reactionUntil, phaseUntil, waitUntil, travelUntil, searchUntil;
        private float failureSince = -1, noticeAfter;
        private bool aware, patrolMoving, inspecting;
        private int waypoint, navigationRetries;
        private float tacticalUntil,nextTacticalMove,nextTacticalGoal;private Vector3 tacticalGoal;
        public EnemyTacticalIntent Tactic{get;private set;}
        public EnemyActor SupportTarget{get;private set;}
        public int TacticalMoves{get;private set;}
        private CombatBalanceSettings Tuning=>actor!=null&&actor.Arena!=null?actor.Arena.Balance:null;
        private uint consumedThreat;

        public EnemyState State { get; private set; } = EnemyState.Patrol;
        public int Phase { get; private set; } = 1;
        public int Transitions { get; private set; }
        public int WaypointsVisited { get; private set; }
        public int LastCompletedWaypoint { get; private set; } = -1;
        public int SkippedWaypoints { get; private set; }
        public int NavigationRetries { get; private set; }
        public int ReturnFallbacks { get; private set; }
        public bool Inspecting => State == EnemyState.Investigate && inspecting;
        public bool ReturnedHome { get; private set; }
        public int WaypointIndex => waypoint;
        public Vector3 InvestigationPoint => investigationPoint;

        public void Configure(EnemyActor subject)
        {
            if (subject == null || subject.Definition == null || subject.Mover == null || subject.Senses == null ||
                subject.Attack == null || subject.Vitals == null || subject.Status == null)
                throw new ArgumentException("Configured enemy, movement, senses, combat, vitals and statuses required.");
            actor = subject; homeRotation = transform.rotation; homeFacing = transform.forward;
            waitUntil = Time.time + subject.Definition.PatrolWait;
        }

        private void Set(EnemyState state)
        {
            if (State == state) return;
            if(state!=EnemyState.Chase)actor?.Arena?.ReleaseIntent(actor);
            if(state==EnemyState.Patrol||state==EnemyState.Return||state==EnemyState.Investigate||state==EnemyState.Controlled||state==EnemyState.Dead||state==EnemyState.PhaseTransition){Tactic=EnemyTacticalIntent.None;SupportTarget=null;}
            State = state; Transitions++; ResetNavigationAttempts();
        }

        private void ResetNavigationAttempts() { failureSince = -1; navigationRetries = 0; }

        public void Die()
        {
            Set(EnemyState.Dead);
            if (actor == null) return;
            actor.Attack.Cancel(); actor.Mover.Stop(); actor.Senses.Forget();
        }

        private void Update() => Tick();
        private void OnDisable() { if (actor != null) { actor.Mover.Stop(); actor.Attack.Cancel(); } }

        public void Tick()
        {
            if (actor == null) return;
            if (!actor.Vitals.Alive) { Die(); return; }
            actor.Mover.Suspend(Time.timeScale <= 0);
            if (Time.timeScale <= 0) return;
            if (!actor.EncounterActive) { actor.Mover.Stop(); actor.Attack.Cancel(); return; }
            if (actor.Status.Staggered)
            { actor.Mover.Stop(); actor.Attack.Cancel(); Set(EnemyState.Controlled); return; }

            var p = actor.Definition;
            if (p.Role == EnemyRole.Boss && Phase == 1 && actor.Vitals.Health.Fraction <= p.PhaseTwoFraction)
            {
                Phase = 2; phaseUntil = Time.time + p.PhaseChangeSeconds;
                actor.Attack.Cancel(); actor.Mover.Stop(); Set(EnemyState.PhaseTransition); return;
            }
            if (Time.time < phaseUntil) { actor.Mover.Stop(); Set(EnemyState.PhaseTransition); return; }

            actor.Senses.Sample(actor.Home);
            actor.Attack.Tick();
            if (actor.Attack.Stage != EnemyAttackStage.Idle)
            {
                if(actor.Attack.Current.Delivery==EnemyDelivery.HealAllies&&actor.Attack.Stage==EnemyAttackStage.Windup&&
                    actor.Attack.Current.Windup-actor.Attack.Elapsed>.25f&&actor.Arena!=null&&actor.Arena.WoundedAlly(actor,actor.Attack.Current.Range)==null)
                {actor.Attack.Cancel();Set(EnemyState.Chase);return;}
                if(actor.Attack.Current.Delivery==EnemyDelivery.Choreography){}
                else if(actor.Definition.Role==EnemyRole.Flying&&actor.Attack.Stage==EnemyAttackStage.Recovery)
                {
                    var away=Vector3.ProjectOnPlane(transform.position-actor.Attack.LockedPoint,Vector3.up);
                    if(away.sqrMagnitude<.01f)away=-actor.Attack.LockedDirection;
                    Move(transform.position+away.normalized*1.5f,actor.Definition.ChaseSpeed,actor.Definition.ArrivalDistance);
                }
                else actor.Mover.Stop();
                actor.Mover.Face(actor.Attack.LockedDirection);
                Set(actor.Attack.Stage == EnemyAttackStage.Windup ? EnemyState.Windup :
                    actor.Attack.Stage == EnemyAttackStage.Active ? EnemyState.Active : EnemyState.Recovery);
                return;
            }
            if (Time.time < nextDecision) return;
            nextDecision = Time.time + p.DecisionInterval;
            actor.Senses.Sample(actor.Home);

            // A return is committed until home (or a bounded safe fallback); no leash-edge oscillation.
            if (State == EnemyState.Return) { Return(); return; }
            if (aware && PlanarDistance(transform.position, actor.Home) > p.LeashRadius) { BeginReturn(); return; }

            bool newThreat = actor.Senses.ThreatRevision != consumedThreat;
            consumedThreat = actor.Senses.ThreatRevision;
            if (Time.time >= noticeAfter && (actor.Senses.Visible || newThreat))
            {
                if (!aware)
                {
                    aware = true; reactionUntil = Time.time + p.ReactionSeconds;
                    actor.Mover.Stop(); Set(EnemyState.Alert);
                }
                if (Time.time < reactionUntil)
                { actor.Mover.Face(actor.Senses.LastKnownPosition - transform.position); return; }
                if (actor.Senses.Visible) { Chase(); return; }
                BeginInvestigation(); return;
            }

            if (State == EnemyState.Investigate) { Investigate(); return; }
            if (aware || State == EnemyState.Controlled || State == EnemyState.Recovery || State == EnemyState.PhaseTransition)
            {
                if (actor.Senses.HasKnownPosition) BeginInvestigation();
                else BeginReturn();
                return;
            }
            Patrol();
        }

        private void Chase()
        {
            Set(EnemyState.Chase);
            var p = actor.Definition;
            var target = actor.Senses.LastKnownPosition;
            var toward = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            float distance = toward.magnitude;
            var observation=actor.Senses.CombatObservation;
            float separation=p.PreferredDistance;
            if(separation>0&&observation.Valid&&observation.Weapon==Edrath.Weapons.WeaponKind.Axe)separation+=.5f;
            if(observation.Has(PlayerCombatCue.Dodge|PlayerCombatCue.Parry)&&Time.time-observation.ConfirmedAt<(Tuning!=null?Tuning.CounterOpportunity:.5f))
            {
                actor.Arena?.ReleaseIntent(actor);Tactic=EnemyTacticalIntent.CounterWindow;
                if(!TryTacticalMove(target,true))actor.Mover.Stop();actor.Mover.Face(toward);return;
            }
            // A bounded separation step, then an emergency close attack if retreat cannot solve the pressure.
            if(separation>0&&distance<separation-.5f&&TryTacticalMove(target,true))
            {actor.Arena?.ReleaseIntent(actor);Tactic=EnemyTacticalIntent.KeepDistance;return;}
            if(p.Id=="veldrath:acechador-raices"&&observation.Valid&&observation.Has(PlayerCombatCue.Basic)&&distance>1.4f&&distance<3.6f&&Time.time-actor.LastDamageAt>.25f&&TryTacticalMove(target,true))
            {actor.Arena?.ReleaseIntent(actor);Tactic=EnemyTacticalIntent.KeepDistance;return;}
            if(!actor.Attack.Ready&&observation.Has(PlayerCombatCue.Basic)&&(p.Role==EnemyRole.Normal||p.Role==EnemyRole.Elite||p.Role==EnemyRole.Flying)&&TryTacticalMove(target,false))
            {actor.Arena?.ReleaseIntent(actor);Tactic=EnemyTacticalIntent.Flank;return;}
            // Move to a clear flank before committing to a swing through the lead attacker.
            if(p.Id.StartsWith("veldrath:")&&distance>2.2f&&distance<6f&&WolfBehindAlly(toward,distance)&&TryTacticalMove(target,false))
            {actor.Arena?.ReleaseIntent(actor);Tactic=EnemyTacticalIntent.Flank;return;}
            EnemyAttackDefinition selected=null;Vector3 selectedPoint=target;float best=float.NegativeInfinity;bool blockedLane=false;
            EnemyActor ally=null;float supportRange=0;
            if(p.Role==EnemyRole.Support&&actor.Arena!=null)
            {foreach(var attack in p.Attacks)if(attack.Delivery==EnemyDelivery.HealAllies){supportRange=attack.Range;ally=actor.Arena.SelectSupportAlly(actor,SupportTarget,attack.Range*1.6f);break;}SupportTarget=ally;}
            foreach(var attack in p.Attacks)
            {
                Vector3 point=target;
                if (attack.Delivery == EnemyDelivery.HealAllies)
                {
                    if(ally==null)continue;point=ally.transform.position;
                }
                if(attack.Affliction==EnemyAffliction.Poison&&observation.Valid&&observation.Poisoned)continue;
                if(!actor.Attack.CanUse(attack,point))continue;
                if(actor.Arena!=null&&actor.Arena.AllyBlocksShot(actor,point,attack)){blockedLane=true;continue;}
                float score=EnemyTacticalDecision.Score(p.Role,attack,observation,PlanarDistance(transform.position,point),actor.Attack.Current==attack,actor.Attack.ConsecutiveUses,Tuning!=null?Tuning.RepeatPenalty:.45f);
                if(attack.Delivery==EnemyDelivery.Choreography)score=1+attack.SelectionWeight+actor.Attack.RepertoireSelectionBonus(attack)-(actor.Attack.Current==attack?.45f:0);
                if(p.Role==EnemyRole.Boss&&p.Id.StartsWith("veldrath:")&&Phase>=2&&attack.MinimumPhase==2&&actor.Attack.Current!=attack)score+=.48f;
                if(attack.Ultimate&&Phase>=2&&p.Id.StartsWith("veldrath:"))
                    score+=actor.Attack.LastRitual==attack?-.85f:1.15f;
                if(p.Role==EnemyRole.Boss && actor.Attack.OpeningPending(attack))score+=1.5f;
                if(score>best){best=score;selected=attack;selectedPoint=point;}
            }
            if(selected!=null)
            {
                actor.Arena?.UpdateIntent(actor,selected,selectedPoint,best);
                if(actor.Attack.TryBegin(selected,selectedPoint))
                {
                    Tactic=selected.Delivery==EnemyDelivery.HealAllies?EnemyTacticalIntent.Assist:EnemyTacticalIntent.Attack;
                    actor.Mover.Stop(); actor.Mover.Face(selectedPoint - transform.position);
                    Set(EnemyState.Windup); return;
                }
                Tactic=EnemyTacticalIntent.AwaitOpening;
                if(TryTacticalMove(target,false))Tactic=EnemyTacticalIntent.Flank;else actor.Mover.Stop();return;
            }
            actor.Arena?.ReleaseIntent(actor);
            if(ally!=null)
            {
                Tactic=EnemyTacticalIntent.Assist;
                if(PlanarDistance(transform.position,ally.transform.position)>supportRange)Move(ally.transform.position,p.ChaseSpeed,supportRange*.8f);else actor.Mover.Stop();
                if(NavigationExhausted())BeginInvestigation();return;
            }
            if((blockedLane||WolfBehindAlly(toward,distance))&&TryTacticalMove(target,false)){Tactic=EnemyTacticalIntent.Flank;return;}
            Tactic=EnemyTacticalIntent.Approach;
            if(separation>0&&distance<=separation+.5f)actor.Mover.Stop();
            else Move(actor.Senses.LastKnownPosition,p.ChaseSpeed,separation>0?separation:.85f);
            if (NavigationExhausted()) BeginInvestigation();
        }
        // Only yield while closing. An attack already in range has priority.
        private bool WolfBehindAlly(Vector3 toward,float distance)
        {
            if((actor.Definition.Id!="veldrath:lobo-corrupto"&&actor.Definition.Id!="veldrath:acechador-raices")||actor.Arena==null||distance<2||distance>8)return false;
            Vector3 axis=toward/distance;
            var pack=actor.Arena.Actors;
            for(int i=0;i<pack.Count;i++)
            {
                var ally=pack[i];
                if(ally==null||ally==actor||!ally.isActiveAndEnabled||ally.Vitals==null||!ally.Vitals.Alive)continue;
                Vector3 offset=ally.transform.position-transform.position;
                if(Mathf.Abs(offset.y)>1)continue;
                offset.y=0;
                float along=Vector3.Dot(offset,axis);
                if(along<.2f||along>2.8f||along>distance-.3f)continue;
                float width=actor.Definition.Radius+ally.Definition.Radius;
                if((offset-axis*along).sqrMagnitude<width*width)return true;
            }
            return false;
        }
        private bool TryTacticalMove(Vector3 observedPoint,bool retreat)
        {
            if(actor.Arena==null||actor.Status.Rooted)return false;
            if(Time.time>=tacticalUntil)
            {
                if(Time.time<nextTacticalMove)return false;
                tacticalUntil=Time.time+(Tuning!=null?Tuning.RepositionSeconds:.55f);
                nextTacticalMove=Time.time+(Tuning!=null?Tuning.RepositionCooldown:1.5f);
            }
            if(Time.time>=nextTacticalGoal)
            {
                tacticalGoal=actor.Arena.StandbyPoint(actor,observedPoint,retreat);
                nextTacticalGoal=Time.time+(Tuning!=null?Tuning.RepositionInterval:.9f);TacticalMoves++;
            }
            if(PlanarDistance(tacticalGoal,actor.Home)>actor.Definition.LeashRadius)return false;
            Move(tacticalGoal,actor.Definition.ChaseSpeed,actor.Definition.ArrivalDistance);
            actor.Mover.Face(observedPoint-transform.position);
            return !actor.Mover.Failed;
        }

        private void BeginInvestigation()
        {
            investigationPoint = actor.Senses.LastKnownPosition; inspecting = false;
            travelUntil = Time.time + actor.Definition.InvestigationTravelSeconds;
            actor.Mover.Stop(); Set(EnemyState.Investigate);
        }

        private void Investigate()
        {
            var p = actor.Definition;
            if (!inspecting)
            {
                Move(investigationPoint, p.ChaseSpeed, p.ArrivalDistance);
                if (actor.Status.Rooted) return;
                if (actor.Mover.Arrived || Time.time >= travelUntil || NavigationExhausted())
                {
                    actor.Mover.Stop(); inspecting = true; searchUntil = Time.time + p.SearchSeconds;
                    searchFacing = transform.forward;
                }
            }
            else
            {
                float progress = p.SearchSeconds > 0 ? 1 - (searchUntil - Time.time) / p.SearchSeconds : 1;
                float angle = Mathf.Sin(progress * Mathf.PI * 2) * p.SearchAngle;
                actor.Mover.Face(Quaternion.Euler(0, angle, 0) * searchFacing);
                if (Time.time >= searchUntil) BeginReturn();
            }
        }

        private void BeginReturn()
        {
            aware = false; inspecting = false; patrolMoving = false; ReturnedHome = false;
            actor.Attack.Cancel(); actor.Mover.Stop(); actor.Senses.Forget();
            travelUntil = Time.time + actor.Definition.ReturnTravelSeconds; Set(EnemyState.Return);
        }

        private void Return()
        {
            Move(actor.Home, actor.Definition.PatrolSpeed, actor.Definition.ArrivalDistance);
            if (actor.Status.Rooted) return;
            if (actor.Mover.Arrived) FinishReturn(true);
            else if (Time.time >= travelUntil || NavigationExhausted()) FinishReturn(false);
        }

        private void FinishReturn(bool reachedHome)
        {
            // No teleport through a closed gate: keep the last reachable position if home is disconnected.
            ReturnedHome = reachedHome; if (!reachedHome) ReturnFallbacks++;
            actor.Mover.Stop(); actor.Mover.Face(homeFacing); actor.Senses.Forget();
            noticeAfter = Time.time + actor.Definition.ReacquireDelay;
            waitUntil = Time.time + actor.Definition.PatrolWait;
            Set(EnemyState.Patrol);
        }

        private void Patrol()
        {
            Set(EnemyState.Patrol);
            var p = actor.Definition;
            if (actor.Status.Rooted) { actor.Mover.Stop(); patrolMoving = false; return; }
            if (p.PatrolOffsets.Length == 0) { actor.Mover.Stop(); actor.Mover.Face(homeFacing); return; }
            if (!patrolMoving)
            {
                if (Time.time < waitUntil) return;
                patrolMoving = true; ResetNavigationAttempts();
            }
            Move(actor.Home + homeRotation * p.PatrolOffsets[waypoint], p.PatrolSpeed, p.ArrivalDistance);
            if (actor.Mover.Arrived)
            {
                LastCompletedWaypoint = waypoint; WaypointsVisited++;
                NextWaypoint(p.PatrolWaits.Length == 0 ? p.PatrolWait : p.PatrolWaits[waypoint]);
            }
            else if (NavigationExhausted()) { SkippedWaypoints++; NextWaypoint(Mathf.Max(.5f, p.PatrolWait)); }
        }

        private void NextWaypoint(float wait)
        {
            actor.Mover.Stop(); patrolMoving = false; waitUntil = Time.time + wait;
            waypoint = (waypoint + 1) % actor.Definition.PatrolOffsets.Length; ResetNavigationAttempts();
        }

        private void Move(Vector3 target, float speed, float stop)
        {
            if (actor.Status.Rooted) { actor.Mover.Stop(); ResetNavigationAttempts(); return; }
            actor.Mover.MoveTo(target, speed, stop);
        }

        private bool NavigationExhausted()
        {
            if (!actor.Mover.Failed) { failureSince = -1; return false; }
            if (failureSince < 0) failureSince = Time.time;
            if (Time.time - failureSince < actor.Definition.NavigationRetrySeconds) return false;
            if (navigationRetries >= actor.Definition.NavigationRetryCount) return true;
            navigationRetries++; NavigationRetries++; failureSince = Time.time;
            actor.Mover.Retry(); return false;
        }

        private static float PlanarDistance(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude;

        private void OnDrawGizmosSelected()
        {
            if (actor == null) return;
            Gizmos.color = new Color(.4f, .65f, .6f);
            var points = actor.Definition.PatrolOffsets;
            for (int i = 0; i < points.Length; i++)
            {
                var point = actor.Home + homeRotation * points[i]; Gizmos.DrawWireSphere(point, .15f);
                if (points.Length > 1) Gizmos.DrawLine(point, actor.Home + homeRotation * points[(i + 1) % points.Length]);
            }
            if (State == EnemyState.Investigate) { Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(investigationPoint, .3f); }
        }
    }
}
