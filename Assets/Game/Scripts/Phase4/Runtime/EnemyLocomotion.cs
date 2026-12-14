using System;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Enemies
{
    public enum EnemyNavigationState { Idle, Moving, Arrived, Partial, Invalid, Stuck, Unavailable }

    [DefaultExecutionOrder(-20), RequireComponent(typeof(NavMeshAgent)), DisallowMultipleComponent]
    public sealed class EnemyLocomotion : MonoBehaviour
    {
        private NavMeshAgent agent;
        private Edrath.Character.CharacterVitals ownerVitals;
        private NavMeshPath calculatedPath;
        private Vector3 solidAnchor;private bool solidAnchorValid;
        public int SolidStops{get;private set;}
        private bool hasGoal, suspended, requestedStop = true;
        private Vector3 goal, progressPosition;
        private float nextRepath, lastProgressAt, repath = .25f, stuckSeconds = 2, progressDistance = .08f;
        private NavMeshPathStatus plannedStatus = NavMeshPathStatus.PathInvalid;
        private EnemyNavigationState issue = EnemyNavigationState.Idle;

        public Vector3 Velocity => Ready ? agent.velocity : Vector3.zero;
        public bool Ready => agent != null && agent.enabled && agent.isOnNavMesh;
        public int DestinationRequests { get; private set; }
        public int StuckEvents { get; private set; }
        public Vector3 Goal => goal;
        public NavMeshPathStatus PathStatus => Ready && hasGoal ? plannedStatus : NavMeshPathStatus.PathInvalid;
        public EnemyNavigationState NavigationState
        {
            get
            {
                if (!Ready) return EnemyNavigationState.Unavailable;
                if (issue == EnemyNavigationState.Invalid || issue == EnemyNavigationState.Stuck) return issue;
                if (!hasGoal) return EnemyNavigationState.Idle;
                if (plannedStatus != NavMeshPathStatus.PathComplete || (!agent.pathPending && agent.pathStatus == NavMeshPathStatus.PathPartial))
                    return EnemyNavigationState.Partial;
                return Arrived ? EnemyNavigationState.Arrived : EnemyNavigationState.Moving;
            }
        }
        public bool Failed => NavigationState == EnemyNavigationState.Invalid || NavigationState == EnemyNavigationState.Partial ||
                              NavigationState == EnemyNavigationState.Stuck || NavigationState == EnemyNavigationState.Unavailable;
        public bool Arrived => Ready && hasGoal && issue != EnemyNavigationState.Stuck &&
                               plannedStatus == NavMeshPathStatus.PathComplete && !agent.pathPending &&
                               agent.pathStatus != NavMeshPathStatus.PathPartial &&
                               PlanarDistance(transform.position, goal) <= agent.stoppingDistance + .08f;

        public void Configure(EnemyDefinition data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            agent = GetComponent<NavMeshAgent>(); calculatedPath = new NavMeshPath();
            ownerVitals=GetComponent<Edrath.Character.CharacterVitals>();solidAnchor=transform.position;solidAnchorValid=true;
            var body=GetComponent<CapsuleCollider>();
            agent.radius = body!=null?body.radius:data.Radius; agent.height = body!=null?body.height:data.Height; agent.baseOffset = data.HoverHeight;
            agent.speed = data.ChaseSpeed; agent.acceleration = data.Acceleration; agent.angularSpeed = data.TurnSpeed;
            agent.stoppingDistance = data.ArrivalDistance;
            agent.updatePosition = agent.updateRotation = true;
            agent.autoBraking = true; agent.autoRepath = true;
            repath = data.RepathInterval; stuckSeconds = data.StuckSeconds; progressDistance = data.ProgressDistance;
            progressPosition = transform.position; lastProgressAt = Time.time;
        }

        public bool MoveTo(Vector3 point, float speed, float stoppingDistance)
        {
            if (!Finite(point) || !float.IsFinite(speed) || speed <= 0 ||
                !float.IsFinite(stoppingDistance) || stoppingDistance < 0)
                throw new ArgumentException("Finite destination, positive speed and nonnegative stopping distance required.");
            if (!Ready) { issue = EnemyNavigationState.Unavailable; return false; }
            if (issue == EnemyNavigationState.Stuck) return false;
            requestedStop = false; agent.speed = speed*(ownerVitals?.CombatDebuffs?.MovementMultiplier??1); agent.stoppingDistance = stoppingDistance;
            agent.updateRotation = true; agent.isStopped = suspended;
            // Both gates matter: moving targets cannot force a new path on every decision tick.
            if (Time.time < nextRepath) return hasGoal && !Failed;
            if (hasGoal && !Failed && PlanarDistance(point, goal) < .25f) return true;
            nextRepath = Time.time + repath; DestinationRequests++;
            bool firstGoal = !hasGoal;
            if (!NavMesh.SamplePosition(point, out var sample, 1.5f, agent.areaMask) ||
                !agent.CalculatePath(sample.position, calculatedPath) || calculatedPath.status == NavMeshPathStatus.PathInvalid)
            {
                issue = EnemyNavigationState.Invalid; hasGoal = false; agent.ResetPath(); agent.isStopped = true;
                return false;
            }
            goal = sample.position; plannedStatus = calculatedPath.status; hasGoal = true;
            issue = EnemyNavigationState.Moving;
            if (firstGoal) { progressPosition = transform.position; lastProgressAt = Time.time; }
            if (!agent.SetPath(calculatedPath))
            {
                issue = EnemyNavigationState.Invalid; hasGoal = false; agent.isStopped = true; return false;
            }
            // A partial path may approach its reachable endpoint, but never counts as arrival.
            return plannedStatus == NavMeshPathStatus.PathComplete;
        }

        private void Update()
        {
            ClampToSolids();
            Suspend(Time.timeScale <= 0);
            if(ownerVitals!=null&&!ownerVitals.Alive)pushRemaining=0;
            if(Ready&&!suspended&&pushRemaining>0){float delta=Mathf.Min(pushRemaining,Time.deltaTime);var desired=transform.position+pushVelocity*delta;if(NavMesh.Raycast(transform.position,desired,out var edge,agent.areaMask))desired=edge.position;agent.Move(desired-transform.position);pushRemaining-=delta;ClampToSolids();}
            if (!Ready || suspended || requestedStop || !hasGoal || Arrived) return;
            if (PlanarDistance(transform.position, progressPosition) >= progressDistance)
            {
                progressPosition = transform.position; lastProgressAt = Time.time;
            }
            else if (Time.time - lastProgressAt >= stuckSeconds && issue != EnemyNavigationState.Stuck)
            {
                issue = EnemyNavigationState.Stuck; StuckEvents++; agent.isStopped = true;
            }
        }

        // A NavMeshAgent is kinematic: a solid collider alone cannot stop it from
        // crossing decoration which was added after the baked navigation surface.
        // Sweep the actual body core, not the larger damage trigger.
        private void LateUpdate()=>ClampToSolids();
        private void ClampToSolids()
        {
            if(!Ready||Time.timeScale<=0||ownerVitals==null||!ownerVitals.Alive){solidAnchor=transform.position;solidAnchorValid=true;return;}
            var current=transform.position;if(!solidAnchorValid){solidAnchor=current;solidAnchorValid=true;return;}
            var delta=current-solidAnchor;float length=delta.magnitude;
            if(length<.00001f)return;
            var body=GetComponent<CapsuleCollider>();float radius=body!=null?body.radius:agent.radius,height=body!=null?body.height:agent.height;
            // Small step clearance preserves authored ramps/stairs; high walls remain solid.
            var low=solidAnchor+Vector3.up*Mathf.Min(height-radius,radius+.25f);var high=solidAnchor+Vector3.up*Mathf.Max(radius,height-radius);
            int count=Physics.CapsuleCastNonAlloc(low,high,radius,delta/length,attackObstacles,length+.015f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float allowed=length;for(int i=0;i<count;i++){var hit=attackObstacles[i];var c=hit.collider;if(c==null||c.transform.IsChildOf(transform)||hit.normal.y>=.55f)continue;var receiver=Edrath.Weapons.WeaponCollisionQueries.Receiver(c);if(receiver!=null&&receiver.Team==ownerVitals.Team)continue;allowed=Mathf.Min(allowed,Mathf.Max(0,hit.distance-.02f));}
            if(count==attackObstacles.Length)allowed=0;
            if(allowed<length-.00001f){var safe=solidAnchor+delta/length*allowed;agent.nextPosition=safe;transform.position=safe;SolidStops++;}
            solidAnchor=transform.position;
        }

        public void Suspend(bool pause)
        {
            suspended = pause;
            if (Ready) agent.isStopped = pause || requestedStop || issue == EnemyNavigationState.Stuck;
        }

        public void Retry()
        {
            Stop(); nextRepath = Time.time;
        }
        Vector3 pushVelocity;float pushRemaining;
        public bool Push(Vector3 direction,float speed,float seconds)
        {
            if(!Ready||Time.timeScale<=0||!Finite(direction)||!float.IsFinite(speed)||!float.IsFinite(seconds)||speed<=0||seconds<=0)return false;
            Stop();pushVelocity=Vector3.ProjectOnPlane(direction,Vector3.up).normalized*speed;pushRemaining=Mathf.Min(seconds,.5f);return pushVelocity.sqrMagnitude>.001f;
        }

        public void Stop()
        {
            requestedStop = true; hasGoal = false; issue = EnemyNavigationState.Idle; nextRepath = Time.time;
            if (Ready) { agent.isStopped = true; if (agent.hasPath) agent.ResetPath(); }
            progressPosition = transform.position; lastProgressAt = Time.time;
        }

        public void Face(Vector3 direction)
        {
            direction = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (!Ready || Time.timeScale <= 0 || direction.sqrMagnitude < .0001f) return;
            agent.updateRotation = false;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), agent.angularSpeed * Time.deltaTime);
        }

        readonly RaycastHit[] attackObstacles=new RaycastHit[24];
        public bool AttackStep(Vector3 desired,float maximumDistance)
        {
            if(!Ready||Time.timeScale<=0||!Finite(desired)||maximumDistance<0)return false;
            Stop();var delta=Vector3.ProjectOnPlane(desired-transform.position,Vector3.up);
            if(delta.sqrMagnitude<.00001f)return true;
            if(delta.magnitude>maximumDistance+.02f)return false;
            if(NavMesh.Raycast(transform.position,transform.position+delta,out var edge,agent.areaMask))return false;
            int count=Physics.CapsuleCastNonAlloc(transform.position+Vector3.up*agent.radius,transform.position+Vector3.up*Mathf.Max(agent.radius,agent.height-agent.radius),agent.radius*.85f,delta.normalized,attackObstacles,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(count==attackObstacles.Length)return false;
            for(int i=0;i<count;i++){var c=attackObstacles[i].collider;if(c!=null&&!c.transform.IsChildOf(transform)&&Edrath.Weapons.WeaponCollisionQueries.Receiver(c)==null&&attackObstacles[i].normal.y<.55f)return false;}
            agent.Move(delta);return Vector3.ProjectOnPlane(desired-transform.position,Vector3.up).sqrMagnitude<.04f;
        }

        public bool Warp(Vector3 point)
        {
            if (!Finite(point)) return false;
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (!NavMesh.SamplePosition(point, out var sample, 2, agent.areaMask)) return false;
            Stop();bool warped=agent.Warp(sample.position);if(warped){solidAnchor=transform.position;solidAnchorValid=true;}return warped;
        }

        private void OnDisable(){pushRemaining=0;Stop();}
        private static float PlanarDistance(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude;
        private static bool Finite(Vector3 p) => !float.IsNaN(p.x) && !float.IsInfinity(p.x) &&
            !float.IsNaN(p.y) && !float.IsInfinity(p.y) && !float.IsNaN(p.z) && !float.IsInfinity(p.z);
    }
}
