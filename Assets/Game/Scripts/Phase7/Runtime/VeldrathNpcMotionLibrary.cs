using Edrath.Character;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Additional presentation data, retaining the approved identities and scale catalogue.
    public sealed class VeldrathNpcMotionLibrary:ScriptableObject
    {
        public ActorDirectionalArt[] Idle=new ActorDirectionalArt[9],Walk=new ActorDirectionalArt[9];
        public ActorDirectionalArt For(int npc,bool walking)=>npc>=0&&npc<Idle.Length?(walking&&Walk[npc]!=null?Walk[npc]:Idle[npc]):null;
    }
}
