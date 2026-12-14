using System;
using Edrath.Enemies;
using Edrath.Mandate;
using UnityEngine;

namespace Edrath.Phase5
{
    // Own candidate art collection, never an approval of or replacement for Cartoon FX.
    [CreateAssetMenu(menuName="Edrath/Mandate/Curse particle candidates")]
    public sealed class CurseParticleLibrary:ScriptableObject
    {
        public const string ActivationId="edrath.phase5.curse.activation";
        public const string ExpiryId="edrath.phase5.curse.expiry";
        public const string MitigationId="edrath.phase5.curse.mitigation";
        public string ArtStatus="Candidate - human review pending";
        public CombatFxLibrary.Entry[] Entries;
        public static string Id(CurseTransitionKind kind)=>kind==CurseTransitionKind.Activated?ActivationId:kind==CurseTransitionKind.Expired?ExpiryId:MitigationId;
        public void Validate()
        {
            if(Entries==null||Entries.Length!=3)throw new InvalidOperationException("Three authored C1/C2 effects required.");
            foreach(CurseTransitionKind kind in Enum.GetValues(typeof(CurseTransitionKind)))
            {
                string id=Id(kind);var entry=Array.Find(Entries,e=>e!=null&&e.Id==id);
                if(entry==null||entry.Prefab==null||entry.EmissionSeconds<=0||string.IsNullOrEmpty(entry.PrefabSha256))throw new InvalidOperationException("Incomplete authored curse particle collection.");
            }
        }
    }
}
