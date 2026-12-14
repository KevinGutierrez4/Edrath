using System;

namespace Edrath.Persistence
{
    [Serializable]
    public sealed class SaveData
    {
        public bool firstDeathHeard;
        // v4 protects persistent difficulty/full-look semantics from older executables.
        public const int CurrentVersion = 4;
        public Edrath.Progression.CampaignDifficulty difficulty;
        public bool absoluteUnlocked;
        public string campaignCompletionReceipt;
        public int schemaVersion;
        public Edrath.Learning.PlayerLearningSaveState[] learningStates;
        public Edrath.Learning.PlayerLearningSaveState learning {get=>learningStates!=null&&learningStates.Length==1?learningStates[0]:null;set=>learningStates=value==null?Array.Empty<Edrath.Learning.PlayerLearningSaveState>():new[]{value};}
        public Edrath.Prologue.PrologueSaveState[] prologueStates;
        public Edrath.Prologue.PrologueSaveState prologue {get=>prologueStates!=null&&prologueStates.Length==1?prologueStates[0]:null;set=>prologueStates=value==null?Array.Empty<Edrath.Prologue.PrologueSaveState>():new[]{value};}
        // Optional regional envelope: older campaigns begin with no Ignaroth progress.
        public Edrath.Exploration.IgnarothState[] ignarothStates;
        public Edrath.Exploration.IgnarothState ignaroth {get=>ignarothStates!=null&&ignarothStates.Length==1?ignarothStates[0]:null;set=>ignarothStates=value==null?Array.Empty<Edrath.Exploration.IgnarothState>():new[]{value};}
        public Edrath.Exploration.NivoriaState[] nivoriaStates;
        public Edrath.Exploration.NivoriaState nivoria {get=>nivoriaStates!=null&&nivoriaStates.Length==1?nivoriaStates[0]:null;set=>nivoriaStates=value==null?Array.Empty<Edrath.Exploration.NivoriaState>():new[]{value};}
        public string sceneId;
        public string restPointId;
        // v2 is intentionally not writable by old v1 builds: they must not silently
        // discard dungeon/NPC progress. Legacy v1 is upgraded in memory by SaveStore.
        public CanonicalVeldrathState[] canonicalVeldrathStates;
        public CanonicalVeldrathState canonicalVeldrath
        {
            get => canonicalVeldrathStates != null && canonicalVeldrathStates.Length == 1 ? canonicalVeldrathStates[0] : null;
            set => canonicalVeldrathStates = value == null ? Array.Empty<CanonicalVeldrathState>() : new[] { value };
        }
        // Additive optional v1 field: existing saves load the approved default identity.
        public Edrath.Character.CharacterIdentity character;
        public Edrath.Weapons.WeaponSaveState weapons;
        public Edrath.Inventory.InventorySaveState[] inventoryStates;
        public ReferenceWorldState[] referenceWorldStates;
        public Edrath.Exploration.ExplorationSaveState[] explorationStates;
        public Edrath.Exploration.ExplorationSaveState exploration {get=>explorationStates!=null&&explorationStates.Length==1?explorationStates[0]:null;set=>explorationStates=value==null?Array.Empty<Edrath.Exploration.ExplorationSaveState>():new[]{value};}
        public ReferenceWorldState referenceWorld {get=>referenceWorldStates!=null&&referenceWorldStates.Length==1?referenceWorldStates[0]:null;set=>referenceWorldStates=value==null?Array.Empty<ReferenceWorldState>():new[]{value};}
        public Edrath.Inventory.InventorySaveState inventory { get => inventoryStates != null && inventoryStates.Length == 1 ? inventoryStates[0] : null; set => inventoryStates = value == null ? Array.Empty<Edrath.Inventory.InventorySaveState>() : new[]{value}; }
        // Optional additive v1 fields. Old saves have no curse; the nested format is independently versioned.
        // Zero/one arrays preserve optionality: JsonUtility materializes null inline classes.
        public Edrath.Mandate.MandateSaveState[] mandateStates;
        public Edrath.Character.CharacterResourceSnapshot[] mandateResourceStates;
        public Edrath.Mandate.MandateSaveState mandate { get => mandateStates != null && mandateStates.Length == 1 ? mandateStates[0] : null; set => mandateStates = value == null ? Array.Empty<Edrath.Mandate.MandateSaveState>() : new[]{value}; }
        public Edrath.Character.CharacterResourceSnapshot mandateResources { get => mandateResourceStates != null && mandateResourceStates.Length == 1 ? mandateResourceStates[0] : null; set => mandateResourceStates = value == null ? Array.Empty<Edrath.Character.CharacterResourceSnapshot>() : new[]{value}; }
        public static SaveData AtRestPoint(string scene, string restPoint) => new SaveData
            { schemaVersion = CurrentVersion, sceneId = scene, restPointId = restPoint };
    }

    public enum SaveLoadStatus { NotFound, Loaded, BackupRecovered, Invalid, UnsupportedVersion }

    public readonly struct SaveLoadResult
    {
        public readonly SaveLoadStatus Status;
        public readonly SaveData Data;
        public readonly string Detail;
        public bool Success => Status == SaveLoadStatus.Loaded || Status == SaveLoadStatus.BackupRecovered;
        public SaveLoadResult(SaveLoadStatus status, SaveData data = null, string detail = null)
        { Status = status; Data = data; Detail = detail; }
    }
}
