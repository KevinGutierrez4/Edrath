using System;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed class RegionalUrbanNpcCatalogue:ScriptableObject
    {
        [Serializable]public sealed class Entry
        {
            public string ServiceId,Label;
            public CharacterIdentity Appearance;
            public ActorDirectionalArt Art;
            public float Scale=1,TargetHeight=1.7f;
            public Vector3 PresentationOffset=Vector3.forward*.85f;
        }
        public Entry[] Entries=Array.Empty<Entry>();
        public Entry Find(string id)=>Array.Find(Entries,e=>e.ServiceId==id);
        public void Validate()
        {
            var ids=new System.Collections.Generic.HashSet<string>();
            foreach(var entry in Entries)
            {
                if(entry==null||!ids.Add(entry.ServiceId)||string.IsNullOrWhiteSpace(entry.Label)||entry.Art==null||!entry.Art.Complete||entry.Scale<=0||entry.TargetHeight<1.4f||entry.TargetHeight>2.4f)throw new ArgumentException("Invalid urban NPC identity.");
                entry.Appearance.Validate();if(!entry.Appearance.UsesModules)throw new ArgumentException("Urban NPC requires a complete independent modular identity.");
            }
        }
    }
}
