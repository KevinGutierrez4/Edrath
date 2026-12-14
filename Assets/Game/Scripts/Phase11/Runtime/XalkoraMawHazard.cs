using Edrath.Character;
using UnityEngine;
namespace Edrath.Xalkora
{
    // One advertised closing bite per cycle. Damage goes through existing defenses and dodge i-frames.
    public sealed class XalkoraMawHazard:MonoBehaviour
    {
        XalkoraFrontier frontier;int index,hitCycle=-1,warnedCycle=-1;ParticleSystem breath;
        public int Offers{get;private set;}
        public void Initialize(int node){index=node;frontier=FindAnyObjectByType<XalkoraFrontier>();breath=GetComponentInChildren<ParticleSystem>();}
        void Update()
        {
            if(frontier==null||!frontier.CombatActive||frontier.LiveState.dungeon!=0||(frontier.LiveState.baitMask&(1<<index))!=0)return;
            float clock=Time.time+index*1.1f,phase=Mathf.Repeat(clock,5);int cycle=Mathf.FloorToInt(clock/5);
            if(phase>=2.4f&&warnedCycle!=cycle){warnedCycle=cycle;breath?.Emit(45);}
            if(phase<3.05f||phase>=3.35f||hitCycle==cycle)return;hitCycle=cycle;
            if(Vector3.ProjectOnPlane(frontier.transform.position-transform.position,Vector3.up).sqrMagnitude>4.41f)return;
            Offers++;var delta=Vector3.ProjectOnPlane(frontier.transform.position-transform.position,Vector3.up).normalized;
            frontier.GetComponent<CharacterVitals>().Receive(new DamageHit(13,gameObject,2,0xEC00000000000000UL+(ulong)cycle*3+(ulong)index,delta,frontier.transform.position,0,DamageKind.Physical|DamageKind.Trap,.12f));
        }
    }
}
