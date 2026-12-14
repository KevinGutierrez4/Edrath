using System;
using UnityEngine;

namespace Edrath.Prologue
{
    [Serializable] public sealed class PrologueLine
    {public string id,speaker,text;public AudioClip clip;}
    public sealed class PrologueContent:ScriptableObject
    {
        public PrologueLine[] lines;
        public AudioClip villageBed,ruinsBed,villageScore,ruinsScore,swell,impact,pulse,mechanism,earthStep,stoneStep;
        public RuntimeAnimatorController actingController;
        public Sprite[] contactFrames,standingFrames;
        public Vector2[] markPoints,touchPoints;
        public PrologueLine Line(string id)=>Array.Find(lines,l=>l.id==id);
    }
}
