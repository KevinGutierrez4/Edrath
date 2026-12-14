using UnityEngine;
namespace Edrath.Character
{
    // Authored sprite assets, independent of the protagonist's Animator and importer metadata.
    public sealed class ActorDirectionalArt : ScriptableObject
    {
        public string SourceId;
        public Sprite[] Frames = new Sprite[64];
        public Sprite Frame(int pose,int direction) => Frames[Mathf.Clamp(pose,0,7)*8+((direction%8+8)%8)];
        public bool Complete { get { if(Frames==null||Frames.Length!=64)return false;foreach(var s in Frames)if(s==null)return false;return true; } }
    }
}
