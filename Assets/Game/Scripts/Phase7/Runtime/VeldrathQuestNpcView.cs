using Edrath.ArtTests;
using Edrath.Character;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Veldrath
{
    public sealed class VeldrathQuestNpcView:MonoBehaviour
    {
        public VeldrathQuestWorld World;public ActorDirectionalArt Art;public SpriteRenderer Body;public Camera Camera;public int Npc;
        public VeldrathNpcMotionLibrary Motion;public Transform PosePivot;
        public bool IsDeparting{get;private set;}
        public string ActingState{get;private set;}="Idle";
        NavMeshAgent agent;int direction;float clock,departureClock,lastProgress;Vector3 facing=Vector3.forward,lastPosition,home;bool wasRescued,finished;
        bool Rescued=>World!=null&&(Npc==1&&World.Session.VeldrathFact("teren.alive")||Npc==4&&World.Session.VeldrathFact("elian.alive"));
        public void Initialize(){wasRescued=Rescued;clock=Npc*.173f;home=lastPosition=transform.position;}
        public void RefreshRescue()
        {
            bool rescued=Rescued;
            if(!rescued&&wasRescued)
            {
                // A real checkpoint rollback must restore captivity, not leave a walking duplicate.
                if(agent!=null){agent.enabled=false;Destroy(agent);agent=null;}
                transform.position=home;lastPosition=home;IsDeparting=false;finished=false;departureClock=lastProgress=0;
                var restoredCage=transform.Find("WitnessRootCage");if(restoredCage!=null)restoredCage.gameObject.SetActive(true);
            }
            if(rescued&&!wasRescued&&!finished&&World.SceneCode!="outside"&&(Npc==1||Npc==4))
            {
                var cage=transform.Find("WitnessRootCage");if(cage!=null)cage.gameObject.SetActive(false);
                var path=new NavMeshPath();
                if(NavMesh.SamplePosition(transform.position,out var start,1.2f,NavMesh.AllAreas)&&NavMesh.SamplePosition(World.Canonical.PortalPosition,out var exit,2,NavMesh.AllAreas)&&NavMesh.CalculatePath(start.position,exit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)
                {
                    agent=gameObject.AddComponent<NavMeshAgent>();agent.radius=.25f;agent.height=1.7f;agent.speed=1.65f;agent.acceleration=5;agent.angularSpeed=180;agent.updateRotation=false;agent.stoppingDistance=1.2f;
                    if(agent.isOnNavMesh&&agent.SetPath(path)){IsDeparting=true;lastPosition=transform.position;}
                    else{Destroy(agent);agent=null;finished=true;}
                }
                else finished=true; // Never walk through a closed or disconnected route.
            }
            wasRescued=rescued;
        }
        void LateUpdate()
        {
            if(World==null||Art==null||Body==null||Camera==null||Time.timeScale<=0)return;
            bool stopped=World.Canonical.Host.Arena.Player.InputSuspended||!World.Canonical.Host.Arena.PlayerVitals.Alive;
            if(agent!=null&&agent.isOnNavMesh)agent.isStopped=stopped;
            if(stopped&&!World.NpcTalking(Npc))return;
            clock+=Time.deltaTime;
            bool walking=IsDeparting&&agent!=null&&agent.velocity.sqrMagnitude>.025f;
            if(IsDeparting&&!stopped)
            {
                departureClock+=Time.deltaTime;
                if((transform.position-lastPosition).sqrMagnitude>.04f){lastPosition=transform.position;lastProgress=departureClock;}
                if(agent==null||!agent.isOnNavMesh||departureClock>.25f&&!agent.pathPending&&agent.remainingDistance<=agent.stoppingDistance+.15f||departureClock-lastProgress>6||departureClock>100)
                {IsDeparting=false;finished=true;gameObject.SetActive(false);return;}
            }
            bool talking=World.NpcTalking(Npc);var player=World.Canonical.Host.Actor.transform.position-transform.position;
            if(walking)facing=agent.velocity.normalized;
            else if(player.sqrMagnitude<25||talking){player.y=0;if(player.sqrMagnitude>.01f)facing=Vector3.RotateTowards(facing,player.normalized,Time.deltaTime*2.5f,0);}
            var toward=Vector3.ProjectOnPlane(Camera.transform.position-transform.position,Vector3.up);
            if(toward.sqrMagnitude>.001f)direction=PixelMotionAvatar.ResolveDirectionIndex(Vector3.SignedAngle(facing,toward,Vector3.up),direction,4);
            bool relieved=Rescued||Npc==5&&World.Session.VeldrathFact("patient.saved");
            bool grief=Npc==0&&World.Session.VeldrathFact("teren.gone")||Npc==3&&World.Session.VeldrathFact("elian.lost")||Npc==5&&World.Session.VeldrathFact("patient.gone");
            ActingState=walking?"Departing":talking?"Speaking":grief?"Grieving":relieved?"Relieved":Npc==8?"Weakened":"Idle";
            float speed=walking?6.5f:talking?5:grief?2:3;
            var bank=Motion!=null?Motion.For(Npc,walking):null;Body.sprite=(bank!=null?bank:Art).Frame((int)(clock*speed)%8,direction);
            if(PosePivot!=null){float lean=grief?-1.5f:Npc==8?1.2f:0;float nod=talking?Mathf.Sin(clock*5)*1.3f:relieved?Mathf.Sin(clock*2)*.35f:0;PosePivot.localRotation=Quaternion.Euler(0,0,lean+nod);}
        }
        void OnDisable(){if(agent!=null&&agent.isOnNavMesh)agent.isStopped=true;}
    }
}
