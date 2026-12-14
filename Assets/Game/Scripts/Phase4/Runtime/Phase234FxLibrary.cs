using UnityEngine;
namespace Edrath.Enemies
{
    public sealed class Phase234FxLibrary:ScriptableObject
    {
        public CombatFxLibrary.Entry[] Entries;
        public const string Dodge="edrath.phase2.dodge",Landing="edrath.phase2.landing",Charge="edrath.phase3.charge",Trail="edrath.phase3.magic-trail",Heal="edrath.phase4.heal-confirmed",Item="edrath.phase6.item-use",Scroll="edrath.phase6.scroll-use";
        public const string HealArea="edrath.phase6.heal-area";
    }
}
