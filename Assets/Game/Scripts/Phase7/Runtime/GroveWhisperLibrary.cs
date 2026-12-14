using System;
using Edrath.Exploration;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Provisional local voices and their equally usable visual alternatives.
    public sealed class GroveWhisperLibrary : ScriptableObject
    {
        [Serializable] public sealed class Hint
        {
            public string Id, Text, VisualAlternative;
            public int Crossing, Route;
            public bool TrueHint;
            public AudioClip Clip;
        }
        public string Provenance;
        public Hint[] Hints = Array.Empty<Hint>();
        public Hint Find(int crossing,int route)=>Array.Find(Hints,h=>h!=null&&h.Crossing==crossing&&h.Route==route);
        public void Validate()
        {
            if(Hints==null||Hints.Length!=6||string.IsNullOrWhiteSpace(Provenance))throw new ArgumentException("Six authored whispers and provenance are required.");
            for(int crossing=0;crossing<3;crossing++)for(int route=0;route<2;route++)
            {
                var hint=Find(crossing,route);
                if(hint==null||Array.FindAll(Hints,h=>h!=null&&h.Crossing==crossing&&h.Route==route).Length!=1||
                    string.IsNullOrWhiteSpace(hint.Id)||string.IsNullOrWhiteSpace(hint.Text)||string.IsNullOrWhiteSpace(hint.VisualAlternative)||
                    hint.Clip==null||hint.Clip.channels!=1||hint.Clip.frequency!=22050||hint.Clip.length<1||hint.Clip.length>10||
                    hint.TrueHint!=(VeldrathDungeonRules.TrueWhisper(crossing)==route))
                    throw new ArgumentException("Missing, duplicated or inconsistent whisper clue.");
            }
        }
    }
}
