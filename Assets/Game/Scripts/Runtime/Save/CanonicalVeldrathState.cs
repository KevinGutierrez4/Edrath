using System;
using System.IO;
using UnityEngine;

namespace Edrath.Persistence
{
    // Facts only. Inventory, resources, Mandate and rewards retain their existing owners.
    // F9 D1-A preserves legacy slice wins; earlier dungeons still require actual completion.
    [Serializable]
    public sealed class CanonicalVeldrathState
    {
        public const int CurrentVersion = 2;
        public int version = CurrentVersion;
        public bool sliceSanctuaryAccess;
        public int exteriorCleared, sanctuaryCleared, totemMask;
        public int explorerChoice = -1; // -1 uncommitted; 0 obey; 1 help; 2 defy and help
        public bool explorerFreed, informationReceived, memoryRecalled, coreClaimed;
        public int legacyReferenceEncounters;
        public VeldrathRegionalState[] regionalStates = Array.Empty<VeldrathRegionalState>();
        public VeldrathRegionalState Regional => regionalStates != null && regionalStates.Length == 1 ? regionalStates[0] : null;
        public int PreviousDungeonsCompleted => Regional?.CompletedCount ?? 0;
        public bool RegionCompleted => PreviousDungeonsCompleted == 3 && BossDefeated && coreClaimed;
        // Availability only: F9 creates no physical Nivoria content or transition.
        public bool NivoriaUnlocked => RegionCompleted;
        public bool BossDefeated => sanctuaryCleared == 3;
        public bool ExplorerMissionResolved => explorerChoice == 0 || informationReceived;

        public void Validate()
        {
            if (version != CurrentVersion || exteriorCleared < 0 || exteriorCleared > 2 ||
                sanctuaryCleared < 0 || sanctuaryCleared > 3 || totemMask < 0 || totemMask > 7 ||
                explorerChoice < -1 || explorerChoice > 2 || legacyReferenceEncounters < 0 || legacyReferenceEncounters > 5)
                throw new InvalidDataException("Invalid canonical Veldrath progression.");
            if (explorerFreed && explorerChoice < 1 || informationReceived && !explorerFreed ||
                memoryRecalled && (explorerChoice != 2 || !explorerFreed) ||
                sanctuaryCleared == 3 && totemMask != 7 || coreClaimed && !BossDefeated)
                throw new InvalidDataException("Conflicting canonical Veldrath facts.");
            if (regionalStates == null || regionalStates.Length > 1 || regionalStates.Length == 1 && regionalStates[0] == null)
                throw new InvalidDataException("Invalid regional Veldrath envelope.");
            Regional?.Validate();
        }

        public void EnableRegionalCampaign()
        {
            Validate();
            if (Regional == null) regionalStates = new[] { new VeldrathRegionalState() };
        }

        // SaveStore invokes this only while reading old data. It never writes a file.
        public void MigrateLegacySlice()
        {
            if (version != 1) throw new InvalidDataException("Only canonical v1 can migrate as an F7 slice.");
            if (!sliceSanctuaryAccess || regionalStates == null || regionalStates.Length != 0)
                throw new InvalidDataException("Legacy slice cannot contain F9 progression.");
            version = CurrentVersion;
            Validate();
        }

        public CanonicalVeldrathState Copy()
        {
            Validate();
            return JsonUtility.FromJson<CanonicalVeldrathState>(JsonUtility.ToJson(this));
        }
    }
}
