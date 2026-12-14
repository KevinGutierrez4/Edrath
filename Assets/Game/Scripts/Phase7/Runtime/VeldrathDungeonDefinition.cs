using System;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Per-place data, consumed by the existing campaign adapter and combat owners.
    public sealed class VeldrathDungeonDefinition : ScriptableObject
    {
        public int Index;
        public string DisplayName, MechanismClue;
        public EnemyDefinition[] Profiles;
        public ArenaWave[] Encounters;
        public Vector3[] EncounterTriggers, MechanismPositions;
        public Vector3 MuralPosition, SecretPosition, GatePosition;
        public float GateWidth=6;
        public int SecretExperience=120;
        public int[] RequiredMechanismForEncounter={0,3,3};
        public PollenHazardProfile Pollen;
        public ItemStack[] SecretReward=Array.Empty<ItemStack>();
        public void Validate()
        {
            if(Index<0||Index>2||string.IsNullOrWhiteSpace(DisplayName)||string.IsNullOrWhiteSpace(MechanismClue)||
                Profiles==null||Profiles.Length==0||Encounters==null||Encounters.Length!=3||EncounterTriggers==null||EncounterTriggers.Length!=3||
                MechanismPositions==null||MechanismPositions.Length!=(Index==1?6:3)||GateWidth<4||SecretExperience<0||SecretReward==null||
                RequiredMechanismForEncounter==null||RequiredMechanismForEncounter.Length!=3||RequiredMechanismForEncounter[0]!=0)
                throw new ArgumentException("Incomplete regional dungeon definition.");
            foreach(int progress in RequiredMechanismForEncounter)if(progress<0||progress>3)throw new ArgumentException("Invalid mechanism requirement.");
            if(Index==2){if(Pollen==null)throw new ArgumentException("Pollen P0 profile required.");Pollen.Validate();}
            foreach(var profile in Profiles){if(profile==null)throw new ArgumentException("Missing dungeon profile.");profile.Validate();}
            foreach(var encounter in Encounters)
            {
                if(encounter==null||encounter.Enemies==null||encounter.Enemies.Length==0)throw new ArgumentException("Empty dungeon encounter.");
                foreach(var spawn in encounter.Enemies)EnemySpawnResolver.Resolve(Profiles,spawn);
            }
        }
        public static VeldrathDungeonDefinition Load(int index)=>Resources.Load<VeldrathDungeonDefinition>("F9Dungeon"+(index+1));
        public string SceneId=>PhaseSevenScenes.LocalDungeonId(Index);
    }
}
