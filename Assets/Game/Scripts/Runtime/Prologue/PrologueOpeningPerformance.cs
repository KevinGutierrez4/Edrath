using UnityEngine;
using UnityEngine.Playables;
using Edrath.Player;
using Edrath.ArtTests;

namespace Edrath.Prologue
{
    // Cinematic command owner. All character displacement still goes through the original motor.
    [DefaultExecutionOrder(90)]
    public sealed class PrologueOpeningPerformance:MonoBehaviour
    {
        [SerializeField] PlayableDirector timeline;
        [SerializeField] ProtagonistController actor;
        [SerializeField] Camera view;
        [SerializeField] Transform[] marks;
        [SerializeField] float[] depart,deadline;
        [SerializeField] Transform deskLook;
        [SerializeField] Transform[] doorParts;
        [SerializeField] Vector3 doorHinge;
        [SerializeField] BoxCollider closedDoor;
        [SerializeField] Transform[] followingShots;
        Vector3[] doorPositions;Quaternion[] doorRotations;
        float vertical,lastTime;Vector3 planar;bool holding;int next=1;
        public ProtagonistController Actor=>actor;
        public PlayableDirector Timeline=>timeline;
        public Transform[] Marks=>marks;
        public int Arrivals{get;private set;}
        public float Travelled{get;private set;}
        public int Holds{get;private set;}
        public bool DoorOpen=>closedDoor!=null&&!closedDoor.enabled;
        public void Configure(PlayableDirector director,ProtagonistController subject,Camera camera,Transform[] targets,float[] starts,float[] ends,Transform look,Transform[] panels,Vector3 hinge,BoxCollider barrier,Transform[] shots)
        {timeline=director;actor=subject;view=camera;marks=targets;depart=starts;deadline=ends;deskLook=look;doorParts=panels;doorHinge=hinge;closedDoor=barrier;followingShots=shots;}
        void Start()
        {
            actor.enabled=false;actor.InputSuspended=true;actor.ResetIntent();actor.GetComponent<PixelMotionAvatar>().BindView(view);
            doorPositions=new Vector3[doorParts.Length];doorRotations=new Quaternion[doorParts.Length];
            for(int i=0;i<doorParts.Length;i++){doorPositions[i]=doorParts[i].position;doorRotations[i]=doorParts[i].rotation;}
            ResetPerformance();
        }
        void ResetPerformance()
        {
            next=1;Arrivals=0;Travelled=0;vertical=0;planar=Vector3.zero;holding=false;
            actor.Teleport(marks[0].position,Quaternion.LookRotation(Vector3.ProjectOnPlane(deskLook.position-marks[0].position,Vector3.up)));
        }
        void Update()
        {
            if(doorPositions==null||Time.deltaTime<=0)return;
            float time=(float)timeline.time;if(time<lastTime-.5f)ResetPerformance();lastTime=time;
            float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(26,27.3f,time));var turn=Quaternion.AngleAxis(-105*t,Vector3.up);
            for(int i=0;i<doorParts.Length;i++)doorParts[i].SetPositionAndRotation(doorHinge+turn*(doorPositions[i]-doorHinge),turn*doorRotations[i]);closedDoor.enabled=t<.95f;
            var motor=actor.Motor;float dt=Time.deltaTime;Vector3 velocity=Vector3.zero,facing=actor.transform.forward;
            bool playing=timeline.state==PlayState.Playing||holding;
            if(playing&&next<marks.Length&&time>=depart[next])
            {
                var delta=Vector3.ProjectOnPlane(marks[next].position-actor.transform.position,Vector3.up);
                if(delta.magnitude<.13f)
                {
                    next++;Arrivals++;if(holding){holding=false;timeline.Resume();}
                }
                else
                {
                    facing=delta.normalized;velocity=facing*Mathf.Min(1.65f,delta.magnitude*2);
                    if(Vector3.Angle(actor.transform.forward,facing)>45)velocity=Vector3.zero;
                    if(time>=deadline[next]&&!holding){holding=true;Holds++;timeline.Pause();}
                }
            }
            else if(playing&&next==1)
            {
                var focus=time<18.3f?deskLook.position:marks[2].position;facing=Vector3.ProjectOnPlane(focus-actor.transform.position,Vector3.up).normalized;
            }
            motor.ProbeGround(motor.Grounded);if(motor.Grounded&&vertical<0)vertical=0;
            float old=vertical;if(!motor.Grounded)vertical=Mathf.Max(-actor.Settings.MaximumFallSpeed,vertical-actor.Settings.Gravity*dt);
            planar=Vector3.MoveTowards(planar,velocity,3*dt);var before=actor.transform.position;motor.Move(planar,(old+vertical)*.5f*dt,facing,velocity.sqrMagnitude>.01f?150:70,dt);
            if(motor.Grounded)vertical=0;Travelled+=Vector3.ProjectOnPlane(actor.transform.position-before,Vector3.up).magnitude;
        }
        void LateUpdate()
        {
            if(actor==null)return;var focus=actor.transform.position+Vector3.up*1.05f;
            foreach(var shot in followingShots)if(shot!=null)shot.rotation=Quaternion.LookRotation(focus-shot.position);
        }
    }
}
