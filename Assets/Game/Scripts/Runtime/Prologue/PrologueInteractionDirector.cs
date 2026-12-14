using System;
using Edrath.InputSystem;
using UnityEngine;

namespace Edrath.Prologue
{
    [Serializable] public sealed class PrologueExplorationFacts
    {
        public int version=1,examinedMask;
        public bool mechanismActivated;
        public PrologueExplorationFacts Copy()
        {
            if(version<0||version>1)throw new ArgumentException("Unsupported prologue facts version");
            return new PrologueExplorationFacts{version=1,examinedMask=examinedMask&127,mechanismActivated=mechanismActivated};
        }
    }
    [DefaultExecutionOrder(500)]
    public sealed class PrologueInteractionDirector:MonoBehaviour
    {
        [SerializeField] PrologueExplorationBinding binding;
        [SerializeField] PrologueMechanicalGate gate;
        [SerializeField] PrologueInteractable[] targets;
        [SerializeField] PrologueExplorationFacts facts=new PrologueExplorationFacts();
        float nextScan;bool queued;
        public PrologueInteractable Selected{get;private set;}
        public PrologueInteractable[] Targets=>targets;
        public PrologueMechanicalGate Gate=>gate;
        public PrologueExplorationBinding Binding=>binding;
        public string LastObservation{get;private set;}="";
        public float ObservationTime{get;private set;}
        public int Interactions{get;private set;}
        public bool MechanismActivated=>facts.mechanismActivated;
        public bool CanControl=>binding!=null&&binding.Ready&&binding.Player.isActiveAndEnabled&&!binding.Player.InputSuspended&&!binding.Input.GameplayBlocked&&Time.timeScale>0;
        public void Configure(PrologueExplorationBinding player,PrologueMechanicalGate door,PrologueInteractable[] nodes)
        {binding=player;gate=door;targets=nodes;facts=new PrologueExplorationFacts();}
        void Start(){gate.Snap(facts.mechanismActivated);Rescan();}
        public bool HasExamined(int index)=>index>=0&&index<7&&(facts.examinedMask&(1<<index))!=0;
        public PrologueExplorationFacts CaptureFacts()=>facts.Copy();
        public void RestoreFacts(PrologueExplorationFacts value)
        {var restored=(value??throw new ArgumentNullException(nameof(value))).Copy();facts=restored;queued=false;gate.Snap(facts.mechanismActivated);Rescan();}
        void Update()
        {
            if(binding==null||!binding.Ready)return;
            bool pressed=(binding.Input.ConsumeInterfacePressed()&InputCommand.Interact)!=0;
            if(!CanControl){queued=false;Select(null);return;}
            if(Time.unscaledTime>=nextScan){nextScan=Time.unscaledTime+.1f;Rescan();}
            if(pressed)QueueInteraction();
        }
        void FixedUpdate()
        {if(!queued)return;queued=false;if(!CanControl)return;Rescan();if(Selected!=null&&Selected.TryInteract())Interactions++;}
        public void QueueInteraction(){if(CanControl&&Selected!=null)queued=true;}
        public bool CanUse(PrologueInteractable target)=>CanControl&&target==Selected&&Reach(target,true);
        public static Vector3 FocusPoint(PrologueInteractable target)
        {
            if(target.Kind!=PrologueInteractionKind.Mechanism)return target.Anchor.position;
            var point=target.transform.position;
            point.y=Mathf.Max(point.y+.58f,target.Anchor.position.y+.45f);
            return point;
        }
        bool Reach(PrologueInteractable target,bool retained)
        {
            if(target==null||!target.isActiveAndEnabled||target.Anchor==null||target.Prompt==null)return false;
            var actor=binding.Player.transform;var delta=FocusPoint(target)-actor.position;float y=delta.y;delta.y=0;
            if(delta.sqrMagnitude>Mathf.Pow(retained?2.875f:2.5f,2)||Mathf.Abs(y)>2.3f)return false;
            bool atCrank=target.Kind==PrologueInteractionKind.Mechanism && delta.sqrMagnitude<=2.1f*2.1f;
            if(!atCrank&&delta.sqrMagnitude>.01f&&Vector3.Dot(actor.forward,delta.normalized)<(retained?.17f:.42f))return false;
            int blockers=binding.Player.Settings.GroundLayers&~(1<<actor.gameObject.layer);
            return !Physics.Linecast(actor.position+Vector3.up*1.45f,FocusPoint(target),blockers,QueryTriggerInteraction.Ignore);
        }
        float Score(PrologueInteractable target)
        {var delta=FocusPoint(target)-binding.Player.transform.position;delta.y=0;return delta.magnitude+(1-Vector3.Dot(binding.Player.transform.forward,delta.normalized))*.45f;}
        public void Rescan()
        {
            if(!CanControl){Select(null);return;}
            PrologueInteractable best=Reach(Selected,true)?Selected:null;float score=best!=null?Score(best):float.PositiveInfinity;
            foreach(var target in targets)
            {if(target==best||!Reach(target,false))continue;float candidate=Score(target);if(candidate<score-.15f){best=target;score=candidate;}}
            Select(best);
        }
        void Select(PrologueInteractable value)
        {if(Selected==value)return;if(Selected!=null)Selected.PresentSelection(false);Selected=value;if(value!=null)value.PresentSelection(true);}
        public bool Examine(PrologueInteractable node,int index)
        {
            if(!CanUse(node)||node.Kind!=PrologueInteractionKind.Inscription||index<0||index>6)return false;
            facts.examinedMask|=1<<index;Notice("Los surcos están desgastados. El símbolo aún se distingue en la piedra.");node.PresentSelection(true);return true;
        }
        public bool ActivateMechanism(PrologueInteractable node)
        {
            if(!CanUse(node)||node.Kind!=PrologueInteractionKind.Mechanism||facts.mechanismActivated||!gate.TryOpen())return false;
            facts.mechanismActivated=true;Notice("El contrapeso comienza a descender. La puerta se eleva.");Rescan();return true;
        }
        void Notice(string text){LastObservation=text;ObservationTime=Time.time;}
        void OnDisable(){queued=false;Select(null);}
    }
}
