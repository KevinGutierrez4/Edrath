using System;
using Edrath.Character;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Enemies
{
    [Flags] public enum PlayerCombatCue { None=0,Basic=1,Strong=2,Special=4,Dodge=8,Parry=16,Charge=32,WeaponSwitch=64,Vulnerable=128,Guard=256,Ranged=512 }
    public struct EnemyCombatObservation
    {
        public PlayerCombatCue Cue;
        public WeaponKind Weapon;
        public bool Poisoned,Valid;
        public float SeenAt,ConfirmedAt;
        public uint Revision;
        public bool Has(PlayerCombatCue cue)=>Valid&&(Cue&cue)!=0;
    }

    // Owned by perception. It samples only after the existing sight query succeeds.
    internal sealed class EnemyCombatObserver
    {
        CharacterActions actions;WeaponCombat combat;CombatStatusReceiver status;
        bool baseline,pending;float pendingAt,lastSeen;
        ulong attack;int dodges,parries;WeaponKind weapon;CharacterAction action;PlayerCombatCue lastCue;bool poison;
        EnemyCombatObservation queued,confirmed;
        public void Bind(CharacterVitals target)
        {
            actions=target!=null?target.GetComponent<CharacterActions>():null;combat=target!=null?target.GetComponent<WeaponCombat>():null;status=target!=null?target.GetComponent<CombatStatusReceiver>():null;Clear();
        }
        public void Clear(){baseline=pending=false;confirmed=default;lastSeen=float.NegativeInfinity;}
        public void LostSight(){baseline=pending=false;}
        public EnemyCombatObservation Read(bool visible,float now,float memory)=>visible&&now-lastSeen<=memory?confirmed:default;
        public void Sample(float now,float delay)
        {
            if(actions==null||combat==null)return;
            var cue=PlayerCombatCue.None;var state=actions.Action;
            if(combat.IsCharging)cue|=PlayerCombatCue.Charge;
            else if(combat.ActiveAttack)cue|=combat.Move==WeaponMove.Basic?PlayerCombatCue.Basic:combat.Move==WeaponMove.Strong?PlayerCombatCue.Strong:PlayerCombatCue.Special;
            if(state==CharacterAction.Dodge||(baseline&&actions.DodgeCount!=dodges))cue|=PlayerCombatCue.Dodge;
            if(baseline&&combat.Parries!=parries)cue|=PlayerCombatCue.Parry;
            if(baseline&&combat.Equipped!=weapon)cue|=PlayerCombatCue.WeaponSwitch;
            if(state==CharacterAction.Hurt)cue|=PlayerCombatCue.Vulnerable;
            if(combat.Blocking)cue|=PlayerCombatCue.Guard;
            if((cue&(PlayerCombatCue.Basic|PlayerCombatCue.Strong|PlayerCombatCue.Special|PlayerCombatCue.Charge))!=0&&(combat.Equipped==WeaponKind.Staff||combat.Equipped==WeaponKind.Bow))cue|=PlayerCombatCue.Ranged;
            bool poisoned=status!=null&&status.Poisoned;
            bool changed=!baseline||combat.AttackId!=attack||actions.DodgeCount!=dodges||combat.Parries!=parries||combat.Equipped!=weapon||state!=action||cue!=lastCue||poisoned!=poison;
            // Short actions may finish before reaction completes. Keep the event, never peek backwards through cover.
            if((changed&&(!pending||Priority(cue)>Priority(queued.Cue)))||(!pending&&confirmed.Valid&&cue!=confirmed.Cue&&now-confirmed.ConfirmedAt>=delay))
            {queued=new EnemyCombatObservation{Cue=cue,Weapon=combat.Equipped,Poisoned=status!=null&&status.Poisoned,SeenAt=now};pendingAt=now;pending=true;}
            if(pending&&now-pendingAt>=delay)
            {queued.Valid=true;queued.ConfirmedAt=now;queued.Revision=confirmed.Revision+1;confirmed=queued;lastSeen=now;pending=false;}
            if(confirmed.Valid&&cue==confirmed.Cue&&combat.Equipped==confirmed.Weapon)lastSeen=now;
            baseline=true;attack=combat.AttackId;dodges=actions.DodgeCount;parries=combat.Parries;weapon=combat.Equipped;action=state;lastCue=cue;poison=poisoned;
        }
        static int Priority(PlayerCombatCue cue)=>(cue&(PlayerCombatCue.Parry|PlayerCombatCue.Dodge))!=0?3:(cue&(PlayerCombatCue.Strong|PlayerCombatCue.Special|PlayerCombatCue.Charge|PlayerCombatCue.Vulnerable))!=0?2:cue!=PlayerCombatCue.None&&cue!=PlayerCombatCue.Guard?1:0;
    }
}
