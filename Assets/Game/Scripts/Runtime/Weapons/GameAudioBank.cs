using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Audio
{
    // Shared imported recordings, selected without touching Unity's gameplay RNG.
    public static class GameAudioBank
    {
        private static Dictionary<string,AudioClip> clips;
        private static Dictionary<string,AudioClip> approved;
        public static AudioClip Approved(string name)
        {
            if(approved==null){approved=new Dictionary<string,AudioClip>();foreach(var clip in Resources.LoadAll<AudioClip>("GameAudio_r02"))approved[clip.name]=clip;}
            approved.TryGetValue(name,out var result);return result;
        }
        public static AudioClip WeaponRelease(Edrath.Weapons.WeaponKind kind)=>Approved(WeaponName(kind)+"-release");
        public static AudioClip WeaponContact(Edrath.Weapons.WeaponKind kind)=>Approved(kind==Edrath.Weapons.WeaponKind.Bow?"block":WeaponName(kind)+"-contact");
        private static string WeaponName(Edrath.Weapons.WeaponKind kind)
        {
            switch(kind){case Edrath.Weapons.WeaponKind.Axe:return "axe";case Edrath.Weapons.WeaponKind.Rapier:return "rapier";case Edrath.Weapons.WeaponKind.Bow:return "bow";default:return "staff";}
        }
        public static AudioClip Conversation(int speaker)
        {
            switch(speaker){case 0:return Approved("npc-explorer");case 1:return Approved("npc-apothecary");case 2:return Approved("npc-merchant");default:return Approved("npc-smith");}
        }
        public static AudioClip Cue(string prefix,int variants,int sequence)
        {
            if(clips==null){clips=new Dictionary<string,AudioClip>();foreach(var clip in Resources.LoadAll<AudioClip>("GameAudio_v001"))clips[clip.name]=clip;}
            int index=(sequence%variants+variants)%variants;
            clips.TryGetValue(prefix+"_"+index,out var result);return result;
        }
    }
}
