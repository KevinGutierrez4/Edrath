using Edrath.Persistence;

namespace Edrath.Exploration
{
    // Called by the regional scene adapter after synchronizing actual encounter facts.
    // Looking at a map or possessing an arbitrary inventory material never invokes it.
    public static class VeldrathAtlasProgress
    {
        public static bool Apply(CanonicalVeldrathState facts, ExplorationSession session)
        {
            if (facts == null || session == null) return false;
            facts.Validate();
            if (facts.Regional == null) return false;
            bool changed = false;
            for (int i = 0; i < 3; i++)
                if (facts.Regional.DungeonCompleted(i))
                    changed |= session.RecordDungeonCompletion("veldrath.dungeon." + (i + 1), false);
            if (facts.PreviousDungeonsCompleted == 3 && facts.BossDefeated)
                changed |= session.RecordDungeonCompletion("veldrath.dungeon.4", facts.coreClaimed);
            return changed;
        }
    }
}
