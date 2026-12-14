using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Edrath.Persistence
{
    public sealed class SaveStore
    {
        public static event Action<SaveStore,SaveData> PreparingSave;
        public static event Action<SaveStore,SaveData> Saved;
        private readonly object sync = new object();
        public string FilePath { get; }
        public string BackupPath => FilePath + ".bak";
        public SaveStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("Save path required.", nameof(filePath));
            FilePath = Path.GetFullPath(filePath);
        }

        public SaveLoadResult Load()
        {
            lock (sync)
            {
                var main = Read(FilePath);
                if (main.Success || main.Status == SaveLoadStatus.UnsupportedVersion) return main;
                var backup = Read(BackupPath);
                if (backup.Success) return new SaveLoadResult(SaveLoadStatus.BackupRecovered, backup.Data, main.Detail);
                return main;
            }
        }

        public void Save(SaveData data)
        {
            lock (sync)
            {
                PreparingSave?.Invoke(this,data);
                Validate(data);
                bool exists = File.Exists(FilePath);
                if (exists && !Read(FilePath).Success)
                    throw new InvalidDataException("Existing save is invalid or belongs to another version; it will not be overwritten.");
                // Snapshot before any disk write; callers cannot mutate the serialized values mid-write.
                string json = JsonUtility.ToJson(data, true);
                var snapshot = JsonUtility.FromJson<SaveData>(json);
                Validate(snapshot);
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string temporary = FilePath + ".tmp";
                byte[] bytes = new UTF8Encoding(false).GetBytes(json);
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                var verified = Read(temporary);
                if (!verified.Success || verified.Data.sceneId != snapshot.sceneId || verified.Data.restPointId != snapshot.restPointId || JsonUtility.ToJson(verified.Data, true) != json)
                    throw new InvalidDataException("Temporary save failed validation; previous save remains untouched.");
                if (exists) File.Replace(temporary, FilePath, BackupPath);
                else File.Move(temporary, FilePath);
                Saved?.Invoke(this,snapshot);
            }
        }

        private static SaveLoadResult Read(string path)
        {
            if (!File.Exists(path)) return new SaveLoadResult(SaveLoadStatus.NotFound);
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path, Encoding.UTF8));
                if (data != null && data.schemaVersion == 1)
                {
                    // Frozen v1 had no canonicalVeldrathStates. Read-only migration:
                    // never rewrite a user's checkpoint merely because Continue reads it.
                    if (data.canonicalVeldrathStates != null && data.canonicalVeldrathStates.Length != 0)
                        return new SaveLoadResult(SaveLoadStatus.UnsupportedVersion, null, "v1 cannot contain v2 narrative progress.");
                    data.schemaVersion = SaveData.CurrentVersion;
                }
                // Additive v2 -> v3 migration is in memory; merely loading never rewrites disk.
                if(data!=null&&(data.schemaVersion==2||data.schemaVersion==3))data.schemaVersion=SaveData.CurrentVersion;
                if (data != null && data.schemaVersion > 0 && data.schemaVersion != SaveData.CurrentVersion)
                    return new SaveLoadResult(SaveLoadStatus.UnsupportedVersion, null, "Unsupported schema version.");
                if (data?.mandate != null && data.mandate.version != Edrath.Mandate.MandateSaveState.CurrentVersion)
                    return new SaveLoadResult(SaveLoadStatus.UnsupportedVersion, null, "Unsupported Mandate version.");
                if (data?.inventory != null && data.inventory.version != Edrath.Inventory.InventorySaveState.CurrentVersion)
                    return new SaveLoadResult(SaveLoadStatus.UnsupportedVersion, null, "Unsupported inventory version.");
                if(data?.referenceWorld!=null&&data.referenceWorld.version!=ReferenceWorldState.CurrentVersion)
                    return new SaveLoadResult(SaveLoadStatus.UnsupportedVersion,null,"Unsupported reference-world version.");
                if(data?.exploration!=null&&data.exploration.version!=Edrath.Exploration.ExplorationSaveState.CurrentVersion)
                    return new SaveLoadResult(SaveLoadStatus.UnsupportedVersion,null,"Unsupported exploration version.");
                if(data?.canonicalVeldrath!=null&&data.canonicalVeldrath.version==1)
                    data.canonicalVeldrath.MigrateLegacySlice();
                if(data?.canonicalVeldrath!=null&&data.canonicalVeldrath.version!=CanonicalVeldrathState.CurrentVersion)
                    return new SaveLoadResult(SaveLoadStatus.UnsupportedVersion,null,"Unsupported canonical Veldrath version.");
                if(data?.canonicalVeldrath?.Regional!=null&&data.canonicalVeldrath.Regional.version!=VeldrathRegionalState.CurrentVersion)
                    return new SaveLoadResult(SaveLoadStatus.UnsupportedVersion,null,"Unsupported regional Veldrath version.");
                if(data?.nivoria!=null&&data.nivoria.version!=1)return new SaveLoadResult(SaveLoadStatus.UnsupportedVersion,null,"Unsupported Nivoria version");
                Validate(data);
                return new SaveLoadResult(SaveLoadStatus.Loaded, data);
            }
            catch (Exception error) when (error is ArgumentException || error is IOException || error is InvalidDataException || error is UnauthorizedAccessException)
            { return new SaveLoadResult(SaveLoadStatus.Invalid, null, error.Message); }
        }

        private static void Validate(SaveData data)
        {
            if (data == null || data.schemaVersion != SaveData.CurrentVersion ||
                string.IsNullOrWhiteSpace(data.sceneId) || string.IsNullOrWhiteSpace(data.restPointId))
                throw new InvalidDataException("Save must contain a supported version, scene id and rest point id.");
            Edrath.Progression.CampaignChallenge.Validate(data.difficulty);
            if(data.absoluteUnlocked&&(data.sceneId!="challenge-profile"||string.IsNullOrWhiteSpace(data.campaignCompletionReceipt)))throw new InvalidDataException("Invalid completion profile");
            data.character?.Validate();
            if(data.learningStates!=null&&(data.learningStates.Length>1||data.learningStates.Length==1&&data.learningStates[0]==null))throw new InvalidDataException("Invalid learning envelope");
            data.learning?.Validate();
            if(data.prologueStates!=null&&(data.prologueStates.Length>1||data.prologueStates.Length==1&&data.prologueStates[0]==null))throw new InvalidDataException("Invalid prologue envelope");
            data.prologue?.Validate();
            if(data.prologue?.stage==2&&data.mandate?.fragmentReceived!=true)throw new InvalidDataException("Completed prologue requires the acquired Fragment");
            if(data.sceneId=="prologue-ruins"&&(data.prologue==null||data.prologue.stage>1||data.restPointId!="prologue-exploration"))throw new InvalidDataException("Invalid prologue scene checkpoint");
            if(data.nivoriaStates!=null&&(data.nivoriaStates.Length>1||data.nivoriaStates.Length==1&&data.nivoriaStates[0]==null))throw new InvalidDataException("Invalid Nivoria envelope");
            data.nivoria?.Validate(data.canonicalVeldrath);
            if(data.nivoria?.inside==true&&data.sceneId!=Edrath.Core.PhaseSevenScenes.ReferenceId)throw new InvalidDataException("Nivoria frontier checkpoint requires the cumulative exterior scene");
            if (data.canonicalVeldrathStates != null && (data.canonicalVeldrathStates.Length > 1 ||
                data.canonicalVeldrathStates.Length == 1 && data.canonicalVeldrathStates[0] == null))
                throw new InvalidDataException("Invalid canonical Veldrath envelope.");
            data.canonicalVeldrath?.Validate();
            if(data.canonicalVeldrath!=null)
            {
                var facts=data.canonicalVeldrath;
                if(data.referenceWorld!=null&&(data.sceneId==Edrath.Core.PhaseSevenScenes.ReferenceId&&data.referenceWorld.completedEncounters!=facts.exteriorCleared||data.sceneId==Edrath.Core.PhaseSevenScenes.SanctuaryId&&data.referenceWorld.completedEncounters!=facts.sanctuaryCleared))throw new InvalidDataException("Canonical encounter checkpoint conflicts with scene facts.");
                int dungeon=Edrath.Core.PhaseSevenScenes.LocalDungeonIndex(data.sceneId);
                if(dungeon>=0&&(facts.Regional==null||data.referenceWorld==null||data.referenceWorld.completedEncounters!=facts.Regional.clearedEncounters[dungeon]))
                    throw new InvalidDataException("Regional dungeon checkpoint conflicts with its actual encounter facts.");
                bool core=data.inventory!=null&&Array.Exists(data.inventory.items,p=>p!=null&&p.id=="quest.nucleus_sap"&&p.count==1)&&Array.IndexOf(data.inventory.claimedRewards,"campaign:f7:ciervo:sap-core")>=0;
                if(facts.coreClaimed!=core)throw new InvalidDataException("Canonical sap core fact must match the unique protected inventory reward.");
            }
            data.weapons?.Validate();
            if(data.inventoryStates!=null&&(data.inventoryStates.Length>1||data.inventoryStates.Length==1&&data.inventoryStates[0]==null))
                throw new InvalidDataException("Invalid optional inventory envelope.");
            data.inventory?.Validate();
            if(data.ignarothStates!=null&&(data.ignarothStates.Length>1||data.ignarothStates.Length==1&&data.ignarothStates[0]==null))throw new InvalidDataException("Invalid Ignaroth envelope");
            data.ignaroth?.Validate(Edrath.Exploration.IgnarothRules.Earned(data));
            if(data.ignaroth?.inside==true&&(data.sceneId!=Edrath.Core.PhaseSevenScenes.ReferenceId||data.nivoria?.inside==true||data.inventory?.xalkora?.inside==true))throw new InvalidDataException("Ignaroth requires one cumulative regional location owner");
            if(data.referenceWorldStates!=null&&(data.referenceWorldStates.Length>1||data.referenceWorldStates.Length==1&&data.referenceWorldStates[0]==null))throw new InvalidDataException("Invalid reference-world envelope.");
            data.referenceWorld?.Validate();
            if(data.explorationStates!=null&&(data.explorationStates.Length>1||data.explorationStates.Length==1&&data.explorationStates[0]==null))throw new InvalidDataException("Invalid exploration envelope.");
            data.exploration?.Validate();
            if(data.referenceWorld!=null&&data.referenceWorld.sceneId!=data.sceneId)throw new InvalidDataException("Reference checkpoint belongs to another scene.");
            if(data.mandateStates!=null&&(data.mandateStates.Length>1||data.mandateStates.Length==1&&data.mandateStates[0]==null)||
               data.mandateResourceStates!=null&&(data.mandateResourceStates.Length>1||data.mandateResourceStates.Length==1&&data.mandateResourceStates[0]==null))
                throw new InvalidDataException("Invalid optional Mandate envelope.");
            data.mandate?.Validate();
            data.mandateResources?.Validate();
        }
    }
}
