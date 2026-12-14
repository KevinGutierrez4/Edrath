using System;
using Edrath.Persistence;

namespace Edrath.Exploration
{
    // Deterministic mechanisms. Scene adapters own proximity, combat locks and their presentation.
    public static class VeldrathDungeonRules
    {
        static readonly int[] RootOrder = {0, 2, 1};
        static readonly int[] TrueWhispers = {1, 0, 1};
        public static int MuralTotem(int step) => step >= 0 && step < 3 ? RootOrder[step] : -1;
        public static int TrueWhisper(int crossing) => crossing >= 0 && crossing < 3 ? TrueWhispers[crossing] : -1;

        public static bool ActivateRootTotem(VeldrathRegionalState facts, int totem)
        {
            facts.Validate();
            if (totem < 0 || totem > 2 || facts.clearedEncounters[0] < 1 || facts.mechanismProgress[0] == 3) return false;
            int step = facts.mechanismProgress[0];
            bool correct = RootOrder[step] == totem;
            facts.mechanismProgress[0] = correct ? step + 1 : 0;
            return correct;
        }

        public static bool FollowWhisper(VeldrathRegionalState facts, int crossing, int route)
        {
            facts.Validate();
            if (crossing < 0 || crossing > 2 || route < 0 || route > 1 || facts.clearedEncounters[1] < 1 ||
                facts.mechanismProgress[1] != crossing || TrueWhispers[crossing] != route) return false;
            facts.mechanismProgress[1]++;
            return true;
        }

        public static bool RedirectAir(VeldrathRegionalState facts, int valve, bool towardExtraction)
        {
            facts.Validate();
            if (valve < 0 || valve > 2 || facts.clearedEncounters[2] < 1 || facts.mechanismProgress[2] == 3) return false;
            int bit = 1 << valve;
            facts.airflowTouchedMask |= bit;
            facts.airflowMask = towardExtraction ? facts.airflowMask | bit : facts.airflowMask & ~bit;
            int correct = 0;
            for (int i = 0; i < 3; i++)
                if ((facts.airflowTouchedMask & (1 << i)) != 0 && (facts.airflowMask & (1 << i)) == (5 & (1 << i))) correct++;
            facts.mechanismProgress[2] = correct;
            return true;
        }

        // Entrance/return refuges (sector 0) are always safe. Each inner sector has its own duct.
        public static bool PollenSectorToxic(VeldrathRegionalState facts, int sector)
        {
            if (sector <= 0) return false;
            if (sector > 3) throw new ArgumentOutOfRangeException(nameof(sector));
            int bit = 1 << (sector - 1);
            return (facts.airflowTouchedMask & bit) == 0 || (facts.airflowMask & bit) != (5 & bit);
        }
    }
}
