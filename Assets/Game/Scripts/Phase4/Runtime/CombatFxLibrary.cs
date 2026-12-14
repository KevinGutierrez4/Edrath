using System;
using UnityEngine;

namespace Edrath.Enemies
{
    [CreateAssetMenu(menuName="Edrath/Combat/Approved effects")]
    public sealed class CombatFxLibrary:ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string Id,Title,PrefabSha256;
            public GameObject Prefab;
            public float EmissionSeconds;
        }
        public string ApprovalEvidence;
        public Entry[] Entries;
        public int InstanceLimit=12,ParticleLimit=256,PerFrameLimit=5;
        public Entry Find(string id)=>Array.Find(Entries,e=>e.Id==id);
        public void Validate()
        {
            if(Entries==null||Entries.Length!=20||string.IsNullOrEmpty(ApprovalEvidence))throw new InvalidOperationException("Twenty explicitly approved effects required.");
            var ids=new System.Collections.Generic.HashSet<string>();
            foreach(var e in Entries)if(e==null||e.Prefab==null||!ids.Add(e.Id)||e.EmissionSeconds<=0||string.IsNullOrEmpty(e.PrefabSha256))throw new InvalidOperationException("Invalid approved combat effect.");
            if(InstanceLimit<1||ParticleLimit<1||PerFrameLimit<1)throw new InvalidOperationException("Bounded feedback required.");
        }
    }
    public static class CombatFxIds
    {
        public const string Block="0c2509361b13505428ce788b7f846686",Parry="6718dc24203da53468af9ada8fef7d6d",Forge="798157bad7358b04499c9d71cd3c0d9b",Precise="b85d21f3b8fed714bacf0c4fd50fa512",Poison="bbeeb0ddc21369746aaaae5c5c1c09cf",Residue="effb650189dc5714e9e9801b1cfb3991",Burst="3ef3ae421f71c5c4e97fe12dc2fc6312",Dust="9fe8f8b3288e45a44af36ff8aa04486e",Critical="59a35ab9f68edff40b6e5332bed330f5",Thrust="5c755f9bc5253ea418e919994537dcc7",Iron="265d3a5ba69981a4698ceabcedf368b0",Ash="4bda94453d2ca7444a0fff05b2d425f5",Runes="a71be3e7990efb040a07565c43cbb198",Motes="3801a320e9ae1bf44a14efa194c86c3f",Seal="6398d43fe79ea0140913dc5530c646af",Ember="3ed0d324122d7b24eaec75c55c74aafc",Frost="6f34ef0d986e9db4199cf75805f79753",Souls="b5c8ca7ed10b61e499cce8ec3b6e2e4c",Discharge="bbf9e36a48d6c5648a13889afab076fd",Arrow="83036083a4ebcd34f98131bd3cf6f4d2";
    }
}
