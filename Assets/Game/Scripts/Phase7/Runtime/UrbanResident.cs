using Edrath.ArtTests;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Veldrath
{
    public enum UrbanActivity{Walking,Waiting,Conversing,Yielding}

    // NavMeshAgent owns movement; this component owns decisions and the existing sprite presentation.
    public sealed class UrbanResident:MonoBehaviour
    {
        public UrbanLifeDefinition.Resident Definition{get;private set;}
        public NavMeshAgent Agent{get;private set;}
        public SpriteRenderer Body{get;private set;}
        public UrbanActivity Activity{get;private set;}
        public float DistanceTravelled{get;private set;}
        public int CompletedStops{get;private set;}
        public float AnimationPhase{get;private set;}
        Transform player;Camera view;Vector3 priorPosition;int waypoint,direction;float wait,stalled;bool bound;

        public void Bind(UrbanLifeDefinition.Resident definition,NavMeshAgent agent,SpriteRenderer body,Transform observer,Camera camera)
        {
            Definition=definition;Agent=agent;Body=body;player=observer;view=camera;priorPosition=transform.position;wait=.5f;bound=true;
            Activity=definition.Conversing?UrbanActivity.Conversing:UrbanActivity.Waiting;
            Agent.updateRotation=!definition.Conversing;Agent.isStopped=true;
            if(definition.Conversing)transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(definition.ConversationFocus-transform.position,Vector3.up).normalized);
        }
        void Update()
        {
            if(!bound||Agent==null||!Agent.enabled||!Agent.isOnNavMesh)return;
            if(Time.timeScale<=0){Agent.isStopped=true;return;}
            if(Definition.Conversing){
                Activity=UrbanActivity.Conversing;Agent.isStopped=true;
                bool greet=player!=null&&(player.position-transform.position).sqrMagnitude<10
                    &&Mathf.Repeat(Time.time+transform.position.x,8f)<2.6f;
                var gaze=Vector3.ProjectOnPlane((greet?player.position:Definition.ConversationFocus)-transform.position,Vector3.up);
                if(gaze.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(gaze),135*Time.deltaTime);
                return;
            }
            // Start braking before bodies overlap; hysteresis prevents stop/start jitter at the boundary.
            float yieldRange=Activity==UrbanActivity.Yielding?2.1f:1.8f;
            bool yielding=player!=null&&Vector3.ProjectOnPlane(player.position-transform.position,Vector3.up).sqrMagnitude<yieldRange*yieldRange;
            if(yielding){Agent.isStopped=true;Activity=UrbanActivity.Yielding;stalled=0;return;}
            if(Activity==UrbanActivity.Yielding)Activity=wait>0?UrbanActivity.Waiting:UrbanActivity.Walking;
            if(wait>0){Agent.isStopped=true;Activity=UrbanActivity.Waiting;wait-=Time.deltaTime;if(wait<=0)NextDestination();return;}
            Agent.isStopped=false;Activity=UrbanActivity.Walking;
            if(Agent.pathPending)return;
            if(Agent.pathStatus!=NavMeshPathStatus.PathComplete){wait=2;NextDestination();return;}
            if(Agent.remainingDistance<=Agent.stoppingDistance+.08f)
            {Agent.isStopped=true;Activity=UrbanActivity.Waiting;// Stagger dwell time without touching destinations or the game RNG.
                if(player!=null&&Vector3.Distance(player.position,transform.position)<6)transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(player.position-transform.position,Vector3.up).normalized);
                wait=(CompletedStops%3==2?1.25f:1)*Definition.WaitSeconds*(1+.22f*Mathf.Sin(CompletedStops*2.39996f+transform.position.x*.72f));CompletedStops++;stalled=0;return;}
            if(Agent.velocity.sqrMagnitude<.0025f)stalled+=Time.deltaTime;else stalled=0;
            if(stalled>5){wait=1.5f;Agent.isStopped=true;NextDestination();stalled=0;}
        }
        void NextDestination()
        {
            var path=new NavMeshPath();
            for(int attempt=0;attempt<Definition.Route.Length;attempt++)
            {
                waypoint=(waypoint+1)%Definition.Route.Length;
                if(!NavMesh.SamplePosition(Definition.Route[waypoint],out var target,.7f,Agent.areaMask)||!NavMesh.CalculatePath(Agent.transform.position,target.position,Agent.areaMask,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
                if(Agent.SetPath(path)){wait=0;Agent.isStopped=false;Activity=UrbanActivity.Walking;return;}
            }
            // Bounded retry: no warping, movement through obstacles or infinite blocked destination.
            wait=3;Activity=UrbanActivity.Waiting;Agent.isStopped=true;
        }
        void LateUpdate()
        {
            if(!bound||Body==null||Definition==null||view==null)return;
            if(Time.timeScale<=0)return;
            float distance=Vector3.ProjectOnPlane(transform.position-priorPosition,Vector3.up).magnitude;priorPosition=transform.position;
            if(Time.timeScale>0){DistanceTravelled+=distance;AnimationPhase+=distance/.9f;}
            var toward=Vector3.ProjectOnPlane(view.transform.position-transform.position,Vector3.up);
            if(toward.sqrMagnitude>.001f)direction=PixelMotionAvatar.ResolveDirectionIndex(Vector3.SignedAngle(transform.forward,toward,Vector3.up),direction,4);
            bool moving=Activity==UrbanActivity.Walking&&Agent!=null&&Agent.velocity.sqrMagnitude>.01f;
            Body.sprite=moving?Definition.Walk.Frame((int)(AnimationPhase*8)%8,direction):Definition.Idle.Frame((int)(Time.time*1.25f)%2,direction);
        }
        void OnDisable(){if(Agent!=null&&Agent.enabled&&Agent.isOnNavMesh)Agent.isStopped=true;}
    }
}
