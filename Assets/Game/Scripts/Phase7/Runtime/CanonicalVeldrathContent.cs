using Edrath.Character;
using Edrath.Enemies;
using UnityEngine;
namespace Edrath.Veldrath
{
    public sealed class CanonicalVeldrathContent : ScriptableObject
    {
        public ActorDirectionalArt Explorer;
        public float ExplorerVisualScale=.75f;
        public EnemyDefinition Wolf,BarkGuardian,Deer;
        public Material Stone,Bark,Sap;
        // Explicit opt-out for the preserved historical reference harness, never a normal-player setting.
        public static bool UseHistoricalReferenceHarness;
        public static CanonicalVeldrathContent Active => UseHistoricalReferenceHarness?null:Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");
        public void Validate()
        {
            if(Explorer==null||!Explorer.Complete||Wolf==null||BarkGuardian==null||Deer==null)throw new System.ArgumentException("Canonical F7 art/profiles required.");
            Wolf.Validate();BarkGuardian.Validate();Deer.Validate();
            if(Wolf.PrototypeOnly||BarkGuardian.PrototypeOnly||Deer.PrototypeOnly||Deer.Role!=EnemyRole.Boss)throw new System.ArgumentException("Canonical definitions must be distinct from trial profiles.");
        }
    }
}
