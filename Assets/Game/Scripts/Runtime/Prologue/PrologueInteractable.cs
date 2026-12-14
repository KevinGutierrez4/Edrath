using UnityEngine;
using Edrath.Exploration;

namespace Edrath.Prologue
{
    public enum PrologueInteractionKind { Inscription, Mechanism }
    public sealed class PrologueInteractable:MonoBehaviour,ICampaignInteraction
    {
        [SerializeField] PrologueInteractionDirector director;
        [SerializeField] Transform anchor,approach;
        [SerializeField] Renderer highlight;
        [SerializeField] PrologueInteractionKind kind;
        [SerializeField] int index;
        MaterialPropertyBlock block;
        public PrologueInteractionKind Kind=>kind;
        public int Index=>index;
        public Transform Anchor=>anchor;
        public Transform Approach=>approach;
        public string RegionHeading=>null;
        public string Prompt=>director==null?null:kind==PrologueInteractionKind.Mechanism?(director.MechanismActivated?null:"Accionar mecanismo"):(director.HasExamined(index)?null:"Examinar inscripción");
        public void Configure(PrologueInteractionDirector owner,Transform at,Transform nearby,Renderer accent,PrologueInteractionKind type,int id)
        {director=owner;anchor=at;approach=nearby;highlight=accent;kind=type;index=id;}
        public bool TryInteract()
        {
            if(director==null||!director.CanUse(this))return false;
            if(kind==PrologueInteractionKind.Mechanism)return director.ActivateMechanism(this);
            return director.Examine(this,index);
        }
        public void PresentSelection(bool selected)
        {
            if(highlight==null)return;block??=new MaterialPropertyBlock();highlight.GetPropertyBlock(block);
            float strength=selected?.9f:director!=null&&kind==PrologueInteractionKind.Inscription&&director.HasExamined(index)?.2f:.035f;
            block.SetColor("_EmissionColor",new Color(.28f,.52f,.43f)*strength);highlight.SetPropertyBlock(block);
        }
    }
}
