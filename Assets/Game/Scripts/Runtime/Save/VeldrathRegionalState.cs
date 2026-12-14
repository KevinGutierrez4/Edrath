using System;
using System.IO;

namespace Edrath.Persistence
{
    // F9 facts only; inventory, quests, resources and reward claims retain their owners.
    [Serializable]
    public sealed class VeldrathRegionalState
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        // Three local dungeons in GDD order. The existing Sanctuary remains in its F7 fields.
        public int[] clearedEncounters = new int[3];
        public int[] mechanismProgress = new int[3];
        public int secretMask, exteriorEncounterMask, ingredientSourceMask;
        public int airflowMask, airflowTouchedMask;
        public bool sanctuaryMemoryRevealed;
        // Optional routing fact; old F7/F9 saves default to their historical forest exit.
        public bool sanctuaryRegionalEntrance;

        public bool DungeonCompleted(int index) => index >= 0 && index < 3 && clearedEncounters[index] == 3;
        public int CompletedCount
        {
            get { int count = 0; for (int i = 0; i < 3; i++) if (DungeonCompleted(i)) count++; return count; }
        }

        public void Validate()
        {
            if (version != CurrentVersion || clearedEncounters == null || clearedEncounters.Length != 3 ||
                mechanismProgress == null || mechanismProgress.Length != 3 || secretMask < 0 || secretMask > 7 ||
                exteriorEncounterMask < 0 || exteriorEncounterMask > 255 || ingredientSourceMask < 0 || ingredientSourceMask > 7 ||
                airflowMask < 0 || airflowMask > 7 || airflowTouchedMask < 0 || airflowTouchedMask > 7)
                throw new InvalidDataException("Invalid regional Veldrath facts.");
            for (int i = 0; i < 3; i++)
                if (clearedEncounters[i] < 0 || clearedEncounters[i] > 3 || mechanismProgress[i] < 0 || mechanismProgress[i] > 3 ||
                    clearedEncounters[i] == 3 && mechanismProgress[i] != 3)
                    throw new InvalidDataException("Dungeon victory requires its resolved mechanism and guardian encounter.");
            if(mechanismProgress[2]==3&&(airflowMask!=5||airflowTouchedMask!=7))
                throw new InvalidDataException("Resolved pollen mechanism requires all three correctly directed ducts.");
        }
    }
}
