using UnityEngine;

namespace Edrath.Prologue
{
    public enum PrologueGatePhase { Closed, Opening, Open }
    public sealed class PrologueMechanicalGate:MonoBehaviour
    {
        [SerializeField] Transform leaf,counterweight,crank;
        [SerializeField] BoxCollider blocker;
        [SerializeField] Vector3 leafClosed,weightClosed;
        [SerializeField] Quaternion crankClosed;
        [SerializeField] float rise=8.6f,duration=2.4f;
        float elapsed;
        public PrologueGatePhase Phase{get;private set;}
        public int OpenCount{get;private set;}
        public BoxCollider Blocker=>blocker;
        public Transform Leaf=>leaf;
        public void Configure(Transform panel,Transform weight,Transform handle,BoxCollider collision)
        {leaf=panel;counterweight=weight;crank=handle;blocker=collision;leafClosed=leaf.position;weightClosed=weight.position;crankClosed=crank.rotation;Snap(false);}
        void Awake()=>Snap(false);
        public bool TryOpen()
        {
            if(Phase!=PrologueGatePhase.Closed||leaf==null||blocker==null)return false;
            Phase=PrologueGatePhase.Opening;elapsed=0;OpenCount++;return true;
        }
        public void Snap(bool open)
        {Phase=open?PrologueGatePhase.Open:PrologueGatePhase.Closed;elapsed=open?duration:0;Pose(open?1:0);if(blocker!=null)blocker.enabled=!open;}
        void Update()
        {
            if(Phase!=PrologueGatePhase.Opening||Time.deltaTime<=0)return;
            elapsed=Mathf.Min(duration,elapsed+Time.deltaTime);float t=elapsed/Mathf.Max(.01f,duration);Pose(t*t*(3-2*t));
            if(elapsed>=duration){Phase=PrologueGatePhase.Open;blocker.enabled=false;}
        }
        void Pose(float t)
        {if(leaf!=null)leaf.position=leafClosed+Vector3.up*(rise*t);if(counterweight!=null)counterweight.position=weightClosed-Vector3.up*(4*t);if(crank!=null)crank.rotation=Quaternion.AngleAxis(220*t,Vector3.up)*crankClosed;}
    }
}
